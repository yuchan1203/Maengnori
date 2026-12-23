using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Maengnori.Core;

namespace Maengnori
{
    /// <summary>하늘과 달, 안개에 잠긴 산, 계절의 공기, 화면 보정.</summary>
    public sealed class SkyView : MonoBehaviour
    {
        static readonly int IdMoonDir = Shader.PropertyToID("_MoonDir"), IdMoonColor = Shader.PropertyToID("_MoonColor");
        static readonly int IdAmbTop = Shader.PropertyToID("_AmbientTop"), IdAmbBottom = Shader.PropertyToID("_AmbientBottom");
        static readonly int IdMist = Shader.PropertyToID("_MistColor"), IdLake = Shader.PropertyToID("_LakeInfo");
        static readonly int IdDawn = Shader.PropertyToID("_Dawn"), IdFever = Shader.PropertyToID("_Fever");
        static readonly int IdZenith = Shader.PropertyToID("_Zenith"), IdHorizon = Shader.PropertyToID("_Horizon"), IdCloud = Shader.PropertyToID("_CloudColor");
        static readonly int IdSky = Shader.PropertyToID("_SkyInfo"), IdSun = Shader.PropertyToID("_SunDir");
        static readonly int IdDawnTop = Shader.PropertyToID("_DawnTop"), IdDawnLow = Shader.PropertyToID("_DawnLow");
        static readonly int IdInk = Shader.PropertyToID("_Ink");
        static readonly int IdAir = Shader.PropertyToID("_AirInfo"), IdAirBox = Shader.PropertyToID("_AirBox"), IdAirA = Shader.PropertyToID("_AirA"), IdAirB = Shader.PropertyToID("_AirB");

        GameHost _host;
        Mesh _quad;
        MaterialPropertyBlock _air, _rainAir;
        int _from, _to;
        float _blend = 1;
        float _flash, _fever, _rain, _moonHigh;
        Material _sky, _m0, _m1, _m2, _isletMat;
        Transform _islets;
        Volume _volume;
        Bloom _bloom;
        ColorAdjustments _color;
        WhiteBalance _white;
        Vignette _vignette;
        ChromaticAberration _chroma;

        public SeasonLook Look { get; private set; }
        /// <summary>0은 밤, 1은 해돋이. 엔딩만 올린다.</summary>
        public float Dawn;
        /// <summary>연출이 화면을 어둡게 할 때 쓴다(0~1).</summary>
        public float Dim;
        public float Fever => _fever;
        public Vector3 MoonDir { get; private set; }

        public void Init(GameHost host, Volume volume)
        {
            _host = host;
            _quad = MeshKit.Quad();
            _air = new MaterialPropertyBlock();
            _rainAir = new MaterialPropertyBlock();
            // 계절마다 색을 바꾸므로, 재질 자산이 더러워지지 않게 사본을 쓴다
            _sky = new Material(host.Art.sky);
            _m0 = new Material(host.Art.mountainNear);
            _m1 = new Material(host.Art.mountainMid);
            _m2 = new Material(host.Art.mountainFar);
            _isletMat = new Material(host.Art.islet);
            Make("Sky", MeshKit.Dome(), _sky);
            Make("Mountains Far", MeshKit.Mountains(150, 9, 44, 5, 0.75f), _m2);
            Make("Mountains Mid", MeshKit.Mountains(98, 3, 24, 21, 0.62f), _m1);
            Make("Mountains Near", MeshKit.Mountains(62, -1.2f, 10.5f, 41, 0.42f), _m0);
            // 섬은 호수가 넓어지면 함께 물러난다
            _islets = Make("Islets", IsletKit.Build(9, 1.36f * 10, 2.5f * 10, 78, 17), _isletMat);

            _volume = volume;
            var p = volume.profile;
            p.TryGet(out _bloom);
            p.TryGet(out _color);
            p.TryGet(out _white);
            p.TryGet(out _vignette);
            p.TryGet(out _chroma);

            var tones = new Vector4[8];
            var shapes = new Vector4[8];
            for (int i = 0; i < 8; i++)
            {
                int k = Mathf.Min(i, Palette.Tones.Length - 1);
                Color c = Palette.Lin(Palette.Tones[k]);
                tones[i] = new Vector4(c.r, c.g, c.b, 1);
                shapes[i] = Palette.ToneShapes[k];
            }
            Shader.SetGlobalVectorArray("_ToneColor", tones);
            Shader.SetGlobalVectorArray("_ToneShape", shapes);
            _from = _to = Mathf.Min(host.Game.Perm.act, SeasonLook.All.Length - 1);
            Look = SeasonLook.All[_to];
        }

