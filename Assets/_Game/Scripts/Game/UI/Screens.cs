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

        /// <summary>탁본 한 장으로 된 창. 놀이 화면처럼 왼쪽 위에 이름을 내려 쓰고, 왼쪽 아래에 닫는 칸을 둔다.</summary>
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

    /// <summary>길게 눌러야 듣는 칸. 되돌릴 수 없는 일에 쓴다. 짧게 누르면 어떻게 하는지 일러 준다.</summary>
    public sealed class HoldCell : VisualElement
    {
        const float Seconds = 2.2f, SaySeconds = 1.8f;
        readonly VisualElement _fill;
        readonly Label _text;
        readonly string _word;
        readonly Action _act;
        readonly bool _down_;
        float _hold, _say;
        bool _down;

        public HoldCell(string word, Action act)
        {
            _word = word;
            _act = act;
            Hold();
            Add(_fill = Ui.Box("hold__fill"));
            Add(_text = Ui.Text(word));
        }

        /// <summary>세로로 내려 쓴 칸. 길게 누르라는 말을 이름 위에 늘 적어 두고, 누르는 동안 아래부터 찬다.</summary>
        public HoldCell(string word, string how, Action act)
        {
            _act = act;
            _down_ = true;
            Hold();
            Add(_fill = Ui.Box("hold__fill hold__fill--up"));
            Add(Ui.Text(how, "end__how"));
            Add(new Down("", 27, word));
        }

        void Hold()
        {
            AddToClassList("cell--press");
            RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) return; _down = true; this.CapturePointer(e.pointerId); e.StopPropagation(); });
            RegisterCallback<PointerUpEvent>(e => { if ((e.pressedButtons & 1) != 0) return; if (_down) _say = SaySeconds; _down = false; this.ReleasePointer(e.pointerId); });
            RegisterCallback<PointerCaptureOutEvent>(e => _down = false);
        }

        void Full(float k)
        {
            if (_down_) _fill.style.height = Length.Percent(Mathf.Clamp01(k) * 100);
            else _fill.style.width = Length.Percent(Mathf.Clamp01(k) * 100);
        }

        public void Drop()
        {
            _down = false;
            _hold = _say = 0;
            Full(0);
            _text?.Set(_word);
        }

        public void Tick(float dt)
        {
            _hold = _down ? _hold + dt / Seconds : Mathf.Max(0, _hold - dt * 2);
            _say -= dt;
            _text?.Set(_down || _say > 0 ? "길게 누른다" : _word);
            Full(_hold);
            if (_hold < 1) return;
            Drop();
            _act();
        }
    }

    // ─── 고요 ─────────────────────────────────────────────────────────

    /// <summary>밤을 끝내기 전에 얻는 것과 내려놓는 것, 다음 밤의 화두를 보여 준다. 막을 마친 뒤에도 같은 창을 쓴다.</summary>
    public sealed class StillScreen : SheetScreen
    {
        const float KoanWide = 112, Wide = KoanWide * 7, SumWide = 400, SumHigh = 40;

        readonly BrushName _name = new BrushName(61);
        readonly Label _gain, _go;
        readonly VisualElement _nextRow, _vowRow, _close;
        readonly Ledger _sums;
        readonly Gauge _sum = new Gauge(), _next = new Gauge(), _vow = new Gauge();
        readonly Label _vowName;
        readonly Jeonggan _koans;
        readonly VisualElement[] _cards = new VisualElement[Content.Koans.Length];
        readonly Label[] _awake = new Label[Content.Koans.Length];
        int _koan;
        Action<int> _actClear;

        public override bool Dismissable => _actClear == null;
        public int Koan => _koan;

        public StillScreen(GameUi ui) : base(ui)
        {
            var gain = Ui.Box("still__gain", Ui.Text(Words.Afterglow, "still__k"), _gain = Ui.Text("", "still__n")).Rubbed(Rub.Big, 62);
            _sums = new Ledger(63, SumWide);
            _sums.Row(SumHigh, (130, Ui.Box("still__name", Ui.Text(Words.Kept))), (0, _sum));
            _nextRow = _sums.Row(SumHigh, (130, Ui.Box("still__name", Ui.Text("다음 " + Words.Afterglow))), (0, _next));
            _vowRow = _sums.Row(SumHigh, (130, Ui.Box("still__name", _vowName = Ui.Text(""))), (0, _vow));

            // 물에 풀리는 것과 남는 것
            var fate = new Ledger(64, Wide);
            Fate(fate, "내려놓는 것", "still__lost", Words.Echo, Words.Lotus, "기예", Words.Instrument);
            Fate(fate, "남는 것", "still__kept", Words.Afterglow, "별", Words.Stone, "업적");

            _koans = new Jeonggan(65, Jeonggan.Even(_cards.Length, KoanWide), new[] { 126f, 56, 56, 32 });
            for (int i = 0; i < _cards.Length; i++) Card(i);

            var go = new Ledger(66, Wide);
            go.Row(56, (0, Ui.Box("cell--press still__go", new Seal("bell__seal", 4), _go = Ui.Text("")).Press(Go)));
            var leaf = Leaf("still", 11, _name, null, Ui.Box("still__body", Ui.Box("still__get", gain, _sums), fate, _koans, go));
            _close = leaf.Q(className: "leaf__close");
            Add(leaf);
        }

        static void Fate(Ledger table, string name, string cls, params string[] things)
        {
            var row = new (float, VisualElement)[things.Length + 1];
            row[0] = (KoanWide * 1.5f, Ui.Box("still__name", Ui.Text(name)));
            for (int i = 0; i < things.Length; i++) row[i + 1] = (0, Ui.Box(cls, Ui.Text(things[i])));
            table.Row(42, row);
        }

        /// <summary>화두 하나를 풀어 보인다. 북돋는 것은 움직이는 그림으로, 얻고 잃는 것과 깨달음은 수로 적는다.</summary>
        public static void Explain(Tip t, Game g, int koan)
        {
            var d = Content.Koans[koan];
            t.Name(d.Name).Play(Boons.Play(d.Gain)).Say(Boons.Name(d.Gain), d.GainBy).Say(Boons.Name(d.Loss), d.LossBy == "" ? Words.None : d.LossBy);
            if (g.Perm.enlightened[koan]) t.Say(Boons.Awake, Words.AwakeMult);
            else if (koan == g.Run.koan) t.Say(Boons.Awake, Num.Format(g.Run.echoTotal) + " / " + Num.Format(g.EnlightenAt));
            else t.Say("깨치면 " + Words.AllEcho, Words.AwakeMult);
        }

        void Card(int i)
        {
            var d = Content.Koans[i];
            _awake[i] = Ui.Text("");
            var c = _cards[i] = i == 0
                ? _koans.Put(Ui.Box("skill__name", new Down("", 27, "화두 없이")), Ui.Box(), Ui.Box(), Ui.Box())
                : _koans.Put(Ui.Box("skill__name", new Down("", 27, d.Name)), Half(Boons.Name(d.Gain), d.GainBy, ""), Half(Boons.Name(d.Loss), d.LossBy == "" ? Words.None : d.LossBy, "koan__loss"), Ui.Box("koan__awake", _awake[i]));
            if (i > 0) UI.Tip.Attach(c, Side.Above, t => Explain(t, G, i));
            c.Press(() => { _koan = i; UiSound.Click(); Refresh(); });
        }

        static VisualElement Half(string what, string by, string cls) => Ui.Box("koan__side " + cls, Ui.Text(what, "koan__what"), Ui.Text(by, "koan__by"));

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
            bool act = _actClear != null;
            int next = Mathf.Min(Content.FinaleAct, G.Perm.act + 1);
            _name.Set(act ? G.Act.Season : Boons.Still);
            _close.visible = !act;
            double gain = G.AfterglowGain, total = G.Perm.afterglowTotal;
            _gain.Set("+" + Num.Format(gain));
            _gain.EnableInClassList("still__n--none", gain < 1);
            _sum.Set(total >= 1 && gain >= 1 ? Num.Format(total) + " → " + Num.Format(total + gain) : Num.Format(total + gain));
            // 얼마 안 될 때는 하나 더 남길 문턱까지 온 길을 보여 준다
            bool few = !act && gain < 20;
            _nextRow.Show(few);
            if (few) _next.Set(Num.Format(G.Run.echoTotal) + " / " + Num.Format(G.NextAfterglowAt()), Hud.Toward(G.Run.echoTotal, G.NextAfterglowAt()));
            bool vowed = G.Koan != KoanId.None && !G.Perm.enlightened[G.Run.koan];
            _vowRow.Show(vowed);
            if (vowed)
            {
                _vowName.Set(Content.Koans[G.Run.koan].Name);
                if (G.WillEnlighten) _vow.Set(Boons.Awake + " " + Words.AwakeMult, 1);
                else _vow.Set(Num.Format(G.Run.echoTotal) + " / " + Num.Format(G.EnlightenAt), Hud.Toward(G.Run.echoTotal, G.EnlightenAt));
            }
            _sums.Redraw();
            _koans.Show(G.KoansUnlocked && !(act && next >= Content.FinaleAct));
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].Show(G.KoanUnlocked(i));
                _cards[i].EnableInClassList("col--on", i == _koan);
                _awake[i].Set(i > 0 && G.Perm.enlightened[i] ? Boons.Awake : "");
            }
            _go.Set(act ? Words.Greet(Content.Acts[next].Season) : "고요에 든다");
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

    /// <summary>
    /// 비석에서 뜬 천문도 한 장. 가운데에 새긴 하늘, 왼쪽에 이름과 풀이, 오른쪽에 지금 켤 수 있는 별의 표를 놓는다.
    /// 하늘과 표 어느 쪽에서 별을 짚어도 풀이는 늘 같은 자리에 적힌다.
    /// </summary>
    public sealed class SkyScreen : SheetScreen
    {
        const float ColWide = 62, NameHigh = 54, WhatHigh = 132, ByHigh = 36, CostHigh = 62, Gap = 10, Narrow = 1300;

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
            var have = Ui.Box("sky__have", Ui.Text(Words.Afterglow, "sky__k"), _have = Ui.Text("", "sky__n"), _lit = Ui.Text("", "sky__k")).Rubbed(Rub.Small, 84);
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
            var name = Ui.Text(d.Name, d.Name.Length > 1 ? "star__name star__name--two" : "star__name");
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
            t.Name(d.Name, max ? "다 켰다" : d.Max > 1 ? l + " / " + d.Max : "").Play(scene, tone);
            t.Note(Boons.Name(d) + (d.Boon == Boon.Ensemble ? ". 연쇄 " + Content.ChainShown + "일 때" : ""));
            // 켜기 전에도 값이 있는 별은 그 값부터 적는다
            bool had = l > 0 || d.Boon == Boon.Away || d.Boon == Boon.Milestone || d.Boon == Boon.Band;
            string now = had ? d.Effect(l) : "", next = max ? "" : d.Effect(l + 1);
            if (now != "") t.Say(Words.Now, now);
            if (next != "") t.Say(l > 0 ? Words.Then : "켜면", next);
            if (!G.QuarterUnlocked(d.Quarter)) t.Say(Words.Comes(Content.QuarterAct[(int)d.Quarter]), "열린다");
            else if (!G.StarUnlocked(i)) t.Say("먼저 켤 별", Content.Stars[d.Requires].Name);
            if (!max) t.Say("드는 " + Words.Afterglow, Num.Format(G.StarCost(i)));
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
            _lit.Set("켠 별 " + Content.LitStars(G) + " / " + Content.Stars.Length);
            if (_table == null) return;
            // 다 놓을 수 없으면 싼 별부터 놓는다
            int room = _cols * Mathf.Max(1, Mathf.FloorToInt((_list.resolvedStyle.height + Gap) / (NameHigh + WhatHigh + ByHigh + CostHigh + Gap))), shown = 0;
            for (int i = 0; i < _items.Length; i++)
            {
                var it = _items[i];
                bool on = G.StarUnlocked(i) && !G.StarMaxed(i) && Cheaper(i) < room;
                // 손이 표 위에 있는 동안에는 줄을 거두지 않는다. 다 켠 별 자리에 다음 별이 밀려와 잘못 눌리지 않게 한다
                on |= _over && it.Root.Shown() && shown < room;
                it.Root.Show(on);
                if (!on) continue;
                shown++;
                bool max = G.StarMaxed(i);
                string by = Content.Stars[i].Effect(max ? G.Perm.stars[i] : G.Perm.stars[i] + 1);
                it.By.Set(by);
                it.By.EnableInClassList("star__by--long", by.Length > 5);
                if (max) it.Price.Say("다 켰다");
                else it.Price.Set(G.StarCost(i), G.Perm.afterglow, 0);
            }
            _table.Fit(shown);
            _table.Show(shown > 0);
            Tell();
        }

        /// <summary>이 별보다 먼저 놓일 별의 수.</summary>
        int Cheaper(int i)
        {
            int n = 0;
            double cost = G.StarCost(i);
            for (int k = 0; k < Content.Stars.Length; k++)
            {
                if (k == i || !G.StarUnlocked(k) || G.StarMaxed(k)) continue;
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
    /// 이룬 것은 흰 글자로 새겨져 남고, 갈래마다 다음에 이룰 칸 하나는 온 만큼 아래부터 차오른다.
    /// </summary>
    public sealed class FeatScreen : SheetScreen
    {
        const float Side_ = 42, CellWide = 123, CellHigh = 78, FootHigh = 46, ColWide = Side_ + CellWide;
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
            public Label Way;
        }

        sealed class Kind
        {
            public VisualElement Side;
            public readonly List<Note> Notes = new List<Note>();
        }

        readonly List<Kind> _kinds = new List<Kind>();
        readonly HashSet<int> _new = new HashSet<int>();
        readonly Label _sum, _echo, _time, _rung, _nights;

        public FeatScreen(GameUi ui) : base(ui)
        {
            float wide = Lines.Length * ColWide, high = Rows * CellHigh + FootHigh;
            var board = new Board(71, wide, high);
            for (int c = 0; c < Lines.Length; c++)
            {
                float x = c * ColWide, y = 0;
                foreach (var kind in Lines[c])
                {
                    var k = new Kind();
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
                if (c > 0) board.Bar(x, 0, x, Rows * CellHigh);
            }
            float low = Rows * CellHigh, third = wide / 3;
            board.Bar(0, low, wide, low);
            board.Put(0, low, third, FootHigh, Stat("보낸 시간", out _time));
            board.Put(third, low, third, FootHigh, Stat(Boons.Name(FeatKind.Ring), out _rung));
            board.Put(third * 2, low, third, FootHigh, Stat("보낸 밤", out _nights));
            var under = Ui.Box("feats__sum", _sum = Ui.Text("", "feats__n"), Ui.Text(Words.AllEcho), _echo = Ui.Text("", "feats__n")).Rubbed(Rub.Small, 73);
            Add(Leaf("feats", 10, new BrushName(74, "업적"), under, board));
        }

        static double Order(int i)
        {
            var d = Content.Achievements[i];
            return i == 39 ? double.MaxValue : d.Kind == FeatKind.First || d.Kind == FeatKind.Alone ? i : d.Goal;
        }

        static VisualElement Stat(string name, out Label v) => Ui.Box("feats__stat", Ui.Text(name, "stat__k"), v = Ui.Text("", "stat__v"));

        Note Cell(Board board, int i, float x, float y, bool left)
        {
            var n = new Note { Index = i, Fill = Ui.Box("feat__fill"), Way = Ui.Text("", "feat__way") };
            string word = Boons.Cell(i);
            bool season = Content.Achievements[i].Kind == FeatKind.Season && i != 3 && i != 39;
            n.Root = Ui.Box("feat", n.Fill, Ui.Text(word, season ? "feat__season" : word[0] >= '가' ? "feat__word" : "feat__n"), n.Way);
            n.Root.pickingMode = PickingMode.Position;
            // 제 갈래를 가리지 않게 바깥쪽으로 편다
            UI.Tip.Attach(n.Root, left ? Side.Right : Side.Left, t => Explain(t, i));
            board.Put(x, y, CellWide, CellHigh, n.Root);
            return n;
        }

        /// <summary>업적 하나를 풀어 보인다. 이루는 길과 온 만큼, 이루면 얻는 것이다.</summary>
        void Explain(Tip t, int i)
        {
            var scene = Boons.PlayFeat(i);
            t.Name(Boons.Name(i));
            if (scene.HasValue) t.Play(scene.Value);
            t.Say(Words.Now, Boons.Way(i, G)).Say(Words.AllEcho, "+5%");
        }

        /// <summary>방금 이루었다. 다음에 이 창을 열면 그 칸을 뒤집어 보인다.</summary>
        public void Got(int i) => _new.Add(i);

        /// <summary>저장을 새로 열었다.</summary>
        public void Forget() => _new.Clear();

        public override void OnOpen()
        {
            int got = 0;
            foreach (var k in _kinds)
            {
                bool next = true;
                foreach (var n in k.Notes)
                {
                    var d = Content.Achievements[n.Index];
                    bool on = G.Perm.achievements[n.Index], here = !on && next;
                    if (on) got++;
                    else next = false;
                    n.Root.EnableInClassList("cell--on", _new.Contains(n.Index));
                    n.Root.EnableInClassList("feat--next", here);
                    n.Root.EnableInClassList("feat--far", !on && !here);
                    n.Fill.Show(here);
                    n.Way.Show(here);
                    if (!here) continue;
                    double now = d.Now(G);
                    float way = d.Goal >= 1e4 ? Hud.Toward(now, d.Goal) : Mathf.Clamp01((float)(now / d.Goal));
                    n.Fill.style.height = (CellHigh - 8) * way;
                    n.Way.Set(Words.Now + " " + Boons.Came(n.Index, G));
                }
                k.Side.EnableInClassList("cell--on", next);
            }
            var s = G.Stats;
            _sum.Set(got + " / " + Content.Achievements.Length);
            _echo.Set("+" + got * 5 + "%");
            _time.Set(Num.Time(s.playSeconds));
            _rung.Set(Num.Format(s.resonances));
            _nights.Set(G.Perm.nights.ToString());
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

        readonly List<Action> _refresh = new List<Action>();
        readonly List<VolumeString> _strings = new List<VolumeString>();
        readonly HoldCell _reset;
        readonly Board _board = new Board(91, Wide * 10, NameHigh + Cell * 4);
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
            Toggle("수직 동기화", () => S.vsync, v => S.vsync = v);
            Toggle("움직임 줄이기", () => S.reduceMotion, v => S.reduceMotion = v);
            Choice("큰 수", () => S.scientific ? 1 : 0, v => S.scientific = v == 1, Ui.Text(Sample(false), "set__num"), Ui.Text(Sample(true), "set__num"));

            float x = Wide * 6, y = NameHigh + Cell * 2;
            _board.Bar(x, y, Wide * 10, y);
            _board.Bar(x, y, x, y + Cell * 2);
            _board.Put(x, y, Wide * 4, Cell, _reset = new HoldCell("처음부터 다시", () => UI.StartOver()));
            _board.Put(x, y + Cell, Wide * 4, Cell, Ui.Box("cell--press", Ui.Text("끝내기"))).Press(ui.Quit);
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

        void Toggle(string name, Func<bool> get, Action<bool> set) =>
            Choice(name, () => get() ? 0 : 1, v => set(v == 0), Ui.Text(Words.On), Ui.Text(Words.Off));

        public override void OnOpen()
        {
            _reset.Drop();
#if !UNITY_EDITOR
            // Alt+Enter로 바꾼 상태를 그대로 보여 준다
            S.fullscreen = Screen.fullScreen;
#endif
            foreach (var f in _refresh) f();
            _reset.SetEnabled(Host.HadSave || Host.Started);
        }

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

    // ─── 돌아온 사람에게 ──────────────────────────────────────────────

    /// <summary>자리를 비운 사이에 모인 것. 호수를 가리지 않게 위에 쪽지 한 장으로 건다.</summary>
    public sealed class OfflineCard : SheetScreen
    {
        readonly Label _time, _gain, _kept;
        readonly VisualElement _keptRow;
        readonly Ledger _sums = new Ledger(111, 356);

        public OfflineCard(GameUi ui) : base(ui, "back")
        {
            VisualElement Line(string name, out Label v) => Ui.Box("back__line", Ui.Text(name, "back__k"), v = Ui.Text("", "back__v"));
            _sums.Row(44, (0, Line("비운 시간", out _time)));
            _keptRow = _sums.Row(44, (0, Line("모인 시간", out _kept)));
            _sums.Row(96, (0, Ui.Box("back__gain", Ui.Text(Words.Echo, "back__k"), _gain = Ui.Text("", "back__n"))));
            _sums.Row(56, (0, Ui.Box("back__go cell--press", new Seal("bell__seal", 6), Ui.Text("호수 보기")).Press(() => UI.Close())));
            var card = Ui.Box("back__card", new Takbon(ui.Host.Art.rubbing, 15, 9), _sums, new Down("back__to", 31, "돌아온 너에게").Rubbed(Rub.Small, 112));
            card.pickingMode = PickingMode.Position;
            Add(card);
        }

        public void Fill(double gain, double seconds)
        {
            _time.Set(Num.Span(seconds));
            _keptRow.Show(seconds > G.OfflineCap);
            _kept.Set(Num.Span(G.OfflineCap));
            string n = "+" + Num.Format(gain);
            _gain.Set(n);
            _gain.EnableInClassList("back__n--long", n.Length > 8);
            _sums.Redraw();
        }
    }

    // ─── 끝 ───────────────────────────────────────────────────────────

    /// <summary>
    /// 목판으로 찍은 책의 마지막 장. 밤에 상점이 걸렸던 오른쪽에, 흑백이 뒤집힌 흰 종이로 놓인다. 해돋이와 누각은 가리지 않는다.
    /// 겹줄 안을 세로줄로 나누고 오른쪽부터 이름, 문장, 기록, 누를 것의 차례로 읽는다.
    /// </summary>
    public sealed class EndingCard : SheetScreen
    {
        const float Name_ = 150, Say = 50, Col = 104, Press_ = 66, High = 594, Wide = Name_ + Say + Col * 3 + Press_, NameHigh = 233, NumHigh = 64, Tail = 36;
        /// <summary>종이가 가리는 폭. 누각을 그만큼 왼쪽으로 민다.</summary>
        public const float Covered = 678;

        readonly Label[] _n = new Label[6];
        readonly Down _say, _time;
        readonly HoldCell _again;
        public override bool Dismissable => false;

        public EndingCard(GameUi ui) : base(ui, "ending")
        {
            var board = new Board(121, Wide, High) { Line = Palette.Ground };
            float x = Wide - Name_;
            board.Put(x, 0, Name_, High, Ui.Box("end__name", new Down("brush end__a", 0, "맥놀이").Rubbed(Rub.Big, 122), new Down("end__b", 27, "가라앉은 종")));
            x -= Say;
            board.Put(x, 0, Say, High, Ui.Box("end__say", _say = new Down("end__line", 29), Ui.Box("grow"), _time = new Down("end__line", 29)));
            string[] names = { Boons.Name(FeatKind.Ring), "가장 긴 연쇄", "가장 높은 상생", Words.GhostFlower, "켠 별자리", "업적" };
            for (int i = 0; i < names.Length; i++)
            {
                float cx = x - Col * (i % 3 + 1), y = i / 3 * (NameHigh + NumHigh);
                board.Put(cx, y, Col, NameHigh, Ui.Box("end__k", new Down("", 29, names[i])));
                board.Put(cx, y + NameHigh, Col, NumHigh, Ui.Box(null, _n[i] = Ui.Text("", "end__n")));
            }
            board.Bar(Press_, NameHigh + NumHigh, x + Say, NameHigh + NumHigh);
            board.Bar(Press_, 0, Press_, High);
            board.Bar(x + Say, 0, x + Say, High);
            _again = new HoldCell("처음부터", "길게", () => UI.StartOver());
            board.Put(0, 0, Press_, Tail, new FishTail(false));
            board.Put(0, Tail, Press_, 164, Ui.Box("end__press", new Seal("end__seal", 8), new Down("", 27, "호수 보기"))).Press(() => UI.Close());
            board.Put(0, Tail + 164, Press_, 84, Ui.Box("end__press", new Down("", 27, "설정"))).Press(() => UI.Open(UI.Settings));
            board.Put(0, Tail + 248, Press_, 108, Ui.Box("end__press", new Down("", 27, "끝내기"))).Press(ui.Quit);
            board.Put(0, Tail + 356, Press_, High - Tail * 2 - 356, _again);
            board.Put(0, High - Tail, Press_, Tail, new FishTail(true));
            var frame = Ui.Box("end__frame").Rubbed(Rub.Line, 123);
            var page = Ui.Box("end", new Takbon(ui.Host.Art.rubbing, 16, 4, true), frame, board);
            page.pickingMode = PickingMode.Position;
            Add(page);
        }

        public override void OnOpen()
        {
            _again.Drop();
            var s = G.Stats;
            _say.Set("밤이 " + G.Perm.nights + "번 지나고 해가 떴다");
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
                _n[i].EnableInClassList("end__n--long", v[i].Length > 5);
            }
        }

        public override void Tick(float dt) => _again.Tick(dt);
    }
}
