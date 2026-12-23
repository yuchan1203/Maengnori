using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Maengnori.Core;

namespace Maengnori
{
    /// <summary>잉어와 손님(두루미, 불나비, 제비), 그리고 엔딩의 풍등.</summary>
    public sealed class CreatureView : MonoBehaviour
    {
        const int MaxKoi = 14, MaxLanterns = 420;

        static readonly int IdGlow = Shader.PropertyToID("_Glow"), IdPhase = Shader.PropertyToID("_Phase"), IdBend = Shader.PropertyToID("_Bend"), IdFlap = Shader.PropertyToID("_Flap"), IdTint = Shader.PropertyToID("_Tint");
        static readonly int IdLanterns = Shader.PropertyToID("_Lanterns");

        [StructLayout(LayoutKind.Sequential)]
        struct LanternData
        {
            public Vector3 Pos;
            public float Scale;
            public Vector3 Color;
            public float Seed;
            public float Light;
            public Vector3 Pad;
        }

        struct LanternState
        {
            public Vector3 P, V;
            public float Age, Delay, Seed, Scale, Light;
            public Color C;
        }

        GameHost _host;
        MaterialPropertyBlock _props;
        readonly List<Transform> _koi = new List<Transform>();
        readonly List<MeshRenderer> _koiR = new List<MeshRenderer>();
        readonly float[] _koiShown = new float[MaxKoi];
        Transform _visitor;
        MeshRenderer _visitorR;
        MeshFilter _visitorF;
        Mesh _crane, _moth, _swallow, _lantern;
        float _visitorShown;
        int _visitorKind = -1;
        Vector3 _visitorLast;
        GraphicsBuffer _lanternBuf;
        readonly LanternData[] _lanternData = new LanternData[MaxLanterns];
        readonly List<LanternState> _lanterns = new List<LanternState>();
        MaterialPropertyBlock _lanternProps;

        public int LanternCount => _lanterns.Count;

        public void Init(GameHost host)
        {
            _host = host;
            _props = new MaterialPropertyBlock();
            var koi = BuildKoi();
            for (int i = 0; i < MaxKoi; i++)
            {
                var r = Make("Koi " + (i + 1), koi);
                _koi.Add(r.transform);
                _koiR.Add(r);
                r.gameObject.SetActive(false);
            }
            _crane = BuildBird(1.0f, 0.62f, 0.55f, Palette.Hex(0xF3F1EA), Palette.Hex(0x22262E), Palette.Vermilion, false);
            _swallow = BuildBird(0.62f, 0.20f, 0f, Palette.Hex(0x2E4C86), Palette.Hex(0x18243E), Palette.Vermilion, true);
            _moth = BuildMoth();
            _visitorR = Make("Visitor", _crane);
            _visitor = _visitorR.transform;
            _visitorF = _visitor.GetComponent<MeshFilter>();
            _visitor.gameObject.SetActive(false);
            _lantern = BuildLantern();
            _lanternBuf = new GraphicsBuffer(GraphicsBuffer.Target.Structured, MaxLanterns, 48);
            _lanternProps = new MaterialPropertyBlock();
            _lanternProps.SetBuffer(IdLanterns, _lanternBuf);
        }

        void OnDestroy() => _lanternBuf?.Dispose();

        MeshRenderer Make(string label, Mesh mesh)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _host.Art.creature;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        // ─── 모양 ─────────────────────────────────────────────────────

