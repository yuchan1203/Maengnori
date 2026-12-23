using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Maengnori.Core;
using Maengnori.UI;

namespace Maengnori
{
    /// <summary>규칙과 화면, 소리, 입력을 한 순서로 돌린다. 규칙을 바꾸는 길은 Game의 명령뿐이다.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class GameHost : MonoBehaviour
    {
        const float AutoSaveSeconds = 20;

        public static GameHost I { get; private set; }

        public ArtLibrary Art;
        public Camera MainCamera;
        public Volume Volume;

        public Game Game { get; private set; }
        public LakeView Lake { get; private set; }
        public SkyView Sky { get; private set; }
        public WaterView Water { get; private set; }
        public PavilionView Pavilion { get; private set; }
        public StoneView Stones { get; private set; }
        public CreatureView Creatures { get; private set; }
        public CameraDirector Cam { get; private set; }
        public GameUi Ui { get; private set; }
        public LakeInput Input { get; private set; }
        public StoryDirector Story { get; private set; }
        public AudioDirector Audio { get; private set; }

        /// <summary>타이틀을 지나 플레이가 시작됐는가.</summary>
        public bool Started { get; private set; }
        public bool HadSave { get; private set; }
        public double AwaySeconds { get; private set; }
        public float ViewTime { get; private set; }
        public float ShownLakeRadius { get; private set; } = 8.5f;
        public int Quality => Game.Data.settings.effects;
        /// <summary>1이면 보통 속도. 돌이 깨지는 순간 잠깐 느려진다.</summary>
        public float Slow = 1;
        /// <summary>검증용 배속.</summary>
        public float Speed = 1;

        public event System.Action<GameEvent> Event;
        public event System.Action<NoteEvent> Note;
        /// <summary>새 게임을 시작하거나 저장을 지워 규칙 객체가 바뀌었을 때.</summary>
        public event System.Action Replaced;

        float _saveIn = AutoSaveSeconds;
        // 타이틀 뒤에서 호수가 도는 동안 일어난 일. 플레이가 시작되면 차례로 보여 준다
        readonly System.Collections.Generic.List<GameEvent> _missed = new System.Collections.Generic.List<GameEvent>();

        void Awake()
        {
            I = this;
#if UNITY_EDITOR
            // 시험마다 저장을 갈라 쓰고 싶을 때 이름을 정한다
            string other = UnityEditor.SessionState.GetString("maengnori.save", "");
            if (other != "") SaveSystem.FileName = other;
#endif
            var data = SaveSystem.Load();
            // 첫 이야기를 다 보기 전에 꺼진 저장은 새 게임으로 친다
            HadSave = data != null && data.perm.introSeen;
            AwaySeconds = SaveSystem.SecondsAway(data);
            Game = new Game(data);
            var kept = SaveSystem.LoadSettings();
            Game.Data.settings = kept ?? Game.Data.settings;
            if (kept == null && data == null) Game.Data.settings.uiScale = FirstTextSize();
            Num.Scientific = Game.Data.settings.scientific;
            ShownLakeRadius = Game.LakeRadius;

            Lake = Child<LakeView>("Lake View");
            Sky = Child<SkyView>("Sky View");
            Water = Child<WaterView>("Water View");
            Pavilion = Child<PavilionView>("Pavilion View");
            Stones = Child<StoneView>("Stone View");
            Creatures = Child<CreatureView>("Creature View");
            Cam = Child<CameraDirector>("Camera Director");
            Lake.Init(this);
            Sky.Init(this, Volume);
            Pavilion.Init(this);
            Stones.Init(this);
            Creatures.Init(this);
            Cam.Init(this, MainCamera);
            Water.Init(this, MainCamera);

            Ui = Child<GameUi>("UI");
            Input = Child<LakeInput>("Input");
            Story = Child<StoryDirector>("Story");
            Audio = Child<AudioDirector>("Audio");
            Ui.Init(this);
            Input.Init(this);
            Story.Init(this);
            Audio.Init(this);
            if (Game.Perm.finished) Sky.Dawn = 1;
            ApplySettings();
        }

        T Child<T>(string label) where T : Component
        {
            var t = transform.Find(label);
            if (t == null)
            {
                t = new GameObject(label).transform;
                t.SetParent(transform, false);
            }
            return t.TryGetComponent(out T c) ? c : t.gameObject.AddComponent<T>();
        }

#pragma warning disable 0414, 0649 // 빌드에서만 읽는다
        float _screenAt = -9;
#pragma warning restore 0414, 0649

        /// <summary>작고 촘촘한 화면에서는 처음부터 글자를 키운다. 윈도우 배율로 나눈 높이로 가늠한다.</summary>
        static int FirstTextSize()
        {
            float tall = Screen.dpi > 0 ? Screen.currentResolution.height * 96f / Screen.dpi : 1080;
            return tall < 850 ? 3 : tall < 1000 ? 2 : 1;
        }

        public void ApplySettings()
        {
            var s = Game.Data.settings;
            Num.Scientific = s.scientific;
            QualitySettings.vSyncCount = s.vsync ? 1 : 0;
            Application.targetFrameRate = s.vsync ? -1 : 120;
            Lake.QualityChanged();
#if !UNITY_EDITOR
            // 「적게」에서는 호수만 성기게 그린다. 글자와 단추는 제 해상도로 남는다
            var rp = UniversalRenderPipeline.asset;
            rp.renderScale = s.effects == 0 ? 0.7f : 1;
            rp.msaaSampleCount = s.effects == 0 ? 2 : 4;
            if (Screen.fullScreen != s.fullscreen)
            {
                _screenAt = Time.unscaledTime;
                var d = Screen.mainWindowDisplayInfo;
                if (s.fullscreen) Screen.SetResolution(d.width, d.height, FullScreenMode.FullScreenWindow);
                else
                {
                    // 제목 줄과 작업 표시줄이 들어갈 자리를 남긴다. 촘촘한 화면에서는 그만큼 크게 연다
                    float h = Mathf.Min(900 * Mathf.Max(1, Screen.dpi / 96), d.workArea.height * 0.9f, d.workArea.width * 0.95f * 9 / 16);
                    Screen.SetResolution(Mathf.RoundToInt(h * 16 / 9), Mathf.RoundToInt(h), FullScreenMode.Windowed);
                }
            }
#endif
        }

        /// <summary>타이틀에서 물을 눌렀을 때.</summary>
        public void Begin()
        {
            if (Started) return;
            Started = true;
            UiSound.Play?.Invoke("enter");
            if (Game.Perm.finished) { Story.PlayAfter(); return; }
            if (!Game.Perm.introSeen) { Story.PlayIntro(); return; }
            // 자리를 비운 몫부터 보여 준다. 창이 열려 있는 동안 밀린 이야기는 차례를 기다린다
            double gain = AwaySeconds > 60 ? Game.ApplyOffline(AwaySeconds) : 0;
            if (gain > 0)
            {
                Ui.Offline.Fill(gain, AwaySeconds);
                Ui.Open(Ui.Offline);
            }
            Cam.Cut(Shot.Play, false, 3.4f);
            bool cleared = false;
            foreach (var e in _missed)
            {
                cleared |= e.Kind == GameEventKind.ActCleared;
                Story.OnEvent(e);
                Ui.OnEvent(e);
            }
            _missed.Clear();
            if (Game.ActClearPending && !cleared) Story.ResumeActClear();
        }

        /// <summary>처음부터 다시. 설정은 남긴다.</summary>
        public void Restart()
        {
            var keep = Game.Data.settings;
            SaveSystem.Delete();
            HadSave = false;
            Replace(new SaveData { settings = keep });
            if (!Started) return;
            Save();
            Story.PlayIntro();
        }

        /// <summary>규칙 객체를 통째로 바꾼다.</summary>
        public void Replace(SaveData data)
        {
            Game = new Game(data);
            _missed.Clear();
            ShownLakeRadius = Game.LakeRadius;
            Lake.Snap();
            Pavilion.Snap();
            Sky.Dawn = Game.Perm.finished ? 1 : 0;
            Sky.SetSeason(Game.Perm.act, true);
            Creatures.ClearLanterns();
            Story.StopAll();
            Input.EndBrush();
            Input.CancelStill();
            Ui.OnReplaced();
            Audio.Replaced();
            Replaced?.Invoke();
        }

        public void Save()
        {
            _saveIn = AutoSaveSeconds;
            SaveSystem.Save(Game.Data);
        }

        /// <summary>설정은 따로 적는다. 타이틀에서 바꾸고 바로 꺼도 남고, 자리를 비운 시각은 건드리지 않는다.</summary>
        public void SaveSettings() => SaveSystem.SaveSettings(Game.Data.settings);

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            ViewTime += dt;
            Input.Tick(dt);
            if (Started || HadSave) Game.Tick(dt * Slow * Speed);

            var sim = Game.Sim;
            for (int i = 0; i < sim.NoteCount; i++)
            {
                Lake.OnNote(sim.Notes[i]);
                Ui.OnNote(sim.Notes[i]);
                Audio.OnNote(sim.Notes[i]);
                Note?.Invoke(sim.Notes[i]);
            }
            sim.NoteCount = 0;

            while (Game.Events.TryPop(out var e))
            {
                Lake.OnEvent(e);
                Sky.OnEvent(e);
                Pavilion.OnEvent(e);
                Stones.OnEvent(e);
                if (Started)
                {
                    Cam.OnEvent(e);
                    Story.OnEvent(e);
                    Ui.OnEvent(e);
                    Audio.OnEvent(e);
                }
                else if (Keeps(e.Kind)) _missed.Add(e);
                Event?.Invoke(e);
            }

            ShownLakeRadius = Mathf.MoveTowards(ShownLakeRadius, Game.LakeRadius, dt * 2.2f);
            Stones.Tick(dt);
            Creatures.Tick(dt);
            Creatures.TickLanterns(dt);
            Pavilion.Tick(dt);
            Cam.Tick(dt);
            Lake.Tick(dt);
            Sky.Tick(dt);
            Ui.Tick(dt);
            Audio.Tick(dt);

            if (!Started) return;
            _saveIn -= dt;
            if (_saveIn <= 0) Save();
        }

        static bool Keeps(GameEventKind k) =>
            k == GameEventKind.StoneBroken || k == GameEventKind.ActCleared || k == GameEventKind.ToneUnlocked || k == GameEventKind.PatternUnlocked
            || k == GameEventKind.InstrumentUnlocked || k == GameEventKind.KoanUnlocked || k == GameEventKind.Achievement;

        void LateUpdate()
        {
            Lake.Draw();
            Sky.Draw();
            Creatures.Draw();
            Water.Draw(Sky.Look.WaterDeep, Sky.Look.WaterShallow);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Started) Save();
        }

        void OnApplicationQuit()
        {
#if !UNITY_EDITOR
            // Alt+Enter로 바꾼 것도 남긴다. 방금 설정에서 바꿔 아직 옮겨 가는 중이면 고른 쪽을 따른다
            if (Time.unscaledTime - _screenAt > 1) Game.Data.settings.fullscreen = Screen.fullScreen;
#endif
            SaveSettings();
            if (Started) Save();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }
    }
}
