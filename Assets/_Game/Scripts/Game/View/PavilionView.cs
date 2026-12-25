using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Maengnori.Core;

namespace Maengnori
{
    /// <summary>호수 가운데의 범종각. 침묵석이 깨질 때마다 위에서부터 떠오른다.</summary>
    public sealed class PavilionView : MonoBehaviour
    {
        // 물 위로 드러난 높이. 막이 끝날 때마다의 값이고 사이는 돌 수로 잇는다
        static readonly float[] Shown = { 0.42f, 1.80f, 2.42f, 2.95f, 3.45f, 3.98f };
        const float Top = 3.93f;

        static readonly Color Tile = Palette.Hex(0x232A36), TileEdge = Palette.Hex(0x4A5568), Lime = Palette.Hex(0xB9B7AE);
        static readonly Color Green = Palette.Hex(0x2F7A66), GreenPale = Palette.Hex(0x6DB39A), Red = Palette.Hex(0x9A3A2A), RedDeep = Palette.Hex(0x6E2A22);
        static readonly Color Ochre = Palette.Hex(0xD9A441), Orange = Palette.Hex(0xD8622F), Blue = Palette.Hex(0x2F5FA8), White = Palette.Hex(0xE8E0CF);
        static readonly Color Stone = Palette.Hex(0x6E747C), StoneDark = Palette.Hex(0x4E545E), Bronze = Palette.Hex(0x6B5A34), BronzePale = Palette.Hex(0xA68A4C), Wood = Palette.Hex(0x6A4A34);

        static readonly int IdEmit = Shader.PropertyToID("_EmitGain"), IdEmitColor = Shader.PropertyToID("_Emit"), IdGloss = Shader.PropertyToID("_Gloss"), IdGrain = Shader.PropertyToID("_Grain");

        GameHost _host;
        Transform _root, _bell, _log;
        readonly Transform[] _instr = new Transform[4];
        readonly List<Transform> _chimes = new List<Transform>();
        readonly float[] _swing = new float[5];
        readonly float[] _glow = new float[5];
        MeshRenderer _hall, _roof, _bellR;
        readonly MeshRenderer[] _instrR = new MeshRenderer[4];
        MaterialPropertyBlock _props;
        float _height = -10, _target, _rumble, _logPush;
        public bool Rising => Mathf.Abs(_height - _target) > 0.01f;
        public float Size { get; private set; } = 1;
        /// <summary>누각에 무언가를 앉힐 때 쓰는 바탕.</summary>
        public Transform Root => _root;
        /// <summary>지붕 앞면의 한가운데. 현판이 걸릴 자리다.</summary>
        public Vector3 Front => _root.TransformPoint(new Vector3(0, 2.46f, -1.22f));
        public Vector3 BellPosition => _bell != null ? _bell.position : Vector3.up;

