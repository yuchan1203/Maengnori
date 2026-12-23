using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>오른쪽 상점. 음마다 패 하나, 기예와 악기는 그림 칸 두 줄로 놓는다. 다 익힌 기예는 아래에 메달로 모인다.</summary>
    public sealed class ShopPanel : VisualElement
    {
        /// <summary>새로 열린 칸이 빛나는 시간.</summary>
        const float FreshSeconds = 7;

        sealed class Item
        {
            public VisualElement Root, Fill, Done;
            public Label Count, Plus;
            public Worth Cost, Each;
            public Label Times;
            public RingGauge Ring;
            public Action Refresh;
            public float Bump, Fresh;
            public bool Open;
        }

        readonly GameUi _ui;
        readonly GameHost _host;
        readonly List<Item> _items = new List<Item>();
        readonly Item[] _lotus = new Item[LakeParams.Tones], _arts = new Item[Content.Arts.Length];
        readonly VisualElement[] _seg = new VisualElement[3];
        readonly VisualElement _bandGrid, _bandSec, _done, _autoLotus, _autoArts, _more;
        readonly ScrollView _scroll;
        readonly Worth _top;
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
            Add(new BrushFrame(Ink.A(Palette.Paper, 0.40f), true));

            var seg = Ui.Box("seg");
            string[] names = { "×1", "×10", "∞" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                _seg[i] = Ui.Text(names[i], "seg__b").Press(() => { _amount = k; UiSound.Click(); Refresh(); });
                seg.Add(_seg[i]);
            }
            _autoLotus = Auto(() => G.Perm.autoLotus = !G.Perm.autoLotus, Scene.AutoPlant, () => G.Perm.autoLotus);
            _autoArts = Auto(() => G.Perm.autoArts = !G.Perm.autoArts, Scene.AutoLearn, () => G.Perm.autoArts);
            Add(Ui.Box("shop__top", _top = new Worth(Sign.Flower, "shop__have", 24), _autoLotus, seg));

            var scroll = _scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("shop__scroll");
            scroll.mouseWheelScrollSize = 420;
            Add(scroll);
            Add(_more = new FadeDown());

            for (int t = 0; t < LakeParams.Tones; t++) scroll.Add(LotusPlate(t));
            scroll.Add(Section(_autoArts));
            // 값이 싼 차례가 아니라 배우는 차례로 놓는다
            var grid = Ui.Box("tiles");
            _done = Ui.Box("medals");
            for (int i = 0; i < Content.Arts.Length; i++) grid.Add(ArtTile(i));
            scroll.Add(grid);
            scroll.Add(_done);
            scroll.Add(_bandSec = Section(null));
            scroll.Add(_bandGrid = Ui.Box("tiles"));
            for (int i = 0; i < Content.Instruments.Length; i++) _bandGrid.Add(BandTile(i));
        }

        static VisualElement Section(VisualElement auto)
        {
            var line = new BrushRule(Ink.A(Palette.Paper, 0.35f));
            line.AddToClassList("shop__sec-line");
            return Ui.Box("shop__sec", line, auto);
        }

        VisualElement Auto(Action toggle, Scene scene, Func<bool> on)
        {
            var b = Ui.Box("auto", new SignIcon(Sign.Auto, 20)).Press(() => { toggle(); UiSound.Click(); Refresh(); });
            _ui.Tip.Attach(b, Side.Left, t => t.Play(scene).Row(Sign.Auto, "", on() ? Palette.Gold : Palette.Paper, !on()));
            return b;
        }

        // ─── 칸 ───────────────────────────────────────────────────────

        void Buyable(Item it, string sound, Action buy, Func<bool> can)
        {
            it.Root.Press(() =>
            {
                buy();
                UiSound.Play?.Invoke(sound);
                it.Bump = 0.12f;
                it.Fresh = 0;
                it.Root.AddToClassList("item--bump");
                Refresh();
            }, can, repeat: true);
            _items.Add(it);
        }

        void Price(Item it, double cost, bool full = false)
        {
            double have = G.Run.echo;
            bool can = !full && have >= cost;
            it.Root.EnableInClassList("item--can", can);
            it.Root.EnableInClassList("item--full", full);
            it.Cost.Show(!full);
            it.Cost.Of(can ? Palette.Gold : Ink.A(Palette.Paper, 0.45f)).Set(Num.Format(cost));
            it.Fill.style.width = Length.Percent(full || can ? 0 : (float)Math.Min(100, 100 * have / Math.Max(1, cost)));
            it.Times.Set(!can && !full && G.Run.rate > 0 ? Num.Wait((cost - have) / G.Run.rate) : "");
        }

        /// <summary>놀이하는 동안 새로 열린 칸은 한동안 빛나 눈에 띄게 한다.</summary>
        void Opened(Item it, bool open)
        {
            if (open && !it.Open && _warm) it.Fresh = FreshSeconds;
            it.Open = open;
            it.Root.EnableInClassList("item--fresh", it.Fresh > 0 && Mathf.Repeat(it.Fresh, 1) > 0.4f);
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

        VisualElement LotusPlate(int t)
        {
            var def = Content.Tones[t];
            var icon = new LotusIcon(t);
            var need = new NeedMark();
            var it = _lotus[t] = new Item { Ring = new RingGauge() };
            it.Root = Ui.Box("item plate", new Sheen(), it.Fill = Ui.Box("item__fill"),
                Ui.Box("plate__icon", it.Ring, Ui.Box("plate__lotus", icon)),
                Ui.Text(def.Name, "plate__name"), need,
                Ui.Box("plate__mid", Ui.Box("row", it.Count = Ui.Text("", "plate__count"), it.Plus = Ui.Text("", "plate__plus")), it.Each = new Worth(Sign.Echo, "plate__each", 13).Of(Ink.A(Palette.Paper, 0.6f))),
                Ui.Box("plate__right", it.Cost = new Worth(Sign.Echo, "item__cost", 16), it.Times = Ui.Text("", "item__times")));
            Buyable(it, "plant", () => G.BuyLotus(t, CountFor(t)),
                () => G.ToneUnlocked(t) && G.TotalLotus < G.LotusCapacity && G.Run.echo >= G.LotusCostTotal(t, CountFor(t)));
            it.Refresh = () =>
            {
                bool open = G.ToneUnlocked(t), next = !open && (t == 0 || G.ToneUnlocked(t - 1));
                it.Root.Show(open || next);
                it.Root.EnableInClassList("item--locked", !open);
                icon.Lit = open;
                need.Show(!open);
                Opened(it, open);
                if (!open)
                {
                    need.Set(G, def.Stage);
                    it.Ring.Set(-1, Palette.Gold);
                    // 처음부터 다시 하면 앞 판에서 살 수 있던 빛이 남아 있다
                    it.Root.EnableInClassList("item--can", false);
                    it.Root.EnableInClassList("item--full", false);
                    it.Fill.style.width = 0;
                    return;
                }
                int n = CountFor(t), have = G.Run.lotus[t];
                it.Count.Set(have.ToString());
                it.Plus.Set(n > 1 ? "+" + n : "");
                it.Each.Set(Num.Format(G.P.Value[t]));
                // 고리가 다 차면 이 음의 울림이 곱절이 된다
                int mile = Game.NextMilestone(have), from = 0;
                foreach (int m in Content.Milestones) if (m <= have) from = m;
                it.Ring.Set(mile > 0 ? (have - from) / (float)(mile - from) : 1, Palette.Tones[t]);
                Price(it, G.LotusCostTotal(t, n), G.TotalLotus >= G.LotusCapacity);
            };
            _ui.Tip.Attach(it.Root, Side.Left, tip =>
            {
                tip.Name(def.Name, G.ToneUnlocked(t) ? G.Run.lotus[t].ToString() : "").Play(Scenes.Trait(t));
                if (!G.ToneUnlocked(t)) { tip.Need(G, def.Stage); return; }
                tip.Row(Sign.Echo, Num.Format(G.P.Value[t]), Palette.Gold);
                tip.Row(Sign.Wide, G.P.Radius[t].ToString("0.0"));
                tip.Row(Sign.Time, Num.Seconds(G.P.Recharge[t]));
                if (t == G.Perm.act) tip.Row(Signs.Season(t), "×3", Palette.Gold);
                if (t == (int)Tone.Gak) tip.Row(Sign.Spring, Num.LiveMult(G.GrowthMult), Palette.Tones[t]);
                int mile = Game.NextMilestone(G.Run.lotus[t]);
                if (mile > 0) tip.Row(Signs.Lotus(t), mile + " → " + Num.Mult(2 + 0.15 * G.StarLevel(StarId.Bang)), Palette.Tones[t]);
            });
            return it.Root;
        }

        // ─── 기예와 악기 ──────────────────────────────────────────────

        Item Tile(Sign sign)
        {
            var it = new Item();
            it.Root = Ui.Box("item tile", new Sheen(), it.Fill = Ui.Box("item__fill"),
                Ui.Box("tile__top", Ui.Box("tile__icon", new SignIcon(sign)), Ui.Box("tile__side", it.Count = Ui.Text("", "tile__count"), it.Times = Ui.Text("", "item__times"))),
                it.Cost = new Worth(Sign.Echo, "item__cost", 15));
            return it;
        }

        VisualElement ArtTile(int i)
        {
            var def = Content.Arts[i];
            var it = _arts[i] = Tile(Signs.Of(def.Id));
            Buyable(it, "buy", () => G.BuyArt(i), () => G.ArtUnlocked(i) && !G.ArtMaxed(i) && G.Run.echo >= G.ArtCost(i));
            _done.Add(it.Done = Ui.Box("medal", new SignIcon(Signs.Of(def.Id), 24)));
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
                Price(it, G.ArtCost(i));
            };
            void Fill(Tip tip)
            {
                int l = G.Run.arts[i];
                tip.Name(def.Name, l == 0 ? "" : def.Max < 900 ? l + " / " + def.Max : l.ToString()).Play(Scenes.Of(def.Id));
                bool chain = def.Id == ArtId.Ensemble;
                tip.Change(chain ? Sign.Echo : Signs.Of(def.Id), l == 0 ? "" : def.Effect(l), G.ArtMaxed(i) ? "" : def.Effect(l + 1));
                if (chain) tip.Row(Sign.Ensemble, Content.ChainShown.ToString());
            }
            _ui.Tip.Attach(it.Root, Side.Left, Fill);
            _ui.Tip.Attach(it.Done, Side.Left, Fill);
            return it.Root;
        }

        VisualElement BandTile(int i)
        {
            var def = Content.Instruments[i];
            var it = Tile(Signs.Of(def.Id));
            Buyable(it, "buy", () => G.BuyInstrument(i), () => G.InstrumentUnlocked(i) && G.Run.echo >= G.InstrumentCost(i));
            it.Refresh = () =>
            {
                bool open = G.InstrumentUnlocked(i);
                it.Root.Show(open);
                Opened(it, open);
                if (!open) return;
                int l = G.Run.instruments[i];
                it.Count.Set(l > 0 ? l.ToString() : "");
                Price(it, G.InstrumentCost(i));
            };
            _ui.Tip.Attach(it.Root, Side.Left, tip => BandTip(tip, G, i));
            return it.Root;
        }

        /// <summary>악기 쪽지. 상점과 아래의 악기 단추가 함께 쓴다.</summary>
        public static void BandTip(Tip tip, Game g, int i)
        {
            var def = Content.Instruments[i];
            int l = g.Run.instruments[i];
            tip.Name(def.Name, l > 0 ? l.ToString() : "").Play(Scenes.Of(def.Id));
            tip.Change(Sign.Echo, l == 0 ? "" : Num.Mult(Math.Pow(g.InstrumentStep, l)), Num.Mult(Math.Pow(g.InstrumentStep, l + 1)));
        }

        // ─── 새로 고침 ────────────────────────────────────────────────

        static void Mark(VisualElement auto, bool have, bool on)
        {
            auto.Show(have);
            auto.EnableInClassList("auto--on", on);
            ((SignIcon)auto[0]).Tint = on ? Palette.Gold : Ink.A(Palette.Paper, 0.6f);
        }

        public void Refresh()
        {
            int a = Amount();
            for (int i = 0; i < 3; i++) _seg[i].EnableInClassList("seg__b--on", i == a);
            foreach (var it in _items) it.Refresh();
            _warm = true;
            // 붓을 든 동안에는 위쪽 숫자가 숨으므로 가진 울림을 여기에 적는다
            bool brush = _host.Input.BrushOn;
            _top.Of(brush ? Palette.Gold : Palette.Paper).Icon.Sign = brush ? Sign.Echo : Sign.Flower;
            _top.Set(brush ? Num.Live(G.Run.echo) : G.TotalLotus + " / " + G.LotusCapacity);
            bool band = G.InstrumentUnlocked(0);
            _bandSec.Show(band);
            _bandGrid.Show(band);
            Mark(_autoLotus, G.StarLevel(StarId.Cheongi) > 0, G.Perm.autoLotus);
            Mark(_autoArts, G.StarLevel(StarId.Gaeyang) > 0, G.Perm.autoArts);
        }

        /// <summary>저장을 새로 열었다. 이미 열려 있던 칸이 새것처럼 빛나지 않게 한다.</summary>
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
