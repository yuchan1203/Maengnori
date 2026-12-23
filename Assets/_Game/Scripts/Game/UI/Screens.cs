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
        /// <summary>닫히며 흐려지는 동안 잠긴다. 「다음 계절로」를 두 번 눌러도 한 번만 듣는다.</summary>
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

        protected VisualElement Head(string title, string hanja, bool close = true)
        {
            var h = Ui.Box("sheet__head", Ui.Text(title, "sheet__title"), Ui.Text(hanja, "sheet__hanja"));
            if (close) h.Add(Ui.Text("닫기", "link").Press(() => UI.Close()));
            return h;
        }
    }

    // ─── 고요 ─────────────────────────────────────────────────────────

    /// <summary>밤을 끝내기 전에 얻는 것과 다음 밤의 화두를 보여 준다. 막을 마친 뒤에도 같은 창을 쓴다.</summary>
    public sealed class StillScreen : SheetScreen
    {
        readonly Label _gain, _unit, _note, _next, _vow, _title, _go;
        readonly VisualElement _koans, _koanBox, _goBtn, _close, _sheet;
        readonly VisualElement[] _cards = new VisualElement[Content.Koans.Length];
        readonly Label[] _marks = new Label[Content.Koans.Length];
        int _koan;
        Action<int> _actClear;

        public override bool Dismissable => _actClear == null;
        public int Koan => _koan;

        public StillScreen(GameUi ui) : base(ui)
        {
            _koans = Ui.Box("koans");
            for (int i = 0; i < _cards.Length; i++)
            {
                int k = i;
                var d = Content.Koans[i];
                _cards[i] = Ui.Box("koan", Ui.Text(d.Name, "koan__name"), Ui.Text(d.Line, "koan__line"), _marks[i] = Ui.Text("", "koan__mark"));
                if (d.Gain != "") _cards[i].Add(Ui.Text(d.Gain, "koan__gain"));
                if (d.Price != "") _cards[i].Add(Ui.Text(d.Price, "koan__price"));
                _cards[i].Press(() => { _koan = k; UiSound.Click(); Refresh(); });
                _koans.Add(_cards[i]);
            }
            var head = Ui.Box("sheet__head", _title = Ui.Text("고요", "sheet__title"), Ui.Text("靜", "sheet__hanja"));
            head.Add(_close = Ui.Text("닫기", "link").Press(() => UI.Close()));
            _koanBox = Ui.Box("", Ui.Text("다음 밤의 화두", "still__h"), Ui.Text("화두를 지키며 그동안 모은 여운의 7할이 남을 만큼 울리면 깨달음을 얻는다. 하나마다 모든 울림이 영구히 ×1.6이 된다.", "still__p"), _koans);
            _goBtn = Ui.Box("btn btn--gold", _go = Ui.Text("")).Press(Go);
            Add(_sheet = Sheet("still", head,
                Ui.Box("still__gain", _gain = Ui.Text("", "still__n"), _unit = Ui.Text("", "still__u")),
                _note = Ui.Text("", "still__p"), _next = Ui.Text("", "still__p"), _vow = Ui.Text("", "still__p"), _koanBox,
                Ui.Box("sheet__foot", _goBtn)));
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

        // 얼마 안 될 때는 하나 더 남길 문턱을, 넉넉할 때는 그동안 모은 것에 견준 크기를 알려 준다
        string NextLine()
        {
            double gain = G.AfterglowGain, total = G.Perm.afterglowTotal;
            if (gain < 20) return "여운이 하나 더 남으려면 오늘 밤 " + Num.Format(G.NextAfterglowAt()) + " 울림이 필요하다 (지금까지 " + Num.Format(G.Run.echoTotal) + ")";
            if (total < 1) return "";
            double ratio = gain / total;
            return "그동안 남긴 여운 " + Num.Format(total) + "의 " + (ratio < 10 ? Num.Percent(ratio) + "가" : Num.Format(ratio) + "배가") + " 더 남는다.";
        }

        void Refresh()
        {
            bool act = _actClear != null;
            _title.Set(act ? G.Act.Season + "을 보낸다" : "고요");
            _close.Show(!act);
            _gain.Set("+" + Num.Format(G.AfterglowGain));
            _unit.Set("여운");
            _note.Set(act
                ? "침묵석 넷이 모두 깨졌다. 연꽃과 기예, 악기는 물에 풀리고, 여운과 별자리는 다음 계절로 이어진다."
                : "연꽃과 기예, 악기는 물에 풀린다. 여운과 별자리, 깨진 침묵석은 남는다.\n여운은 지난 밤들의 최고 기록을 넘어선 만큼만 새로 남는다."
                  + (G.AfterglowGain >= 1 ? "\n여운이 남는 밤에는 여운꽃도 한 송이 핀다. 밤이 바뀌어도 그 자리에서 함께 울리고, 어느 음 다음에도 상생을 잇는다." : ""));
            string next = act ? "" : NextLine();
            _next.Set(next);
            _next.Show(next != "");
            bool vowed = G.Koan != KoanId.None && !G.Perm.enlightened[G.Run.koan];
            _vow.Show(vowed);
            if (vowed)
            {
                string koan = Content.Koans[G.Run.koan].Name, name = "화두 「" + koan + "」";
                _vow.Set(G.WillEnlighten ? "<color=#F2B84B>" + name + Ui.Josa(koan, "을", "를") + " 지켰다. 이 밤을 보내면 깨달음이 남는다.</color>"
                    : name + "의 깨달음은 " + Num.Format(G.EnlightenAt) + " 울림에 있다 (지금까지 " + Num.Format(G.Run.echoTotal) + ")");
            }
            _koanBox.Show(G.KoansUnlocked && !(act && G.Perm.act + 1 >= Content.FinaleAct));
            int open = 0;
            for (int i = 0; i < _cards.Length; i++)
            {
                bool on = G.KoanUnlocked(i);
                if (on) open++;
                _cards[i].Show(on);
                _cards[i].EnableInClassList("koan--on", i == _koan);
                _marks[i].Set(i > 0 && G.Perm.enlightened[i] ? "깨달음" : "");
            }
            _koans.EnableInClassList("koans--two", open == 2 || open == 4);
            _sheet.EnableInClassList("still--wide", open > 6);
            _goBtn.EnableInClassList("btn--gold", act || G.AfterglowGain >= 1);
            _go.Set(act ? "다음 계절로" : G.AfterglowGain >= 1 ? "여운꽃이 필 자리를 고른다" : "여운 없이 새 밤을 연다");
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
        readonly Label _glow, _lit, _name, _hanja, _desc, _now, _next, _cost, _state;
        readonly VisualElement _buy;
        int _pick = -1;
        public override bool Covers => true;

        public SkyScreen(GameUi ui) : base(ui, "sky")
        {
            Add(_map = new StarMap(ui.Host));
            _map.Hovered = i => { if (i >= 0) { _pick = i; Refresh(); } };
            _map.Clicked = Buy;
            var side = Ui.Box("sky__side",
                Ui.Box("sheet__head", Ui.Text("천문도", "sheet__title"), Ui.Text("天象列次分野之圖", "sheet__hanja sky__small"), Ui.Text("닫기", "link").Press(() => UI.Close())),
                Ui.Box("sky__sum", Ui.Text("여운", "soft"), _lit = Ui.Text("", "soft")), _glow = Ui.Text("", "sky__glow"),
                Ui.Box("sky__card", new BrushFrame(Ink.A(Palette.Tones[5], 0.42f)),
                    Ui.Box("row", _name = Ui.Text("", "sky__name"), _hanja = Ui.Text("", "item__hanja")),
                    _desc = Ui.Text("", "sky__desc"), _now = Ui.Text("", "sky__line"), _next = Ui.Text("", "sky__line"),
                    _cost = Ui.Text("", "sky__cost"), _state = Ui.Text("", "sky__line soft")),
                _buy = Ui.Button("별자리를 켠다", "btn--gold sky__buy", () => Buy(_pick), () => _pick >= 0 && CanBuy(_pick)),
                Ui.Text("별을 누르거나 위의 단추로 켠다.", "still__p"),
                Ui.Box("sky__key", StarMap.Key(0, "켠 별"), StarMap.Key(1, "지금 켤 수 있는 별"), StarMap.Key(2, "여운이 모자란 별"), StarMap.Key(3, "이웃한 별이나 계절을 기다리는 별")));
            // 설명 쪽지를 눌렀다고 천문도가 닫히지 않게 한다
            side.pickingMode = PickingMode.Position;
            Add(side);
        }

        bool CanBuy(int i) => G.StarUnlocked(i) && !G.StarMaxed(i) && G.StarCost(i) <= G.Perm.afterglow;

        void Buy(int i)
        {
            if (i < 0) return;
            _pick = i;
            if (G.BuyStar(i)) _map.Flash(i);
            else UiSound.Deny();
            Refresh();
        }

        public override void OnOpen()
        {
            if (_pick < 0 || G.StarMaxed(_pick))
            {
                _pick = 0;
                double best = double.MaxValue;
                for (int i = 0; i < Content.Stars.Length; i++)
                    if (G.StarUnlocked(i) && !G.StarMaxed(i) && G.StarCost(i) < best) { best = G.StarCost(i); _pick = i; }
            }
            Refresh();
        }

        void Refresh()
        {
            _glow.Set(Num.Format(G.Perm.afterglow));
            _lit.Set("켠 별자리 " + Content.LitStars(G) + " / " + Content.Stars.Length);
            _map.Chosen = _pick;
            if (_pick < 0) return;
            var d = Content.Stars[_pick];
            int l = G.Perm.stars[_pick];
            bool open = G.StarUnlocked(_pick), max = G.StarMaxed(_pick);
            _name.Set(d.Name);
            _hanja.Set(d.Hanja);
            _desc.Set(d.Desc);
            _now.Set(l > 0 ? "지금  " + d.Effect(l) : "아직 켜지 않은 별");
            _next.Set(max ? "" : "다음  <color=#F2B84B>" + d.Effect(l + 1) + "</color>");
            _cost.Set(max ? "다 켰다" : "여운 " + Num.Format(G.StarCost(_pick)));
            _cost.style.color = max ? Palette.Gold : CanBuy(_pick) ? Palette.Gold : Ink.A(Palette.Paper, 0.5f);
            string why = d.Max > 1 ? l + " / " + d.Max + "단" : "";
            if (!G.QuarterUnlocked(d.Quarter)) why = Content.QuarterNames[(int)d.Quarter] + Ui.Josa(Content.QuarterNames[(int)d.Quarter], "은 ", "는 ") + Content.Acts[Content.QuarterAct[(int)d.Quarter]].Season + "에 열린다";
            else if (!open) why = Content.Stars[d.Requires].Name + Ui.Josa(Content.Stars[d.Requires].Name, "을", "를") + " 먼저 켠다";
            _state.Set(why);
            _buy.EnableInClassList("btn--off", !CanBuy(_pick));
        }

        float _t;
        public override void Tick(float dt)
        {
            _map.Tick(dt);
            _t -= dt;
            if (_t > 0) return;
            _t = 0.25f;
            Refresh();
        }
    }

    // ─── 업적 ─────────────────────────────────────────────────────────

    public sealed class FeatScreen : SheetScreen
    {
        readonly List<(VisualElement e, Label name, Label desc)> _cells = new List<(VisualElement, Label, Label)>();
        readonly Label _sum, _stats;

        public FeatScreen(GameUi ui) : base(ui)
        {
            var grid = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            grid.AddToClassList("feats__scroll");
            grid.mouseWheelScrollSize = 420;
            foreach (var _ in Content.Achievements)
            {
                var n = Ui.Text("", "feat__name");
                var d = Ui.Text("", "feat__desc");
                var c = Ui.Box("feat", n, d);
                grid.Add(c);
                _cells.Add((c, n, d));
            }
            Add(Sheet("feats", Head("업적", "業績"), Ui.Box("feats__top", _sum = Ui.Text("", "gold"), _stats = Ui.Text("", "soft")), grid));
        }

        public override void OnOpen()
        {
            int got = 0;
            for (int i = 0; i < _cells.Count; i++)
            {
                var d = Content.Achievements[i];
                bool on = G.Perm.achievements[i];
                if (on) got++;
                _cells[i].e.EnableInClassList("feat--on", on);
                _cells[i].name.Set(d.Name);
                _cells[i].desc.Set(d.Desc);
            }
            var s = G.Stats;
            _sum.Set(got + " / " + _cells.Count + "  ·  모든 울림 +" + got * 5 + "%");
            _stats.Set("흐른 시간 " + Num.Time(s.playSeconds) + "   울린 연꽃 " + Num.Format(s.resonances) + " 번   가장 긴 연쇄 " + Num.Format(s.bestChain) + "송이   보낸 밤 " + G.Perm.nights);
        }
    }

    // ─── 설정 ─────────────────────────────────────────────────────────

    public sealed class SettingScreen : SheetScreen
    {
        readonly List<Action> _refresh = new List<Action>();
        readonly VisualElement _reset, _resetFill, _toTitle;
        readonly Label _resetText;
        float _hold;
        bool _holding;

        SettingState S => G.Data.settings;

        public SettingScreen(GameUi ui) : base(ui)
        {
            var sheet = Sheet("set", Head("설정", "設定"));
            sheet.Add(Slide("전체 소리", () => S.master, v => S.master = v));
            sheet.Add(Slide("바탕 음악", () => S.music, v => S.music = v));
            sheet.Add(Slide("연꽃과 효과음", () => S.sfx, v => S.sfx = v));
            sheet.Add(Slide("물과 바람", () => S.ambient, v => S.ambient = v));
            sheet.Add(Ui.Box("set__line"));
            sheet.Add(Choice("화면 효과", new[] { "적게", "보통", "많이" }, () => S.effects, v => S.effects = v));
            sheet.Add(Choice("글자 크기", new[] { "작게", "보통", "크게", "아주 크게" }, () => S.uiScale, v => S.uiScale = v));
            sheet.Add(Choice("화면", new[] { "창", "전체 화면" }, () => S.fullscreen ? 1 : 0, v => S.fullscreen = v == 1));
            sheet.Add(Choice("수직 동기화", new[] { "끔", "켬" }, () => S.vsync ? 1 : 0, v => S.vsync = v == 1));
            sheet.Add(Choice("움직임 줄이기", new[] { "끔", "켬" }, () => S.reduceMotion ? 1 : 0, v => S.reduceMotion = v == 1));
            sheet.Add(Choice("큰 수 적기", new[] { "만 억 조", "1.23e45" }, () => S.scientific ? 1 : 0, v => S.scientific = v == 1));
            sheet.Add(Ui.Box("set__line"));
            _resetFill = Ui.Box("btn__fill");
            _reset = Ui.Box("btn btn--red minibtn", _resetFill, _resetText = Ui.Text("처음부터 다시 (길게 누르기)"));
            _reset.pickingMode = PickingMode.Position;
            _reset.RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) return; _holding = true; _reset.CapturePointer(e.pointerId); e.StopPropagation(); });
            _reset.RegisterCallback<PointerUpEvent>(e => { _holding = false; _reset.ReleasePointer(e.pointerId); });
            _reset.RegisterCallback<PointerCaptureOutEvent>(e => _holding = false);
            _toTitle = Ui.Button("저장하고 끝내기", "minibtn", ui.Quit);
            sheet.Add(Ui.Box("sheet__foot", _reset, Ui.Box("grow"), _toTitle));
            Add(sheet);
        }

        VisualElement Slide(string name, Func<float> get, Action<float> set)
        {
            var v = Ui.Text("", "set__v");
            var s = new InkSlider(get(), x => { set(x); v.Set(Num.Percent(x)); });
            _refresh.Add(() => { s.Set(get()); v.Set(Num.Percent(get())); });
            return Ui.Box("set__row", Ui.Text(name, "set__k"), s, v);
        }

        VisualElement Choice(string name, string[] options, Func<int> get, Action<int> set)
        {
            var seg = Ui.Box("seg");
            var cells = new VisualElement[options.Length];
            void Mark() { for (int i = 0; i < cells.Length; i++) cells[i].EnableInClassList("seg__b--on", i == get()); }
            for (int i = 0; i < options.Length; i++)
            {
                int k = i;
                cells[i] = Ui.Text(options[i], "seg__b set__b").Press(() =>
                {
                    set(k);
                    UiSound.Click();
                    Mark();
                    UI.ApplySettings();
                });
                seg.Add(cells[i]);
            }
            _refresh.Add(Mark);
            return Ui.Box("set__row", Ui.Text(name, "set__k"), Ui.Box("grow"), seg);
        }

        public override void OnOpen()
        {
            _hold = 0;
#if !UNITY_EDITOR
            // Alt+Enter로 바꾼 상태를 그대로 보여 준다
            S.fullscreen = Screen.fullScreen;
#endif
            foreach (var f in _refresh) f();
            _reset.Show(Host.HadSave || Host.Started);
        }

        public override void OnClose()
        {
            _holding = false;
            Host.SaveSettings();
        }

        public override void Tick(float dt)
        {
            _hold = _holding ? _hold + dt / 2.2f : Mathf.Max(0, _hold - dt * 2);
            _resetFill.style.width = Length.Percent(Mathf.Clamp01(_hold) * 100);
            _resetText.Set(_hold > 0.02f ? "계속 누르면 모든 밤이 지워진다" : "처음부터 다시 (길게 누르기)");
            if (_hold < 1) return;
            _hold = 0;
            _holding = false;
            UI.StartOver();
        }
    }

    // ─── 돌아온 사람에게 ──────────────────────────────────────────────

    public sealed class OfflineCard : SheetScreen
    {
        readonly Label _line, _gain;

        public OfflineCard(GameUi ui) : base(ui)
        {
            Add(Sheet("small", Ui.Text("호수는 쉬지 않았다", "sheet__title"), _line = Ui.Text("", "still__p"), _gain = Ui.Text("", "still__n"),
                Ui.Box("sheet__foot", Ui.Button("이어서 울린다", "btn--gold", () => UI.Close()))));
        }

        public void Fill(double gain, double seconds)
        {
            _line.Set("자리를 비운 " + Num.Time(seconds) + (seconds <= G.OfflineCap ? " 동안에도 물결이 돌았다." : " 가운데 " + Num.Time(G.OfflineCap) + " 동안 물결이 돌았다."));
            _gain.Set("울림 +" + Num.Format(gain));
        }
    }

    // ─── 끝 ───────────────────────────────────────────────────────────

    public sealed class EndingCard : SheetScreen
    {
        readonly VisualElement _rows, _card, _again;
        bool _confirm;
        public override bool Dismissable => false;

        public EndingCard(GameUi ui) : base(ui, "ending")
        {
            _rows = Ui.Box("credits__rows");
            _again = Ui.Button("처음부터 다시", "minibtn", Again);
            _card = Ui.Box("credits", new BrushFrame(Ink.A(Palette.DayInk, 0.62f)),
                Ui.Text("맥놀이", "credits__name"), Ui.Text("가라앉은 종", "credits__sub"), _rows,
                Ui.Text("한 번에 한 사람씩, 서른세 번.\n마지막은 종지기의 이름이었다.", "credits__line"),
                Ui.Text("글꼴 고운바탕 · 동해독도 · IBM Plex Sans KR · Noto Serif KR (SIL OFL 1.1)\n만든 엔진 Unity", "credits__small"),
                Ui.Box("sheet__foot", _again, Ui.Box("grow"),
                    Ui.Button("설정", "minibtn", () => UI.Open(UI.Settings)),
                    Ui.Button("끝내기", "minibtn", ui.Quit),
                    Ui.Button("해돋이를 본다", "btn--gold minibtn", () => UI.Close())));
            _card.pickingMode = PickingMode.Position;
            Add(_card);
        }

        void Again()
        {
            if (!_confirm)
            {
                _confirm = true;
                ((Label)_again[0]).text = "모든 밤을 지우고 다시 시작한다";
                return;
            }
            UI.StartOver();
        }

        void Row(string k, string v) => _rows.Add(Ui.Box("tip__r", Ui.Text(k, "tip__k"), Ui.Text(v, "tip__v")));

        public override void OnOpen()
        {
            _confirm = false;
            ((Label)_again[0]).text = "처음부터 다시";
            _rows.Clear();
            var s = G.Stats;
            Row("밤을 지새운 시간", Num.Time(s.playSeconds));
            Row("보낸 밤", G.Perm.nights + "");
            Row("울린 연꽃", Num.Format(s.resonances) + " 번");
            Row("가장 긴 연쇄", Num.Format(s.bestChain) + "송이");
            Row("가장 길게 이은 상생", s.bestStreak + "단");
            Row("남긴 여운꽃", G.Perm.ghosts.Count + "송이");
            int got = 0;
            foreach (bool b in G.Perm.achievements) if (b) got++;
            Row("업적", got + " / " + Content.Achievements.Length);
        }
    }
}