        Transform Make(string label, Mesh mesh, Material mat)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go.transform;
        }

        /// <summary>계절을 바꾼다. 서서히 물든다.</summary>
        public void SetSeason(int act, bool instant = false)
        {
            act = Mathf.Clamp(act, 0, SeasonLook.All.Length - 1);
            if (act == _to && !instant) return;
            _from = _to;
            _to = act;
            _blend = instant ? 1 : 0;
        }

        public void OnEvent(in GameEvent e)
        {
            if (e.Kind == GameEventKind.Lightning) _flash = 1;
            if (e.Kind == GameEventKind.StoneBroken) _flash = Mathf.Max(_flash, 0.35f);
        }

        public void Tick(float dt)
        {
            var g = _host.Game;
            _blend = Mathf.MoveTowards(_blend, 1, dt / 5f);
            float s = _blend * _blend * (3 - 2 * _blend);
            Look = SeasonLook.Lerp(SeasonLook.All[_from], SeasonLook.All[_to], s);
            _flash = Mathf.Max(0, _flash - dt * 2.6f);
            _fever = Mathf.MoveTowards(_fever, g.Run.feverLeft > 0 ? 1 : 0, dt * (g.Run.feverLeft > 0 ? 2.5f : 0.8f));
            _rain = Mathf.MoveTowards(_rain, g.Raining ? 1 : 0, dt * 0.8f);

            float far = _host.ShownLakeRadius / 10f;
            _islets.localScale = new Vector3(far, Mathf.Lerp(1, far, 0.5f), far);

            // 달은 밤새 아주 천천히 기운다
            float t = _host.ViewTime;
            // 낮은 시점에서는 산마루 위에 걸리고, 플레이 시점에서는 물에 비친 달이 화면 위쪽에 든다
            _moonHigh = Mathf.MoveTowards(_moonHigh, _host.Cam.Current == Shot.Play || _host.Cam.Current == Shot.Night ? 1 : 0, dt * 0.32f);
            float high = Mathf.SmoothStep(0, 1, _moonHigh);
            float az = Mathf.Deg2Rad * (-15 + Mathf.Sin(t * 0.004f) * 5), el = Mathf.Deg2Rad * (Mathf.Lerp(15.5f, 24.5f, high) + Mathf.Sin(t * 0.0031f) * 1.2f - Dawn * 14);
            MoonDir = new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));

            float k = 1 - Dim * 0.75f;
            var look = Look;
            Color warm = new Color(1.0f, 0.55f, 0.22f);
            Shader.SetGlobalVector(IdMoonDir, MoonDir);
            Shader.SetGlobalColor(IdMoonColor, Color.Lerp(look.Moon, new Color(1.6f, 0.95f, 0.6f), Dawn) * (k * (0.62f + _flash * 2.2f)));
            Shader.SetGlobalColor(IdAmbTop, Color.Lerp(look.AmbientTop, new Color(0.75f, 0.5f, 0.42f), Dawn) * (k * (1 + _flash * 3)) + warm * (_fever * 0.035f));
            Shader.SetGlobalColor(IdAmbBottom, Color.Lerp(look.AmbientBottom, new Color(0.35f, 0.2f, 0.2f), Dawn) * k);
            Color mist = Color.Lerp(look.Mist, new Color(0.92f, 0.52f, 0.34f), Dawn) * (k * (1.05f + _flash * 1.6f)) + warm * (_fever * 0.020f);
            mist.a = look.MistAmount;
            Shader.SetGlobalVector(IdMist, mist);
            Shader.SetGlobalVector(IdLake, new Vector4(_host.ShownLakeRadius, _host.Lake.Half, t, 0));
            Shader.SetGlobalFloat(IdDawn, Dawn);
            Shader.SetGlobalFloat(IdFever, _fever);

            _sky.SetColor(IdZenith, look.Zenith * k);
            _sky.SetColor(IdHorizon, look.Horizon * (k * 0.85f) + warm * (_fever * 0.03f));
            _sky.SetColor(IdCloud, look.Cloud * (k * (0.7f + _flash * 4)));
            _sky.SetVector(IdSky, new Vector4(look.Stars * k * (1 - Dawn), look.Clouds, look.Milky * (1 - Dawn), look.Aurora * (1 - Dawn)));
            _sky.SetVector(IdSun, new Vector3(0.08f, Mathf.Lerp(-0.06f, 0.115f, Dawn), 1).normalized);
            _sky.SetColor(IdDawnTop, new Color(0.20f, 0.26f, 0.46f));
            _sky.SetColor(IdDawnLow, new Color(1.05f, 0.50f, 0.30f));
            _m0.SetColor(IdInk, look.Ink * 0.55f);
            _m1.SetColor(IdInk, look.Ink * 0.9f);
            _m2.SetColor(IdInk, look.Ink * 1.4f);
            _isletMat.SetColor(IdInk, look.Ink * 0.35f);

            if (_bloom != null) _bloom.intensity.value = Mathf.Lerp(Mathf.Lerp(0.85f, 0.46f, Mathf.Clamp01(g.Sim.Count / 900f)), 1.15f, _fever) + _flash * 0.4f;
            if (_white != null) _white.temperature.value = look.Warmth + _fever * 10 + Dawn * 10;
            if (_color != null) _color.postExposure.value = 0.18f + _fever * 0.12f - Dim * 0.2f;
            if (_vignette != null) _vignette.intensity.value = Mathf.Lerp(0.30f, 0.20f, _fever) * (1 - Dawn * 0.5f);
            if (_chroma != null) _chroma.intensity.value = _host.Game.Data.settings.reduceMotion ? 0 : _fever * 0.16f + _flash * 0.12f;
        }

        public void Draw()
        {
            var look = Look;
            float amount = _host.Quality == 0 ? 0.45f : 1;
            DrawAir(_air, (int)look.Air, look.AirPower * (1 - Dawn), look.Wind, look.AirSize, Mathf.RoundToInt(look.AirCount * amount), look.AirA, look.AirB);
            // 운판이 부른 비는 어느 계절에나 내린다
            if (_rain > 0.01f && look.Air != AirKind.Rain)
                DrawAir(_rainAir, (int)AirKind.Rain, _rain * 0.6f, 0.6f, 0.12f, Mathf.RoundToInt(420 * amount), Palette.Lin(0x9FC0E6), Palette.Lin(0xC8DCF4));
        }

        void DrawAir(MaterialPropertyBlock block, int kind, float power, float wind, float size, int count, Color a, Color b)
        {
            if (power <= 0.01f || count <= 0) return;
            float w = _host.ShownLakeRadius * 2 + 16;
            block.SetVector(IdAir, new Vector4(kind, power, wind, size));
            block.SetVector(IdAirBox, new Vector4(w, kind == 0 ? 4.5f : 13f, w, 0));
            block.SetVector(IdAirA, a);
            block.SetVector(IdAirB, b);
            var rp = new RenderParams(_host.Art.ambience)
            {
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 120), matProps = block,
                shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false
            };
            Graphics.RenderMeshPrimitives(rp, _quad, 0, count);
        }
    }
}
