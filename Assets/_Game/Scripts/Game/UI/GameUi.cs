using System;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>화면 전체를 짜고, 창을 여닫고, 사건을 알림으로 바꾼다.</summary>
    public sealed class GameUi : MonoBehaviour
    {
        public GameHost Host { get; private set; }
        public LakeInput Input => Host.Input;
        public VisualElement Root { get; private set; }

        public Tip Tip { get; private set; }
        public ToastList Toasts { get; private set; }
        public FloatLayer Floats { get; private set; }
        public StoryOverlay Story { get; private set; }
        public GuideLine Guide { get; private set; }
        public TitleScreen Title { get; private set; }
        public Hud Hud { get; private set; }
        public ShopPanel Shop { get; private set; }
        public BrushBar BrushBar { get; private set; }
        public StillScreen Still { get; private set; }
        public SkyScreen Sky { get; private set; }
        public FeatScreen Feats { get; private set; }
        public SettingScreen Settings { get; private set; }
        public OfflineCard Offline { get; private set; }
        public EndingCard Ending { get; private set; }

        PanelSettings _panel;
        SignIcon _noticeSign;
        VisualElement _noticeBox;
        SheetScreen _open, _back;
        bool _cinema;
        float _titleAlpha = 1, _hudAlpha;
        PickGate _hudGate, _shopGate, _titleGate;
        bool _toolsWas, _shopWas;
        Vector2 _tapAt;
        MarkLayer _marks;
        double _tapEcho;
        float _tapWait;
        int _seenVisitors, _seenSilence;

        Game G => Host.Game;
        public bool AnyScreen => _open != null;

        public void Init(GameHost host)
        {
            Host = host;
            _panel = Instantiate(host.Art.panel);
            var doc = gameObject.AddComponent<UIDocument>();
            doc.panelSettings = _panel;
            var top = doc.rootVisualElement;
            top.pickingMode = PickingMode.Ignore;
            top.style.flexGrow = 1;
            top.styleSheets.Add(host.Art.style);
            Root = Ui.Box("root");
            top.Add(Root);

            // 호수도 창과 같은 종이 위에 그려진 것으로 보이게 화면 전체에 한지 결을 얹는다
            var grain = Ui.Box("grain fill");
            grain.pickingMode = PickingMode.Ignore;
            Root.Add(grain);
            Tip = new Tip();
            Root.Add(_marks = new MarkLayer());
            Root.Add(Floats = new FloatLayer());
            Root.Add(Hud = new Hud(this));
            Guide = new GuideLine(this);
            Root.Add(Toasts = new ToastList());
            Root.Add(BrushBar = new BrushBar(this));
            Root.Add(Shop = new ShopPanel(this));
            Tip.Panel = Shop;
            // 손은 상점과 단추 위를 짚어야 하므로 그것들 뒤에 얹는다
            Root.Add(Guide);
            var stop = Ui.Icon(Sign.Close, "notice__btn", () => { UiSound.Click(); Host.Input.CancelStill(); });
            stop.Add(Ui.Text("Esc", "tool__key"));
            Root.Add(_noticeBox = Ui.Box("notice", _noticeSign = new SignIcon(Sign.Glow, 74), stop));
            Root.Add(Story = new StoryOverlay());
            Root.Add(Title = new TitleScreen(this));
            Root.Add(Still = new StillScreen(this));
            Root.Add(Sky = new SkyScreen(this));
            Root.Add(Feats = new FeatScreen(this));
            Root.Add(Settings = new SettingScreen(this));
            Root.Add(Offline = new OfflineCard(this));
            Root.Add(Ending = new EndingCard(this));
            Root.Add(Tip);
            _hudGate = new PickGate(Hud);
            _shopGate = new PickGate(Shop);
            _titleGate = new PickGate(Title);
            _noticeBox.Show(false);
            Title.Refresh(host);
            Hud.AddToClassList("hud--off");
            Shop.AddToClassList("shop--away");
            ApplyScale();
        }

        void OnDestroy()
        {
            if (_panel != null) Destroy(_panel);
        }

        // ─── 창 ───────────────────────────────────────────────────────

        public void Open(SheetScreen s)
        {
            if (_open == s) return;
            // 끝맺음에서 연 설정은 닫으면 끝맺음으로 돌아간다
            _back = _open == Ending ? Ending : null;
            if (_open != null) Hide(_open);
            Host.Input.EndBrush();
            _open = s;
            // 창을 연 그 누름이 막 열린 창의 바깥이나 단추에 이어지지 않게, 다음 프레임부터 받는다
            s.Gate.Set(false);
            s.Show(true);
            s.OnOpen();
            s.Later(() =>
            {
                s.Gate.Set(true);
                s.AddToClassList("screen--in");
            }, 16);
            Tip.Close();
            UiSound.Open();
        }

        public void Close()
        {
            if (_open == null) return;
            var s = _open;
            _open = null;
            Hide(s);
            if (_back != null) Open(_back);
            else UiSound.Close();
        }

        void Hide(SheetScreen s)
        {
            s.Gate.Set(false);
            s.OnClose();
            s.RemoveFromClassList("screen--in");
            s.Later(() => s.Show(false), 260);
            Tip.Close();
        }

        public void Toggle(SheetScreen s)
        {
            if (_open == s) { Dismiss(); return; }
            if (Host.Story.Busy || !Host.Started) return;
            if (_open != null && !_open.Dismissable) return;
            Open(s);
        }

        public void Dismiss()
        {
            if (_open != null && _open.Dismissable) Close();
        }

        /// <summary>이 화면 좌표를 UI가 가리고 있는가. 가리면 호수를 두드리지 않는다.</summary>
        public bool Blocks(Vector2 screen)
        {
            if (Root?.panel == null) return false;
            if (_open != null) return true;
            var p = RuntimePanelUtils.ScreenToPanel(Root.panel, new Vector2(screen.x, Screen.height - screen.y));
            return Root.panel.Pick(p) != null;
        }

        /// <summary>연출 동안 HUD와 상점을 치운다.</summary>
        public void Cinema(bool on)
        {
            _cinema = on;
            Tip.Close();
        }

        /// <summary>끝낸다. 저장은 GameHost가 꺼지면서 한다.</summary>
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void StartOver()
        {
            _back = null;
            Close();
            Host.Restart();
        }

        void ApplyScale()
        {
            float[] scale = { 0.88f, 1f, 1.14f, 1.3f };
            _panel.scale = scale[Mathf.Clamp(G.Data.settings.uiScale, 0, scale.Length - 1)];
        }

        public void ApplySettings()
        {
            ApplyScale();
            Host.ApplySettings();
        }

        public bool AnyStarAffordable()
        {
            if (!G.StarsUnlocked) return false;
            for (int i = 0; i < Content.Stars.Length; i++)
                if (G.StarUnlocked(i) && !G.StarMaxed(i) && G.StarCost(i) <= G.Perm.afterglow) return true;
            return false;
        }

        // ─── 사건 ─────────────────────────────────────────────────────

        public void OnReplaced()
        {
            Toasts.ClearAll();
            Floats.ClearAll();
            _marks.ClearAll();
            Tip.Close();
            ApplyScale();
            Title.Refresh(Host);
            Shop.Forget();
            Hud.Forget();
            Guide.Forget();
            _seenVisitors = _seenSilence = 0;
            _tapWait = 0;
            _tapEcho = 0;
        }

        public void OnNote(in NoteEvent n)
        {
            Hud.OnNote(n);
            if (n.Source == RippleKind.Tap || n.Source == RippleKind.Heavy) _tapEcho += G.P.TapPay;
        }

        void Pop(float x, float y, Sign? sign, string text, Color c, float size = 19, float life = 1.1f) =>
            Floats.Pop(new Vector3(x, 0.5f, y), sign, text, c, size, life);

        static VisualElement Pic(Sign s, Color c, bool barred = false) => ToastList.Pic(s, c, barred);
        static VisualElement Num_(string v) => ToastList.Num(v);
        static VisualElement To() => new SignIcon(Sign.Next, 16).Of(Ink.A(Palette.Paper, 0.6f));

        public void OnEvent(in GameEvent e)
        {
            Hud.OnEvent(e);
            Color gold = Palette.Gold, paper = Palette.Paper, glow = Palette.Tones[5];
            switch (e.Kind)
            {
                case GameEventKind.Tap:
                case GameEventKind.Heavy:
                    _tapAt = new Vector2(e.X, e.Y);
                    if (_tapWait <= 0) { _tapEcho = 0; _tapWait = 0.42f; }
                    break;
                case GameEventKind.ToneUnlocked:
                    if (e.Index > 0) Toasts.Push(Palette.Tones[e.Index], Pic(Sign.Shine, gold), ToastList.Pic(new LotusIcon(e.Index)));
                    break;
                case GameEventKind.PatternUnlocked:
                    if (e.Index > 2)
                    {
                        var icon = new PatternIcon();
                        icon.Set(Patterns.Build(Content.PatternList[e.Index].id, G.PatternContext()), true);
                        Toasts.Push(gold, Pic(Sign.Shine, gold), Pic(Sign.Brush, paper), ToastList.Pic(icon));
                    }
                    break;
                case GameEventKind.InstrumentUnlocked:
                    Toasts.Push(gold, Pic(Sign.Shine, gold), Pic(Signs.Of((InstrumentId)e.Index), paper));
                    break;
                case GameEventKind.KoanUnlocked:
                    Toasts.Push(glow, Pic(Sign.Shine, gold), Pic(Sign.Still, paper), Pic(Sign.Awake, glow));
                    break;
                case GameEventKind.Enlightened:
                    Toasts.Push(glow, Pic(Sign.Awake, glow), Pic(Boons.Of(Content.Koans[e.Index].Gain), paper), To(), Pic(Sign.Echo, gold), Num_("×1.6"));
                    break;
                case GameEventKind.Achievement:
                    Toasts.Push(gold, Pic(Sign.Feat, gold), Pic(Boons.Feat(e.Index), paper), Num_(Boons.Goal(e.Index)), To(), Pic(Sign.Echo, gold), Num_("+5%"));
                    break;
                case GameEventKind.SelfRinging:
                    Toasts.Push(Palette.Tones[3], Pic(Sign.Auto, Palette.Tones[3]), Pic(Sign.Echo, gold));
                    break;
                case GameEventKind.LotusBought:
                    if (e.Value > 0)
                        Toasts.Push(Palette.Tones[e.Index], ToastList.Pic(new LotusIcon(e.Index)), Num_(((int)e.Value).ToString()), To(), Pic(Sign.Echo, Palette.Tones[e.Index]), Num_(Num.Mult(2 + 0.15 * G.StarLevel(StarId.Bang))));
                    break;
                case GameEventKind.StreakRecord:
                    if (e.Value >= 2) Floats.Pop(new Vector3(e.X, 0.5f, e.Y), Sign.Harmony, ((int)e.Value).ToString(), gold, 28, 1.6f, "streak");
                    break;
                case GameEventKind.FeverStart:
                    Floats.Pop(new Vector3(0, 3.6f, 0), Sign.Pulse, Num.Mult(e.Value), gold, 52, 2.2f);
                    break;
                case GameEventKind.VisitorSpawned:
                    if (_seenVisitors++ < 2 && G.Stats.visitors < 4) Toasts.Push(paper, Pic(Sign.Guest, gold), Pic(Sign.Hand, paper));
                    break;
                case GameEventKind.VisitorCaught:
                    if (e.Index == (int)VisitorKind.Bounty) Pop(e.X, e.Y, Sign.Echo, "+" + Num.Format(e.Value), gold, 30, 1.9f);
                    else if (e.Index == (int)VisitorKind.Pulse) Pop(e.X, e.Y, Sign.Gauge, "+60%", Palette.Vermilion, 30, 1.9f);
                    else Pop(e.X, e.Y, Sign.Wind, "×2.5", Palette.Tones[3], 30, 1.9f);
                    break;
                case GameEventKind.BellRung:
                    if (!G.Perm.finished) Floats.Pop(new Vector3(0, 3.6f, 0), Sign.Glow, "+" + Num.Format(e.Value), glow, 32, 2.4f);
                    break;
                case GameEventKind.TargetSpawned:
                    // 얼음꽃은 겹물결에, 새싹은 상생에 여운꽃이 된다
                    Toasts.Push(e.Index == 0 ? Palette.Frost : Palette.Sprout, Pic(e.Index == 0 ? Sign.Winter : Sign.Spring, e.Index == 0 ? Palette.Frost : Palette.Sprout),
                        Pic(e.Index == 0 ? Sign.Overlap : Sign.Harmony, paper), Pic(Sign.Hand, paper), To(), Pic(Sign.Ghost, glow));
                    break;
                case GameEventKind.TargetDone:
                    // 막 핀 여운꽃과 겹치지 않게 그 위에 띄운다
                    Floats.Pop(new Vector3(e.X, 1.7f, e.Y), Sign.Ghost, "+1", glow, 32, 1.9f);
                    break;
                case GameEventKind.SilenceWave:
                    if (_seenSilence++ == 0 && G.Perm.act == 0) Toasts.Push(Palette.Wash, Pic(Sign.Stone, paper), To(), Pic(Sign.Flower, paper, true));
                    break;
            }
        }

        /// <summary>호수의 한 자리(반지름의 비)가 화면에서 놓이는 곳.</summary>
        Vector2 Lake(Vector2 at) => RuntimePanelUtils.CameraTransformWorldToPanel(Root.panel, new Vector3(at.x * G.LakeRadius, 0.1f, at.y * G.LakeRadius), Host.MainCamera);

        // ─── 매 프레임 ────────────────────────────────────────────────

        public void Tick(float dt)
        {
            bool started = Host.Started, finished = G.Perm.finished;
            bool brush = Host.Input.BrushOn, still = Host.Input.StillOn;
            bool hud = started && !_cinema && !finished && !(_open != null && _open.Covers);
            bool tools = hud && !brush && !still;
            Hud.EnableInClassList("hud--off", !tools || AnyScreen);
            // 흐려지는 동안에도 클릭을 가로채지 않는다. 다 흐려지면 그리지도 않는다.
            // 켜질 때는 한 프레임 늦게 받아, 타이틀을 누른 손이 막 나타난 단추까지 누르지 않게 한다.
            // 창이 막 열려 아직 손을 받지 않는 사이에 그 뒤의 단추가 눌리지도 않게 한다
            bool shopOn = hud && !still;
            if (_hudGate.Open && !tools) Tip.Close();
            _hudGate.Set(tools && _toolsWas && !AnyScreen);
            _shopGate.Set(shopOn && _shopWas && !AnyScreen);
            _toolsWas = tools;
            _shopWas = shopOn;
            _titleGate.Set(!started && !AnyScreen);
            _hudAlpha = Mathf.MoveTowards(_hudAlpha, tools ? 1 : 0, dt / 0.5f);
            Hud.visible = _hudAlpha > 0;
            Shop.EnableInClassList("shop--away", !hud || still);
            // 상점이 실제로 가리는 폭. 화면 비율과 글자 크기에 따라 달라진다
            float wide = Root.resolvedStyle.width, shop = Shop.resolvedStyle.width;
            Host.Cam.PanelShare = hud && !still && wide > 1 && shop > 1 ? Mathf.Min(0.4f, shop / wide) : 0;

            _titleAlpha = Mathf.MoveTowards(_titleAlpha, started ? 0 : 1, dt / 1.2f);
            Title.EnableInClassList("title--off", started);
            Title.Show(_titleAlpha > 0);
            if (_titleAlpha > 0) Title.Tick(dt, Lake(new Vector2(0, -0.42f)), !started && !AnyScreen);

            _noticeBox.Show(still);
            if (still)
            {
                // 여운이 남는 밤에는 꽃이, 아닌 밤에는 달만 뜬다
                bool bloom = G.AfterglowGain >= 1;
                _noticeSign.Sign = bloom ? Sign.Ghost : Sign.Night;
                _noticeSign.Tint = bloom ? Palette.Tones[5] : Palette.Paper;
            }

            BrushBar.Show(brush && !_cinema);
            Toasts.EnableInClassList("toasts--high", brush);
            // 아래 가운데 놓인 종 단추가 왼쪽까지 닿으면 알림을 그 위로 올린다
            Toasts.EnableInClassList("toasts--up", G.InFinale && (wide - shop) * 0.5f - 150 < 412);
            if (brush) BrushBar.Tick(dt);
            if (started && Hud.visible) Hud.Tick(dt);
            if (hud) Shop.Tick(dt);
            Guide.Tick(dt, G, !hud || brush || still || AnyScreen);
            if (still && !Input.StillHolding && !_cinema) Guide.Ask(Move.Hold, Lake(new Vector2(0.30f, -0.34f)));
            else if (brush && hud && !Input.Brush.Drawing && G.Pattern == PatternId.Scatter && G.Stats.strokesDrawn == 0)
                Guide.Ask(Move.Drag, Lake(Vector2.zero), Lake(new Vector2(0.62f, 0)) + new Vector2(0, Lake(new Vector2(0, -0.62f)).y - Lake(Vector2.zero).y));
            Guide.Animate(dt);
            Toasts.Tick(dt, !hud || AnyScreen);
            Story.Beside(wide > 1 ? wide * Host.Cam.PanelShare : 0);
            Story.Tick(dt);
            Floats.Tick(dt, Host.MainCamera);
            Floats.Show(hud);
            _marks.Show(hud && !still);
            if (hud && !still) _marks.Tick(dt, G, Host.MainCamera, wide * (1 - Host.Cam.PanelShare));
            _open?.Tick(dt);
            Tip.Tick(dt);

            if (_tapWait > 0)
            {
                _tapWait -= dt;
                // 저절로 도는 울림에 견주어 하찮아지면 숫자를 띄우지 않는다
                if (_tapWait <= 0 && _tapEcho > G.Run.rate * 0.12)
                    Pop(_tapAt.x, _tapAt.y, null, "+" + Num.Format(_tapEcho), Palette.Paper, 20, 1f);
            }
        }
    }
}
