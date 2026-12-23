using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Maengnori.Core;

namespace Maengnori
{
    public enum Shot { Title, Play, Pavilion, Night, Ending, Sunrise, Season }

    /// <summary>장면마다 Cinemachine 카메라를 하나씩 두고 우선순위로 바꾼다. 흔들림은 Impulse로만 준다.</summary>
    public sealed class CameraDirector : MonoBehaviour
    {
        GameHost _host;
        CinemachineBrain _brain;
        CinemachineImpulseSource _impulse;
        const int Shots = 7;
        readonly CinemachineCamera[] _cams = new CinemachineCamera[Shots];
        readonly CinemachineOrbitalFollow[] _orbit = new CinemachineOrbitalFollow[Shots];
        readonly CinemachineRotationComposer[] _compose = new CinemachineRotationComposer[Shots];
        readonly CinemachineBasicMultiChannelPerlin[] _noise = new CinemachineBasicMultiChannelPerlin[Shots];
        Transform _center, _tower, _horizon;

        public Camera Main { get; private set; }
        public Shot Current { get; private set; } = Shot.Title;

        // 플레이 시점
        float _zoom = 1, _zoomTo = 1, _yaw, _yawTo, _tilt, _tiltTo;
        float _radius = 8.5f;
        /// <summary>오른쪽 상점이 가리는 폭(화면 비율). 호수를 그만큼 왼쪽으로 민다.</summary>
        public float PanelShare = 0.21f;
        float _panel = 0.21f;
        /// <summary>해돋이에서 오른쪽에 놓인 종이가 가리는 폭(화면 비율). 누각을 그만큼 왼쪽으로 민다.</summary>
        public float PageShare;
        float _page;
        /// <summary>붓을 든 동안 위에서 내려다본다. 비스듬히 보면 원을 긋기 어렵다.</summary>
        public bool Plan;
        float _plan;

        public void Init(GameHost host, Camera main)
        {
            _host = host;
            Main = main;
            _brain = main.GetComponent<CinemachineBrain>();
            if (_brain == null) _brain = main.gameObject.AddComponent<CinemachineBrain>();
            _brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
            _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 2.4f);

            _center = Point("Lake Center", Vector3.zero);
            _tower = Point("Pavilion Focus", new Vector3(0, 1.4f, 0));
            _horizon = Point("Horizon Focus", new Vector3(0, 6, 60));

            var noise = Breath();
            Build(Shot.Title, _tower, 42, 7f, 15f, new Vector2(0.04f, 0.20f), noise, 0.9f);
            Build(Shot.Play, _center, 34, 36f, 24f, Vector2.zero, noise, 0.25f);
            Build(Shot.Pavilion, _tower, 32, 9f, 9.5f, new Vector2(-0.26f, 0.07f), noise, 0.8f);
            Build(Shot.Night, _tower, 40, 52f, 34f, Vector2.zero, noise, 0.4f);
            Build(Shot.Ending, _tower, 38, 8f, 20f, new Vector2(0, 0.20f), noise, 0.7f);
            Build(Shot.Sunrise, _tower, 42, 6f, 26f, new Vector2(0, 0.17f), noise, 0.6f);
            Build(Shot.Season, _tower, 44, 5f, 14f, new Vector2(0, 0.25f), noise, 0.8f);
            _impulse = gameObject.AddComponent<CinemachineImpulseSource>();
            _impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Rumble;
            _impulse.ImpulseDefinition.ImpulseDuration = 0.45f;
            _impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            _impulse.DefaultVelocity = new Vector3(0.05f, -0.16f, 0.03f);
            _radius = host.Game.LakeRadius;
            Cut(Shot.Title, true);
        }

        Transform Point(string label, Vector3 at)
        {
            var t = new GameObject(label).transform;
            t.SetParent(transform, false);
            t.position = at;
            return t;
        }

        // 물 위에 떠 있는 듯한 아주 느린 숨
        static NoiseSettings Breath()
        {
            var n = ScriptableObject.CreateInstance<NoiseSettings>();
            n.name = "Breath";
            var pos = new NoiseSettings.TransformNoiseParams();
            pos.X = new NoiseSettings.NoiseParams { Frequency = 0.09f, Amplitude = 0.16f, Constant = false };
            pos.Y = new NoiseSettings.NoiseParams { Frequency = 0.12f, Amplitude = 0.10f, Constant = false };
            pos.Z = new NoiseSettings.NoiseParams { Frequency = 0.07f, Amplitude = 0.12f, Constant = false };
            n.PositionNoise = new[] { pos };
            var rot = new NoiseSettings.TransformNoiseParams();
            rot.X = new NoiseSettings.NoiseParams { Frequency = 0.10f, Amplitude = 0.45f, Constant = false };
            rot.Y = new NoiseSettings.NoiseParams { Frequency = 0.08f, Amplitude = 0.55f, Constant = false };
            n.OrientationNoise = new[] { rot };
            return n;
        }

