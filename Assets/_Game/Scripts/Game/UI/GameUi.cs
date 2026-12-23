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
        Label _notice, _noticeSub;
        VisualElement _noticeBox;
        SheetScreen _open;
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
            Root.Add(Guide = new GuideLine());
            Root.Add(Toasts = new ToastList());
            Root.Add(BrushBar = new BrushBar(this));
            Root.Add(Shop = new ShopPanel(this));
            var under = new InkWash(Ink.A(Palette.Shade, 0.80f));
            under.AddToClassList("notice__wash");
            Root.Add(_noticeBox = Ui.Box("notice", under, _notice = Ui.Text("", "notice__text"), _noticeSub = Ui.Text("여운꽃은 밤이 바뀌어도 그 자리에서 함께 울린다. 길 가까이에 두면 상생을 이어 준다.", "notice__sub"),
                Ui.Button("그만두기 (Esc)", "minibtn notice__btn", () => { UiSound.Click(); Host.Input.CancelStill(); })));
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
            if (_open != null) Hide(_open);
            Host.Input.EndBrush();
            _open = s;
            // 창을 연 그 누름이 막 열린 창의 바깥이나 단추에 이어지지 않게, 다음 프레임부터 받는다
            s.Gate.Set(false);
            s.Show(true);
            s.OnOpen();
            s.schedule.Execute(() =>
            {
                if (_open != s) return;
                s.Gate.Set(true);
                s.AddToClassList("screen--in");
            }).StartingIn(16);
            Tip.Close();
            UiSound.Open();
        }

        public void Close()
        {
            if (_open == null) return;
            var s = _open;
            _open = null;
            Hide(s);
            UiSound.Close();
        }

        void Hide(SheetScreen s)
        {
            s.Gate.Set(false);
            s.OnClose();
            s.RemoveFromClassList("screen--in");
            s.schedule.Execute(() => { if (_open != s) s.Show(false); }).StartingIn(260);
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
            Tip.Close();
            ApplyScale();
            Title.Refresh(Host);
            _seenVisitors = _seenSilence = 0;
        }

        public void OnNote(in NoteEvent n)
        {
            Hud.OnNote(n);
            if (n.Source == RippleKind.Tap || n.Source == RippleKind.Heavy) _tapEcho += G.P.TapPay;
        }

        void Pop(float x, float y, string text, Color c, float size = 19, float life = 1.1f) =>
            Floats.Pop(new Vector3(x, 0.5f, y), text, c, size, life);

        public void OnEvent(in GameEvent e)
        {
            Hud.OnEvent(e);
            switch (e.Kind)
            {
                case GameEventKind.Tap:
                case GameEventKind.Heavy:
                    _tapAt = new Vector2(e.X, e.Y);
                    if (_tapWait <= 0) { _tapEcho = 0; _tapWait = 0.42f; }
                    break;
                case GameEventKind.ToneUnlocked:
                {
                    var t = Content.Tones[e.Index];
                    if (e.Index > 0) Toasts.Push("새 음, " + t.Name, t.Desc, Palette.Tones[e.Index], new LotusIcon(e.Index));
                    break;
                }
                case GameEventKind.PatternUnlocked:
                    if (e.Index > 2) Toasts.Push("새 도안, " + Content.PatternList[e.Index].name, Content.PatternList[e.Index].desc, Palette.Gold);
                    break;
                case GameEventKind.InstrumentUnlocked:
                    Toasts.Push(Content.Instruments[e.Index].Name + Ui.Josa(Content.Instruments[e.Index].Name, "이", "가") + " 깨어났다", Content.Instruments[e.Index].Passive, Palette.Gold);
                    break;
                case GameEventKind.KoanUnlocked:
                    Toasts.Push("화두가 열렸다", "고요에 들 때 다음 밤의 화두를 고를 수 있다.", Palette.Tones[5]);
                    break;
                case GameEventKind.Enlightened:
                    Toasts.Push("깨달음, " + Content.Koans[e.Index].Name, "모든 울림이 영구히 ×1.6이 된다.", Palette.Tones[5]);
                    break;
                case GameEventKind.Achievement:
                    Toasts.Push(Content.Achievements[e.Index].Name, Content.Achievements[e.Index].Desc + " · 모든 울림 +5%", Palette.Gold, new Glyph(GlyphKind.Feat, 26) { Tint = Palette.Gold });
                    break;
                case GameEventKind.SelfRinging:
                    Toasts.Push("호수가 스스로 운다", "손을 떼도 물결이 꼬리를 물고 돈다.", Palette.Tones[3]);
                    break;
                case GameEventKind.LotusBought:
                    if (e.Value > 0)
                        Toasts.Push(Content.Tones[e.Index].Name + " " + (int)e.Value + "송이", Content.Tones[e.Index].Name + "의 울림 " + Num.Mult(2 + 0.15 * G.StarLevel(StarId.Bang)), Palette.Tones[e.Index], new LotusIcon(e.Index));
                    break;
                case GameEventKind.StreakRecord:
                    if (e.Value >= 2) Floats.Pop(new Vector3(e.X, 0.5f, e.Y), "상생 " + (int)e.Value + "단", Palette.Gold, 24, 1.6f, "상생");
                    break;
                case GameEventKind.FeverStart:
                    Floats.Pop(new Vector3(0, 3.6f, 0), "맥놀이 " + Num.Mult(e.Value), Palette.Gold, 46, 2.2f);
                    break;
                case GameEventKind.VisitorSpawned:
                    if (_seenVisitors++ < 2 && G.Stats.visitors < 4)
                    {
                        string[] who = { "두루미가 지나간다", "불나비가 날아든다", "제비가 스친다" };
                        Toasts.Push(who[e.Index], "그 곁을 눌러 물결로 맞이한다.", Palette.Paper);
                    }
                    break;
                case GameEventKind.VisitorCaught:
                    if (e.Index == (int)VisitorKind.Bounty) Pop(e.X, e.Y, "+" + Num.Format(e.Value), Palette.Gold, 30, 1.9f);
                    else if (e.Index == (int)VisitorKind.Pulse) Pop(e.X, e.Y, "맥 +60%", Palette.Vermilion, 28, 1.9f);
                    else Pop(e.X, e.Y, "순풍 ×2.5", Palette.Tones[3], 28, 1.9f);
                    break;
                case GameEventKind.BellRung:
                    if (!G.Perm.finished) Floats.Pop(new Vector3(0, 3.6f, 0), "여운 +" + Num.Format(e.Value), Palette.Tones[5], 30, 2.4f);
                    break;
                case GameEventKind.TargetSpawned:
                    Toasts.Push(e.Index == 0 ? "얼음꽃이 피었다" : "새싹이 돋았다", e.Index == 0 ? "겹물결과 두드림에 녹아 오늘 밤의 여운꽃이 된다." : "상생과 두드림에 자라 오늘 밤의 여운꽃이 된다.", Palette.Tones[e.Index == 0 ? 2 : 3]);
                    break;
                case GameEventKind.TargetDone:
                    // 막 핀 여운꽃과 겹치지 않게 그 위에 띄운다
                    Floats.Pop(new Vector3(e.X, 1.7f, e.Y), e.Index == 0 ? "녹았다" : "피었다", Palette.Paper, 28, 1.9f);
                    break;
                case GameEventKind.SilenceWave:
                    if (_seenSilence++ == 0 && G.Perm.act == 0) Toasts.Push("침묵이 번진다", "침묵에 닿은 연꽃은 잠시 울지 못한다.", Palette.Wash);
                    break;
            }
        }

        // ─── 매 프레임 ────────────────────────────────────────────────

        public void Tick(float dt)
        {
            bool started = Host.Started, finished = G.Perm.finished;
            bool brush = Host.Input.BrushOn, still = Host.Input.StillOn;
            bool hud = started && !_cinema && !finished && !(_open != null && _open.Covers);
            bool tools = hud && !brush && !still;
            Hud.EnableInClassList("hud--off", !tools || AnyScreen);
            // 흐려지는 동안에도 클릭을 가로채지 않는다. 다 흐려지면 그리지도 않는다.
            // 켜질 때는 한 프레임 늦게 받아, 타이틀을 누른 손이 막 나타난 단추까지 누르지 않게 한다
            bool shopOn = hud && !still;
            if (_hudGate.Open && !tools) Tip.Close();
            _hudGate.Set(tools && _toolsWas);
            _shopGate.Set(shopOn && _shopWas);
            _toolsWas = tools;
            _shopWas = shopOn;
            _titleGate.Set(!started);
            _hudAlpha = Mathf.MoveTowards(_hudAlpha, tools ? 1 : 0, dt / 0.5f);
            Hud.visible = _hudAlpha > 0;
            Shop.EnableInClassList("shop--away", !hud || still);
            // 상점이 실제로 가리는 폭. 화면 비율과 글자 크기에 따라 달라진다
            float wide = Root.resolvedStyle.width, shop = Shop.resolvedStyle.width;
            Host.Cam.PanelShare = hud && !still && wide > 1 && shop > 1 ? Mathf.Min(0.4f, shop / wide) : 0;

            _titleAlpha = Mathf.MoveTowards(_titleAlpha, started ? 0 : 1, dt / 1.2f);
            Title.EnableInClassList("title--off", started);
            Title.Show(_titleAlpha > 0);
            if (!started) Title.Tick(dt);

            _noticeBox.Show(still);
            if (still)
            {
                bool bloom = G.AfterglowGain >= 1;
                _notice.Set(bloom ? "여운꽃이 필 자리를 길게 누른다" : "물을 길게 누르면 여운 없이 새 밤이 열린다");
                _noticeSub.Show(bloom);
            }

            BrushBar.Show(brush && !_cinema);
            Toasts.EnableInClassList("toasts--high", brush);
            // 아래 가운데 놓인 종 단추나 안내가 왼쪽까지 닿으면 알림을 그 위로 올린다
            float half = G.InFinale ? 190 : Guide.HalfWidth;
            Toasts.EnableInClassList("toasts--up", half > 0 && (wide - shop) * 0.5f - half < 412);
            if (brush) BrushBar.Tick(dt);
            if (started && Hud.visible) Hud.Tick(dt);
            if (hud) Shop.Tick(dt);
            Guide.Tick(dt, G, !hud || brush || still || AnyScreen);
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
                    Pop(_tapAt.x, _tapAt.y, "+" + Num.Format(_tapEcho), Palette.Paper, 20, 1f);
            }
        }
    }
}
