using UnityEngine;
using UnityEngine.Rendering;
using Maengnori.Core;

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

        void Awake()
        {
            I = this;
#if UNITY_EDITOR
            // 에디터에서 검증할 때는 다른 이름의 저장을 써서 실제 저장을 건드리지 않는다
            string other = UnityEditor.SessionState.GetString("maengnori.save", "");
            if (other != "") SaveSystem.FileName = other;
#endif
            var data = SaveSystem.Load();
            HadSave = data != null;
            AwaySeconds = SaveSystem.SecondsAway(data);
            Game = new Game(data);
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

        public void ApplySettings()
        {
            var s = Game.Data.settings;
            Num.Scientific = s.scientific;
            QualitySettings.vSyncCount = s.vsync ? 1 : 0;
            Application.targetFrameRate = s.vsync ? -1 : 120;
            Lake.QualityChanged();
        }

        /// <summary>타이틀에서 물을 눌렀을 때.</summary>
        public void Begin()
        {
            if (Started) return;
            Started = true;
            if (HadSave && AwaySeconds > 60) Game.ApplyOffline(AwaySeconds);
            Cam.Cut(Shot.Play, false, 3.4f);
        }

        /// <summary>처음부터 다시. 설정은 남긴다.</summary>
        public void Restart()
        {
            var keep = Game.Data.settings;
            SaveSystem.Delete();
            HadSave = false;
            Replace(new SaveData { settings = keep });
            Save();
        }

        /// <summary>규칙 객체를 통째로 바꾼다.</summary>
        public void Replace(SaveData data)
        {
            Game = new Game(data);
            ShownLakeRadius = Game.LakeRadius;
            Lake.Snap();
            Pavilion.Snap();
            Sky.Dawn = 0;
            Sky.SetSeason(Game.Perm.act, true);
            Creatures.ClearLanterns();
            Replaced?.Invoke();
        }

        public void Save()
        {
            _saveIn = AutoSaveSeconds;
            SaveSystem.Save(Game.Data);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            ViewTime += dt;
            if (Started || HadSave) Game.Tick(dt * Slow * Speed);

            var sim = Game.Sim;
            for (int i = 0; i < sim.NoteCount; i++)
            {
                Lake.OnNote(sim.Notes[i]);
                Note?.Invoke(sim.Notes[i]);
            }
            sim.NoteCount = 0;

            while (Game.Events.TryPop(out var e))
            {
                Lake.OnEvent(e);
                Sky.OnEvent(e);
                Pavilion.OnEvent(e);
                Stones.OnEvent(e);
                if (Started) Cam.OnEvent(e);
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

            if (!Started) return;
            _saveIn -= dt;
            if (_saveIn <= 0) Save();
        }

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
            if (Started) Save();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }
    }
}