        void Build(Shot shot, Transform focus, float fov, float pitch, float distance, Vector2 screen, NoiseSettings noise, float sway)
        {
            int i = (int)shot;
            var go = new GameObject("Cam " + shot);
            go.transform.SetParent(transform, false);
            var cam = go.AddComponent<CinemachineCamera>();
            cam.Follow = focus;
            cam.LookAt = focus;
            var lens = cam.Lens;
            lens.FieldOfView = fov;
            lens.NearClipPlane = 0.1f;
            lens.FarClipPlane = 700;
            cam.Lens = lens;
            var o = go.AddComponent<CinemachineOrbitalFollow>();
            o.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            o.Radius = distance;
            var h = o.HorizontalAxis;
            h.Range = new Vector2(-180, 180);
            h.Wrap = true;
            h.Value = 0;
            h.Recentering.Enabled = false;
            o.HorizontalAxis = h;
            var v = o.VerticalAxis;
            v.Range = new Vector2(1, 80);
            v.Value = pitch;
            v.Recentering.Enabled = false;
            o.VerticalAxis = v;
            o.TrackerSettings.PositionDamping = Vector3.zero;
            var c = go.AddComponent<CinemachineRotationComposer>();
            c.Damping = Vector2.zero;
            c.Composition.ScreenPosition = screen;
            var p = go.AddComponent<CinemachineBasicMultiChannelPerlin>();
            p.NoiseProfile = noise;
            p.AmplitudeGain = sway;
            p.FrequencyGain = 1;
            var listener = go.AddComponent<CinemachineImpulseListener>();
            listener.Gain = 1;
            _cams[i] = cam;
            _orbit[i] = o;
            _compose[i] = c;
            _noise[i] = p;
        }

