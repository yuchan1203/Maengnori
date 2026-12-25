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
        /// <summary>흐려지며 다 사라진 뒤에 부른다. 그 전에 다시 열면 부르지 않는다.</summary>
        public virtual void Gone() { }
        public virtual void Tick(float dt) { }

        /// <summary>
        /// 위에서 드리운 탁본 한 장으로 된 창. 상점처럼 위 끝은 화면 밖에 있다. 놀이 화면처럼 왼쪽 위에 이름을 내려 쓰고, 왼쪽 아래에 닫는 칸을 둔다.
        /// </summary>
        /// <param name="under">이름 아래에 붙는 셈. 없으면 비운다.</param>
        protected VisualElement Leaf(string cls, int seed, BrushName name, VisualElement under, params VisualElement[] kids)
        {
            var side = Ui.Box("leaf__side", name, under, Ui.Box("grow"), CloseCell(seed + 0.3f));
            var body = Ui.Box("leaf__body");
            foreach (var k in kids) body.Add(k);
            var leaf = Ui.Box("leaf " + cls, new Takbon(UI.Host.Art.rubbing, seed, 10), side, body);
            leaf.pickingMode = PickingMode.Position;
            return leaf;
        }

        protected VisualElement CloseCell(float seed)
        {
            var table = KeyCell.Table(seed, 1);
            table.AddToClassList("leaf__close");
            KeyCell.Put(table, "Esc", "닫기", out _).Press(() => UI.Close());
            return table;
        }
    }

    /// <summary>길게 눌러야 듣는 칸. 되돌릴 수 없는 일에 쓴다. 길게 누르라는 말을 이름 앞에 늘 적어 두고, 누르는 동안 잿빛이 차오른다.</summary>
    public sealed class HoldCell : VisualElement
    {
        const float Seconds = 2.2f;
        readonly VisualElement _fill;
        readonly Action _act;
        readonly bool _up;
        float _hold;
        bool _down;

        /// <param name="up">이름을 세로로 내려 쓰고 아래부터 채운다. 아니면 가로로 적고 왼쪽부터 채운다.</param>
        public HoldCell(string word, bool up, Action act)
        {
            _act = act;
            _up = up;
            Ui.Classes(this, up ? "cell--press hold hold--up" : "cell--press hold");
            Add(_fill = Ui.Box("hold__fill"));
            Add(Ui.Text("길게", "hold__how"));
            Add(up ? new Down("", 27, word) : (VisualElement)Ui.Text(word));
            RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) return; _down = true; this.CapturePointer(e.pointerId); e.StopPropagation(); });
            RegisterCallback<PointerUpEvent>(e => { if ((e.pressedButtons & 1) != 0) return; _down = false; this.ReleasePointer(e.pointerId); });
            // 누른 채 칸을 벗어나면 그만둔 것이다. 지우는 일이므로 돌아와도 처음부터 다시 눌러야 한다
            RegisterCallback<PointerMoveEvent>(e => { if (_down && !worldBound.Contains(e.position)) this.ReleasePointer(e.pointerId); });
            RegisterCallback<PointerCaptureOutEvent>(e => _down = false);
        }

        void Full(float k)
        {
            var size = Length.Percent(Mathf.Clamp01(k) * 100);
            if (_up) _fill.style.height = size;
            else _fill.style.width = size;
        }

        public void Drop()
        {
            _down = false;
            Full(_hold = 0);
        }

        public void Tick(float dt)
        {
            _hold = _down ? _hold + dt / Seconds : Mathf.Max(0, _hold - dt * 2);
            Full(_hold);
            if (_hold < 1) return;
            Drop();
            _act();
        }
    }

    // ─── 고요 ─────────────────────────────────────────────────────────

    /// <summary>
    /// 밤을 끝내는 창. 왼쪽에는 이 밤이 남기는 여운을 적고, 가운데에는 다음 밤의 화두를 정간보 한 장으로 편다. 맨 끝 줄을 눌러 고요에 든다.
    /// 막을 마친 뒤에도 같은 창을 쓴다. 그때는 끝 줄에 다음 계절의 이름이 선다.
    /// </summary>
    public sealed class StillScreen : SheetScreen
    {
        const float High = 540, HeadWide = 48, KoanWide = 72, GoWide = 96;

        readonly BrushName _name = new BrushName(61);
        readonly Label _gain, _kept;
        readonly VisualElement _close, _goSeal;
        readonly Way _next = new Way(), _vow = new Way();
        readonly Seat _seat = new Seat();
        readonly Picto _picto = new Picto();
        readonly Jeonggan _koans, _go;
        readonly Down _goSay = new Down("still__say", 46, "고요에 든다"), _goMeet = new Down("still__meet", 32, "맞이");
        readonly BrushName _goSeason = new BrushName(68, "", 112);
        readonly VisualElement[] _cards = new VisualElement[Content.Koans.Length];
        readonly Label[] _awake = new Label[Content.Koans.Length];
        int _koan, _look;
        float _blink;
        Action<int> _actClear;

        public override bool Dismissable => _actClear == null;

        public StillScreen(GameUi ui) : base(ui)
        {
            var night = Ui.Box("still__night",
                Ui.Box("still__picture", _seat.Rubbed(Rub.Big, 62), _picto.Rubbed(Rub.Small, 67)),
                Ui.Text(Words.Afterglow, "still__k still__k--first"),
                (_gain = Ui.Text("", "still__n")).Rubbed(Rub.Big, 63),
                _kept = Ui.Text("", "still__k"),
                Ui.Box("still__ways", _next, _vow).Rubbed(Rub.Small, 64), Ui.Box("grow"),
                Ui.Box(null,
                    Fate("비운다", Words.Echo, Words.Lotus, "기예", Words.Instrument),
                    Fate("남는다", Words.Afterglow, "별", Words.Stone, "업적")).Rubbed(Rub.Small, 65));

            var cols = new float[_cards.Length + 1];
            for (int i = 0; i < cols.Length; i++) cols[i] = i == 0 ? HeadWide : KoanWide;
            _koans = new Jeonggan(65, cols, new[] { 140f, 160, 160, 80 });
            _koans.Put(Ui.Box("koan__head koan__head--name", new Down("", 23, Words.Then + " 화두")), Head("얻는 것"), Head("대가"), Head(Boons.Awake)).AddToClassList("col--head");
            for (int i = 0; i < _cards.Length; i++) Card(i);

            _go = new Jeonggan(66, new[] { GoWide }, new[] { High });
            _go.AddToClassList("go");
            _go.Put(Ui.Box("still__go", _goSeal = new Seal("still__seal", 4), _goSay, _goSeason, _goMeet)).Press(Go);
            var leaf = Leaf("still", 11, _name, null, night, _koans, _go);
            _close = leaf.Q(className: "leaf__close");
            Add(leaf);
        }

        static VisualElement Head(string word) => Ui.Box("koan__head", new Down("", 21, word));

        static VisualElement Fate(string name, params string[] things)
        {
            var row = Ui.Box("fate", Ui.Text(name, "fate__k"));
            foreach (string t in things) row.Add(Ui.Text(t, "fate__v"));
            return row;
        }

        /// <summary>화두 하나를 풀어 보인다. 북돋는 것은 움직이는 그림으로, 얻고 잃는 것과 깨달음은 수로 적는다.</summary>
        public static void Explain(Tip t, Game g, int koan)
        {
            var d = Content.Koans[koan];
            t.Name(d.Name).Play(Boons.Play(d.Gain)).Say(Boons.Name(d.Gain), d.GainBy).Say(Boons.Name(d.Loss), d.LossBy == "" ? Words.None : d.LossBy);
            if (g.Perm.enlightened[koan]) t.Say(Boons.Awake, Words.AwakeMult);
            else t.Say(Boons.Awake, Num.Format(g.Run.echoTotal) + " / " + Num.Format(g.EnlightenAt));
        }

        void Card(int i)
        {
            var d = Content.Koans[i];
            // 값은 이름의 길이와 상관없이 칸의 아래에 가지런히 놓는다
            VisualElement Side(Feel f, string by) => Ui.Box("koan__side", new Down("koan__what", 23, Boons.Name(f)), Ui.Text(by == "" ? Words.None : by, "koan__by"));
            var c = _cards[i] = i == 0
                ? _koans.Put(Ui.Box("koan__name", new Down("", 34, Words.Without)), Ui.Box(), Ui.Box(), Ui.Box())
                : _koans.Put(Ui.Box("koan__name", new Down("", 34, d.Name)), Side(d.Gain, d.GainBy), Side(d.Loss, d.LossBy), Ui.Box("koan__awake", _awake[i] = Ui.Text("")));
            c.AddToClassList("koan");
            // 손을 댄 화두가 북돋는 것을 문양 자리에 움직이는 그림으로 보인다
            c.RegisterCallback<PointerEnterEvent>(_ => Look(i));
            c.RegisterCallback<PointerLeaveEvent>(_ => { if (_look == i) Look(0); });
            c.Press(() => { _koan = i; UiSound.Click(); Refresh(); });
        }

        void Look(int i)
        {
            _look = i;
            if (i > 0) _picto.Set(Boons.Play(Content.Koans[i].Gain));
            _picto.Show(i > 0);
            _seat.Show(i == 0);
        }

        public void ForAct(Action<int> done) => _actClear = done;

        public override void OnOpen()
        {
            _koan = 0;
            _blink = 0;
            Look(0);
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
            bool act = _actClear != null;
            int next = Mathf.Min(Content.FinaleAct, G.Perm.act + 1);
            _name.Set(act ? G.Act.Season : Boons.Still);
            _close.visible = !act;
            double gain = G.AfterglowGain;
            string n = "+" + Num.Format(gain);
            _gain.Set(n);
            _gain.EnableInClassList("still__n--long", n.Length > 8);
            _gain.EnableInClassList("still__n--none", gain < 1);
            _seat.Full = gain >= 1;
            _kept.Set("모두 " + Num.Format(G.Perm.afterglowTotal + gain));
            // 얼마 안 될 때는 하나 더 남길 문턱까지 온 길을 보여 준다
            bool few = !act && gain < 20, vowed = G.Koan != KoanId.None && !G.Perm.enlightened[G.Run.koan];
            _next.Show(few);
            if (few) _next.Set(Words.Then + " " + Words.Afterglow + "까지", Words.Echo + " " + Num.Format(G.NextAfterglowAt()), Hud.Toward(G.Run.echoTotal, G.NextAfterglowAt()));
            _vow.Show(vowed);
            if (vowed)
            {
                float k = Hud.Toward(G.Run.echoTotal, G.EnlightenAt);
                _vow.Set("이 밤 " + Content.Koans[G.Run.koan].Name, Boons.Awake + " " + (G.WillEnlighten ? Words.AwakeMult : Num.Percent(k)), k);
            }
            _koans.Show(G.KoansUnlocked && !(act && next >= Content.FinaleAct));
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].visible = G.KoanUnlocked(i);
                _cards[i].EnableInClassList("koan--on", i == _koan);
                _cards[i].EnableInClassList("koan--awake", G.Perm.enlightened[i]);
                _awake[i]?.Set(G.Perm.enlightened[i] ? "얻음" : Words.AwakeMult);
            }
            _goSeal.visible = act || gain >= 1;
            _goSay.Show(!act);
            _goSeason.Show(act);
            _goMeet.Show(act);
            _goSeason.Set(Content.Acts[next].Season);
        }

        float _t;
        public override void Tick(float dt)
        {
            // 한 번도 들어 보지 않은 밤에는 상점의 새 줄처럼 깜박여 눌러야 할 줄을 알린다
            _blink += dt;
            _go.EnableInClassList("go--fresh", G.Perm.nights == 0 && _blink > 1.2f && Mathf.Repeat(_blink, 1.6f) < 0.6f);
            _t -= dt;
            if (_t > 0) return;
            _t = 0.25f;
            Refresh();
        }
    }

    // ─── 천문도 ───────────────────────────────────────────────────────

    /// <summary>
    /// 비석에서 뜬 천문도 한 장. 가운데에 새긴 하늘, 왼쪽에 이름과 풀이, 오른쪽에 지금 켤 수 있는 별의 표를 놓는다.
    /// 하늘과 표 어느 쪽에서 별을 짚어도 풀이는 늘 같은 자리에 적힌다.
    /// </summary>
    public sealed class SkyScreen : SheetScreen
    {
        const float ColWide = 68, NameHigh = 54, WhatHigh = 132, ByHigh = 36, CostHigh = 62, Gap = 10, Narrow = 1500;

        sealed class Item
        {
            public VisualElement Root;
            public Label By;
            public PriceCell Price;
        }

        readonly StarMap _map;
        readonly Label _have, _lit;
        readonly Tip _tale = new Tip();
        readonly VisualElement _list;
        readonly Item[] _items = new Item[Content.Stars.Length];
        readonly GhostHand _hand = new GhostHand();
        Jeonggan _table;
        int _cols, _look = -1;
        bool _over;

        public override bool Covers => true;

        public SkyScreen(GameUi ui) : base(ui)
        {
            _map = new StarMap(ui.Host) { Hovered = Look, Clicked = Buy };
            var have = Ui.Box("sky__have", Ui.Text("가진 " + Words.Afterglow, "sky__k"), _have = Ui.Text("", "sky__n"), _lit = Ui.Text("", "sky__lit")).Rubbed(Rub.Small, 84);
            var side = Ui.Box("sky__side", Ui.Box("sky__head", new BrushName(83, Boons.Sky), have), _tale, Ui.Box("grow"), CloseCell(85));
            _list = Ui.Box("sky__list");
            _list.RegisterCallback<PointerEnterEvent>(_ => _over = true);
            _list.RegisterCallback<PointerLeaveEvent>(_ => _over = false);
            var leaf = Ui.Box("sky__leaf", new Takbon(ui.Host.Art.rubbing, 12, 13), side, _map, _list);
            leaf.pickingMode = PickingMode.Position;
            Add(leaf);
            Add(_hand);
            RegisterCallback<GeometryChangedEvent>(_ => Build(resolvedStyle.width < Narrow ? 4 : 6));
        }

        void Build(int cols)
        {
            if (_cols == cols) return;
            _cols = cols;
            _list.Clear();
            _list.Add(_table = new Jeonggan(86, Jeonggan.Even(cols, ColWide), new[] { NameHigh, WhatHigh, ByHigh, CostHigh }, gap: Gap));
            _list.style.width = _table.Width;
            for (int i = 0; i < _items.Length; i++) Column(i);
            Refresh();
        }

        void Column(int i)
        {
            var d = Content.Stars[i];
            var it = _items[i] = new Item();
            var name = Ui.Text(Boons.Called(d), d.Name.Length > 1 ? "star__name star__name--two" : "star__name");
            name.style.color = Palette.Tones[(int)d.Quarter];
            string what = Boons.Name(d);
            it.Root = _table.Put(Ui.Box(null, name), Ui.Box(null, new Down("star__what", what.Length > 6 ? 20 : 22, what)), Ui.Box(null, it.By = Ui.Text("", "star__by")), it.Price = new PriceCell(i + 31));
            it.Root.Press(() => Buy(i));
            it.Root.RegisterCallback<PointerEnterEvent>(_ => Look(i));
        }

        bool CanBuy(int i) => G.StarUnlocked(i) && !G.StarMaxed(i) && G.StarCost(i) <= G.Perm.afterglow;

        /// <summary>풀이할 별을 고른다. 손을 떼도 마지막에 짚은 별이 남고, 처음에는 다음에 켤 별을 적어 둔다.</summary>
        void Look(int i)
        {
            if (i < 0) return;
            _look = i;
            Tell();
        }

        void Tell()
        {
            int i = _look >= 0 ? _look : Next();
            _map.Choose(i);
            for (int k = 0; k < _items.Length; k++) _items[k]?.Root.EnableInClassList("col--look", k == i);
            _tale.Show(i >= 0);
            if (i >= 0) _tale.Tell(t => Fill(t, i));
        }

        /// <summary>켤 수 있는 별 가운데 가장 싼 별.</summary>
        int Next()
        {
            int best = -1;
            for (int i = 0; i < Content.Stars.Length; i++)
                if (G.StarUnlocked(i) && !G.StarMaxed(i) && (best < 0 || G.StarCost(i) < G.StarCost(best))) best = i;
            return best;
        }

        void Fill(Tip t, int i)
        {
            var d = Content.Stars[i];
            int l = G.Perm.stars[i];
            bool max = G.StarMaxed(i);
            var (scene, tone) = Boons.Play(d);
            t.Name(Boons.Called(d), max ? "다 켰다" : d.Max > 1 ? l + " / " + d.Max : "").Play(scene, tone);
            t.Note(Boons.Name(d) + (d.Boon == Boon.Ensemble ? ". 연쇄 " + Content.ChainShown + "일 때" : ""));
            // 켜기 전에도 값이 있는 별은 그 값부터 적는다
            bool had = l > 0 || d.Boon == Boon.Away || d.Boon == Boon.Milestone || d.Boon == Boon.Band;
            string now = had ? d.Effect(l) : "", next = max ? "" : d.Effect(l + 1);
            if (now != "") t.Say(Words.Now, now);
            if (next != "") t.Say(l > 0 ? Words.Then : "켜면", next);
            if (!max) t.Say("드는 " + Words.Afterglow, Num.Format(G.StarCost(i)));
            if (!G.QuarterUnlocked(d.Quarter)) t.Say(Words.Comes(Content.QuarterAct[(int)d.Quarter]), "");
            else if (!G.StarUnlocked(i)) t.Say("먼저", Boons.Called(Content.Stars[d.Requires]));
        }

        void Buy(int i)
        {
            if (G.BuyStar(i)) _map.Flash(i);
            else UiSound.Deny();
            Refresh();
        }

        public override void OnOpen()
        {
            _look = -1;
            _over = false;
            Refresh();
        }

        public override void OnClose() => _hand.Off();

        void Refresh()
        {
            string have = Num.Format(G.Perm.afterglow);
            _have.Set(have);
            _have.EnableInClassList("sky__n--long", have.Length > 7);
            _lit.Set("별 " + Content.LitStars(G) + " / " + Content.Stars.Length);
            if (_table == null) return;
            // 다 놓을 수 없으면 싼 별부터 놓는다
            int room = _cols * Mathf.Max(1, Mathf.FloorToInt((_list.resolvedStyle.height + Gap) / (NameHigh + WhatHigh + ByHigh + CostHigh + Gap))), shown = 0, last = -1, left = room;
            ulong bars = 0, kept = 0;
            // 손이 표 위에 있는 동안에는 놓인 줄을 거두지 않고 새 줄은 남은 자리에만 놓는다. 다 켠 별 자리에 다음 별이 밀려와 잘못 눌리지 않게 한다
            for (int i = 0; i < _items.Length && _over; i++)
            {
                if (!_items[i].Root.Shown()) continue;
                kept |= 1ul << i;
                left--;
            }
            for (int i = 0; i < _items.Length; i++)
            {
                var it = _items[i];
                bool on = (kept >> i & 1) != 0 ? shown < room : G.StarUnlocked(i) && !G.StarMaxed(i) && Cheaper(i, kept) < left;
                it.Root.Show(on);
                if (!on) continue;
                // 방위가 바뀌는 자리는 굵은 줄로 가른다
                int quarter = (int)Content.Stars[i].Quarter;
                if (last >= 0 && quarter != last) bars |= 1ul << shown;
                last = quarter;
                shown++;
                bool max = G.StarMaxed(i);
                string by = Content.Stars[i].Effect(max ? G.Perm.stars[i] : G.Perm.stars[i] + 1);
                it.By.Set(by);
                it.By.EnableInClassList("star__by--long", by.Length > 6);
                if (max) it.Price.Say("다 켰다");
                else it.Price.Set(G.StarCost(i), G.Perm.afterglow, 0);
            }
            _table.Fit(shown);
            _table.Bars(bars);
            _table.Show(shown > 0);
            Tell();
        }

        /// <summary>이 별보다 먼저 놓일 별의 수. 이미 자리를 지키는 별은 세지 않는다.</summary>
        int Cheaper(int i, ulong kept)
        {
            int n = 0;
            double cost = G.StarCost(i);
            for (int k = 0; k < Content.Stars.Length; k++)
            {
                if (k == i || (kept >> k & 1) != 0 || !G.StarUnlocked(k) || G.StarMaxed(k)) continue;
                double c = G.StarCost(k);
                if (c < cost || c == cost && k < i) n++;
            }
            return n;
        }

        float _t;
        public override void Tick(float dt)
        {
            _map.Tick(dt);
            // 아직 하나도 켜지 않았으면 첫 별을 짚어 준다
            if (Content.LitStars(G) == 0 && CanBuy(0) && _look != 0) _hand.Aim(Move.Tap, _hand.WorldToLocal(_map.LocalToWorld(_map.Center(0))));
            else _hand.Off();
            _hand.Tick(dt);
            _t -= dt;
            if (_t > 0) return;
            _t = 0.25f;
            Refresh();
        }
    }

    // ─── 업적 ─────────────────────────────────────────────────────────

    /// <summary>
    /// 업적은 정간보 한 장이다. 마흔두 칸을 여섯 줄에 일곱 칸씩 채우고, 옛 악보처럼 갈래마다 굵은 선으로 묶어 곁줄에 이름을 적는다.
    /// 이룬 것은 목표만 흰 글자로 남는다. 다음에 이룰 칸에는 온 만큼을 함께 적고, 상점의 값처럼 아랫줄이 차오른다.
    /// 앞 칸을 먼저 이루어야 하는 칸은 아직 적지 않은 악보처럼 비워 둔다.
    /// </summary>
    public sealed class FeatScreen : SheetScreen
    {
        const float Side_ = 42, CellWide = 123, CellHigh = 78, ColWide = Side_ + CellWide;
        const int Rows = 7;

        static readonly FeatKind[][] Lines =
        {
            new[] { FeatKind.First, FeatKind.Guest, FeatKind.Alone },
            new[] { FeatKind.Chain, FeatKind.Lotus },
            new[] { FeatKind.Streak, FeatKind.Fever },
            new[] { FeatKind.Season },
            new[] { FeatKind.Star, FeatKind.Koan },
            new[] { FeatKind.Ring, FeatKind.Vast, FeatKind.Ghost }
        };

        sealed class Note
        {
            public int Index;
            public VisualElement Root, Fill;
            public Label Word, Came;
            /// <summary>지금 이룰 수 있다. 이 칸만 자세히 풀어 보인다.</summary>
            public bool Open;
        }

        sealed class Kind
        {
            public VisualElement Side;
            /// <summary>앞 칸을 이루어야 다음 칸이 열린다. 저마다 다른 일을 모은 갈래는 그렇지 않다.</summary>
            public bool Staged;
            public readonly List<Note> Notes = new List<Note>();
        }

        readonly List<Kind> _kinds = new List<Kind>();
        readonly HashSet<int> _new = new HashSet<int>();
        readonly Label _sum, _echo, _nights, _time;

        public FeatScreen(GameUi ui) : base(ui)
        {
            float wide = Lines.Length * ColWide, high = Rows * CellHigh;
            var board = new Board(71, wide, high);
            for (int c = 0; c < Lines.Length; c++)
            {
                float x = c * ColWide, y = 0;
                foreach (var kind in Lines[c])
                {
                    var k = new Kind { Staged = !Loose(kind) };
                    var line = new List<int>();
                    for (int i = 0; i < Content.Achievements.Length; i++) if (Content.Achievements[i].Kind == kind) line.Add(i);
                    // 서른세 번째 종은 제야 다음에 놓는다
                    line.Sort((a, b) => Order(a).CompareTo(Order(b)));
                    k.Side = board.Put(x, y, Side_, line.Count * CellHigh, Ui.Box("feat__side", new Down("feat__kind", 25, Boons.Name(kind))));
                    foreach (int i in line)
                    {
                        k.Notes.Add(Cell(board, i, x + Side_, y, c < 3));
                        y += CellHigh;
                    }
                    if (y < Rows * CellHigh) board.Bar(x, y, x + ColWide, y);
                    _kinds.Add(k);
                }
                if (c > 0) board.Bar(x, 0, x, high);
            }
            var under = Ui.Box("feats__sum", _sum = Ui.Text("", "feats__n"), Ui.Text(Words.AllEcho), _echo = Ui.Text("", "feats__n"), _nights = Ui.Text("", "feats__past"), _time = Ui.Text("")).Rubbed(Rub.Small, 73);
            Add(Leaf("feats", 10, new BrushName(74, "업적"), under, board));
        }

        static bool Loose(FeatKind kind) => kind == FeatKind.First || kind == FeatKind.Alone;

        static double Order(int i)
        {
            var d = Content.Achievements[i];
            return i == 39 ? double.MaxValue : Loose(d.Kind) ? i : d.Goal;
        }

        Note Cell(Board board, int i, float x, float y, bool left)
        {
            var n = new Note { Index = i, Fill = Ui.Box("price__fill"), Came = Ui.Text("", "feat__way") };
            string word = Boons.Cell(i);
            bool season = Content.Achievements[i].Kind == FeatKind.Season && i != 3 && i != 39;
            // 말이거나, 말이 붙어 칸을 다 채우는 긴 수는 조금 작게 적는다
            bool small = word[0] >= '가' || word.Length > 4 && word[word.Length - 1] >= '가';
            n.Root = Ui.Box("feat", n.Fill, n.Word = Ui.Text(word, season ? "feat__season" : small ? "feat__word" : "feat__n"), n.Came);
            n.Root.pickingMode = PickingMode.Position;
            // 제 갈래를 가리지 않게 바깥쪽으로 편다
            UI.Tip.Attach(n.Root, left ? Side.Right : Side.Left, t => Explain(t, n));
            board.Put(x, y, CellWide, CellHigh, n.Root);
            return n;
        }

        /// <summary>업적 하나를 풀어 보인다. 이루는 길과 온 만큼, 이루면 얻는 것이다. 지금 이룰 수 없는 것은 이름과 목표만 적는다.</summary>
        void Explain(Tip t, Note n)
        {
            int i = n.Index;
            if (!n.Open) { t.Name(Boons.Title(i)); return; }
            var scene = Boons.PlayFeat(i);
            t.Name(Boons.Name(i));
            if (scene.HasValue) t.Play(scene.Value);
            t.Say(Words.Now, Boons.Way(i, G)).Say(Words.AllEcho, "+5%");
        }

        /// <summary>방금 이루었다. 다음에 이 창을 열면 그 칸을 뒤집어 보인다.</summary>
        public void Got(int i) => _new.Add(i);

        /// <summary>저장을 새로 열었다.</summary>
        public void Forget() => _new.Clear();

        public override void OnOpen() => Refresh();

        void Refresh()
        {
            int got = 0;
            foreach (var k in _kinds)
            {
                bool all = true;
                foreach (var n in k.Notes)
                {
                    bool on = G.Perm.achievements[n.Index];
                    n.Open = !on && (all || !k.Staged);
                    if (on) got++;
                    else all = false;
                    var (far, came) = n.Open ? Boons.Toward(n.Index, G) : (0, "");
                    n.Root.EnableInClassList("cell--on", _new.Contains(n.Index));
                    n.Root.EnableInClassList("feat--next", n.Open);
                    n.Word.Show(on || n.Open);
                    // 아직 한 걸음도 떼지 않았으면 목표만 적는다
                    n.Came.Show(far > 0);
                    n.Came.Set(came);
                    n.Fill.style.width = Length.Percent(far * 100);
                }
                k.Side.EnableInClassList("feat__side--done", all);
            }
            var s = G.Stats;
            _sum.Set(got + " / " + Content.Achievements.Length);
            _echo.Set("+" + got * 5 + "%");
            _nights.Set(Words.Night(G.Perm.nights + 1));
            _time.Set(Num.Span(s.playSeconds));
        }

        // 창을 보고 있는 동안에도 호수는 울린다
        float _t;
        public override void Tick(float dt)
        {
            _t -= dt;
            if (_t > 0) return;
            _t = 0.25f;
            Refresh();
        }

        public override void OnClose() => _new.Clear();
    }

    // ─── 설정 ─────────────────────────────────────────────────────────

    /// <summary>
    /// 한 줄에 한 가지씩 세로로 적은 표. 소리 넷은 현처럼 맨 줄이고, 흰 칸을 올릴수록 그 아래의 줄이 크게 떤다.
    /// 나머지는 줄마다 고른 칸 하나만 뒤집힌다.
    /// </summary>
    public sealed class SettingScreen : SheetScreen
    {
        const float Wide = 80, NameHigh = 164, Cell = 80;
        // 웹에는 수직 동기화와 끝내기가 없다. 그리는 때는 브라우저가 정하고, 닫을 창도 없다
        static readonly int Cols = Web.On ? 9 : 10;

        readonly List<Action> _refresh = new List<Action>();
        readonly List<VolumeString> _strings = new List<VolumeString>();
        readonly HoldCell _reset;
        readonly Board _board = new Board(91, Wide * Cols, NameHigh + Cell * 4);
        int _col;

        SettingState S => G.Data.settings;

        public SettingScreen(GameUi ui) : base(ui)
        {
            Slide("소리", () => S.master, v => S.master = v);
            Slide("음악", () => S.music, v => S.music = v);
            Slide(Words.Echo, () => S.sfx, v => S.sfx = v);
            Slide("바람", () => S.ambient, v => S.ambient = v);
            _board.Bar(Wide * 4, 0, Wide * 4, NameHigh + Cell * 4);
            Choice("빛", () => 2 - S.effects, v => S.effects = 2 - v, Ui.Text("많이"), Ui.Text("보통"), Ui.Text("적게"));
            _board.Put(Wide * 4, NameHigh + Cell * 3, Wide, Cell, Ui.Box());
            var sizes = new VisualElement[4];
            for (int i = 0; i < sizes.Length; i++) sizes[i] = new Label("가") { pickingMode = PickingMode.Ignore, style = { fontSize = 32 - i * 5 } };
            Choice("글자", () => 3 - S.uiScale, v => S.uiScale = 3 - v, sizes);
            Toggle("전체 화면", () => S.fullscreen, v => S.fullscreen = v);
            if (!Web.On) Toggle("수직 동기화", () => S.vsync, v => S.vsync = v);
            Toggle("움직임 적게", () => S.reduceMotion, v => S.reduceMotion = v);
            Choice("큰 수", () => S.scientific ? 1 : 0, v => S.scientific = v == 1, Ui.Text(Sample(false), "set__num"), Ui.Text(Sample(true), "set__num"));

            float x = Wide * 6, y = NameHigh + Cell * 2, w = Wide * Cols - x;
            _board.Bar(x, y, x + w, y);
            _board.Bar(x, y, x, y + Cell * 2);
            if (Web.On) _board.Put(x, y, w, Cell, Ui.Box());
            else _board.Put(x, y, w, Cell, Ui.Box("cell--press", Ui.Text("끝내기"))).Press(ui.Quit);
            _board.Put(x, y + Cell, w, Cell, _reset = new HoldCell("처음부터", false, () => UI.StartOver()));
            Add(Leaf("set", 9, new BrushName(94, "설정"), null, _board));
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

        float Head(string name)
        {
            float x = Wide * _col++;
            _board.Put(x, 0, Wide, NameHigh, Ui.Box("set__k", new Down("", 24, name)));
            return x;
        }

        void Slide(string name, Func<float> get, Action<float> set)
        {
            float x = Head(name);
            var bar = _board.Put(x, NameHigh, Wide, Cell * 4, new VolumeString(set, _strings.Count));
            _strings.Add(bar);
            _refresh.Add(() => bar.Set(get()));
        }

        void Choice(string name, Func<int> get, Action<int> set, params VisualElement[] options)
        {
            float x = Head(name);
            var cells = new VisualElement[options.Length];
            void Mark() { for (int i = 0; i < cells.Length; i++) cells[i].EnableInClassList("cell--on", i == get()); }
            for (int i = 0; i < options.Length; i++)
            {
                int k = i;
                cells[i] = _board.Put(x, NameHigh + Cell * i, Wide, Cell, Ui.Box("cell--press", options[i])).Press(() =>
                {
                    set(k);
                    UiSound.Click();
                    Mark();
                    UI.ApplySettings();
                });
            }
            _refresh.Add(Mark);
        }

        void Toggle(string name, Func<bool> get, Action<bool> set) => Choice(name, () => get() ? 0 : 1, v => set(v == 0), Ui.Text(Words.On), Ui.Text(Words.Off));

        public override void OnOpen()
        {
            _reset.Drop();
#if !UNITY_EDITOR
            // Alt+Enter로 바꾼 상태를 그대로 보여 준다
            S.fullscreen = Screen.fullScreen;
#endif
            Refresh();
            _reset.SetEnabled(Host.HadSave || Host.Started);
        }

        /// <summary>고른 칸을 지금의 설정에 맞춘다.</summary>
        public void Refresh() { foreach (var f in _refresh) f(); }

        public override void OnClose()
        {
            _reset.Drop();
            Host.SaveSettings();
        }

        public override void Tick(float dt)
        {
            _reset.Tick(dt);
            foreach (var s in _strings) s.Tick(dt, S.reduceMotion);
        }
    }

    // ─── 돌아왔을 때 ──────────────────────────────────────────────────

    /// <summary>자리를 비운 사이에 모인 울림. 울림이 적히던 자리에 작은 탁본 한 장을 드리운다. 받으면 그 자리에 모은 울림이 나타난다.</summary>
    public sealed class OfflineCard : SheetScreen
    {
        readonly Label _time, _gain, _name;

        public OfflineCard(GameUi ui) : base(ui, "back")
        {
            var table = new Jeonggan(111, new[] { 180f, 290, 176 }, new[] { 84f });
            table.Put(Ui.Box("back__cell", Ui.Text("비운 시간", "back__k"), _time = Ui.Text("", "back__v")));
            table.Put(Ui.Box("back__cell", _name = Ui.Text("", "back__k"), _gain = Ui.Text("", "back__n")));
            table.Put(Ui.Box("back__go", new Seal("bell__seal", 6), Ui.Text("받기"), Ui.Text(Words.EnterKey, "bell__key"))).Press(() => UI.Close());
            var leaf = Ui.Box("leaf", new Takbon(ui.Host.Art.rubbing, 17, 8), table);
            leaf.pickingMode = PickingMode.Position;
            Add(leaf);
        }

        public void Fill(double gain, double seconds)
        {
            _time.Set(Num.Span(seconds));
            // 너무 오래 비웠으면 모인 동안을 함께 적는다
            _name.Set(seconds > G.OfflineCap ? Num.Span(G.OfflineCap) + " 모은 " + Words.Echo : Words.Echo);
            _gain.Set("+" + Num.Format(gain));
        }
    }

    // ─── 끝 ───────────────────────────────────────────────────────────

    /// <summary>
    /// 목판으로 찍은 책의 마지막 장. 밤에 상점이 걸렸던 오른쪽에, 흑백이 뒤집힌 흰 종이로 놓인다. 해돋이와 종각은 가리지 않는다.
    /// 겹줄 안을 세로줄로 나누고 오른쪽부터 이름, 문장, 기록, 누를 것의 차례로 읽는다.
    /// </summary>
    public sealed class EndingCard : SheetScreen
    {
        const float Name_ = 150, Say = 50, Col = 98, Press_ = 84, High = 594, Wide = Name_ + Say + Col * 3 + Press_, NameHigh = 233, NumHigh = 64, Tail = 36;
        /// <summary>종이가 가리는 폭. 종각을 그만큼 왼쪽으로 민다.</summary>
        public const float Covered = 678;

        readonly Label[] _n = new Label[6];
        readonly Down _say, _time;
        readonly HoldCell _again;

        public EndingCard(GameUi ui) : base(ui, "ending")
        {
            var board = new Board(121, Wide, High) { Line = Palette.Ground };
            float x = Wide - Name_;
            board.Put(x, 0, Name_, High, Ui.Box("end__name", new BrushName(122, Words.Title, 174), new Down("end__b", 27, Words.Subtitle)));
            x -= Say;
            board.Put(x, 0, Say, High, Ui.Box("end__say", _say = new Down("end__line", 29), Ui.Box("grow"), _time = new Down("end__line", 29)));
            string[] names = { Boons.Name(FeatKind.Ring), "연쇄", Words.Streak, Words.GhostFlower, "별", "업적" };
            for (int i = 0; i < names.Length; i++)
            {
                float cx = x - Col * (i % 3 + 1), y = i / 3 * (NameHigh + NumHigh);
                board.Put(cx, y, Col, NameHigh, Ui.Box("end__k", new Down("", 36, names[i])));
                board.Put(cx, y + NameHigh, Col, NumHigh, Ui.Box(null, _n[i] = Ui.Text("", "end__n")));
            }
            board.Bar(Press_, NameHigh + NumHigh, x, NameHigh + NumHigh);
            board.Bar(Press_, 0, Press_, High);
            board.Bar(x + Say, 0, x + Say, High);
            _again = new HoldCell("처음부터", true, () => UI.StartOver());
            board.Put(0, 0, Press_, Tail, new FishTail(false));
            // 웹에는 끝내기가 없어 그 높이를 나머지 칸이 나눠 갖는다
            float lake = Web.On ? 220 : 178, set = Web.On ? 122 : 82, quit = Web.On ? 0 : 106, low = Tail + lake + set + quit;
            board.Put(0, Tail, Press_, lake, Ui.Box("end__press end__press--first", new Seal("end__seal", 8), new Down("", 30, "호수 보기"))).Press(() => UI.Close());
            board.Put(0, Tail + lake, Press_, set, Ui.Box("end__press", new Down("", 27, "설정"))).Press(() => UI.Open(UI.Settings));
            if (!Web.On) board.Put(0, Tail + lake + set, Press_, quit, Ui.Box("end__press", new Down("", 27, "끝내기"))).Press(ui.Quit);
            board.Put(0, low, Press_, High - Tail - low, _again);
            board.Put(0, High - Tail, Press_, Tail, new FishTail(true));
            var frame = Ui.Box("end__frame").Rubbed(Rub.Line, 123);
            var page = Ui.Box("end", new Takbon(ui.Host.Art.rubbing, 16, 4, true), frame, board);
            page.pickingMode = PickingMode.Position;
            Add(page);
        }

        public override void OnOpen()
        {
            _again.Drop();
            // 설정을 보고 돌아온 때에는 이미 해돋이의 자리에 있다
            if (UI.Host.Cam.Current != Shot.Sunrise) UI.Host.Cam.Cut(Shot.Sunrise, false, 3f);
            var s = G.Stats;
            _say.Set(Words.Night(G.Perm.nights + 1) + "에 해가 떴다");
            _time.Set(Num.Span(s.playSeconds));
            int got = 0;
            foreach (bool b in G.Perm.achievements) if (b) got++;
            string[] v =
            {
                Num.Format(s.resonances), Num.Format(s.bestChain), s.bestStreak.ToString(),
                G.Perm.ghosts.Count.ToString(), Content.LitStars(G) + " / " + Content.Stars.Length, got + " / " + Content.Achievements.Length
            };
            for (int i = 0; i < v.Length; i++)
            {
                _n[i].Set(v[i]);
                _n[i].EnableInClassList("end__n--long", v[i].Length > 7);
            }
        }

        public override void OnClose()
        {
            _again.Drop();
            if (!UI.AnyScreen) UI.Host.Cam.Cut(Shot.Play, false, 3.2f);
        }

        public override void Tick(float dt) => _again.Tick(dt);
    }
}
