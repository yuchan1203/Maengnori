using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>화면을 덮는 창 하나. 여닫는 일은 GameUi가 한다.</summary>
    public abstract class SheetScreen : VisualElement
    {
        protected readonly GameUi UI;
        protected GameHost Host => UI.Host;
        protected Game G => UI.Host.Game;
        /// <summary>Esc나 바깥을 눌러 닫을 수 있는가.</summary>
        public virtual bool Dismissable => true;
        /// <summary>화면을 다 덮어 HUD를 치워야 하는가.</summary>
        public virtual bool Covers => false;
        /// <summary>닫히며 흐려지는 동안 잠긴다. 다음 계절로 가는 단추를 두 번 눌러도 한 번만 듣는다.</summary>
        public readonly PickGate Gate;

        protected SheetScreen(GameUi ui, string cls = "screen")
        {
            UI = ui;
            Gate = new PickGate(this);
            Ui.Classes(this, "fill screen");
            if (cls != "screen") Ui.Classes(this, cls);
            pickingMode = PickingMode.Position;
            RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.target == this && Dismissable && e.button == 0) { UI.Close(); e.StopPropagation(); }
            });
            this.Show(false);
        }

        IVisualElementScheduledItem _later;

        /// <summary>여닫으며 미뤄 두는 일은 하나뿐이다. 닫자마자 다시 열면 앞서 맡긴 숨기기를 거둔다.</summary>
        public void Later(Action act, long ms)
        {
            _later?.Pause();
            _later = schedule.Execute(act).StartingIn(ms);
        }

        public virtual void OnOpen() { }
        public virtual void OnClose() { }
        public virtual void Tick(float dt) { }

        protected static VisualElement Sheet(string cls, params VisualElement[] kids)
        {
            var s = Ui.Box("sheet " + cls, new BrushFrame(Ink.A(Palette.Paper, 0.46f)));
            foreach (var k in kids) s.Add(k);
            s.pickingMode = PickingMode.Position;
            return s;
        }

        protected VisualElement Cross() => Ui.Icon(Sign.Close, "sheet__x", () => UI.Close());
        protected static VisualElement To(float size = 18) => new SignIcon(Sign.Next, size).Of(Ink.A(Palette.Paper, 0.55f));
    }

    /// <summary>길게 눌러야 듣는 단추. 되돌릴 수 없는 일에 쓴다.</summary>
    public sealed class HoldButton : VisualElement
    {
        const float Seconds = 2.2f;
        readonly VisualElement _fill;
        readonly Action _act;
        float _hold;
        bool _down;

        public HoldButton(string cls, Action act, params VisualElement[] kids)
        {
            _act = act;
            Ui.Classes(this, "btn btn--red " + cls);
            Add(_fill = Ui.Box("btn__fill"));
            foreach (var k in kids) Add(k);
            RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) return; _down = true; this.CapturePointer(e.pointerId); e.StopPropagation(); });
            RegisterCallback<PointerUpEvent>(e => { if ((e.pressedButtons & 1) != 0) return; _down = false; this.ReleasePointer(e.pointerId); });
            RegisterCallback<PointerCaptureOutEvent>(e => _down = false);
        }

        public void Drop()
        {
            _down = false;
            _hold = 0;
            _fill.style.width = 0;
        }

        public void Tick(float dt)
        {
            _hold = _down ? _hold + dt / Seconds : Mathf.Max(0, _hold - dt * 2);
            _fill.style.width = Length.Percent(Mathf.Clamp01(_hold) * 100);
            if (_hold < 1) return;
            Drop();
            _act();
        }
    }

    // ─── 고요 ─────────────────────────────────────────────────────────

    /// <summary>밤을 끝내기 전에 얻는 것과 다음 밤의 화두를 보여 준다. 막을 마친 뒤에도 같은 창을 쓴다.</summary>
    public sealed class StillScreen : SheetScreen
    {
        readonly Label _gain, _title, _go;
        readonly Worth _sum, _next, _vow;
        readonly VisualElement _koans, _goBtn, _close, _nextBar, _nextFill, _vowBar, _vowFill;
        readonly SignIcon _sign, _goSign, _gainSign;
        readonly VisualElement[] _cards = new VisualElement[Content.Koans.Length], _awake = new VisualElement[Content.Koans.Length];
        int _koan;
        Action<int> _actClear;

        public override bool Dismissable => _actClear == null;
        public int Koan => _koan;

        public StillScreen(GameUi ui) : base(ui)
        {
            _koans = Ui.Box("koans");
            for (int i = 0; i < _cards.Length; i++) _koans.Add(Card(i));
            var head = Ui.Box("sheet__head", _sign = new SignIcon(Sign.Still, 44), _title = Ui.Text("", "sheet__title"), Ui.Box("grow"), _close = Cross());
            var get = Ui.Box("still__get",
                Ui.Box("still__gain", _gainSign = new SignIcon(Sign.Glow, 78).Of(Palette.Tones[5]), _gain = Ui.Text("", "still__n")),
                _sum = new Worth(Sign.Glow, "still__row", 22).Of(Palette.Tones[5]),
                _next = new Worth(Sign.Echo, "still__row", 22), _nextBar = Bar(out _nextFill, Palette.Tones[5]),
                _vow = new Worth(Sign.Awake, "still__row", 22), _vowBar = Bar(out _vowFill, Palette.Gold));
            // 물에 풀리는 것과 남는 것
            var lost = Ui.Box("still__lost");
            foreach (var s in new[] { Sign.Echo, Sign.Flower, Sign.Strike, Sign.Drum }) lost.Add(new SignIcon(s, 34) { Barred = true }.Of(Ink.A(Palette.Paper, 0.55f)));
            var kept = Ui.Box("still__kept");
            foreach (var s in new[] { Sign.Glow, Sign.Star, Sign.Stone, Sign.Feat }) kept.Add(new SignIcon(s, 34).Of(Palette.Gold));
            var picto = new Picto(Scene.Rest);
            picto.AddToClassList("still__picto");
            _goBtn = Ui.Box("btn btn--gold still__go", _goSign = new SignIcon(Sign.Still, 30).Of(Palette.Gold), _go = Ui.Text("")).Press(Go);
            Add(Sheet("still", head, Ui.Box("still__body", picto, get),
                Ui.Box("still__fate", lost, kept), _koans, Ui.Box("sheet__foot", _goBtn)));
        }

        /// <summary>화두 하나를 풀어 보인다. 북돋는 것은 움직이는 그림으로, 얻고 잃는 것과 깨달음은 수로 적는다.</summary>
        public static void Explain(Tip t, Game g, int koan)
        {
            var d = Content.Koans[koan];
            bool awake = g.Perm.enlightened[koan];
            t.Name(d.Name).Play(Boons.Play(d.Gain));
            t.Row(Boons.Of(d.Gain), Boons.Name(d.Gain) + "  " + d.GainBy, Palette.Gold);
            t.Row(Boons.Of(d.Loss), Boons.Name(d.Loss) + "  " + d.LossBy, Palette.Vermilion, d.LossBy == "");
            t.Row(Sign.Awake, Boons.Awake + "  " + (koan == g.Run.koan && !awake ? Num.Format(g.Run.echoTotal) + " / " + Num.Format(g.EnlightenAt) : "×1.6"), awake ? Palette.Gold : Palette.Paper);
        }

        VisualElement Card(int i)
        {
            var d = Content.Koans[i];
            _awake[i] = new SignIcon(Sign.Awake, 26).Of(Palette.Gold);
            _awake[i].AddToClassList("koan__awake");
            var c = _cards[i] = Ui.Box("koan");
            if (i == 0)
            {
                // 화두 없이. 붓으로 그린 빈 동그라미 하나
                var circle = new RingGauge(4);
                circle.Set(1, Ink.A(Palette.Paper, 0.75f));
                c.Add(Ui.Box("koan__none", circle));
            }
            else
            {
                c.Add(Ui.Text(d.Name, "koan__name"));
                c.Add(Ui.Box("koan__line", new Worth(Boons.Of(d.Gain), "koan__gain", 26).Of(Palette.Gold).Set(d.GainBy), Loss(d)));
                c.Add(_awake[i]);
                // 둘째 줄에서는 아래로 펴 첫 줄의 화두를 가리지 않는다
                UI.Tip.Attach(c, () => c.worldBound.yMin > _koans.worldBound.yMin + 40 ? Side.Below : Side.Above, t => Explain(t, G, i));
            }
            return c.Press(() => { _koan = i; UiSound.Click(); Refresh(); });
        }

        static Worth Loss(KoanDef d)
        {
            var w = new Worth(Boons.Of(d.Loss), "koan__loss", 26).Of(d.LossBy == "" ? Palette.Paper : Palette.Vermilion).Set(d.LossBy);
            w.Icon.Barred = d.LossBy == "";
            return w;
        }

        static VisualElement Bar(out VisualElement fill, Color c)
        {
            fill = Ui.Box("still__fill");
            fill.style.backgroundColor = c;
            return Ui.Box("still__bar", fill);
        }

        public void ForAct(Action<int> done) => _actClear = done;

        public override void OnOpen()
        {
            _koan = 0;
            Refresh();
        }

        public override void OnClose() => _actClear = null;

        void Go()
        {
            if (_actClear != null)
            {
                var f = _actClear;
                UI.Close();
                f(_koan);
                return;
            }
            UI.Close();
            UI.Input.BeginStill(_koan);
        }

        void Refresh()
        {
            bool act = _actClear != null, bloom = G.AfterglowGain >= 1;
            int next = Mathf.Min(Content.FinaleAct, G.Perm.act + 1);
            _sign.Sign = act ? Signs.Season(G.Perm.act) : Sign.Still;
            _title.Set(act ? G.Act.Season : "고요");
            _close.Show(!act);
            _gain.Set("+" + Num.Format(G.AfterglowGain));
            _gainSign.Tint = bloom ? Palette.Tones[5] : Ink.A(Palette.Paper, 0.35f);
            double total = G.Perm.afterglowTotal;
            _sum.Show(total >= 1 && bloom);
            _sum.Set(Num.Format(total) + " → " + Num.Format(total + G.AfterglowGain));
            // 얼마 안 될 때는 하나 더 남길 문턱까지 온 길을 보여 준다
            bool few = !act && G.AfterglowGain < 20;
            _next.Show(few);
            _nextBar.Show(few);
            if (few)
            {
                _next.Set(Num.Format(G.Run.echoTotal) + " / " + Num.Format(G.NextAfterglowAt()));
                _nextFill.style.width = Length.Percent(100 * Hud.Toward(G.Run.echoTotal, G.NextAfterglowAt()));
            }
            bool vowed = G.Koan != KoanId.None && !G.Perm.enlightened[G.Run.koan];
            _vow.Show(vowed);
            _vowBar.Show(vowed);
            if (vowed)
            {
                _vow.Of(G.WillEnlighten ? Palette.Gold : Palette.Paper).Set(G.WillEnlighten ? Content.Koans[G.Run.koan].Name + "  ×1.6" : Num.Format(G.Run.echoTotal) + " / " + Num.Format(G.EnlightenAt));
                _vowFill.style.width = Length.Percent(100 * Hud.Toward(G.Run.echoTotal, G.EnlightenAt));
            }
            _koans.Show(G.KoansUnlocked && !(act && next >= Content.FinaleAct));
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].Show(G.KoanUnlocked(i));
                _cards[i].EnableInClassList("koan--on", i == _koan);
                _awake[i].Show(i > 0 && G.Perm.enlightened[i]);
            }
            _goBtn.EnableInClassList("btn--gold", act || bloom);
            _goSign.Sign = act ? Signs.Season(next) : Sign.Still;
            _goSign.Tint = act || bloom ? Palette.Gold : Palette.Paper;
            _go.Set(act ? Content.Acts[next].Season : "고요에 든다");
        }

        float _t;
        public override void Tick(float dt)
        {
            _t -= dt;
            if (_t > 0) return;
            _t = 0.25f;
            Refresh();
        }
    }

    // ─── 천문도 ───────────────────────────────────────────────────────

    public sealed class SkyScreen : SheetScreen
    {
        readonly StarMap _map;
        readonly Worth _glow, _lit;
        readonly VisualElement _spot;
        readonly GhostHand _hand = new GhostHand();
        int _pick = -1;
        public override bool Covers => true;

        public SkyScreen(GameUi ui) : base(ui, "sky")
        {
            Add(_map = new StarMap(ui.Host));
            _map.Hovered = Look;
            _map.Clicked = Buy;
            Add(_spot = Ui.Box("sky__spot"));
            Add(Ui.Box("sky__have", _glow = new Worth(Sign.Glow, "sky__glow", 60).Of(Palette.Tones[5]), _lit = new Worth(Sign.Star, "sky__lit", 26)));
            var x = Cross();
            x.AddToClassList("sky__x");
            Add(x);
            Add(_hand);
        }

        bool CanBuy(int i) => G.StarUnlocked(i) && !G.StarMaxed(i) && G.StarCost(i) <= G.Perm.afterglow;

        /// <summary>별에 손을 대면 천문도 바깥의 빈 하늘에 쪽지를 편다. 좁은 화면에서는 별의 안쪽에 편다.</summary>
        void Look(int i)
        {
            _pick = i;
            _map.Chosen = i;
            if (i < 0) { UI.Tip.Close(); return; }
            var at = _map.Center(i);
            float r = _map.Radius + 8, mid = _map.Middle.x, room = Mathf.Min(mid - r, resolvedStyle.width - mid - r);
            bool right = at.x > mid, wide = room > 300;
            _spot.style.left = wide ? mid - r : at.x - 50;
            _spot.style.width = wide ? r * 2 : 100;
            _spot.style.top = at.y - 1;
            // 자리를 옮긴 것이 셈에 들어간 뒤에 편다
            _spot.schedule.Execute(() => { if (_pick == i) UI.Tip.Open(_spot, right == wide ? Side.Right : Side.Left, t => Fill(t, i)); }).StartingIn(20);
        }

        void Fill(Tip t, int i)
        {
            var d = Content.Stars[i];
            int l = G.Perm.stars[i];
            bool open = G.StarUnlocked(i), max = G.StarMaxed(i);
            var (scene, tone) = Boons.Play(d);
            t.Name(d.Name, d.Max > 1 ? l + " / " + d.Max : "").Play(scene, tone);
            string now = l > 0 ? d.Effect(l) : "", next = max ? "" : d.Effect(l + 1);
            bool chain = d.Boon == Boon.Ensemble;
            if (now != "" || next != "") t.Change(chain ? Sign.Echo : Boons.Of(d), now, next);
            if (chain) t.Row(Sign.Ensemble, Content.ChainShown.ToString());
            if (!max) t.Row(Sign.Glow, Num.Format(G.StarCost(i)), CanBuy(i) ? Palette.Gold : Ink.A(Palette.Paper, 0.6f));
            if (!G.QuarterUnlocked(d.Quarter)) t.Need(Content.QuarterAct[(int)d.Quarter]);
            else if (!open) t.Row(Boons.Of(Content.Stars[d.Requires]), Content.Stars[d.Requires].Name, Palette.Vermilion);
        }

        void Buy(int i)
        {
            if (i < 0) return;
            if (G.BuyStar(i)) _map.Flash(i);
            else UiSound.Deny();
            Refresh();
        }

        public override void OnOpen() => Refresh();

        public override void OnClose()
        {
            _pick = _map.Chosen = -1;
            _hand.Off();
        }

        void Refresh()
        {
            _glow.Set(Num.Format(G.Perm.afterglow));
            _lit.Set(Content.LitStars(G) + " / " + Content.Stars.Length);
        }

        float _t;
        public override void Tick(float dt)
        {
            _map.Tick(dt);
            // 아직 하나도 켜지 않았으면 첫 별을 짚어 준다
            if (Content.LitStars(G) == 0 && CanBuy(0) && _pick != 0) _hand.Aim(Move.Tap, _map.Center(0));
            else _hand.Off();
            _hand.Tick(dt);
            _t -= dt;
            if (_t > 0) return;
            _t = 0.25f;
            Refresh();
        }
    }

    // ─── 업적 ─────────────────────────────────────────────────────────

    /// <summary>업적은 갈래마다 한 줄에 꿴 구슬이다. 이룬 구슬은 빛나고, 다음 구슬에는 온 만큼 고리가 찬다.</summary>
    public sealed class FeatScreen : SheetScreen
    {
        static readonly FeatKind[] Order =
        {
            FeatKind.First, FeatKind.Ring, FeatKind.Chain, FeatKind.Streak, FeatKind.Lotus, FeatKind.Fever, FeatKind.Guest,
            FeatKind.Alone, FeatKind.Season, FeatKind.Ghost, FeatKind.Star, FeatKind.Koan, FeatKind.Vast
        };

        sealed class Bead
        {
            public int Index;
            public VisualElement Root;
            public RingGauge Ring;
            public SignIcon Icon;
        }

        readonly List<Bead> _beads = new List<Bead>();
        readonly Worth _sum, _echo, _time, _rung, _nights;

        public FeatScreen(GameUi ui) : base(ui)
        {
            var hall = Ui.Box("feats__hall");
            foreach (var kind in Order)
            {
                var strand = Ui.Box("strand", Ui.Box("strand__line"), Ui.Box("strand__top", new SignIcon(Boons.Of(kind), 34)));
                var order = new List<int>();
                for (int i = 0; i < Content.Achievements.Length; i++) if (Content.Achievements[i].Kind == kind) order.Add(i);
                order.Sort((a, b) => a == 39 ? 1 : b == 39 ? -1 : Content.Achievements[a].Goal != Content.Achievements[b].Goal && kind != FeatKind.First && kind != FeatKind.Alone
                    ? Content.Achievements[a].Goal.CompareTo(Content.Achievements[b].Goal) : a.CompareTo(b));
                foreach (int i in order)
                {
                    var b = new Bead { Index = i, Ring = new RingGauge(3.4f), Icon = new SignIcon(Boons.Feat(i), 26) };
                    string goal = Boons.Goal(i);
                    b.Root = Ui.Box("bead", Ui.Box("bead__ball", b.Ring, b.Icon), goal == "" ? null : Ui.Text(goal, "bead__goal"));
                    b.Root.pickingMode = PickingMode.Position;
                    ui.Tip.Attach(b.Root, Side.Right, t => Explain(t, i));
                    strand.Add(b.Root);
                    _beads.Add(b);
                }
                hall.Add(strand);
            }
            Add(Sheet("feats",
                Ui.Box("sheet__head", _sum = new Worth(Sign.Feat, "feats__sum", 38).Of(Palette.Gold), To(20), _echo = new Worth(Sign.Echo, "feats__sum", 34).Of(Palette.Gold), Ui.Box("grow"),
                    _time = new Worth(Sign.Time, "feats__stat", 24), _rung = new Worth(Sign.Echo, "feats__stat", 24), _nights = new Worth(Sign.Night, "feats__stat", 24), Cross()),
                new BrushRule(Ink.A(Palette.Paper, 0.6f)) { style = { height = 10, flexShrink = 0 } }, hall));
        }

        /// <summary>구슬 하나를 풀어 보인다. 이루는 길과 온 만큼, 이루면 얻는 것이다.</summary>
        void Explain(Tip t, int i)
        {
            bool on = G.Perm.achievements[i];
            var scene = Boons.PlayFeat(i);
            t.Name(Boons.Name(i));
            if (scene.HasValue) t.Play(scene.Value);
            t.Row(Boons.Feat(i), Boons.Way(i, G), on ? Palette.Gold : Palette.Paper);
            t.Row(Sign.Echo, "+5%", on ? Palette.Gold : Ink.A(Palette.Paper, 0.6f));
        }

        public override void OnOpen()
        {
            int got = 0;
            var seen = new HashSet<FeatKind>();
            foreach (var b in _beads)
            {
                var d = Content.Achievements[b.Index];
                bool on = G.Perm.achievements[b.Index];
                if (on) got++;
                b.Root.EnableInClassList("bead--on", on);
                b.Icon.Tint = on ? Palette.Gold : Ink.A(Palette.Paper, 0.5f);
                // 갈래마다 다음에 이룰 구슬 하나에만 온 길을 그린다
                bool next = !on && seen.Add(d.Kind);
                b.Root.EnableInClassList("bead--next", next);
                double now = d.Now(G);
                b.Ring.Set(on ? 1 : !next ? -1 : d.Goal >= 1e4 ? Hud.Toward(now, d.Goal) : Mathf.Clamp01((float)(now / d.Goal)), on ? Palette.Gold : Palette.Paper);
            }
            var s = G.Stats;
            _sum.Set(got + " / " + _beads.Count);
            _echo.Set("+" + got * 5 + "%");
            _time.Set(Num.Time(s.playSeconds));
            _rung.Set(Num.Format(s.resonances));
            _nights.Set(G.Perm.nights.ToString());
        }
    }

    // ─── 설정 ─────────────────────────────────────────────────────────

    public sealed class SettingScreen : SheetScreen
    {
        readonly List<Action> _refresh = new List<Action>();
        readonly HoldButton _reset;

        SettingState S => G.Data.settings;

        public SettingScreen(GameUi ui) : base(ui)
        {
            var sheet = Sheet("set", Ui.Box("sheet__head", new SignIcon(Sign.Gear, 34), Ui.Box("grow"), Cross()));
            sheet.Add(Slide(Sign.Speaker, "소리", () => S.master, v => S.master = v));
            sheet.Add(Slide(Sign.Note, "음악", () => S.music, v => S.music = v));
            sheet.Add(Slide(Sign.Echo, "울림", () => S.sfx, v => S.sfx = v));
            sheet.Add(Slide(Sign.Gust, "바람", () => S.ambient, v => S.ambient = v));
            sheet.Add(Ui.Box("set__line"));
            sheet.Add(Choice(Sign.Shine, "빛", 3, (k, cell) => Pips(cell, k + 1), () => S.effects, v => S.effects = v));
            sheet.Add(Choice(Sign.Lens, "글자", 4, (k, cell) => cell.Add(new Label("가") { pickingMode = PickingMode.Ignore, style = { fontSize = 13 + k * 4 } }), () => S.uiScale, v => S.uiScale = v));
            sheet.Add(Toggle(Sign.Frame, "전체 화면", () => S.fullscreen, v => S.fullscreen = v));
            sheet.Add(Toggle(Sign.Sync, "수직 동기화", () => S.vsync, v => S.vsync = v));
            sheet.Add(Toggle(Sign.Motion, "움직임 줄이기", () => S.reduceMotion, v => S.reduceMotion = v));
            sheet.Add(Choice(Sign.Vast, "큰 수", 2, (k, cell) => cell.Add(Ui.Text(Sample(k == 1))), () => S.scientific ? 1 : 0, v => S.scientific = v == 1));
            sheet.Add(Ui.Box("set__line"));
            _reset = new HoldButton("set__b", () => UI.StartOver(), new SignIcon(Sign.Again, 24).Of(new Color(1, 0.62f, 0.52f)), Ui.Text("처음부터 다시"));
            var quit = Ui.Icon(Sign.Door, "set__b", ui.Quit, null, 24);
            quit.Add(Ui.Text("끝내기"));
            sheet.Add(Ui.Box("sheet__foot", _reset, Ui.Box("grow"), quit));
            Add(sheet);
        }

        // 같은 수를 두 가지로 적어 보인다
        static string Sample(bool scientific)
        {
            bool was = Num.Scientific;
            Num.Scientific = scientific;
            string s = Num.Format(1.234e8);
            Num.Scientific = was;
            return s;
        }

        static void Pips(VisualElement cell, int n)
        {
            for (int i = 0; i < n; i++) cell.Add(new SignIcon(Sign.Star, 15).Of(Palette.Paper));
        }

        static VisualElement Row(Sign sign, string name, params VisualElement[] kids)
        {
            var row = Ui.Box("set__row", new SignIcon(sign, 26).Of(Ink.A(Palette.Paper, 0.75f)), Ui.Text(name, "set__k"));
            foreach (var k in kids) row.Add(k);
            return row;
        }

        VisualElement Slide(Sign sign, string name, Func<float> get, Action<float> set)
        {
            var v = Ui.Text("", "set__v");
            var s = new InkSlider(get(), x => { set(x); v.Set(Num.Percent(x)); });
            _refresh.Add(() => { s.Set(get()); v.Set(Num.Percent(get())); });
            return Row(sign, name, s, v);
        }

        VisualElement Choice(Sign sign, string name, int n, Action<int, VisualElement> draw, Func<int> get, Action<int> set)
        {
            var seg = Ui.Box("seg");
            var cells = new VisualElement[n];
            void Mark() { for (int i = 0; i < n; i++) cells[i].EnableInClassList("seg__b--on", i == get()); }
            for (int i = 0; i < n; i++)
            {
                int k = i;
                cells[i] = Ui.Box("seg__b seg__pic").Press(() =>
                {
                    set(k);
                    UiSound.Click();
                    Mark();
                    UI.ApplySettings();
                });
                draw(i, cells[i]);
                seg.Add(cells[i]);
            }
            _refresh.Add(Mark);
            return Row(sign, name, Ui.Box("grow"), seg);
        }

        VisualElement Toggle(Sign sign, string name, Func<bool> get, Action<bool> set)
        {
            var knob = Ui.Box("switch", Ui.Box("switch__dot"));
            void Mark() => knob.EnableInClassList("switch--on", get());
            knob.Press(() =>
            {
                set(!get());
                UiSound.Click();
                Mark();
                UI.ApplySettings();
            });
            _refresh.Add(Mark);
            return Row(sign, name, Ui.Box("grow"), knob);
        }

        public override void OnOpen()
        {
            _reset.Drop();
#if !UNITY_EDITOR
            // Alt+Enter로 바꾼 상태를 그대로 보여 준다
            S.fullscreen = Screen.fullScreen;
#endif
            foreach (var f in _refresh) f();
            _reset.Show(Host.HadSave || Host.Started);
        }

        public override void OnClose()
        {
            _reset.Drop();
            Host.SaveSettings();
        }

        public override void Tick(float dt) => _reset.Tick(dt);
    }

    // ─── 돌아온 사람에게 ──────────────────────────────────────────────

    public sealed class OfflineCard : SheetScreen
    {
        readonly Worth _time, _gain;

        public OfflineCard(GameUi ui) : base(ui)
        {
            var picto = new Picto(Scene.Away);
            picto.AddToClassList("small__picto");
            Add(Sheet("small", picto, _time = new Worth(Sign.Time, "small__time", 26), _gain = new Worth(Sign.Echo, "small__gain", 52).Of(Palette.Gold),
                Ui.Icon(Sign.Next, "btn--gold small__go", () => UI.Close(), null, 26)));
        }

        public void Fill(double gain, double seconds)
        {
            _time.Set(Num.Time(seconds) + (seconds <= G.OfflineCap ? "" : " → " + Num.Time(G.OfflineCap)));
            _gain.Set("+" + Num.Format(gain));
        }
    }

    // ─── 끝 ───────────────────────────────────────────────────────────

    public sealed class EndingCard : SheetScreen
    {
        readonly VisualElement _rows;
        readonly HoldButton _again;
        public override bool Dismissable => false;

        public EndingCard(GameUi ui) : base(ui, "ending")
        {
            _rows = Ui.Box("credits__rows");
            _again = new HoldButton("credits__b", () => UI.StartOver(), new SignIcon(Sign.Again, 24).Of(new Color(0.72f, 0.20f, 0.13f)), Ui.Text("처음부터"));
            var stay = Day(Sign.Sunrise, "btn--gold credits__b", () => UI.Close());
            stay.Add(Ui.Text("호수 보기"));
            var card = Ui.Box("credits", new BrushFrame(Ink.A(Palette.DayInk, 0.62f)), new Logo("logo--card"), _rows,
                Ui.Box("sheet__foot", _again, Ui.Box("grow"), Day(Sign.Gear, "", () => UI.Open(UI.Settings)), Day(Sign.Door, "", ui.Quit), stay));
            card.pickingMode = PickingMode.Position;
            Add(card);
        }

        static VisualElement Day(Sign sign, string cls, Action act)
        {
            var b = Ui.Icon(sign, cls, act, null, 26);
            ((SignIcon)b[0]).Tint = cls == "" ? Palette.DayInk : new Color(1, 0.96f, 0.88f);
            return b;
        }

        void Row(Sign sign, string v) => _rows.Add(new Worth(sign, "credits__row", 30).Of(Palette.DayInk).Set(v));

        public override void OnOpen()
        {
            _again.Drop();
            _rows.Clear();
            var s = G.Stats;
            Row(Sign.Time, Num.Time(s.playSeconds));
            Row(Sign.Night, G.Perm.nights.ToString());
            Row(Sign.Echo, Num.Format(s.resonances));
            Row(Sign.Ensemble, Num.Format(s.bestChain));
            Row(Sign.Harmony, s.bestStreak.ToString());
            Row(Sign.Ghost, G.Perm.ghosts.Count.ToString());
            Row(Sign.Star, Content.LitStars(G) + " / " + Content.Stars.Length);
            int got = 0;
            foreach (bool b in G.Perm.achievements) if (b) got++;
            Row(Sign.Feat, got + " / " + Content.Achievements.Length);
        }

        public override void Tick(float dt) => _again.Tick(dt);
    }
}