        public void Init(GameHost host)
        {
            _host = host;
            _props = new MaterialPropertyBlock();
            _root = new GameObject("Bell Pavilion").transform;
            _root.SetParent(transform, false);
            _hall = Part("Hall", BuildHall(), _root);
            _roof = Part("Roof", BuildRoof(), _root);
            _bellR = Part("Great Bell", BuildBell(), _root);
            _bell = _bellR.transform;
            _bell.localPosition = new Vector3(0, 1.86f, 0);
            var log = Part("Striker", BuildLog(), _root);
            _log = log.transform;
            _log.localPosition = new Vector3(0.92f, 1.86f, 0);

            _instrR[0] = null;
            var chime = BuildChime();
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90 + 45) * Mathf.Deg2Rad;
                var r = Part("Wind Bell " + (i + 1), chime, _root);
                r.transform.localPosition = new Vector3(Mathf.Sin(a) * 2.09f, 2.30f, Mathf.Cos(a) * 2.09f);
                _chimes.Add(r.transform);
                if (i == 0) _instrR[0] = r;
            }
            _instr[0] = _chimes[0];
            _instrR[1] = Part("Cloud Gong", BuildCloudGong(), _root);
            _instr[1] = _instrR[1].transform;
            _instr[1].localPosition = new Vector3(-0.52f, 1.88f, -0.92f);
            _instrR[2] = Part("Wooden Fish", BuildFish(), _root);
            _instr[2] = _instrR[2].transform;
            _instr[2].localPosition = new Vector3(0.45f, 1.88f, -0.94f);
            _instrR[3] = Part("Dharma Drum", BuildDrum(), _root);
            _instr[3] = _instrR[3].transform;
            _instr[3].localPosition = new Vector3(-0.98f, 0.52f, -0.35f);
            Snap();
        }

        MeshRenderer Part(string label, Mesh mesh, Transform parent)
        {
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _host.Art.solid;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        // ─── 짓기 ─────────────────────────────────────────────────────

        static Mesh BuildHall()
        {
            var b = new MeshBuilder();
            // 기단 두 층과 사방의 계단
            b.Paint(StoneDark);
            b.Box(new Vector3(0, -0.06f, 0), new Vector3(2.75f, 0.30f, 2.75f));
            b.Paint(Stone);
            b.Box(new Vector3(0, 0.11f, 0), new Vector3(2.82f, 0.06f, 2.82f));
            b.Box(new Vector3(0, 0.24f, 0), new Vector3(2.35f, 0.20f, 2.35f));
            b.Box(new Vector3(0, 0.36f, 0), new Vector3(2.42f, 0.05f, 2.42f));
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90, 0);
                b.Box(q * new Vector3(0, 0.02f, 1.47f), new Vector3(0.7f, 0.10f, 0.16f), q);
                b.Box(q * new Vector3(0, 0.20f, 1.30f), new Vector3(0.62f, 0.09f, 0.18f), q);
            }
            // 마루
            b.Paint(Wood);
            b.Box(new Vector3(0, 0.41f, 0), new Vector3(2.1f, 0.05f, 2.1f));

            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90 + 45) * Mathf.Deg2Rad;
                var c = new Vector3(Mathf.Sin(a) * 1.30f, 0, Mathf.Cos(a) * 1.30f);
                b.Paint(Stone);
                b.Cylinder(c + Vector3.up * 0.38f, c + Vector3.up * 0.50f, 0.15f, 0.12f, 12);
                b.Paint(Red);
                b.Cylinder(c + Vector3.up * 0.50f, c + Vector3.up * 1.72f, 0.088f, 0.078f, 14);
                // 기둥머리 단청 띠
                b.Paint(Green); b.Cylinder(c + Vector3.up * 1.52f, c + Vector3.up * 1.62f, 0.090f, 0.090f, 14);
                b.Paint(Ochre); b.Cylinder(c + Vector3.up * 1.62f, c + Vector3.up * 1.65f, 0.092f, 0.092f, 14);
                b.Paint(Blue); b.Cylinder(c + Vector3.up * 1.65f, c + Vector3.up * 1.72f, 0.090f, 0.090f, 14);
            }
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90, 0);
                // 창방과 평방. 머리초의 색 띠를 짧은 토막으로 얹는다
                b.Paint(Green); b.Box(q * new Vector3(0, 1.66f, 0.92f), new Vector3(1.84f, 0.13f, 0.09f), q);
                b.Paint(RedDeep); b.Box(q * new Vector3(0, 1.755f, 0.92f), new Vector3(2.06f, 0.05f, 0.15f), q);
                Color[] band = { Ochre, Orange, White, Blue, GreenPale };
                for (int k = 0; k < band.Length; k++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Paint(band[k]);
                        b.Box(q * new Vector3(s * (0.80f - k * 0.055f), 1.66f, 0.92f), new Vector3(0.030f, 0.132f, 0.096f), q);
                    }
                b.Paint(Ochre, 0.10f);
                b.Box(q * new Vector3(0, 1.66f, 0.969f), new Vector3(0.20f, 0.06f, 0.006f), q);
                // 공포
                for (int k = -3; k <= 3; k++)
                {
                    float x = k * 0.305f;
                    b.Paint(k % 2 == 0 ? Orange : Green); b.Box(q * new Vector3(x, 1.80f, 0.93f), new Vector3(0.10f, 0.05f, 0.24f), q);
                    b.Paint(Ochre); b.Box(q * new Vector3(x, 1.835f, 0.96f), new Vector3(0.15f, 0.028f, 0.30f), q);
                    b.Paint(k % 2 == 0 ? Green : Blue); b.Box(q * new Vector3(x, 1.875f, 1.0f), new Vector3(0.11f, 0.05f, 0.36f), q);
                    b.Paint(White); b.Box(q * new Vector3(x, 1.875f, 1.185f), new Vector3(0.07f, 0.035f, 0.02f), q);
                }
                b.Paint(RedDeep); b.Box(q * new Vector3(0, 1.93f, 0.98f), new Vector3(2.15f, 0.07f, 0.12f), q);
                // 낮은 난간. 앞뒤 가운데는 열어 둔다
                b.Paint(Red);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(q * new Vector3(s * 0.66f, 0.78f, 0.96f), new Vector3(0.50f, 0.035f, 0.045f), q);
                    b.Box(q * new Vector3(s * 0.66f, 0.62f, 0.96f), new Vector3(0.50f, 0.022f, 0.03f), q);
                    for (int k = 0; k < 4; k++) b.Box(q * new Vector3(s * (0.44f + k * 0.147f), 0.61f, 0.96f), new Vector3(0.022f, 0.36f, 0.022f), q);
                }
            }
            // 종을 매단 대들보
            b.Paint(RedDeep);
            b.Box(new Vector3(0, 1.95f, 0), new Vector3(2.0f, 0.15f, 0.17f));
            b.Box(new Vector3(0, 1.95f, 0), new Vector3(0.15f, 0.13f, 2.0f));
            b.Paint(Orange); b.Box(new Vector3(0.45f, 1.95f, 0), new Vector3(0.05f, 0.155f, 0.176f));
            b.Paint(Orange); b.Box(new Vector3(-0.45f, 1.95f, 0), new Vector3(0.05f, 0.155f, 0.176f));
            // 처마 안쪽에 건 등롱
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90 + 45) * Mathf.Deg2Rad;
                var c = new Vector3(Mathf.Sin(a) * 0.98f, 1.42f, Mathf.Cos(a) * 0.98f);
                b.Paint(Ochre, 1.0f); b.Cylinder(c - Vector3.up * 0.12f, c + Vector3.up * 0.12f, 0.085f, 0.085f, 8);
                b.Paint(RedDeep); b.Cylinder(c + Vector3.up * 0.12f, c + Vector3.up * 0.155f, 0.10f, 0.06f, 8);
                b.Cylinder(c - Vector3.up * 0.155f, c - Vector3.up * 0.12f, 0.06f, 0.10f, 8);
            }
            return b.Build("Hall");
        }

        const float Eave = 1.70f, EaveY = 2.04f, ApexY = 3.34f;

        // 사모지붕 한 면의 곡면. u는 가로(-1~1), v는 처마(0)에서 꼭지(1)
        static Vector3 RoofPoint(int side, float u, float v, float lift = 0)
        {
            float corner = Mathf.Pow(Mathf.Abs(u), 3.2f);
            float reach = Eave * (1 - v) * (1 + 0.055f * corner * (1 - v)) + 0.055f;
            float y = EaveY + (ApexY - EaveY) * Mathf.Pow(v, 1.42f) + 0.30f * Mathf.Pow(Mathf.Abs(u), 3.6f) * Mathf.Pow(1 - v, 2.2f);
            var p = new Vector3(u * reach, y + lift, reach);
            return Quaternion.Euler(0, side * 90, 0) * p;
        }

        static Mesh BuildRoof()
        {
            var b = new MeshBuilder();
            const int Rows = 17;
            for (int s = 0; s < 4; s++)
            {
                int side = s;
                // 암키와 바탕
                b.Paint(Tile);
                b.Surface(34, 12, (u, v) => RoofPoint(side, u * 2 - 1, v));
                // 수키와 골. 처마에서 꼭지로 모인다
                for (int k = 0; k < Rows; k++)
                {
                    float u = Mathf.Lerp(-0.94f, 0.94f, k / (float)(Rows - 1));
                    var path = new List<Vector3>();
                    // 가장자리 골은 추녀마루에 먼저 닿는다
                    float x0 = u * Eave;
                    for (int i = 0; i <= 9; i++)
                    {
                        float v = i / 9f;
                        float reach = Eave * (1 - v);
                        float uu = reach < 1e-3f ? 0 : x0 / reach;
                        if (Mathf.Abs(uu) > 1) break;
                        path.Add(RoofPoint(side, uu, v, 0.022f));
                    }
                    if (path.Count < 2) continue;
                    b.Paint(Color.Lerp(Tile, TileEdge, 0.35f));
                    b.Tube(path, t => 0.030f, 6);
                    // 막새
                    b.Paint(TileEdge);
                    var end = path[0];
                    var outward = Quaternion.Euler(0, side * 90, 0) * Vector3.forward;
                    b.Cylinder(end, end + outward * 0.03f, 0.040f, 0.040f, 8);
                }
                // 처마 밑. 서까래와 부연
                b.Paint(Green);
                b.Surface(22, 4, (u, v) =>
                {
                    var p = RoofPoint(side, u * 2 - 1, v * 0.42f, -0.075f);
                    return p;
                }, true);
                for (int k = 0; k < 21; k++)
                {
                    float u = Mathf.Lerp(-0.95f, 0.95f, k / 20f);
                    var a = RoofPoint(side, u, 0.02f, -0.085f);
                    var c = RoofPoint(side, u * 0.92f, 0.42f, -0.10f);
                    b.Paint(RedDeep); b.Cylinder(c, a, 0.026f, 0.024f, 6, false);
                    b.Paint(GreenPale, 0.05f); b.Cylinder(a, a + (a - c).normalized * 0.035f, 0.027f, 0.027f, 6);
                }
                b.Paint(Ochre);
                var rim = new List<Vector3>();
                for (int i = 0; i <= 22; i++) rim.Add(RoofPoint(side, i / 11f - 1, 0f, -0.035f));
                b.Tube(rim, t => 0.020f, 5);
                // 추녀마루. 회를 발라 희다
                var ridge = new List<Vector3>();
                for (int i = 0; i <= 16; i++) ridge.Add(RoofPoint(side, 1, i / 16f * 0.97f, 0.055f));
                b.Paint(Lime);
                b.Tube(ridge, t => Mathf.Lerp(0.055f, 0.045f, t), 7);
                b.Paint(TileEdge);
                b.Tube(ridge.ConvertAll(p => p + Vector3.up * 0.055f), t => 0.026f, 6);
                // 용두
                b.Paint(Tile);
                b.Ball(ridge[0] + Vector3.up * 0.05f, new Vector3(0.075f, 0.095f, 0.075f), 7);
                b.Cylinder(ridge[0] + Vector3.up * 0.08f, ridge[0] + Vector3.up * 0.23f + (ridge[0] - ridge[3]).normalized * 0.09f, 0.04f, 0.012f, 7);
            }
            // 절병통
            b.Paint(TileEdge);
            var prof = new[]
            {
                new Vector2(0.17f, 0f), new Vector2(0.19f, 0.03f), new Vector2(0.12f, 0.08f), new Vector2(0.10f, 0.10f), new Vector2(0.155f, 0.15f), new Vector2(0.165f, 0.20f),
                new Vector2(0.12f, 0.27f), new Vector2(0.07f, 0.30f), new Vector2(0.105f, 0.34f), new Vector2(0.11f, 0.38f), new Vector2(0.075f, 0.43f), new Vector2(0.035f, 0.46f),
                new Vector2(0.05f, 0.50f), new Vector2(0.03f, 0.56f), new Vector2(0.0f, 0.63f)
            };
            var keep = b.M;
            b.M = Matrix4x4.Translate(new Vector3(0, ApexY - 0.04f, 0));
            b.Lathe(prof, 14);
            b.Paint(Ochre, 0.55f);
            b.Ball(new Vector3(0, 0.555f, 0), Vector3.one * 0.052f, 8);
            b.M = keep;
            return b.Build("Roof");
        }

        // 한국 범종: 용뉴와 음통, 상대와 하대, 유곽과 당좌
        static Mesh BuildBell()
        {
            var b = new MeshBuilder();
            b.Paint(Bronze);
            var prof = new[]
            {
                new Vector2(0.0f, -0.14f), new Vector2(0.20f, -0.15f), new Vector2(0.285f, -0.19f), new Vector2(0.310f, -0.26f), new Vector2(0.330f, -0.42f), new Vector2(0.350f, -0.62f),
                new Vector2(0.362f, -0.80f), new Vector2(0.362f, -0.95f), new Vector2(0.350f, -1.06f), new Vector2(0.330f, -1.07f), new Vector2(0.315f, -1.03f), new Vector2(0.325f, -0.8f), new Vector2(0.27f, -0.25f), new Vector2(0, -0.2f)
            };
            var flipped = new List<Vector2>(prof);
            flipped.Reverse();
            b.Lathe(flipped, 36);
            void Band(float y0, float y1, float r0, float r1, Color c)
            {
                b.Paint(c, 0.06f);
                b.Lathe(new[] { new Vector2(r0, y0), new Vector2(r0 + 0.012f, y0 + 0.004f), new Vector2(r1 + 0.012f, y1 - 0.004f), new Vector2(r1, y1) }, 36);
            }
            Band(-1.05f, -0.955f, 0.350f, 0.362f, BronzePale);
            Band(-0.285f, -0.215f, 0.314f, 0.294f, BronzePale);
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90 + 45, 0);
                b.Paint(BronzePale, 0.05f);
                b.Box(q * new Vector3(0, -0.40f, 0.327f), new Vector3(0.20f, 0.17f, 0.012f), q * Quaternion.Euler(-4, 0, 0));
                b.Paint(Bronze);
                for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                    b.Ball(q * new Vector3((c - 1) * 0.058f, -0.35f - r * 0.05f, 0.337f), new Vector3(0.014f, 0.014f, 0.022f), 5);
                // 당좌: 연꽃 모양
                var d = Quaternion.Euler(0, i * 90, 0);
                b.Paint(BronzePale, 0.12f);
                b.Ball(d * new Vector3(0, -0.80f, 0.362f), d * Vector3.forward * 0.012f + new Vector3(0.05f, 0.05f, 0.05f), 7);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * 45 * Mathf.Deg2Rad;
                    b.Ball(d * new Vector3(Mathf.Cos(a) * 0.062f, -0.80f + Mathf.Sin(a) * 0.062f, 0.360f), new Vector3(0.024f, 0.024f, 0.024f), 5);
                }
            }
            // 용뉴
            b.Paint(BronzePale, 0.04f);
            var loop = new List<Vector3>();
            for (int i = 0; i <= 14; i++)
            {
                float a = Mathf.PI * i / 14;
                loop.Add(new Vector3(Mathf.Cos(a) * 0.11f, -0.14f + Mathf.Sin(a) * 0.17f, 0));
            }
            b.Tube(loop, t => 0.026f, 7);
            b.Cylinder(new Vector3(0.0f, -0.15f, -0.09f), new Vector3(0.0f, 0.06f, -0.09f), 0.032f, 0.038f, 9);
            return b.Build("Bell");
        }

        static Mesh BuildLog()
        {
            var b = new MeshBuilder();
            b.Paint(Wood);
            b.Cylinder(new Vector3(-0.42f, -0.80f, 0), new Vector3(0.46f, -0.80f, 0), 0.062f, 0.062f, 12);
            b.Paint(Ochre); b.Cylinder(new Vector3(-0.44f, -0.80f, 0), new Vector3(-0.38f, -0.80f, 0), 0.068f, 0.068f, 12);
            b.Paint(White);
            b.Cylinder(new Vector3(-0.22f, -0.76f, 0), new Vector3(-0.22f, 0.05f, 0), 0.010f, 0.010f, 5);
            b.Cylinder(new Vector3(0.28f, -0.76f, 0), new Vector3(0.28f, 0.05f, 0), 0.010f, 0.010f, 5);
            return b.Build("Striker");
        }

        static Mesh BuildChime()
        {
            var b = new MeshBuilder();
            b.Paint(BronzePale, 0.10f);
            b.Lathe(new[] { new Vector2(0.050f, -0.17f), new Vector2(0.055f, -0.155f), new Vector2(0.042f, -0.08f), new Vector2(0.022f, -0.045f), new Vector2(0, -0.04f) }, 10);
            b.Cylinder(new Vector3(0, -0.045f, 0), new Vector3(0, 0.03f, 0), 0.006f, 0.006f, 4);
            b.Cylinder(new Vector3(0, -0.24f, 0), new Vector3(0, -0.12f, 0), 0.004f, 0.004f, 4);
            // 물고기 바람판
            b.Paint(Ochre, 0.18f);
            b.Ball(new Vector3(0, -0.275f, 0.01f), new Vector3(0.006f, 0.028f, 0.060f), 7);
            b.Box(new Vector3(0, -0.275f, -0.062f), new Vector3(0.006f, 0.050f, 0.028f), Quaternion.Euler(45, 0, 0));
            return b.Build("WindBell");
        }

        static Mesh BuildCloudGong()
        {
            var b = new MeshBuilder();
            b.Paint(White);
            b.Cylinder(new Vector3(-0.10f, -0.12f, 0), new Vector3(-0.10f, 0.02f, 0), 0.007f, 0.007f, 4);
            b.Cylinder(new Vector3(0.10f, -0.12f, 0), new Vector3(0.10f, 0.02f, 0), 0.007f, 0.007f, 4);
            // 구름 모양 청동판. 원 여럿을 붙인 윤곽을 앞뒤로 세운다
            float Edge(float a)
            {
                float r = 0.17f + 0.035f * Mathf.Abs(Mathf.Sin(a * 3 + 0.6f));
                if (Mathf.Sin(a) < -0.2f) r *= 0.92f + 0.10f * Mathf.Cos(a * 2);
                return r;
            }
            const int N = 40;
            for (int f = -1; f <= 1; f += 2)
            {
                b.Paint(Bronze);
                int c = b.Add(new Vector3(0, -0.29f, f * 0.022f), new Vector3(0, 0, f), Vector2.zero);
                for (int i = 0; i <= N; i++)
                {
                    float a = i / (float)N * Mathf.PI * 2, r = Edge(a);
                    b.Paint(i % 4 < 2 ? BronzePale : Bronze, 0.08f);
                    b.Add(new Vector3(Mathf.Cos(a) * r * 1.18f, -0.29f + Mathf.Sin(a) * r, f * 0.014f), new Vector3(0, 0, f), Vector2.one);
                    if (i == N) break;
                    b.T.Add(c); b.T.Add(c + 1 + i); b.T.Add(c + 2 + i);
                }
            }
            b.Paint(BronzePale, 0.15f);
            b.Ball(new Vector3(0, -0.30f, 0), new Vector3(0.05f, 0.05f, 0.034f), 8);
            return b.Build("CloudGong");
        }

        static Mesh BuildFish()
        {
            var b = new MeshBuilder();
            b.Paint(White);
            b.Cylinder(new Vector3(-0.20f, -0.26f, 0), new Vector3(-0.20f, 0.02f, 0), 0.007f, 0.007f, 4);
            b.Cylinder(new Vector3(0.18f, -0.26f, 0), new Vector3(0.18f, 0.02f, 0), 0.007f, 0.007f, 4);
            var spine = new List<Vector3>();
            for (int i = 0; i <= 14; i++)
            {
                float t = i / 14f;
                spine.Add(new Vector3(Mathf.Lerp(-0.40f, 0.36f, t), -0.36f + Mathf.Sin(t * Mathf.PI) * 0.02f, 0));
            }
            b.Paint(Orange, 0.05f);
            b.Tube(spine, t => 0.012f + 0.105f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(t * 0.94f + 0.03f) * Mathf.PI), 0.7f) * Mathf.Lerp(0.72f, 1.05f, t), 12);
            b.Paint(Blue, 0.05f);
            for (int k = 0; k < 5; k++) b.Ball(new Vector3(-0.22f + k * 0.10f, -0.36f, 0), new Vector3(0.014f, 0.108f, 0.108f) * Mathf.Lerp(0.72f, 1.0f, k / 4f), 7);
            b.Paint(Green); // 꼬리와 지느러미
            b.Box(new Vector3(-0.45f, -0.31f, 0), new Vector3(0.14f, 0.07f, 0.02f), Quaternion.Euler(0, 0, 35 + 90));
            b.Box(new Vector3(-0.45f, -0.41f, 0), new Vector3(0.14f, 0.07f, 0.02f), Quaternion.Euler(0, 0, -35 + 90));
            b.Box(new Vector3(0.02f, -0.23f, 0), new Vector3(0.22f, 0.05f, 0.018f), Quaternion.Euler(0, 0, -8));
            b.Paint(White, 0.2f);
            b.Ball(new Vector3(0.27f, -0.335f, 0.075f), Vector3.one * 0.024f, 6);
            b.Ball(new Vector3(0.27f, -0.335f, -0.075f), Vector3.one * 0.024f, 6);
            b.Paint(Ochre, 0.5f); // 입에 문 여의주
            b.Ball(new Vector3(0.39f, -0.355f, 0), Vector3.one * 0.034f, 7);
            return b.Build("WoodenFish");
        }

        static Mesh BuildDrum()
        {
            var b = new MeshBuilder();
            b.Paint(RedDeep);
            b.Box(new Vector3(0, 0.0f, 0), new Vector3(0.42f, 0.05f, 0.40f));
            b.Box(new Vector3(0, 0.10f, 0.17f), new Vector3(0.10f, 0.20f, 0.05f));
            b.Box(new Vector3(0, 0.10f, -0.17f), new Vector3(0.10f, 0.20f, 0.05f));
            var keep = b.M;
            b.M = Matrix4x4.TRS(new Vector3(0, 0.38f, 0), Quaternion.Euler(0, 0, 90), Vector3.one);
            b.Paint(Red);
            b.Lathe(new[] { new Vector2(0.225f, -0.19f), new Vector2(0.262f, -0.09f), new Vector2(0.27f, 0), new Vector2(0.262f, 0.09f), new Vector2(0.225f, 0.19f) }, 22);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Paint(White);
                b.Cylinder(new Vector3(0, s * 0.185f, 0), new Vector3(0, s * 0.196f, 0), 0.226f, 0.222f, 22);
                b.Paint(Ochre, 0.1f);
                for (int k = 0; k < 18; k++)
                {
                    float a = k * 20 * Mathf.Deg2Rad;
                    b.Ball(new Vector3(Mathf.Cos(a) * 0.236f, s * 0.170f, Mathf.Sin(a) * 0.236f), Vector3.one * 0.013f, 5);
                }
                // 태극
                b.Paint(Orange, 0.05f); b.Ball(new Vector3(0.05f, s * 0.198f, 0), new Vector3(0.05f, 0.004f, 0.09f), 8);
                b.Paint(Blue, 0.05f); b.Ball(new Vector3(-0.05f, s * 0.198f, 0), new Vector3(0.05f, 0.004f, 0.09f), 8);
            }
            b.M = keep;
            return b.Build("Drum");
        }

        // ─── 움직임 ───────────────────────────────────────────────────

        float HeightFor(int act, int stones)
        {
            act = Mathf.Clamp(act, 0, 5);
            if (act >= 5) return Shown[5];
            return Mathf.Lerp(Shown[act], Shown[act + 1], stones / 4f);
        }

        public void Snap()
        {
            var g = _host.Game;
            _target = HeightFor(g.Perm.act, g.Perm.stones);
            _height = _target;
        }

        /// <summary>막 연출용. 잠깐 가라앉은 높이에서 다시 떠오르게 한다.</summary>
        public void Retarget()
        {
            var g = _host.Game;
            _target = HeightFor(g.Perm.act, g.Perm.stones);
        }

        public void OnEvent(in GameEvent e)
        {
            switch (e.Kind)
            {
                case GameEventKind.WindGust: _swing[0] = 1; _glow[0] = 1; break;
                case GameEventKind.RainStart: _swing[1] = 1; _glow[1] = 1; break;
                case GameEventKind.KoiCalled: _swing[2] = 1; _glow[2] = 1; break;
                case GameEventKind.DrumBeat: _swing[3] = 1; _glow[3] = 1; break;
                case GameEventKind.BellRung: _logPush = 1; _swing[4] = 1; _glow[4] = 1.6f; break;
            }
        }

        public void Tick(float dt)
        {
            var g = _host.Game;
            Size = 1 + 0.07f * g.Perm.act;
            bool rising = Rising;
            _height = Mathf.MoveTowards(_height, _target, dt * 0.34f);
            _rumble = Mathf.MoveTowards(_rumble, rising ? 1 : 0, dt * 2);
            float t = _host.ViewTime;
            var shake = g.Data.settings.reduceMotion ? Vector3.zero
                : new Vector3(Mathf.Sin(t * 41), 0, Mathf.Sin(t * 37 + 1)) * (_rumble * 0.012f);
            _root.localPosition = new Vector3(0, (_height - Top) * Size, 0) + shake;
            _root.localScale = Vector3.one * Size;
            _root.localRotation = Quaternion.Euler(0, 24, 0);
            // 물에 앉은 자리에 그늘을 깔아 연꽃밭에서 떠 보이지 않게 한다
            _host.Lake.Extra.Add(new LakeView.Decal { At = Vector2.zero, Size = 3.1f * Size, Kind = 1, Color = Palette.StoneShade, Power = 0.7f * Mathf.Clamp01((_height - 0.3f) / 1.2f) });
            if (rising && Random.value < dt * 16)
            {
                float a = Random.value * Mathf.PI * 2, r = 1.5f * Size * Random.Range(0.3f, 1.05f);
                var p = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                _host.Lake.AddRing(p, 0.2f, 2.6f, 1.5f, 0.06f, 0.8f, Palette.Lin(Palette.Wash) * 1.6f);
                _host.Lake.Burst(new Vector3(p.x, 0.05f, p.y), 3, 1.3f, Palette.Lin(0xCFE0F4) * 0.8f, 0.07f, 0.7f);
            }

            for (int i = 0; i < 5; i++)
            {
                _swing[i] = Mathf.Max(0, _swing[i] - dt * (i == 4 ? 0.28f : 0.45f));
                _glow[i] = Mathf.Max(0, _glow[i] - dt * 0.6f);
            }
            for (int i = 0; i < _chimes.Count; i++)
            {
                float idle = Mathf.Sin(t * 1.1f + i * 1.7f) * 5;
                _chimes[i].localRotation = Quaternion.Euler(idle + Mathf.Sin(t * 7 + i) * _swing[0] * 22, t * 14 + i * 90, Mathf.Sin(t * 6.1f + i * 2) * _swing[0] * 20);
            }
            _instr[1].localRotation = Quaternion.Euler(Mathf.Sin(t * 6.5f) * _swing[1] * 16 + Mathf.Sin(t * 0.8f) * 2, 0, 0);
            _instr[2].localRotation = Quaternion.Euler(Mathf.Sin(t * 5.8f) * _swing[2] * 14 + Mathf.Sin(t * 0.7f + 1) * 2, 0, 0);
            float beat = _swing[3] > 0.8f ? (_swing[3] - 0.8f) * 5 : 0;
            _instr[3].localScale = Vector3.one * (1 + beat * 0.08f);
            _logPush = Mathf.Max(0, _logPush - dt * 1.4f);
            float push = _logPush > 0.7f ? (1 - _logPush) / 0.3f : _logPush / 0.7f;
            _log.localPosition = new Vector3(0.92f - push * 0.15f, 1.86f, 0);
            _bell.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 3.4f) * _swing[4] * 2.6f);

            float lit = Mathf.Clamp01(_height / Top);
            Emit(_hall, Palette.Lin(0xFFB45A), 0.9f + lit * 2.2f + Mathf.Sin(t * 5.1f) * 0.08f, 0.25f, 0.45f);
            Emit(_roof, Palette.Lin(0xFFC978), 0.8f + lit, 0.35f, 0.4f);
            Emit(_bellR, Palette.Lin(0xFFC25A), 1.2f + _glow[4] * 14, 0.65f, 0.5f);
            for (int i = 0; i < 4; i++)
                if (_instrR[i] != null) Emit(_instrR[i], Palette.Lin(0xFFD07A), 1 + _glow[i] * 7, 0.5f, 0.3f);
            for (int i = 1; i < 4; i++) _instr[i].gameObject.SetActive(g.InstrumentUnlocked(i));
        }

        void Emit(MeshRenderer r, Color c, float gain, float gloss, float grain)
        {
            _props.Clear();
            _props.SetColor(IdEmitColor, c);
            _props.SetFloat(IdEmit, gain);
            _props.SetFloat(IdGloss, gloss);
            _props.SetFloat(IdGrain, grain);
            r.SetPropertyBlock(_props);
        }
    }
}