        public void Cut(Shot shot, bool instant = false, float blend = -1)
        {
            Current = shot;
            if (blend >= 0) _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, blend);
            else _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 2.2f);
            if (instant) _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0);
            for (int i = 0; i < _cams.Length; i++) _cams[i].Priority = i == (int)shot ? 20 : 10;
            _shotTime = 0;
        }

        public bool Blending => _brain.IsBlending;
        float _shotTime;

        public void Shake(float force)
        {
            if (_host.Game.Data.settings.reduceMotion) return;
            _impulse.GenerateImpulse(force);
        }

        public void Zoom(float delta) => _zoomTo = Mathf.Clamp(_zoomTo * Mathf.Exp(-delta * 0.12f), 0.52f, 1.28f);

        public void Orbit(Vector2 delta)
        {
            _yawTo = Mathf.Clamp(_yawTo + delta.x * 0.10f, -32, 32);
            _tiltTo = Mathf.Clamp(_tiltTo - delta.y * 0.06f, -13, 22);
        }

        public void ResetView()
        {
            _yawTo = _tiltTo = 0;
            _zoomTo = 1;
        }

        public void OnEvent(in GameEvent e)
        {
            switch (e.Kind)
            {
                case GameEventKind.Heavy: Shake(0.35f + (float)e.Value * 0.6f); break;
                case GameEventKind.StoneBroken: Shake(2.4f); break;
                case GameEventKind.Lightning: Shake(0.9f); break;
                case GameEventKind.DrumBeat: Shake(0.5f + (float)e.Value * 0.25f); break;
                case GameEventKind.FeverStart: Shake(1.0f); break;
                case GameEventKind.BellRung: Shake(1.6f); break;
            }
        }

        public void Tick(float dt)
        {
            _shotTime += dt;
            float k = 1 - Mathf.Exp(-dt * 6);
            _zoom += (_zoomTo - _zoom) * k;
            _yaw += (_yawTo - _yaw) * k;
            _tilt += (_tiltTo - _tilt) * k;
            _panel += (PanelShare - _panel) * (1 - Mathf.Exp(-dt * 4));
            _page += (PageShare - _page) * (1 - Mathf.Exp(-dt * 1.6f));
            _plan += ((Plan ? 1 : 0) - _plan) * (1 - Mathf.Exp(-dt * 4.5f));
            _radius = Mathf.MoveTowards(_radius, _host.Game.LakeRadius, dt * 2.2f);
            float aspect = Main.aspect;

            // 플레이: 호수 전체가 상점 왼쪽에 들어오도록 거리를 맞춘다
            int p = (int)Shot.Play;
            float fov = 34;
            float tan = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            float usable = 1 - _panel;
            float need = Mathf.Max(Mathf.Lerp(2.85f, 3.85f, _plan), 1.08f / (tan * aspect * usable));
            float pitch = Mathf.Lerp(37f + _tilt, 64f, _plan);
            _orbit[p].Radius = _radius * need * Mathf.Lerp(_zoom, 1, _plan);
            Set(p, _yaw * (1 - _plan), pitch);
            _compose[p].Composition.ScreenPosition = new Vector2(-_panel * 0.5f, Mathf.Lerp(-0.040f, -0.055f, _plan));
            _cams[p].Lens.FarClipPlane = 700;

            // 타이틀: 호수 가장자리에서 누각과 달을 함께 본다
            int t = (int)Shot.Title;
            float time = _host.ViewTime;
            _orbit[t].Radius = _radius * 1.62f;
            Set(t, -9 + Mathf.Sin(time * 0.05f) * 5, 7.6f + Mathf.Sin(time * 0.037f) * 1.0f);

            int v = (int)Shot.Pavilion;
            float size = _host.Pavilion.Size;
            // 종각은 왼쪽 절반에 담고, 오른쪽은 비석에 내준다. 화면이 좁으면 그만큼 물러난다
            _orbit[v].Radius = 9.8f * size * Mathf.Max(1, 1.7f / aspect) + _shotTime * 0.10f;
            Set(v, -16 + _shotTime * 2.0f, 8.5f - Mathf.Min(3f, _shotTime * 0.5f));

            int n = (int)Shot.Night;
            _orbit[n].Radius = _radius * 3.3f + _shotTime * 0.25f;
            Set(n, _shotTime * 1.2f, 44);

            int e = (int)Shot.Ending;
            _orbit[e].Radius = _radius * 1.05f;
            Set(e, 10 + Mathf.Sin(time * 0.03f) * 14, 8 + Mathf.Sin(time * 0.021f) * 2);

            int s = (int)Shot.Sunrise;
            _orbit[s].Radius = _radius * 1.35f + _shotTime * 0.12f;
            _compose[s].Composition.ScreenPosition = new Vector2(-_page * 0.5f, 0.17f);
            Set(s, Mathf.Lerp(12, -3, Mathf.SmoothStep(0, 1, _shotTime / 30f)), Mathf.Lerp(9, 6.2f, Mathf.SmoothStep(0, 1, _shotTime / 24f)));

            // 계절이 바뀔 때: 물가에서 새 계절의 하늘과 산을 올려다본다
            int a = (int)Shot.Season;
            _orbit[a].Radius = _radius * 1.18f + _shotTime * 0.10f;
            Set(a, 9 - _shotTime * 1.1f, 6.5f - Mathf.Min(2f, _shotTime * 0.22f));

            bool calm = _host.Game.Data.settings.reduceMotion;
            for (int i = 0; i < _noise.Length; i++) _noise[i].FrequencyGain = calm ? 0 : 1;
            _brain.ManualUpdate();
        }

        void Set(int i, float yaw, float pitch)
        {
            var h = _orbit[i].HorizontalAxis;
            h.Value = yaw;
            _orbit[i].HorizontalAxis = h;
            var v = _orbit[i].VerticalAxis;
            v.Value = Mathf.Clamp(pitch, 1, 80);
            _orbit[i].VerticalAxis = v;
        }

        /// <summary>화면의 한 점을 수면 좌표로 바꾼다.</summary>
        public bool ScreenToLake(Vector2 screen, out Vector2 lake)
        {
            var ray = Main.ScreenPointToRay(screen);
            lake = default;
            if (ray.direction.y > -1e-4f) return false;
            float t = -ray.origin.y / ray.direction.y;
            var p = ray.origin + ray.direction * t;
            lake = new Vector2(p.x, p.z);
            return t < 400;
        }

        public Vector2 LakeToScreen(Vector3 world) => Main.WorldToScreenPoint(world);
    }
}
