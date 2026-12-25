using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Maengnori.Core;

namespace Maengnori
{
    /// <summary>
    /// 노래를 못 끝낸 이의 조각배. 달 아래 배에 앉아 대금을 부는 옛 그림의 사람이다.
    /// 배가 드는 자리의 연꽃은 물 밑으로 비켜나고, 그 앞에 음마다 하나씩 큰 꽃이 뜬다.
    /// </summary>
    public sealed class BoatView : MonoBehaviour
    {
        static readonly Color Plank = Palette.Hex(0x4A3626), PlankPale = Palette.Hex(0x7A5C40), Cloth = Palette.Hex(0xE9E4D8), ClothShade = Palette.Hex(0xB8B4AC);
        static readonly Color Straw = Palette.Hex(0xC9AE78), StrawDark = Palette.Hex(0x7C6238), Bamboo = Palette.Hex(0xA98A48), Skin = Palette.Hex(0xC79A78), Ink = Palette.Hex(0x15171C);

        static readonly int IdEmit = Shader.PropertyToID("_EmitGain"), IdEmitColor = Shader.PropertyToID("_Emit"), IdWet = Shader.PropertyToID("_Wet"), IdGrain = Shader.PropertyToID("_Grain");

        GameHost _host;
        Transform _boat, _man, _arms;
        MaterialPropertyBlock _props;
        float _here, _wake, _yaw, _lift, _beat, _bow;
        Vector3 _last;
        // 꽃마다 마지막으로 울린 뒤 지난 시간
        readonly float[] _rang = new float[LakeParams.Tones];

        /// <summary>대금의 끝. 가락이 여기서 나온다.</summary>
        Vector3 Mouth => _arms.TransformPoint(new Vector3(0.10f, 0.52f, 0.20f));

        public void Init(GameHost host)
        {
            _host = host;
            _props = new MaterialPropertyBlock();
            _boat = new GameObject("Boat").transform;
            _boat.SetParent(transform, false);
            Part("Hull", BuildHull(), _boat);
            _man = Part("Singer", BuildMan(), _boat);
            _man.localPosition = new Vector3(-0.12f, 0.10f, 0);
            _arms = Part("Flute", BuildArms(), _man);
            _boat.gameObject.SetActive(false);
            for (int i = 0; i < _rang.Length; i++) _rang[i] = 99;
        }

        Transform Part(string label, Mesh mesh, Transform parent)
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
            // 달빛만으로는 흰옷이 물에 묻힌다. 등롱이 비추는 만큼 스스로 밝힌다
            _props.SetFloat(IdEmit, 1);
            _props.SetColor(IdEmitColor, Palette.Lin(0xFFD9A0));
            _props.SetFloat(IdWet, 0.35f);
            _props.SetFloat(IdGrain, 0.30f);
            r.SetPropertyBlock(_props);
            return go.transform;
        }

        // ─── 짓기 ─────────────────────────────────────────────────────

        // 바닥이 평평하고 앞뒤가 넓적한 나룻배. u는 고물(-1)에서 이물(1), v는 바닥(0)에서 뱃전(1)
        static Vector3 Side(float u, float v, int s, float inset)
        {
            float a = Mathf.Pow(Mathf.Abs(u), 2.4f), half = 0.37f * (1 - 0.34f * a) - inset;
            float low = -0.09f + 0.20f * a, high = 0.17f + 0.15f * a;
            return new Vector3(u * Mathf.Lerp(1.10f, 1.34f, v), Mathf.Lerp(low, high, v), s * half * Mathf.Lerp(0.74f, 1, v));
        }

