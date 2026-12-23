using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>
    /// 오른쪽 상점. 호수 위에 드리운 탁본 한 장에 정간보처럼 표를 짰다.
    /// 세로줄 하나가 살 것 하나이고, 위에서부터 이름, 지금 가진 만큼, 값을 적는다.
    /// </summary>
    public sealed class ShopPanel : VisualElement
    {
        /// <summary>새로 열린 줄이 깜박이는 시간.</summary>
        const float FreshSeconds = 7;
        const float Wide = 64;
        const int Cols = 5;

        sealed class Item
        {
            public VisualElement Root, Done, Mile;
            public Label Count;
            public Price Price;
            public Action Refresh;
            public float Bump, Fresh;
            public bool Open;
        }

        /// <summary>값 한 칸. 살 수 있으면 붉은 동그라미를 찍고, 모자라면 모인 만큼 아래 줄이 차오른다.</summary>
        sealed class Price : VisualElement
        {
            readonly VisualElement _seal, _fill;
            readonly Label _when, _n, _unit;

            public Price(int seed)
            {
                AddToClassList("price");
                pickingMode = PickingMode.Ignore;
                Add(Ui.Box("price__top", _seal = new Seal(null, seed), _when = Ui.Text("", "price__when")));
                Add(_n = Ui.Text("", "price__n"));
                Add(_unit = Ui.Text("", "price__unit"));
                Add(_fill = Ui.Box("price__fill"));
            }

            /// <param name="count">한 번에 사는 수. 하나면 적지 않는다.</param>
            public void Set(double cost, double have, double rate, int count = 1)
            {
                bool can = have >= cost;
                EnableInClassList("price--can", can);
                _seal.Show(can);
                _when.Set(can ? count > 1 ? "+" + count : "" : rate > 0 ? Num.Wait((cost - have) / rate) : "");
                var (n, unit) = Cut(Num.Format(cost));
                _n.Set(n);
                _n.EnableInClassList("price__n--long", n.Length > 5);
                _unit.Set(unit);
                _unit.EnableInClassList("price__unit--long", unit.Length > 3);
                _unit.Show(unit != "");
                _fill.style.width = Length.Percent(can ? 0 : (float)(100 * have / Math.Max(1, cost)));
            }

            /// <summary>값 대신 말을 적는다.</summary>
            public void Say(string word)
            {
                RemoveFromClassList("price--can");
                _seal.Show(false);
                _when.Set("");
                _n.Set(word);
                _n.RemoveFromClassList("price__n--long");
                _unit.Show(false);
                _fill.style.width = 0;
            }

            /// <summary>큰 수를 숫자와 단위로 가른다. 단위는 아랫줄에 적는다.</summary>
            static (string, string) Cut(string s)
            {
                for (int i = 0; i < s.Length; i++)
                    if (s[i] >= '가' || s[i] == '×' || s[i] == 'e') return (s.Substring(0, i), s.Substring(i));
                return (s, "");
            }
        }

        readonly GameUi _ui;
        readonly GameHost _host;
        readonly List<Item> _items = new List<Item>();
        readonly Item[] _lotus = new Item[LakeParams.Tones], _arts = new Item[Content.Arts.Length], _bands = new Item[Content.Instruments.Length];
        readonly VisualElement[] _seg = new VisualElement[3];
        readonly VisualElement _done, _autoLotus, _autoArts, _more;
        readonly Jeonggan _head, _tones, _skill, _band;
        readonly ScrollView _scroll;
        readonly Label _have;
        int _amount; // 0 하나, 1 열, 2 살 수 있는 만큼
        float _timer;
        bool _warm;

        Game G => _host.Game;

        /// <summary>시범 손이 짚을 칸.</summary>
        public VisualElement Plate(int tone) => _lotus[tone].Root;
        public VisualElement Tile(ArtId art) => _arts[(int)art].Root;

        public ShopPanel(GameUi ui)
        {
            _ui = ui;
            _host = ui.Host;
            AddToClassList("shop");
            pickingMode = PickingMode.Position;
            var sheet = new Takbon(_host.Art.rubbing, 4);
            sheet.AddToClassList("shop__sheet");
            Add(sheet);

            var scroll = _scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("shop__scroll");
            scroll.mouseWheelScrollSize = 420;
            Add(scroll);
            Add(_more = new FadeDown());

            _head = new Jeonggan(1, new[] { Wide * 2, Wide, Wide, Wide }, new[] { 36f });
            var have = _head.Put(Ui.Box("shop__have", _have = Ui.Text("")));
            have.pickingMode = PickingMode.Position;
            _ui.Tip.Attach(have, Side.Left, t =>
            {
                if (_host.Input.BrushOn) t.Name(Words.Echo).Say("가진 울림", Num.Live(G.Run.echo));
                else t.Name("연꽃").Say("심은 연꽃", G.TotalLotus.ToString()).Say("심을 수 있는 자리", G.LotusCapacity.ToString());
            });
            string[] names = { "하나", "열", "모두" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                _seg[i] = Ui.Box("amount", Ui.Text(names[i]));
                _head.Put(_seg[i]).Press(() => { _amount = k; UiSound.Click(); Refresh(); });
            }
            scroll.Add(_head);

            _tones = new Jeonggan(2, Jeonggan.Even(Cols, Wide), new[] { 108f, 38, 62 });
            for (int t = 0; t < LakeParams.Tones; t++) LotusColumn(t);
            _autoLotus = Auto(_tones, "저절로 심기", () => G.Perm.autoLotus = !G.Perm.autoLotus, Scene.AutoPlant);
            scroll.Add(_tones);

            // 값이 싼 차례가 아니라 배우는 차례로 놓는다
            _skill = new Jeonggan(3, Jeonggan.Even(Cols, Wide), new[] { 116f, 34, 62 });
            _done = Ui.Box("mastered").Rubbed(Rub.Small, 9);
            for (int i = 0; i < Content.Arts.Length; i++) ArtColumn(i);
            _autoArts = Auto(_skill, "저절로 익히기", () => G.Perm.autoArts = !G.Perm.autoArts, Scene.AutoLearn);
            scroll.Add(_skill);
            scroll.Add(_done);

            _band = new Jeonggan(4, Jeonggan.Even(Cols, Wide), new[] { 68f, 34, 62 });
            for (int i = 0; i < Content.Instruments.Length; i++) BandColumn(i);
            scroll.Add(_band);
        }

        VisualElement Auto(Jeonggan table, string name, Action toggle, Scene scene)
        {
            var b = table.Foot(30, Ui.Box("auto", Ui.Text(name)), Ui.Box("auto__state", Ui.Text(""))).Press(() => { toggle(); UiSound.Click(); Refresh(); });
            _ui.Tip.Attach(b, Side.Left, t => t.Name(name).Play(scene));
            return b;
        }

        // ─── 세로줄 ───────────────────────────────────────────────────

        void Buyable(Item it, string sound, Action buy, Func<bool> can)
        {
            it.Root.Press(() =>
            {
                buy();
                UiSound.Play?.Invoke(sound);
                it.Bump = 0.12f;
                it.Fresh = 0;
                it.Root.AddToClassList("col--bump");
                Refresh();
            }, can, repeat: true);
            _items.Add(it);
        }

        /// <summary>놀이하는 동안 새로 열린 줄은 한동안 깜박여 눈에 띄게 한다.</summary>
        void Opened(Item it, bool open)
        {
            if (open && !it.Open && _warm) it.Fresh = FreshSeconds;
            it.Open = open;
            it.Root.EnableInClassList("col--fresh", it.Fresh > 0 && Mathf.Repeat(it.Fresh, 1) > 0.4f);
        }

        // ─── 연꽃 ─────────────────────────────────────────────────────

        int Amount()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.ctrlKey.isPressed) return 2;
            if (kb != null && kb.shiftKey.isPressed) return 1;
            return _amount;
        }

        int CountFor(int t)
        {
            int a = Amount();
            int room = Math.Max(0, G.LotusCapacity - G.TotalLotus);
            return a == 0 ? 1 : a == 1 ? Math.Max(1, Math.Min(10, room)) : Math.Max(1, G.MaxAffordableLotus(t, G.Run.echo));
        }

        void LotusColumn(int t)
        {
            var def = Content.Tones[t];
            var flower = new Rosette(t, "tone__flower");
            var name = Ui.Text(def.Name, "tone__name");
            var late = Ui.Box("tone__late");
            Down late1 = new Down("tone__need", 21), late2 = new Down("tone__need", 21);
            late.Add(late1);
            late.Add(late2);
            var it = _lotus[t] = new Item();
            var count = Ui.Box("count", it.Count = Ui.Text("", "count__n"), it.Mile = Ui.Box("count__mile"));
            it.Root = _tones.Put(Ui.Box("tone", flower, name, late), count, it.Price = new Price(t));
            Buyable(it, "plant", () => G.BuyLotus(t, CountFor(t)),
                () => G.ToneUnlocked(t) && G.TotalLotus < G.LotusCapacity && G.Run.echo >= G.LotusCostTotal(t, CountFor(t)));
            it.Refresh = () =>
            {
                bool open = G.ToneUnlocked(t), next = !open && (t == 0 || G.ToneUnlocked(t - 1));
                // 아직 열리지 않은 음은 빈 칸으로 둔다. 바로 다음 음에만 열리는 때를 적는다
                it.Root.EnableInClassList("col--empty", !open && !next);
                flower.Show(open);
                name.Show(open);
                late.Show(next);
                count.visible = open;
                it.Price.visible = open;
                Opened(it, open);
                // 제철 음은 이름만 뒤집는다. 꽃까지 흰 칸에 놓으면 흰 상 꽃이 보이지 않는다
                name.EnableInClassList("cell--on", t == G.Perm.act);
                if (!open)
                {
                    if (!next) return;
                    var (a, b) = Words.When(G, def.Stage);
                    late1.Set(a);
                    late2.Set(b);
                    return;
                }
                int n = CountFor(t), have = G.Run.lotus[t];
                it.Count.Set(have.ToString());
                // 줄이 다 차면 이 음의 울림이 곱절이 된다
                int mile = Game.NextMilestone(have), from = 0;
                foreach (int m in Content.Milestones) if (m <= have) from = m;
                it.Mile.style.width = Length.Percent(mile > 0 ? 100f * (have - from) / (mile - from) : 100);
                if (G.TotalLotus >= G.LotusCapacity) it.Price.Say("가득");
                else it.Price.Set(G.LotusCostTotal(t, n), G.Run.echo, G.Run.rate, n);
            };
            _ui.Tip.Attach(it.Root, Side.Left, tip =>
            {
                if (!G.ToneUnlocked(t))
                {
                    if (t > 0 && !G.ToneUnlocked(t - 1)) return;
                    tip.Name(def.Name).Play(Scenes.Trait(t), 0, true).Note(Words.Whenever(G, def.Stage) + " 심을 수 있다");
                    return;
                }
                tip.Name(def.Name, G.Run.lotus[t] + "송이").Play(Scenes.Trait(t), 0, true).Note(Words.Trait(t));
                tip.Say("한 송이 울림", Num.Format(G.P.Value[t]));
                tip.Say("물결 너비", G.P.Radius[t].ToString("0.0"));
                tip.Say("쉬는 시간", Num.Seconds(G.P.Recharge[t]));
                if (t == (int)Tone.Gak) tip.Say("자란 만큼", Num.LiveMult(G.GrowthMult));
                if (t == G.Perm.act) tip.Say("제철", "×3");
                int mile = Game.NextMilestone(G.Run.lotus[t]);
                if (mile > 0) tip.Say(mile + "송이가 되면", Num.Mult(2 + 0.15 * G.StarLevel(StarId.Bang)));
            });
        }

        // ─── 기예와 악기 ──────────────────────────────────────────────

        Item Column(Jeonggan table, string name, int seed)
        {
            var it = new Item();
            it.Root = table.Put(Ui.Box("skill", new Down(name.Length > 4 ? "skill__name skill__name--long" : "skill__name", name.Length > 4 ? 24 : 26, name)),
                Ui.Box("count", it.Count = Ui.Text("", "count__n")), it.Price = new Price(seed));
            return it;
        }

        void ArtColumn(int i)
        {
            var def = Content.Arts[i];
            var it = _arts[i] = Column(_skill, def.Name, i + 11);
            Buyable(it, "buy", () => G.BuyArt(i), () => G.ArtUnlocked(i) && !G.ArtMaxed(i) && G.Run.echo >= G.ArtCost(i));
            _done.Add(it.Done = Ui.Text(def.Name, "mastered__name"));
            it.Done.pickingMode = PickingMode.Position;
            it.Refresh = () =>
            {
                bool open = G.ArtUnlocked(i), max = open && G.ArtMaxed(i);
                it.Root.Show(open && !max);
                it.Done.Show(max);
                Opened(it, open);
                if (!open || max) return;
                int l = G.Run.arts[i];
                it.Count.Set(l > 0 ? l.ToString() : "");
                it.Price.Set(G.ArtCost(i), G.Run.echo, G.Run.rate);
            };
            void Fill(Tip tip)
            {
                int l = G.Run.arts[i];
                tip.Name(def.Name, l == 0 ? "" : G.ArtMaxed(i) ? "다 익혔다" : (def.Max < 900 ? l + " / " + def.Max : l.ToString()) + "단").Play(Scenes.Of(def.Id)).Note(Words.Of(def.Id));
                if (l > 0) tip.Say("지금", def.Effect(l));
                if (!G.ArtMaxed(i)) tip.Say(l > 0 ? "다음" : "익히면", def.Effect(l + 1));
            }
            _ui.Tip.Attach(it.Root, Side.Left, Fill);
            _ui.Tip.Attach(it.Done, Side.Left, Fill);
        }

        void BandColumn(int i)
        {
            var def = Content.Instruments[i];
            var it = _bands[i] = Column(_band, def.Name, i + 21);
            Buyable(it, "buy", () => G.BuyInstrument(i), () => G.InstrumentUnlocked(i) && G.Run.echo >= G.InstrumentCost(i));
            it.Refresh = () =>
            {
                bool open = G.InstrumentUnlocked(i);
                it.Root.Show(open);
                Opened(it, open);
                if (!open) return;
                int l = G.Run.instruments[i];
                it.Count.Set(l > 0 ? l.ToString() : "");
                it.Price.Set(G.InstrumentCost(i), G.Run.echo, G.Run.rate);
            };
            _ui.Tip.Attach(it.Root, Side.Left, tip => BandTip(tip, G, i));
        }

        static void BandTip(Tip tip, Game g, int i)
        {
            var def = Content.Instruments[i];
            int l = g.Run.instruments[i];
            tip.Name(def.Name, l > 0 ? l + "단" : "").Play(Scenes.Of(def.Id)).Note(Words.Of(def.Id));
            if (l > 0) tip.Say("지금 모든 울림", Num.Mult(Math.Pow(g.InstrumentStep, l)));
            tip.Say(l > 0 ? "다음 단" : "익히면 모든 울림", Num.Mult(Math.Pow(g.InstrumentStep, l + 1)));
        }

        // ─── 새로 고침 ────────────────────────────────────────────────

        static void Mark(VisualElement auto, bool on)
        {
            auto[1].EnableInClassList("cell--on", on);
            ((Label)auto[1][0]).Set(on ? "켬" : "끔");
        }

        static int Shown(Item[] items)
        {
            int n = 0;
            foreach (var it in items) if (it.Root.Shown()) n++;
            return n;
        }

        public void Refresh()
        {
            int a = Amount();
            for (int i = 0; i < 3; i++) _seg[i].EnableInClassList("cell--on", i == a);
            foreach (var it in _items) it.Refresh();
            _warm = true;
            // 붓을 든 동안에는 위쪽 숫자가 숨으므로 가진 울림을 여기에 적는다
            bool brush = _host.Input.BrushOn;
            _have.Set(brush ? Num.Live(G.Run.echo) : G.TotalLotus + " / " + G.LotusCapacity);
            bool band = G.InstrumentUnlocked(0);
            Mark(_autoLotus, G.Perm.autoLotus);
            Mark(_autoArts, G.Perm.autoArts);
            _tones.Fit(Cols, G.StarLevel(StarId.Cheongi) > 0);
            _skill.Fit(Shown(_arts), G.StarLevel(StarId.Gaeyang) > 0);
            _band.Fit(Shown(_bands));
            _band.Show(band);
            bool any = false;
            foreach (var it in _arts) any |= it.Done.Shown();
            _done.Show(any);
        }

        /// <summary>저장을 새로 열었다. 이미 열려 있던 줄이 새것처럼 깜박이지 않게 한다.</summary>
        public void Forget()
        {
            _warm = false;
            foreach (var it in _items) { it.Open = false; it.Fresh = 0; }
        }

        public void Tick(float dt)
        {
            foreach (var it in _items)
            {
                if (it.Fresh > 0) it.Fresh -= dt;
                if (it.Bump <= 0) continue;
                it.Bump -= dt;
                if (it.Bump <= 0) it.Root.RemoveFromClassList("col--bump");
            }
            var bar = _scroll.verticalScroller;
            _more.EnableInClassList("more--on", bar.highValue > 8 && bar.value < bar.highValue - 8);
            _timer -= dt;
            if (_timer > 0) return;
            _timer = 0.1f;
            Refresh();
        }
    }
}
