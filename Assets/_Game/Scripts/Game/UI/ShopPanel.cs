using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>오른쪽 상점. 연꽃, 기예, 악기를 한 줄로 쌓고, 다음에 열릴 것 하나만 흐리게 보여 준다.</summary>
    public sealed class ShopPanel : VisualElement
    {
        sealed class Item
        {
            public VisualElement Root, Fill;
            public Label Name, Count, Sub, Cost, Times;
            public Action Refresh;
            public float Bump;
            public LotusIcon Lotus;
        }

        readonly GameUi _ui;
        readonly GameHost _host;
        readonly List<Item> _items = new List<Item>();
        readonly VisualElement[] _seg = new VisualElement[3];
        readonly VisualElement _instrSec, _autoLotus, _autoArts, _more;
        readonly ScrollView _scroll;
        readonly Label _title;
        int _amount; // 0 하나, 1 열, 2 최대
        float _timer;
        bool _tight;

        Game G => _host.Game;

        public ShopPanel(GameUi ui)
        {
            _ui = ui;
            _host = ui.Host;
            AddToClassList("shop");
            pickingMode = PickingMode.Position;
            Add(new BrushFrame(Ink.A(Palette.Paper, 0.40f), true));

            var seg = Ui.Box("seg");
            string[] names = { "×1", "×10", "최대" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                _seg[i] = Ui.Text(names[i], "seg__b").Press(() => { _amount = k; UiSound.Click(); Refresh(); });
                seg.Add(_seg[i]);
            }
            Add(Ui.Box("shop__top", _title = Ui.Text("연못", "shop__title"), seg));
            ui.Tip.Attach(seg, Side.Left, t => t.Title("한 번에 심을 송이").Body("Shift를 누르고 있으면 열 송이, Ctrl을 누르고 있으면 심을 수 있는 만큼 심는다."));

            var scroll = _scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("shop__scroll");
            scroll.mouseWheelScrollSize = 420;
            Add(scroll);
            Add(_more = new FadeDown());

            scroll.Add(Section("연꽃", out _autoLotus, () => G.Perm.autoLotus = !G.Perm.autoLotus));
            for (int t = 0; t < LakeParams.Tones; t++) scroll.Add(LotusRow(t));
            scroll.Add(Section("기예", out _autoArts, () => G.Perm.autoArts = !G.Perm.autoArts));
            // 값이 싼 차례가 아니라 배우는 차례로 놓는다
            for (int i = 0; i < Content.Arts.Length; i++) scroll.Add(ArtRow(i));
            scroll.Add(_instrSec = Section("악기", out _, null));
            for (int i = 0; i < Content.Instruments.Length; i++) scroll.Add(InstrumentRow(i));
        }

        VisualElement Section(string name, out VisualElement auto, Action toggle)
        {
            var row = Ui.Box("shop__sec", Ui.Text(name, "shop__sec-name"));
            var line = new BrushRule(Ink.A(Palette.Paper, 0.35f));
            line.AddToClassList("shop__sec-line");
            row.Add(line);
            auto = null;
            if (toggle != null)
            {
                auto = Ui.Text("", "auto").Press(() => { toggle(); UiSound.Click(); Refresh(); });
                row.Add(auto);
            }
            return row;
        }

        Item Make(VisualElement icon, string name, string hanja, Action buy, Func<bool> can)
        {
            var it = new Item();
            it.Root = Ui.Box("item");
            it.Root.Add(new Sheen());
            it.Root.Add(it.Fill = Ui.Box("item__fill"));
            var holder = Ui.Box("item__icon", icon);
            it.Name = Ui.Text(name, "item__name");
            var head = Ui.Box("item__line", it.Name);
            if (hanja != "") head.Add(Ui.Text(hanja, "item__hanja"));
            head.Add(it.Count = Ui.Text("", "item__count"));
            it.Root.Add(holder);
            it.Root.Add(Ui.Box("item__mid", head, it.Sub = Ui.Text("", "item__sub")));
            it.Root.Add(Ui.Box("item__right", it.Cost = Ui.Text("", "item__cost"), it.Times = Ui.Text("", "item__times")));
            it.Root.Press(() =>
            {
                buy();
                UiSound.Play?.Invoke("buy");
                it.Bump = 0.12f;
                it.Root.AddToClassList("item--bump");
                Refresh();
            }, can, repeat: true);
            _items.Add(it);
            return it;
        }

        static Label Seal(string s) => Ui.Text(s, "item__seal");

        void Price(Item it, double cost, bool locked, bool maxed)
        {
            double have = G.Run.echo;
            bool can = !locked && !maxed && have >= cost;
            it.Root.EnableInClassList("item--can", can);
            it.Root.EnableInClassList("item--locked", locked);
            it.Root.EnableInClassList("item--max", maxed);
            it.Cost.Set(maxed ? "다 익힘" : locked ? "" : Num.Format(cost));
            it.Fill.style.width = Length.Percent(maxed || locked || can ? 0 : (float)Math.Min(100, 100 * have / Math.Max(1, cost)));
            string wait = "";
            if (!can && !locked && !maxed && G.Run.rate > 0) wait = Num.Wait((cost - have) / G.Run.rate);
            it.Times.Set(wait);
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

        VisualElement LotusRow(int t)
        {
            var def = Content.Tones[t];
            var icon = new LotusIcon(t);
            var it = Make(icon, def.Name, def.Hanja, () => G.BuyLotus(t, CountFor(t)),
                () => G.ToneUnlocked(t) && G.TotalLotus < G.LotusCapacity && G.Run.echo >= G.LotusCostTotal(t, CountFor(t)));
            it.Lotus = icon;
            it.Refresh = () =>
            {
                bool open = G.ToneUnlocked(t);
                bool next = !open && (t == 0 || G.ToneUnlocked(t - 1));
                it.Root.Show(open || next);
                icon.Lit = open;
                if (!open)
                {
                    it.Name.Set("아직 잠긴 음");
                    it.Sub.Set(LockText(def.Stage));
                    it.Count.Set("");
                    Price(it, 0, true, false);
                    return;
                }
                int n = CountFor(t), have = G.Run.lotus[t];
                bool full = G.TotalLotus >= G.LotusCapacity;
                it.Name.Set(def.Name);
                it.Count.Set(have + "송이" + (n > 1 ? "  <color=#F2B84B>+" + n + "</color>" : ""));
                int mile = Game.NextMilestone(have);
                // 항하사부터는 단위가 길어 값과 부딪히므로 말을 줄인다
                string each = Num.Format(G.P.Value[t]);
                it.Sub.Set("한 송이 " + each + (mile > 0 ? " · " + mile + (each.Length > 7 ? "에 " : "송이에 ") + Num.Mult(2 + 0.15 * G.StarLevel(StarId.Bang)) : ""));
                Price(it, G.LotusCostTotal(t, n), false, full);
                if (full) it.Cost.Set("가득 참");
            };
            _ui.Tip.Attach(it.Root, Side.Left, tip =>
            {
                if (!G.ToneUnlocked(t)) { tip.Title("아직 잠긴 음").Body(LockText(def.Stage)); return; }
                tip.Title(def.Name + " · " + def.Element + "의 음").Body(def.Desc);
                tip.Row("한 번 울릴 때", Num.Format(G.P.Value[t]));
                tip.Row("물결 반경", G.P.Radius[t].ToString("0.0"));
                tip.Row("회복 시간", G.P.Recharge[t].ToString("0.0") + "초");
                if (t == G.Perm.act) tip.Row("제철 음", "×3");
                if (t == (int)Tone.Gak) tip.Row("이번 밤에 자란 만큼", Num.Mult(G.GrowthMult));
                if (t > 0) tip.Row("상생", Content.Tones[t - 1].Name + " 다음에 울리면");
                else if (G.LoopClosed) tip.Row("상생", Content.Tones[4].Name + " 다음에 울리면");
                tip.Row("연못의 연꽃", G.TotalLotus + " / " + G.LotusCapacity);
            });
            return it.Root;
        }

        string LockText(int stage)
        {
            int act = stage / Content.StonesPerAct, stone = stage % Content.StonesPerAct;
            if (act > G.Perm.act) return Content.Acts[act].Season + (stone == 0 ? "이 오면 열린다" : "에 침묵석 " + stone + "개를 깨면 열린다");
            return "침묵석을 " + Math.Max(1, stage - G.Stage) + "개 더 깨면 열린다";
        }

        // ─── 기예 ─────────────────────────────────────────────────────

        VisualElement ArtRow(int i)
        {
            var def = Content.Arts[i];
            var it = Make(Ui.Box("item__seal", new ArtGlyph(def.Id)), def.Name, "", () => G.BuyArt(i), () => G.ArtUnlocked(i) && !G.ArtMaxed(i) && G.Run.echo >= G.ArtCost(i));
            it.Refresh = () =>
            {
                bool open = G.ArtUnlocked(i);
                it.Root.Show(open);
                if (!open) return;
                int l = G.Run.arts[i];
                bool max = G.ArtMaxed(i);
                it.Count.Set(l > 0 ? l + "단" : "");
                it.Sub.Set(max ? def.Effect(l) : l == 0 ? def.Effect(1) : def.Effect(l) + " → " + Tail(def.Effect(l), def.Effect(l + 1)));
                Price(it, G.ArtCost(i), false, max);
                // 다 익힌 기예는 한 줄로 접어, 아직 살 수 있는 것과 악기에 자리를 내준다
                it.Root.EnableInClassList("item--done", max);
                if (!max) return;
                it.Count.Set(l + "단 · 다 익힘");
                it.Cost.Set(def.Effect(l));
            };
            _ui.Tip.Attach(it.Root, Side.Left, tip =>
            {
                int l = G.Run.arts[i];
                tip.Title(def.Name).Body(def.Desc);
                tip.Row("지금", l == 0 ? "아직 익히지 않음" : def.Effect(l));
                if (!G.ArtMaxed(i)) tip.Row("다음", def.Effect(l + 1));
                if (def.Max < 900) tip.Row("단수", l + " / " + def.Max);
            });
            return it.Root;
        }

        // 「반경 +6% → 반경 +12%」에서 되풀이되는 앞말을 덜어 낸다
        static string Tail(string a, string b)
        {
            int cut = b.LastIndexOf(' ');
            return cut > 0 && a.Length > cut && a.Substring(0, cut) == b.Substring(0, cut) ? b.Substring(cut + 1) : b;
        }

        // ─── 악기 ─────────────────────────────────────────────────────

        VisualElement InstrumentRow(int i)
        {
            var def = Content.Instruments[i];
            var seal = Seal(def.Hanja.Substring(def.Hanja.Length - 1));
            seal.AddToClassList("hanja");
            var it = Make(seal, def.Name, def.Hanja, () => G.BuyInstrument(i), () => G.InstrumentUnlocked(i) && G.Run.echo >= G.InstrumentCost(i));
            it.Refresh = () =>
            {
                bool open = G.InstrumentUnlocked(i);
                it.Root.Show(open);
                if (!open) return;
                int l = G.Run.instruments[i];
                it.Count.Set(l > 0 ? l + "단" : "");
                it.Sub.Set("모든 울림 " + Num.Mult(Math.Pow(G.InstrumentStep, l)) + " → " + Num.Mult(Math.Pow(G.InstrumentStep, l + 1)));
                Price(it, G.InstrumentCost(i), false, false);
            };
            _ui.Tip.Attach(it.Root, Side.Left, tip =>
            {
                tip.Title(def.Name).Body(def.Passive + " 익힐수록 더 자주, 더 크게 울린다.");
                tip.Row("직접 울리기(" + (i + 1) + ")", def.Active);
                tip.Row("드는 맥", Num.Percent(def.PulseCost));
                tip.Row("모든 울림", Num.Mult(Math.Pow(G.InstrumentStep, G.Run.instruments[i])));
            });
            return it.Root;
        }

        // ─── 새로 고침 ────────────────────────────────────────────────

        static void Auto(VisualElement e, bool have, bool on, string verb)
        {
            e.Show(have);
            if (!have) return;
            ((Label)e).Set(on ? "저절로 " + verb + "는 중" : "저절로 " + verb + "기 멈춤");
            e.EnableInClassList("auto--on", on);
        }

        public void Refresh()
        {
            int a = Amount();
            for (int i = 0; i < 3; i++) _seg[i].EnableInClassList("seg__b--on", i == a);
            foreach (var it in _items) it.Refresh();
            // 붓을 든 동안에는 위쪽 숫자가 숨으므로 가진 울림을 여기에 적는다
            _title.Set(_host.Input.BrushOn ? "<size=14><color=#B9BECB>울림</color></size>  " + Num.Format(G.Run.echo) : "연못");
            _instrSec.Show(G.InstrumentUnlocked(0));
            Fit();
            Auto(_autoLotus, G.StarLevel(StarId.Cheongi) > 0, G.Perm.autoLotus, "심");
            Auto(_autoArts, G.StarLevel(StarId.Gaeyang) > 0, G.Perm.autoArts, "익히");
        }

        /// <summary>다 보이지 않을 만큼 길어지면 칸을 조금 낮춰, 살 수 있는 것이 되도록 한눈에 들어오게 한다.</summary>
        void Fit()
        {
            float view = _scroll.contentViewport.layout.height, all = _scroll.contentContainer.layout.height;
            if (!(view > 100) || !(all > 0)) return;
            // 낮춘 칸을 되돌렸을 때 늘어날 높이. 스타일의 shop--tight와 맞춘다
            float more = 12 + 3 * 7;
            foreach (var it in _items)
                if (it.Root.resolvedStyle.display != DisplayStyle.None) more += it.Root.ClassListContains("item--done") ? 5 : 9;
            _tight = _tight ? all + more > view : all > view + 1;
            EnableInClassList("shop--tight", _tight);
        }

        public void Tick(float dt)
        {
            foreach (var it in _items)
            {
                if (it.Bump <= 0) continue;
                it.Bump -= dt;
                if (it.Bump <= 0) it.Root.RemoveFromClassList("item--bump");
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
