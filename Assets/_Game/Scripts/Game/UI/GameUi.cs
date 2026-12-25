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
        public ScoreSheet Sheet { get; private set; }
        /// <summary>상점 자리에 악보를 펴 두었다.</summary>
        public bool ScoreOn { get; private set; }
        public BrushBar BrushBar { get; private set; }
        public StillScreen Still { get; private set; }
        public SkyScreen Sky { get; private set; }
        public FeatScreen Feats { get; private set; }
        public SettingScreen Settings { get; private set; }
        public OfflineCard Offline { get; private set; }
        public EndingCard Ending { get; private set; }
        public PrintScreen Print { get; private set; }

        PanelSettings _panel;
        Label _noticeText;
        VisualElement _noticeBox, _noticeFill;
        SheetScreen _open, _back;
        bool _cinema;
        float _titleAlpha = 1, _hudAlpha;
        PickGate _hudGate, _shopGate, _sheetGate, _titleGate;
        bool _toolsWas, _shopWas, _sheetWas, _told;
        float _sheetGone;
        PhraseStrip _phrase;
        LostStrip _lost;
        Vector2 _tapAt;
        MarkLayer _marks;
        // 두드려 번 울림을 세기 시작한 값과, 지난 프레임까지의 값
        double _tapFrom, _tapSeen;
        float _tapWait;
        int _seenSilence;

        Game G => Host.Game;
        public bool AnyScreen => _open != null;

        public void Init(GameHost host)
        {
            Host = host;
            _panel = Instantiate(host.Art.panel);
            Rub.Init(host.Art.rub);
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
            Tip = new Tip(host.Art.rubbing);
            Root.Add(_marks = new MarkLayer());
            Root.Add(_phrase = new PhraseStrip());
            Root.Add(_lost = new LostStrip());
            Root.Add(Floats = new FloatLayer());
            Root.Add(Hud = new Hud(this));
            Guide = new GuideLine(this);
            Root.Add(Toasts = new ToastList());
            Root.Add(BrushBar = new BrushBar(this));
            Root.Add(Shop = new ShopPanel(this));
            Root.Add(Sheet = new ScoreSheet(this));
            Tip.Panel = Shop;
            // 손은 상점과 단추 위를 짚어야 하므로 그것들 뒤에 얹는다
            Root.Add(Guide);
            // 자리를 고르는 동안에는 글 한 줄과, 창과 같은 자리의 닫기만 남는다
            var stop = KeyCell.Table(132, 1);
            stop.AddToClassList("tools");
            KeyCell.Put(stop, "Esc", "닫기", out _).Press(() => { UiSound.Click(); Host.Input.CancelStill(); });
            Root.Add(_noticeBox = Ui.Box("fill", Ui.Box("notice", new InkWash(Ink.A(Palette.Shade, 0.86f)), Ui.Box("notice__say", _noticeText = Ui.Text(""), _noticeFill = Ui.Box("notice__fill")).Rubbed(Rub.Small, 131)), stop));
            Root.Add(Story = new StoryOverlay(this));
            Root.Add(Title = new TitleScreen(this));
            Root.Add(Still = new StillScreen(this));
            Root.Add(Sky = new SkyScreen(this));
            Root.Add(Feats = new FeatScreen(this));
            Root.Add(Settings = new SettingScreen(this));
            Root.Add(Offline = new OfflineCard(this));
            Root.Add(Ending = new EndingCard(this));
            Root.Add(Print = new PrintScreen(this));
            Root.Add(Tip);
            _hudGate = new PickGate(Hud);
            _shopGate = new PickGate(Shop);
            _sheetGate = new PickGate(Sheet);
            _sheetGate.Set(false);
            _titleGate = new PickGate(Title);
            _noticeBox.Show(false);
            Title.Refresh(host);
            Hud.AddToClassList("hud--off");
            Shop.AddToClassList("shop--away");
            Sheet.AddToClassList("shop--away");
            Sheet.Show(false);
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
            s.Later(() => { s.Show(false); s.Gone(); }, 260);
            Tip.Close();
        }

        public bool Showing(SheetScreen s) => _open == s;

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

        /// <summary>상점과 악보를 바꿔 편다.</summary>
        public void ToggleScore()
        {
            // 붓을 든 채로도 가락을 고칠 수 있다. 창이나 이야기에 가린 동안에는 뒤에서 몰래 바뀌지 않게 한다
            if (!Host.Input.OnLake && Host.Input.Mode != InputMode.Brush || !ScoreOn && !G.ScoreUnlocked) return;
            ScoreOn = !ScoreOn;
            Tip.Close();
            Tip.Panel = ScoreOn ? Sheet : Shop;
            UiSound.Play?.Invoke(ScoreOn ? "scroll" : "roll");
        }

        /// <summary>한 계절을 나면 호수를 탁본으로 뜰 수 있다. 웹에는 그림을 남길 폴더가 없다.</summary>
        public bool CanPrint => !Web.On && (G.Perm.act > 0 || G.Perm.finished);

        public void TogglePrint()
        {
            if (_open == Print) { Dismiss(); return; }
            if (!CanPrint || !Host.Input.OnLake) return;
            Print.Take();
            Open(Print);
            UiSound.Play?.Invoke("peel");
        }

        /// <summary>연출 동안 HUD와 상점을 치운다.</summary>
        public void Cinema(bool on)
        {
            _cinema = on;
            Tip.Close();
        }

        /// <summary>끝낸다. 저장은 GameHost가 꺼지면서 한다. 웹에는 닫을 창이 없어 이 칸을 놓지 않는다.</summary>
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
            Sheet.Forget();
            ScoreOn = _told = false;
            Tip.Panel = Shop;
            Hud.Forget();
            Guide.Forget();
            Feats.Forget();
            _seenSilence = 0;
            _tapWait = 0;
            _tapFrom = _tapSeen = 0;
        }

        public void OnNote(in NoteEvent n) => Hud.OnNote(n);

        /// <summary>손님과 두드린 자리 위로 글을 띄운다.</summary>
        void Pop(float x, float y, string text, float size = 30, float life = 1.9f) => Floats.Pop(new Vector3(x, 0.5f, y), text, size, life);

        /// <summary>종이 부르는 이가 찾아왔다. 제야에 그 이름과 함께 새겨질 그림을 앞에 놓는다.</summary>
        void Came(int line) => Toasts.Push(Words.Came(G, line), new KeepsakeMark(line));

        void Pop(string text, float size, float life) => Floats.Pop(new Vector3(0, 3.6f, 0), text, size, life);

        public void OnEvent(in GameEvent e)
        {
            Hud.OnEvent(e);
            switch (e.Kind)
            {
                case GameEventKind.Tap:
                case GameEventKind.Heavy:
                    _tapAt = new Vector2(e.X, e.Y);
                    // 이 두드림에 바로 울린 꽃의 몫은 벌써 더해져 있다. 지난 프레임의 값부터 센다
                    if (_tapWait <= 0) { _tapFrom = _tapSeen; _tapWait = 0.42f; }
                    break;
                case GameEventKind.ToneUnlocked:
                    if (e.Index > 0) Toasts.Push(Words.Tone(e.Index), new Rosette(e.Index));
                    break;
                case GameEventKind.PatternUnlocked:
                    if (e.Index > 2)
                    {
                        var icon = new PatternIcon();
                        icon.Set(Patterns.Build(Content.PatternList[e.Index].id, G.PatternContext()), false);
                        Toasts.Push(Words.NewPath, icon);
                    }
                    break;
                case GameEventKind.InstrumentUnlocked:
                    Toasts.Push(Words.Band(e.Index));
                    break;
                case GameEventKind.KoanUnlocked:
                    Toasts.Push(Words.NewKoan);
                    break;
                case GameEventKind.Enlightened:
                    Toasts.Push(Words.Awake(e.Index));
                    break;
                case GameEventKind.Achievement:
                    Toasts.Push(Words.Feat(e.Index));
                    Feats.Got(e.Index);
                    break;
                case GameEventKind.SelfRinging:
                    Toasts.Push(Words.Alone);
                    break;
                case GameEventKind.LotusBought:
                    if (e.Value > 0) Toasts.Push(Words.Milestone(G, e.Index, (int)e.Value), new Rosette(e.Index));
                    break;
                case GameEventKind.StreakRecord:
                    if (e.Value >= 2) Floats.Pop(new Vector3(e.X, 0.5f, e.Y), Words.Streak + " " + (int)e.Value, 30, 1.6f, "streak");
                    break;
                case GameEventKind.FeverStart:
                    Pop(Boons.Fever + " " + Num.Mult(e.Value), 54, 2.2f);
                    break;
                case GameEventKind.VisitorCaught:
                    if (e.Index == (int)VisitorKind.Bounty) Pop(e.X, e.Y, Words.Echo + " +" + Num.Format(e.Value));
                    else if (e.Index == (int)VisitorKind.Pulse) Pop(e.X, e.Y, Words.Pulse + " +60%");
                    else Pop(e.X, e.Y, Words.Wind + " ×2.5");
                    break;
                case GameEventKind.BellRung:
                    if (!G.Perm.finished) Pop(Words.Afterglow + " +" + Num.Format(e.Value), 34, 2.4f);
                    break;
                case GameEventKind.BoatCame: Came(Content.Singer); break;
                case GameEventKind.GuestCame: Came(Content.Guests[e.Index].Line); break;
                case GameEventKind.GuestHelped:
                {
                    if (e.Value > 0) Floats.Pop(new Vector3(e.X, 2.4f * G.BoatScale, e.Y), Words.Echo + " +" + Num.Format(e.Value), 32, 2.4f);
                    if (e.Index < 0) break;
                    int line = Content.Guests[e.Index].Line;
                    Toasts.Push(Words.Became(G, line, true), new KeepsakeMark(line));
                    break;
                }
                case GameEventKind.PhraseFound:
                    if (e.Value > 0) Floats.Pop(new Vector3(e.X, 2.4f * G.BoatScale, e.Y), Words.Echo + " +" + Num.Format(e.Value), 32, 2.4f);
                    if (e.Index < 0) break;
                    Toasts.Push(Words.Phrase(G));
                    if (G.SongWhole) Toasts.Push(Words.Became(G, Content.Singer, false), new KeepsakeMark(Content.Singer));
                    break;
                case GameEventKind.TargetSpawned:
                    Toasts.Push(Words.Target(e.Index));
                    break;
                case GameEventKind.TargetDone:
                    // 막 핀 여운꽃과 겹치지 않게 그 위에 띄운다
                    Floats.Pop(new Vector3(e.X, 1.7f, e.Y), Words.GhostFlower + " +1", 32, 1.9f);
                    break;
                case GameEventKind.SilenceWave:
                    if (_seenSilence++ == 0 && G.Perm.act == 0) Toasts.Push(Words.Silence);
                    break;
            }
        }

        /// <summary>호수의 한 자리(반지름의 비)가 화면에서 놓이는 곳.</summary>
        Vector2 Lake(Vector2 at) => RuntimePanelUtils.CameraTransformWorldToPanel(Root.panel, new Vector3(at.x * G.LakeRadius, 0.1f, at.y * G.LakeRadius), Host.MainCamera);

        // ─── 매 프레임 ────────────────────────────────────────────────

        void LateUpdate() => Rub.Tick();

        public void Tick(float dt)
        {
            bool started = Host.Started, finished = G.Perm.finished;
            bool brush = Host.Input.BrushOn, still = Host.Input.StillOn;
            // 끝을 본 뒤에는 셈과 상점이 물러나고 도구 몇 가지만 남는다
            bool lake = started && !_cinema && !(_open != null && _open.Covers), hud = lake && !finished;
            bool tools = lake && !brush && !still;
            Hud.EnableInClassList("hud--off", !tools || AnyScreen);
            // 흐려지는 동안에도 클릭을 가로채지 않는다. 다 흐려지면 그리지도 않는다.
            // 켜질 때는 한 프레임 늦게 받아, 타이틀을 누른 손이 막 나타난 단추까지 누르지 않게 한다.
            // 창이 막 열려 아직 손을 받지 않는 사이에 그 뒤의 단추가 눌리지도 않게 한다
            bool shopOn = hud && !still, sheetOn = lake && !still && ScoreOn && !AnyScreen;
            if (_hudGate.Open && !tools) Tip.Close();
            _hudGate.Set(tools && _toolsWas && !AnyScreen);
            _shopGate.Set(shopOn && _shopWas && !AnyScreen && !ScoreOn);
            _sheetGate.Set(sheetOn && _sheetWas);
            _toolsWas = tools;
            _shopWas = shopOn && !ScoreOn;
            _sheetWas = sheetOn;
            _titleGate.Set(!started && !AnyScreen);
            _hudAlpha = Mathf.MoveTowards(_hudAlpha, tools ? 1 : 0, dt / 0.5f);
            Hud.visible = _hudAlpha > 0;
            Shop.EnableInClassList("shop--away", !shopOn || ScoreOn || AnyScreen);
            // 다 물러난 악보는 그리지 않는다. 다시 펼 때는 한 프레임 놓아둔 뒤에 밀어 넣어야 미끄러져 들어온다
            if (sheetOn)
            {
                if (Sheet.Shown()) Sheet.RemoveFromClassList("shop--away");
                else Sheet.Show(true);
                _sheetGone = 0.6f;
            }
            else
            {
                Sheet.AddToClassList("shop--away");
                if (_sheetGone > 0 && (_sheetGone -= dt) <= 0) Sheet.Show(false);
            }
            // 상점이 실제로 가리는 폭. 화면 비율과 글자 크기에 따라 달라진다
            float wide = Root.resolvedStyle.width, shop = Shop.resolvedStyle.width, side = (hud || sheetOn) && !still && wide > 1 && shop > 1 ? shop : 0;
            Host.Cam.PanelShare = side > 0 ? Mathf.Min(0.4f, side / wide) : 0;
            Host.Cam.PageShare = _open == Ending && wide > 1 ? Mathf.Min(0.5f, EndingCard.Covered / wide) : 0;

            _titleAlpha = Mathf.MoveTowards(_titleAlpha, started ? 0 : 1, dt / 1.2f);
            Title.EnableInClassList("title--off", started);
            Title.Show(_titleAlpha > 0);
            if (_titleAlpha > 0) Title.Tick(dt, Lake(new Vector2(0, -0.42f)), !started && !AnyScreen);

            _noticeBox.Show(still);
            if (still)
            {
                // 여운이 남지 않는 밤에는 꽃이 피지 않는다
                _noticeText.Set(G.AfterglowGain >= 1 ? Words.GhostFlower + " 필 자리를 길게 누른다" : "호수를 길게 누른다");
                _noticeFill.style.width = Length.Percent(Mathf.Clamp01(Input.StillHold) * 100);
            }

            BrushBar.Show(brush && !_cinema);
            Toasts.EnableInClassList("toasts--high", brush || Guide.AtCorner);
            // 아래 가운데 놓인 종 단추가 왼쪽까지 닿으면 알림을 그 위로 올린다
            Toasts.EnableInClassList("toasts--up", G.InFinale && (wide - shop) * 0.5f - 200 < 450);
            if (brush) BrushBar.Tick(dt);
            if (started && Hud.visible) Hud.Tick(dt);
            if (hud && !ScoreOn) Shop.Tick(dt);
            if (sheetOn) Sheet.Tick(dt);
            // 이미 그 돌을 지난 저장에서도 악보가 생긴 것을 알린다
            if (tools && !_told && G.ScoreUnlocked)
            {
                _told = true;
                if ((G.Perm.guide & (1 << GuideLine.Compose)) == 0) Toasts.Push(Words.NewTune);
            }
            Guide.Tick(dt, G, !hud || brush || still || AnyScreen);
            if (still && !Input.StillHolding && !_cinema) Guide.Ask(Move.Hold, Lake(new Vector2(0.30f, -0.34f)));
            else if (brush && lake && !Input.Brush.Drawing && G.Pattern == PatternId.Scatter && G.Stats.strokesDrawn == 0)
                Guide.Ask(Move.Drag, Lake(Vector2.zero), Lake(new Vector2(0.62f, 0)) + new Vector2(0, Lake(new Vector2(0, -0.62f)).y - Lake(Vector2.zero).y));
            Guide.Animate(dt);
            Toasts.Tick(dt, !lake || AnyScreen);
            Story.Beside(side);
            Story.Tick(dt);
            Floats.Tick(dt, Host.MainCamera);
            Floats.Show(hud);
            _phrase.Tick(dt, G, Host.MainCamera, tools && !AnyScreen);
            _lost.Tick(dt, G, Host.Pavilion.Front, Host.MainCamera, tools && !AnyScreen);
            _marks.Show(hud && !still);
            if (hud && !still) _marks.Tick(dt, G, Host.MainCamera, wide - side);
            _open?.Tick(dt);
            if (Host.Printer.Kept(out bool kept)) Print.Told(kept);
            Tip.Tick(dt);

            if (_tapWait > 0)
            {
                _tapWait -= dt;
                // 저절로 도는 울림에 견주어 하찮아지면 숫자를 띄우지 않는다
                double echo = G.Sim.TapEarned - _tapFrom;
                if (_tapWait <= 0 && echo > G.Run.rate * 0.12)
                    Pop(_tapAt.x, _tapAt.y, "+" + Num.Format(echo), 21, 1f);
            }
            _tapSeen = G.Sim.TapEarned;
        }
    }
}