        static Mesh BuildKoi()
        {
            var b = new MeshBuilder();
            var spine = new List<Vector3>();
            const int N = 14;
            for (int i = 0; i <= N; i++) spine.Add(new Vector3(0, 0, Mathf.Lerp(-0.42f, 0.40f, i / (float)N)));
            float Rad(float t) => 0.010f + 0.092f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(t * 0.93f + 0.045f) * Mathf.PI), 0.72f) * Mathf.Lerp(0.55f, 1.1f, t);
            // 몸통을 토막마다 다른 색으로. 흰 바탕에 붉은 무늬
            int sides = 10, start = 0;
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N;
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2;
                    float back = Mathf.Sin(a);
                    float pat = Mathf.Sin(t * 13 + 0.7f) + Mathf.Sin(t * 5 + a * 2) * 0.6f;
                    b.Paint(back > 0.05f && pat > 0.25f ? Palette.Vermilion : Palette.Hex(0xF6EEDF), 0.5f);
                    var n = new Vector3(Mathf.Cos(a), back, 0);
                    b.Add(spine[i] + Vector3.Scale(n, new Vector3(Rad(t) * 0.86f, Rad(t), 1)), n, Vector2.zero);
                }
            }
            for (int i = 0; i < N; i++)
            for (int s = 0; s < sides; s++)
            {
                int k = start + i * (sides + 1) + s;
                b.T.Add(k); b.T.Add(k + sides + 1); b.T.Add(k + sides + 2);
                b.T.Add(k); b.T.Add(k + sides + 2); b.T.Add(k + 1);
            }
            b.Paint(Palette.Hex(0xFFC9B4), 0.8f);
            // 꼬리지느러미와 가슴지느러미
            b.Quad(new Vector3(0, 0.01f, -0.38f), new Vector3(0.0f, 0.0f, -0.46f), new Vector3(0.17f, 0.015f, -0.68f), new Vector3(0.05f, 0.012f, -0.50f));
            b.Quad(new Vector3(0, 0.01f, -0.38f), new Vector3(0.0f, 0.0f, -0.46f), new Vector3(-0.17f, 0.015f, -0.68f), new Vector3(-0.05f, 0.012f, -0.50f));
            for (int s = -1; s <= 1; s += 2)
                b.Quad(new Vector3(s * 0.07f, 0, 0.20f), new Vector3(s * 0.24f, -0.01f, 0.12f), new Vector3(s * 0.20f, -0.01f, 0.02f), new Vector3(s * 0.07f, 0, 0.10f));
            b.Quad(new Vector3(0, 0.08f, 0.12f), new Vector3(0, 0.155f, 0.0f), new Vector3(0, 0.12f, -0.16f), new Vector3(0, 0.06f, -0.14f));
            return b.Build("Koi");
        }

        static Mesh BuildBird(float span, float neck, float legs, Color body, Color tip, Color accent, bool fork)
        {
            var b = new MeshBuilder();
            b.Paint(body, 0.6f);
            b.Ball(Vector3.zero, new Vector3(0.10f, 0.09f, 0.26f) * (0.7f + span * 0.3f), 9);
            if (neck > 0.3f)
            {
                var path = new List<Vector3>();
                for (int i = 0; i <= 8; i++)
                {
                    float t = i / 8f;
                    path.Add(new Vector3(0, Mathf.Sin(t * 2.6f) * 0.06f, 0.20f + t * neck));
                }
                b.Tube(path, t => Mathf.Lerp(0.055f, 0.026f, t), 7);
                b.Ball(path[8], new Vector3(0.04f, 0.042f, 0.06f), 7);
                b.Paint(accent, 1f);
                b.Ball(path[8] + new Vector3(0, 0.032f, 0.0f), new Vector3(0.028f, 0.016f, 0.036f), 6);
                b.Paint(Palette.Wash, 0.3f);
                b.Cylinder(path[8] + Vector3.forward * 0.04f, path[8] + Vector3.forward * 0.22f, 0.014f, 0.003f, 6);
            }
            else
            {
                b.Ball(new Vector3(0, 0.02f, 0.22f), Vector3.one * 0.07f, 7);
                b.Paint(accent, 1f);
                b.Ball(new Vector3(0, -0.015f, 0.265f), Vector3.one * 0.04f, 6);
            }
            if (legs > 0)
            {
                b.Paint(tip, 0.2f);
                b.Cylinder(new Vector3(0.025f, -0.02f, -0.20f), new Vector3(0.02f, -0.05f, -0.20f - legs), 0.010f, 0.007f, 5);
                b.Cylinder(new Vector3(-0.025f, -0.02f, -0.20f), new Vector3(-0.02f, -0.05f, -0.20f - legs), 0.010f, 0.007f, 5);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                int side = s;
                int first = b.P.Count;
                b.Paint(body, 0.7f);
                b.Surface(10, 5, (u, v) =>
                {
                    float x = u * span;
                    float lead = 0.12f + 0.10f * Mathf.Sin(u * 2.4f) - u * u * 0.16f;
                    float chord = Mathf.Lerp(0.32f, 0.12f, u) * (1 + 0.18f * Mathf.Abs(Mathf.Sin(u * 16)) * v * u) * (fork ? 0.62f : 1);
                    return new Vector3(side * (0.05f + x), 0.03f + Mathf.Sin(u * 1.5f) * 0.05f, lead - v * chord);
                });
                Color dark = tip.linear;
                for (int i = first; i < b.P.Count; i++)
                    if (b.U[i].x > 0.62f || b.U[i].y > 0.75f) b.C[i] = new Color(dark.r, dark.g, dark.b, 0.15f);
            }
            b.Paint(fork ? tip : body, 0.4f);
            if (fork)
                for (int s = -1; s <= 1; s += 2)
                    b.Quad(new Vector3(s * 0.02f, 0, -0.18f), new Vector3(s * 0.05f, 0, -0.22f), new Vector3(s * 0.13f, 0.01f, -0.50f), new Vector3(s * 0.045f, 0, -0.30f));
            else b.Quad(new Vector3(0.05f, 0, -0.20f), new Vector3(0.07f, 0, -0.34f), new Vector3(-0.07f, 0, -0.34f), new Vector3(-0.05f, 0, -0.20f));
            return b.Build("Bird");
        }

        static Mesh BuildMoth()
        {
            var b = new MeshBuilder();
            b.Paint(Palette.Hex(0x7A3A24), 0.5f);
            b.Ball(Vector3.zero, new Vector3(0.026f, 0.026f, 0.15f), 8);
            for (int s = -1; s <= 1; s += 2)
            {
                int side = s;
                b.Cylinder(new Vector3(side * 0.01f, 0.01f, 0.13f), new Vector3(side * 0.08f, 0.05f, 0.25f), 0.005f, 0.003f, 4);
                for (int k = 0; k < 2; k++)
                {
                    int first = b.P.Count;
                    float size = k == 0 ? 0.40f : 0.28f, ang = (k == 0 ? 28 : -38) * Mathf.Deg2Rad;
                    b.Surface(9, 6, (u, v) =>
                    {
                        float a = ang + (v - 0.5f) * 1.35f;
                        float r = u * size * (0.80f + 0.20f * Mathf.Cos((v - 0.5f) * 5)) ;
                        return new Vector3(side * (0.015f + Mathf.Cos(a) * r), 0.01f, Mathf.Sin(a) * r);
                    });
                    for (int i = first; i < b.P.Count; i++)
                    {
                        float u = b.U[i].x;
                        Color c = (u > 0.86f ? Palette.Hex(0x5A1E16) : u > 0.45f && u < 0.66f ? Palette.Gold : Palette.Vermilion).linear;
                        c.a = u > 0.86f ? 0.2f : 1.1f;
                        b.C[i] = c;
                    }
                }
            }
            return b.Build("Moth");
        }

        static Mesh BuildLantern()
        {
            var b = new MeshBuilder();
            // 위가 둥글고 아래가 좁은 한지 풍등
            var prof = new[]
            {
                new Vector2(0.20f, 0), new Vector2(0.23f, 0.10f), new Vector2(0.285f, 0.28f), new Vector2(0.31f, 0.46f), new Vector2(0.29f, 0.60f), new Vector2(0.20f, 0.70f), new Vector2(0, 0.74f)
            };
            b.Lathe(prof, 14);
            return b.Build("SkyLantern");
        }

        // ─── 움직임 ───────────────────────────────────────────────────

        public void Tick(float dt)
        {
            var g = _host.Game;
            int koi = Mathf.Min(MaxKoi, g.KoiCount);
            double time = g.Stats.playSeconds;
            for (int i = 0; i < MaxKoi; i++)
            {
                _koiShown[i] = Mathf.MoveTowards(_koiShown[i], i < koi ? 1 : 0, dt * 0.9f);
                bool on = _koiShown[i] > 0.01f;
                if (_koi[i].gameObject.activeSelf != on) _koi[i].gameObject.SetActive(on);
                if (!on) continue;
                g.KoiPosition(i, time, out float x, out float y, out float heading);
                _koi[i].position = new Vector3(x, Mathf.Lerp(-0.4f, 0.015f, _koiShown[i]) + Mathf.Sin((float)time * 1.3f + i) * 0.02f, y);
                _koi[i].rotation = Quaternion.Euler(0, 90 - heading * Mathf.Rad2Deg, 0);
                _koi[i].localScale = Vector3.one * (1.15f + 0.25f * ((i * 7) % 5) / 4f);
                Set(_koiR[i], Color.white, 0.55f, i * 1.7f, 0.20f, 0);
            }

            var v = g.Visitor;
            _visitorShown = Mathf.MoveTowards(_visitorShown, v.Active ? 1 : 0, dt * (v.Active ? 1.4f : 3f));
            bool shown = _visitorShown > 0.01f;
            if (_visitor.gameObject.activeSelf != shown) _visitor.gameObject.SetActive(shown);
            if (!shown) return;
            if (v.Active)
            {
                if (_visitorKind != (int)v.Kind)
                {
                    _visitorKind = (int)v.Kind;
                    _visitorF.sharedMesh = v.Kind == VisitorKind.Bounty ? _crane : v.Kind == VisitorKind.Pulse ? _moth : _swallow;
                    _visitorLast = new Vector3(v.X, 0, v.Y);
                }
                float bob = Mathf.Sin(_host.ViewTime * (v.Kind == VisitorKind.Pulse ? 3.4f : 1.6f)) * (v.Kind == VisitorKind.Pulse ? 0.28f : 0.12f);
                var at = new Vector3(v.X, 0.95f + bob, v.Y);
                var flat = new Vector3(at.x - _visitorLast.x, 0, at.z - _visitorLast.z);
                if (flat.sqrMagnitude > 1e-7f)
                    _visitor.rotation = Quaternion.Slerp(_visitor.rotation, Quaternion.LookRotation(flat.normalized, Vector3.up), 1 - Mathf.Exp(-dt * 6));
                _visitorLast = at;
                _visitor.position = at;
                if (Random.value < dt * 22)
                    _host.Lake.Mote(at + Random.insideUnitSphere * 0.2f, new Vector3(0, -0.25f, 0), Palette.Lin(v.Kind == VisitorKind.Pulse ? 0xFF8A5A : 0xFFE7B0) * 1.6f, 0.07f, 1.4f);
                _host.Lake.Extra.Add(new LakeView.Decal { At = new Vector2(at.x, at.z), Size = 1.5f, Kind = 3, Color = Palette.Lin(0xFFE7B0), Power = 0.35f * _visitorShown });
                _host.Lake.Focus(new Vector2(at.x, at.z + 0.35f), 1.8f, 0.6f * _visitorShown);
            }
            else _visitor.position += Vector3.up * dt * 4;
            float s = _visitorKind == 1 ? 1.7f : _visitorKind == 2 ? 1.35f : 1.15f;
            _visitor.localScale = Vector3.one * s * _visitorShown;
            Set(_visitorR, Color.white, 0.8f, 0, 0, _visitorKind == 1 ? 1.9f : _visitorKind == 2 ? 0.9f : 0.5f);
        }

        void Set(MeshRenderer r, Color tint, float glow, float phase, float bend, float flap)
        {
            _props.Clear();
            _props.SetColor(IdTint, tint);
            _props.SetFloat(IdGlow, glow);
            _props.SetFloat(IdPhase, phase);
            _props.SetFloat(IdBend, bend);
            _props.SetFloat(IdFlap, flap);
            r.SetPropertyBlock(_props);
        }

        // ─── 풍등 ─────────────────────────────────────────────────────

        public void ReleaseLantern(Vector3 at, Color c, float delay = 0, float scale = 1)
        {
            if (_lanterns.Count >= MaxLanterns) return;
            _lanterns.Add(new LanternState
            {
                P = at, V = new Vector3(Random.Range(-0.10f, 0.10f), Random.Range(0.42f, 0.70f), Random.Range(0.02f, 0.26f)),
                Delay = delay, Seed = Random.value, Scale = scale * Random.Range(0.85f, 1.2f), C = c
            });
        }

        public void ClearLanterns() => _lanterns.Clear();

        public void TickLanterns(float dt)
        {
            for (int i = 0; i < _lanterns.Count; i++)
            {
                var l = _lanterns[i];
                if (l.Delay > 0) { l.Delay -= dt; _lanterns[i] = l; continue; }
                l.Age += dt;
                l.Light = Mathf.Clamp01(l.Age / 1.4f);
                float lift = Mathf.Clamp01(l.Age / 4f);
                float t = _host.ViewTime * 0.4f + l.Seed * 20;
                l.P += (l.V * lift + new Vector3(Mathf.Sin(t), 0, Mathf.Cos(t * 0.8f)) * 0.10f) * dt;
                _lanterns[i] = l;
            }
        }

        public void Draw()
        {
            int n = 0;
            for (int i = 0; i < _lanterns.Count && n < MaxLanterns; i++)
            {
                var l = _lanterns[i];
                if (l.Delay > 0) continue;
                _lanternData[n++] = new LanternData
                {
                    Pos = l.P, Scale = l.Scale * Mathf.SmoothStep(0, 1, Mathf.Clamp01(l.Age / 1.1f)), Color = new Vector3(l.C.r, l.C.g, l.C.b),
                    Seed = l.Seed, Light = l.Light * 1.9f
                };
            }
            if (n == 0) return;
            _lanternBuf.SetData(_lanternData, 0, 0, n);
            var rp = new RenderParams(_host.Art.lantern)
            {
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 400), matProps = _lanternProps,
                shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false
            };
            Graphics.RenderMeshPrimitives(rp, _lantern, 0, n);
        }
    }
}