        static Mesh BuildHull()
        {
            var b = new MeshBuilder();
            for (int k = -1; k <= 1; k += 2)
            {
                int s = k;
                // 삼판 석 장. 판마다 조금 다른 빛깔
                for (int p = 0; p < 3; p++)
                {
                    float v0 = p / 3f, v1 = (p + 1) / 3f;
                    b.Paint(Color.Lerp(Plank, PlankPale, p * 0.30f), 0.02f);
                    b.Surface(22, 1, (u, v) => Side(u * 2 - 1, Mathf.Lerp(v0, v1, v), s, -0.012f * (1 - v)));
                }
                b.Paint(Plank);
                b.Surface(22, 1, (u, v) => Side(u * 2 - 1, v, s, 0.035f));
                // 뱃전
                b.Paint(PlankPale, 0.04f);
                b.Surface(22, 1, (u, v) => Side(u * 2 - 1, 1, s, Mathf.Lerp(-0.02f, 0.05f, v)) + Vector3.up * 0.012f);
            }
            // 바닥과 앞뒤의 넓적한 막이
            b.Paint(Plank);
            b.Surface(18, 1, (u, v) => { var q = Side(u * 2 - 1, 0.10f, 1, 0.02f); return new Vector3(q.x, q.y + 0.02f, Mathf.Lerp(-q.z, q.z, v)); });
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = Side(s, 0, 1, 0), c = Side(s, 1, 1, 0);
                b.Paint(Color.Lerp(Plank, PlankPale, 0.5f), 0.02f);
                b.Quad(a, c, new Vector3(c.x, c.y, -c.z), new Vector3(a.x, a.y, -a.z));
            }
            // 멍에
            b.Paint(PlankPale, 0.03f);
            foreach (float u in new[] { -0.72f, 0.42f, 0.80f })
            {
                var q = Side(u, 0.86f, 1, 0);
                b.Box(new Vector3(q.x, q.y, 0), new Vector3(0.075f, 0.05f, q.z * 2 + 0.05f));
            }
            // 고물에 걸어 둔 노
            b.Paint(PlankPale, 0.03f);
            b.Cylinder(new Vector3(-0.78f, 0.36f, 0.10f), new Vector3(-1.86f, 0.02f, 0.34f), 0.018f, 0.022f, 6);
            b.Box(new Vector3(-1.98f, -0.02f, 0.37f), new Vector3(0.34f, 0.014f, 0.09f), Quaternion.Euler(0, 12, 17));
            // 이물에 단 등롱
            b.Paint(Plank);
            b.Cylinder(new Vector3(1.02f, 0.24f, 0), new Vector3(1.10f, 0.86f, 0), 0.016f, 0.012f, 6);
            b.Cylinder(new Vector3(1.10f, 0.86f, 0), new Vector3(1.24f, 0.84f, 0), 0.010f, 0.008f, 5);
            b.Paint(Palette.Hex(0xE8C68A), 1.5f);
            b.Cylinder(new Vector3(1.24f, 0.56f, 0), new Vector3(1.24f, 0.76f, 0), 0.068f, 0.068f, 10);
            b.Paint(Ink);
            b.Cylinder(new Vector3(1.24f, 0.76f, 0), new Vector3(1.24f, 0.80f, 0), 0.078f, 0.03f, 10);
            b.Cylinder(new Vector3(1.24f, 0.53f, 0), new Vector3(1.24f, 0.56f, 0), 0.04f, 0.074f, 10);
            return b.Build("Boat");
        }

        static Mesh BuildMan()
        {
            var b = new MeshBuilder();
            // 책상다리로 앉은 흰 두루마기
            b.Paint(ClothShade, 0.05f);
            b.Ball(new Vector3(0, 0.07f, 0.05f), new Vector3(0.33f, 0.10f, 0.24f), 9);
            b.Paint(Cloth, 0.10f);
            var keep = b.M;
            b.M = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(1.08f, 1, 0.86f));
            b.Lathe(new[] { new Vector2(0.27f, 0.03f), new Vector2(0.235f, 0.14f), new Vector2(0.185f, 0.27f), new Vector2(0.175f, 0.36f), new Vector2(0.15f, 0.43f), new Vector2(0.06f, 0.485f) }, 16, 0.03f);
            b.Paint(Ink);
            b.Lathe(new[] { new Vector2(0.196f, 0.235f), new Vector2(0.200f, 0.25f), new Vector2(0.194f, 0.268f) }, 16);
            b.M = keep;
            b.Paint(Skin, 0.05f);
            b.Cylinder(new Vector3(0, 0.46f, 0.01f), new Vector3(0, 0.52f, 0.02f), 0.045f, 0.042f, 8);
            b.Ball(new Vector3(0, 0.565f, 0.025f), new Vector3(0.075f, 0.09f, 0.08f), 9);
            // 턱수염
            b.Paint(Ink);
            b.Ball(new Vector3(0, 0.505f, 0.085f), new Vector3(0.028f, 0.050f, 0.022f), 6);
            // 삿갓. 챙이 넓은 갈대 고깔에 테를 두 줄 둘렀다
            Vector2[] Hat(float from, float to, float lift)
            {
                var p = new Vector2[4];
                for (int i = 0; i < 4; i++)
                {
                    float t = Mathf.Lerp(from, to, i / 3f);
                    p[i] = new Vector2(0.35f * (1 - t) + 0.004f, 0.565f + 0.225f * Mathf.Pow(t, 0.86f) + lift);
                }
                return p;
            }
            b.Paint(Straw, 0.12f);
            b.Lathe(Hat(0, 1, 0), 22, 0.012f);
            b.Paint(StrawDark, 0.03f);
            b.Lathe(Hat(0, 0.07f, 0.004f), 22);
            b.Lathe(Hat(0.44f, 0.50f, 0.004f), 22);
            b.Lathe(Hat(0.90f, 1, 0.005f), 12);
            b.Paint(StrawDark);
            b.Lathe(new[] { new Vector2(0.34f, 0.560f), new Vector2(0.08f, 0.60f) }, 18);
            return b.Build("Singer");
        }

        /// <summary>두 소매와 옆으로 비껴 든 대금. 받을 때에는 함께 무릎으로 내린다.</summary>
        static Mesh BuildArms()
        {
            var b = new MeshBuilder();
            Vector3 lip = new Vector3(-0.03f, 0.53f, 0.125f), end = new Vector3(0.60f, 0.50f, 0.165f);
            Vector3 near = Vector3.Lerp(lip, end, 0.40f), far = Vector3.Lerp(lip, end, 0.72f);
            b.Paint(Cloth, 0.10f);
            b.Tube(new List<Vector3> { new Vector3(-0.15f, 0.40f, 0.02f), new Vector3(-0.17f, 0.30f, 0.15f), new Vector3(0.02f, 0.36f, 0.24f), near + new Vector3(-0.03f, -0.045f, 0.03f) }, t => Mathf.Lerp(0.062f, 0.085f, Mathf.Sin(t * 2.6f)), 9);
            b.Tube(new List<Vector3> { new Vector3(0.15f, 0.41f, 0.01f), new Vector3(0.30f, 0.33f, 0.06f), far + new Vector3(-0.01f, -0.055f, 0.0f) }, t => Mathf.Lerp(0.062f, 0.088f, Mathf.Sin(t * 2.4f)), 9);
            b.Paint(Skin, 0.05f);
            b.Ball(near + new Vector3(0.01f, -0.012f, 0.012f), new Vector3(0.040f, 0.026f, 0.03f), 7);
            b.Ball(far + new Vector3(0.01f, -0.012f, 0.012f), new Vector3(0.040f, 0.026f, 0.03f), 7);
            b.Paint(Bamboo, 0.14f);
            b.Cylinder(lip - (end - lip) * 0.10f, end, 0.017f, 0.015f, 8);
            b.Paint(StrawDark);
            foreach (float t in new[] { -0.02f, 0.30f, 0.55f, 0.86f }) b.Cylinder(Vector3.Lerp(lip, end, t), Vector3.Lerp(lip, end, t + 0.02f), 0.0195f, 0.0195f, 8);
            return b.Build("Flute");
        }

        // ─── 사건 ─────────────────────────────────────────────────────

        public void OnEvent(in GameEvent e)
        {
            var at = new Vector3(e.X, 0.35f, e.Y);
            switch (e.Kind)
            {
                case GameEventKind.BoatSang:
                case GameEventKind.BoatHeard:
                {
                    int k = Mathf.RoundToInt((float)e.Value);
                    if (k >= 0 && k < _rang.Length) _rang[k] = 0;
                    Color c = Palette.Lin(Palette.Tones[Core.Score.ToneOf(e.Index)]);
                    float s = _host.Game.BoatScale;
                    _host.Lake.AddRing(new Vector2(e.X, e.Y), 0.3f * s, 1.5f * s, 0.8f, 0.07f * s, 0.35f, c * 1.6f);
                    _host.Lake.Flash(at, 1.5f * s, c * 1.7f, 0.45f);
                    if (e.Kind == GameEventKind.BoatSang)
                    {
                        _beat = 1;
                        // 대금에서 나온 소리가 그 음의 꽃으로 건너간다
                        _host.Lake.Link(Mouth, at, c * 2.2f, 0.075f * s, 0.5f);
                        _host.Lake.Burst(Mouth, 5, 0.5f * s, c * 1.8f, 0.07f * s, 0.9f);
                    }
                    else _host.Lake.Burst(at, 16, 1.5f * s, c * 1.9f, 0.10f * s, 0.9f);
                    break;
                }
                case GameEventKind.BoatMissed:
                    _host.Lake.AddRing(new Vector2(e.X, e.Y), 0.2f, 0.9f * _host.Game.BoatScale, 0.5f, 0.05f, 0.2f, Palette.Lin(Palette.MarkFaint));
                    break;
                case GameEventKind.PhraseFound:
                {
                    _bow = 1;
                    var g = _host.Game;
                    for (int i = 0; i < g.BlossomCount; i++)
                    {
                        _rang[i] = 0;
                        g.BlossomPosition(i, out float x, out float y);
                        _host.Lake.Burst(new Vector3(x, 0.4f, y), 26, 2.2f * g.BoatScale, Palette.Lin(Palette.Tones[g.BlossomTone(i)]) * 2f, 0.13f * g.BoatScale, 1.5f);
                    }
                    _host.Lake.AddRing(new Vector2(e.X, e.Y), 0.4f, g.LakeRadius * 1.5f, 3f, 0.4f, 1.4f, Palette.Lin(Palette.Mark) * 1.5f);
                    break;
                }
            }
        }

        // ─── 매 프레임 ────────────────────────────────────────────────

        public void Snap()
        {
            _here = _bow = _beat = 0;
            for (int i = 0; i < _rang.Length; i++) _rang[i] = 99;
        }

        public void Tick(float dt)
        {
            var g = _host.Game;
            var b = g.Boat;
            bool on = g.BoatHere;
            if (_boat.gameObject.activeSelf != on)
            {
                _boat.gameObject.SetActive(on);
                _yaw = float.NaN;
                Snap();
            }
            if (!on) return;
            float s = g.BoatScale, t = _host.ViewTime;

            // 먼 물가에서 미끄러져 와 옆으로 멎는다
            float away = b.Phase == BoatPhase.Coming ? 1 - Mathf.Clamp01(b.Age / Game.BoatComes) : b.Phase == BoatPhase.Leaving ? Mathf.Clamp01(b.Age / Game.BoatLeaves) : 0;
            away *= away;
            var at = new Vector3(Mathf.Lerp(b.X, b.FarX, away), 0, Mathf.Lerp(b.Y, b.FarY, away));
            var go = new Vector2(b.FarX - b.X, b.FarY - b.Y);
            float to = b.Phase != BoatPhase.Leaving ? Mathf.Atan2(go.y, -go.x) * Mathf.Rad2Deg : Mathf.Atan2(-go.y, go.x) * Mathf.Rad2Deg;
            // 머무는 동안에는 뱃전을 보인다. 이물은 오던 쪽을 따른다
            float rest = Mathf.Abs(Mathf.DeltaAngle(0, to)) < 90 ? 6 : 174;
            float want = Mathf.LerpAngle(rest, to, Mathf.SmoothStep(0, 1, away * 3.2f));
            _yaw = float.IsNaN(_yaw) ? want : Mathf.LerpAngle(_yaw, want, 1 - Mathf.Exp(-dt * 1.8f));
            bool calm = g.Data.settings.reduceMotion;
            float roll = calm ? 0 : Mathf.Sin(t * 1.1f) * 1.6f, pitch = calm ? 0 : Mathf.Sin(t * 0.83f + 1) * 1.1f;
            at.y = 0.045f * s + (calm ? 0 : Mathf.Sin(t * 1.3f) * 0.012f * s);
            _boat.SetPositionAndRotation(at, Quaternion.Euler(roll, _yaw, pitch));
            _boat.localScale = Vector3.one * s;

            // 부는 동안에는 대금을 입에 대고, 받을 차례에는 무릎에 내려놓고 듣는다
            bool plays = b.Phase == BoatPhase.Singing || b.Phase == BoatPhase.Coming;
            _lift = Mathf.MoveTowards(_lift, plays ? 1 : 0, dt * 1.8f);
            float lift = Mathf.SmoothStep(0, 1, _lift);
            _beat = Mathf.Max(0, _beat - dt * 2.4f);
            _bow = Mathf.Max(0, _bow - dt / Game.BoatThanks);
            float bow = Mathf.Sin(Mathf.Clamp01(_bow) * Mathf.PI) * 26;
            // 앉은 사람은 늘 보는 쪽을 향한다
            _man.localRotation = Quaternion.Euler(0, 180 - _yaw, 0) * Quaternion.Euler(bow + _beat * 4 - 3, 0, calm ? 0 : Mathf.Sin(t * 1.5f) * 2.2f * lift);
            _arms.localPosition = new Vector3(0, Mathf.Lerp(-0.23f, 0, lift), Mathf.Lerp(0.05f, 0, lift));
            _arms.localRotation = Quaternion.Euler(Mathf.Lerp(12, 0, lift), 0, Mathf.Lerp(4, 0, lift));

            // 물살
            float ran = (at - _last).magnitude;
            _last = at;
            _wake -= dt;
            if (ran > dt * 0.15f && _wake <= 0)
            {
                _wake = 0.42f;
                var back = _boat.TransformPoint(new Vector3(1.1f, 0, 0));
                _host.Lake.AddRing(new Vector2(back.x, back.z), 0.2f * s, 1.5f * s, 1.5f, 0.05f, 0.35f, Palette.Lin(0x9DB7E8) * 0.45f);
            }
            _host.Lake.Hull(new Vector2(at.x, at.z), _yaw * Mathf.Deg2Rad, s);
            _host.Lake.Extra.Add(new LakeView.Decal { At = new Vector2(at.x, at.z), Size = 2.4f * s, Kind = 3, Color = Palette.Lin(0xFFD9A0), Power = 0.24f });

            Blossoms(g, b, s, dt);
        }

        void Blossoms(Game g, in Game.BoatInfo b, float s, float dt)
        {
            // 배가 멎기 조금 전부터 하나씩 띄우고, 떠나면 거둔다
            float want = b.Phase == BoatPhase.Coming ? Mathf.Clamp01((b.Age - Game.BoatComes + 2f) / 1.6f) : b.Phase == BoatPhase.Leaving ? 0 : 1;
            _here = b.Phase == BoatPhase.Leaving ? Mathf.MoveTowards(_here, 0, dt * 1.1f) : want;
            if (_here <= 0) return;
            int n = g.BlossomCount;
            float half = (n - 1) * 0.775f * s + 1.15f * s;
            _host.Lake.Clear(new Vector2(b.X, b.Y - 0.85f * s), new Vector2(half, 1.75f * s), Mathf.SmoothStep(0, 1, _here * 1.4f));
            bool open = b.Phase == BoatPhase.Listening || b.Phase == BoatPhase.Thanks;
            int next = g.BoatHints ? Core.Score.ToneOf(g.PhraseCode(b.Step)) : -1;
            for (int i = 0; i < n; i++)
            {
                _rang[i] += dt;
                g.BlossomPosition(i, out float x, out float y);
                float k = Mathf.Clamp01(_here * (1 + 0.16f * n) - 0.16f * i), grow = b.Phase == BoatPhase.Leaving ? k : 1 + 2.7f * Mathf.Pow(k - 1, 3) + 1.7f * (k - 1) * (k - 1);
                int tone = g.BlossomTone(i);
                float sway = tone == next ? 1 + 0.14f * Mathf.Sin(b.Age * 6.5f) : 1;
                if (tone == next && Random.value < dt * 14)
                    _host.Lake.Mote(new Vector3(x, 0.4f, y) + Random.insideUnitSphere * 0.3f, new Vector3(0, 1.1f, 0), Palette.Lin(Palette.Tones[tone]) * 2, 0.10f, 1);
                _host.Lake.Bloom(new Vector2(x, y), tone, _rang[i], open ? 9 : -1, grow * sway * 1.55f * s);
            }
        }
    }
}
