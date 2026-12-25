using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Maengnori.Core;

namespace Maengnori
{
    /// <summary>
    /// 제야의 종이 부르는 이들. 먹이 번지듯 나타나 저마다의 놀이를 벌이고, 도와주면 호수에 무언가를 두고 간다.
    /// 두고 간 것이 곧 기록이라 따로 적어 두는 창은 없다.
    /// </summary>
    public sealed class GuestView : MonoBehaviour
    {
        static readonly int IdEmit = Shader.PropertyToID("_EmitGain"), IdEmitColor = Shader.PropertyToID("_Emit"), IdWet = Shader.PropertyToID("_Wet"), IdGrain = Shader.PropertyToID("_Grain");
        static readonly int IdFade = Shader.PropertyToID("_Fade"), IdFadeColor = Shader.PropertyToID("_FadeColor"), IdGloss = Shader.PropertyToID("_Gloss");

        /// <summary>함께 나타나고 사라지는 한 무리.</summary>
        sealed class Group
        {
            public Transform T;
            public readonly List<MeshRenderer> R = new List<MeshRenderer>();
            public float Shown = -1;
            /// <summary>스스로 밝히는 빛깔과 살결. 사람은 등불을 받은 듯 따뜻하고 눈과 꽃은 희다.</summary>
            public Color Emit = Palette.Lin(0xFFE2B4);
            public float Wet, Gloss = 0.03f, Grain = 0.30f;
        }

        static readonly Color White = Palette.Lin(0xE6ECF6), Blush = Palette.Lin(0xFFE9EE), Paper = Palette.Lin(0xF4EFE2);
        /// <summary>사람은 꽃보다 조금 크게 세운다. 멀리서도 몸짓이 읽힌다.</summary>
        const float Tall = 1.28f;

        GameHost _host;
        MaterialPropertyBlock _props;
        float _s = 1, _t;
        bool _calm;

        public void Init(GameHost host)
        {
            _host = host;
            _props = new MaterialPropertyBlock();
        }

        // ─── 무리 ─────────────────────────────────────────────────────

        Group Make(string label)
        {
            var g = new Group { T = new GameObject(label).transform };
            g.T.SetParent(transform, false);
            g.T.gameObject.SetActive(false);
            return g;
        }

        Transform Part(Group g, string label, Mesh mesh, Transform parent = null)
        {
            var go = new GameObject(label);
            go.transform.SetParent(parent != null ? parent : g.T, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _host.Art.solid;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            g.R.Add(r);
            return go.transform;
        }

        /// <summary>먹이 번지는 만큼 드러낸다. 0이면 거둔다.</summary>
        void Show(Group g, float shown)
        {
            if (g == null) return;
            shown = Mathf.Clamp01(shown);
            bool on = shown > 0.01f;
            if (g.T.gameObject.activeSelf != on) g.T.gameObject.SetActive(on);
            if (Mathf.Abs(g.Shown - shown) < 0.002f && shown > 0 && shown < 1 || g.Shown == shown) return;
            g.Shown = shown;
            if (!on) return;
            _props.Clear();
            _props.SetFloat(IdEmit, 1);
            _props.SetColor(IdEmitColor, g.Emit);
            _props.SetFloat(IdWet, g.Wet);
            _props.SetFloat(IdGloss, g.Gloss);
            _props.SetFloat(IdGrain, g.Grain);
            _props.SetFloat(IdFade, 1 - shown);
            _props.SetColor(IdFadeColor, Palette.Lin(0x9FB4D0) * 0.35f);
            foreach (var r in g.R) r.SetPropertyBlock(_props);
        }

        void Vanish(Group g, float dt) { if (g != null && g.Shown > 0) Show(g, g.Shown - dt * 1.8f); }

        static void Put(Group g, Vector3 at, float yaw, float scale)
        {
            g.T.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            g.T.localScale = Vector3.one * scale;
        }

        /// <summary>v가 a에서 b로 가는 동안 0에서 1로 부드럽게.</summary>
        static float S(float a, float b, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, v));
        float Sway(float speed, float size, float shift = 0) => _calm ? 0 : Mathf.Sin(_t * speed + shift) * size;

        // ─── 눈을 쓸던 벗 ─────────────────────────────────────────────

        const int SnowU = 128, SnowV = 28;
        const float SnowTop = 1.34f;
        Group _ice, _snow, _friend;
        Transform _sweepArms, _leanArms;
        Mesh _snowMesh;
        Vector3[] _snowP, _snowN;
        float[] _snowLump, _snowSide, _snowBank, _cover;
        float _snowIn, _snowWas = -1, _puff, _friendYaw;
        Vector3 _friendAt;
        bool _met, _fresh = true;

        void MakeFriend()
        {
            _ice = Make("Ice Path");
            _ice.Emit = White;
            _ice.Wet = 0.55f;
            _ice.Gloss = 0.75f;
            _ice.Grain = 0.12f;
            Part(_ice, "Ice", GuestMeshes.IcePath());
            _friend = Make("Sweeper");
            Part(_friend, "Body", GuestMeshes.Sweeper());
            _sweepArms = Part(_friend, "Sweeping", GuestMeshes.SweepArms());
            _leanArms = Part(_friend, "Leaning", GuestMeshes.LeanArms());
            _sweepArms.localPosition = _leanArms.localPosition = new Vector3(0, 0.74f, 0);
            _snow = Make("Snow");
            _snow.Emit = White;
            _snow.Wet = 0;
            _snow.Gloss = 0.05f;
            _snow.Grain = 0.10f;
            _snowMesh = new Mesh { name = "Snow" };
            _snowMesh.MarkDynamic();
            int n = (SnowU + 1) * (SnowV + 1);
            _snowP = new Vector3[n];
            _snowN = new Vector3[n];
            _snowLump = new float[n];
            _snowSide = new float[n];
            _snowBank = new float[n];
            _cover = new float[Game.SnowColumns * Game.SnowRows];
            var c = new Color[n];
            var t = new List<int>();
            Color white = Palette.Lin(0xEAF1FA), shade = Palette.Lin(0xB9CBDF);
            for (int v = 0; v <= SnowV; v++)
            for (int u = 0; u <= SnowU; u++)
            {
                int i = v * (SnowU + 1) + u;
                float x = (u / (float)SnowU * 2 - 1) * GuestMeshes.PathEnd, z = (v / (float)SnowV * 2 - 1) * SnowTop;
                float lump = Mathf.PerlinNoise(x * 3.1f + 13, z * 3.6f + 8) * 0.62f + Mathf.PerlinNoise(x * 8.5f + 40, z * 9.5f + 30) * 0.38f;
                // 얼음의 가장자리까지 남은 거리. 눈은 그 안쪽에 둥글게 쌓이고, 쓸어 낸 눈은 가장자리에 군데군데 모인다
                float room = GuestMeshes.Edge(x / GuestMeshes.PathEnd, z > 0) - Mathf.Abs(z) + (lump - 0.5f) * 0.22f;
                float heap = Mathf.PerlinNoise(x * 1.15f + (z > 0 ? 60 : 90), 4.4f);
                _snowLump[i] = lump;
                _snowSide[i] = S(0.02f, 0.34f, room);
                _snowBank[i] = S(0.02f, 0.16f, room) * (1 - S(0.20f, 0.42f, room)) * S(0.38f, 0.62f, heap);
                _snowP[i] = new Vector3(x, 0, z + Game.PathBend(x / 3.4f));
                _snowN[i] = Vector3.up;
                c[i] = Color.Lerp(shade, white, Mathf.Clamp01(lump * 1.5f - 0.1f));
                c[i].a = 0.17f;
                if (u == SnowU || v == SnowV) continue;
                t.Add(i); t.Add(i + SnowU + 1); t.Add(i + 1);
                t.Add(i + 1); t.Add(i + SnowU + 1); t.Add(i + SnowU + 2);
            }
            _snowMesh.vertices = _snowP;
            _snowMesh.normals = _snowN;
            _snowMesh.colors = c;
            _snowMesh.SetTriangles(t, 0);
            _snowMesh.bounds = new Bounds(Vector3.zero, new Vector3(8, 1, 3));
            Part(_snow, "Snow", _snowMesh);
        }

        float CoverAt(float x, float z)
        {
            float c = Mathf.Clamp((x / 3.4f * 0.5f + 0.5f) * Game.SnowColumns - 0.5f, 0, Game.SnowColumns - 1), r = Mathf.Clamp((z / 0.85f * 0.5f + 0.5f) * Game.SnowRows - 0.5f, 0, Game.SnowRows - 1);
            int c0 = (int)c, r0 = (int)r, c1 = Mathf.Min(c0 + 1, Game.SnowColumns - 1), r1 = Mathf.Min(r0 + 1, Game.SnowRows - 1);
            float a = Mathf.Lerp(_cover[r0 * Game.SnowColumns + c0], _cover[r0 * Game.SnowColumns + c1], c - c0);
            float b = Mathf.Lerp(_cover[r1 * Game.SnowColumns + c0], _cover[r1 * Game.SnowColumns + c1], c - c0);
            return Mathf.Lerp(a, b, r - r0);
        }

        /// <summary>쌓인 눈의 높이. 쓸린 자리는 얼음 밑으로 꺼지고, 쓸어 낸 만큼 길가에 둑이 쌓인다.</summary>
        void LaySnow(Game g, bool on, float dt)
        {
            bool moved = _snowIn != _snowWas;
            _snowWas = _snowIn;
            for (int r = 0; r < Game.SnowRows; r++)
            for (int c = 0; c < Game.SnowColumns; c++)
            {
                int k = r * Game.SnowColumns + c;
                float to = on && g.Snow(c, r) ? 1 : 0, was = _cover[k];
                if (was == to) continue;
                _cover[k] = Mathf.MoveTowards(was, to, dt * 7);
                moved = true;
            }
            if (!moved) return;
            for (int v = 0; v <= SnowV; v++)
            for (int u = 0; u <= SnowU; u++)
            {
                int i = v * (SnowU + 1) + u;
                float lump = _snowLump[i], left = CoverAt(_snowP[i].x, (v / (float)SnowV * 2 - 1) * SnowTop);
                // 쓸린 가장자리가 칸을 따라 각지지 않게 눈의 결로 흩뜨린다
                float cover = S(0.28f, 0.66f, left + (lump - 0.5f) * 0.55f);
                float h = (cover * _snowSide[i] * (0.07f + 0.13f * lump) + (1 - cover) * _snowBank[i] * (0.05f + 0.20f * lump)) * _snowIn;
                _snowP[i].y = h > 0.012f ? 0.045f + h : -0.03f;
            }
            for (int v = 0; v <= SnowV; v++)
            for (int u = 0; u <= SnowU; u++)
            {
                int i = v * (SnowU + 1) + u, w = SnowU + 1;
                float dx = _snowP[u < SnowU ? i + 1 : i].y - _snowP[u > 0 ? i - 1 : i].y, dz = _snowP[v < SnowV ? i + w : i].y - _snowP[v > 0 ? i - w : i].y;
                _snowN[i] = new Vector3(-dx / 0.114f, 1, -dz / 0.19f).normalized;
            }
            _snowMesh.vertices = _snowP;
            _snowMesh.normals = _snowN;
        }

        void Friend(Game g, in Game.GuestInfo q, bool on, float age, float dt)
        {
            if (!on)
            {
                if (_ice == null) return;
                Vanish(_ice, dt);
                Vanish(_friend, dt);
                _snowIn = Mathf.MoveTowards(_snowIn, 0, dt);
                if (_snow.Shown > 0) LaySnow(g, false, dt);
                if (_snowIn <= 0) Show(_snow, 0);
                _fresh = true;
                _met = false;
                return;
            }
            if (_ice == null) MakeFriend();
            float ice = q.Phase == GuestPhase.Coming ? S(0, 1.9f, age) : q.Phase == GuestPhase.Leaving ? 1 - S(1.8f, 4.2f, age) : 1;
            float man = q.Phase == GuestPhase.Coming ? S(1.6f, 3.2f, age) : q.Phase == GuestPhase.Leaving ? 1 - S(0, 1.7f, age) : 1;
            var mid = new Vector3(q.X, 0, q.Y);
            Put(_ice, mid, 0, _s);
            Put(_snow, mid, 0, _s);
            Show(_ice, ice);
            _snowIn = S(0.25f, 1, ice);
            LaySnow(g, q.Phase != GuestPhase.Leaving, dt);
            Show(_snow, _snowIn > 0 ? 1 : 0);
            _host.Lake.Clear(new Vector2(q.X, q.Y), new Vector2(g.PathHalf + 0.55f * _s, g.PathWide + 0.72f * _s), S(0, 0.5f, ice));

            // 쓸 때는 비 끝을 따라 걸음을 옮기고, 가운데에 이르면 비를 짚고 기다린다
            g.BroomAt(out float bx, out float by);
            float swing = (by - g.PathY(bx)) / (g.PathWide * 0.7f), yaw, bow = 0, hop = 0, reachOut = 0.70f * Tall * _s;
            var foot = new Vector3(bx - reachOut, 0.045f * _s, g.PathY(bx - reachOut) + swing * 0.20f * _s);
            bool lean = false;
            if (q.Phase == GuestPhase.Coming || q.Phase == GuestPhase.Playing && g.Swept < 1)
            {
                yaw = 97 - swing * 15;
                hop = _calm ? 0 : Mathf.Abs(Mathf.Sin(age * 5.6f)) * 0.018f;
                var reach = new Vector2(bx - foot.x, by - foot.z);
                _sweepArms.localRotation = Quaternion.Euler(0, Mathf.Atan2(reach.x, reach.y) * Mathf.Rad2Deg - yaw, 0);
            }
            else
            {
                lean = true;
                yaw = 124 + Sway(0.5f, 5);
                if (q.Phase != GuestPhase.Playing && _met)
                {
                    // 뚫린 길을 건너 맞은편 끝에서 이쪽을 보고 절한다
                    float t = q.Phase == GuestPhase.Leaving ? 99 : age, walk = Mathf.Clamp01((t - 0.5f) / 4.1f);
                    foot.x = Mathf.Lerp(foot.x, q.X + g.PathHalf - 0.45f * _s, Mathf.SmoothStep(0, 1, walk));
                    foot.z = g.PathY(foot.x);
                    hop = _calm || walk <= 0 || walk >= 1 ? 0 : Mathf.Abs(Mathf.Sin(t * 6.4f)) * 0.030f;
                    yaw = Mathf.Lerp(walk > 0 ? 98 : yaw, 176, S(4.3f, 5.0f, t));
                    bow = t < 90 ? Mathf.Sin(Mathf.Clamp01((t - 5.0f) / 1.4f) * Mathf.PI) * 30 : 0;
                }
            }
            if (_fresh) { _friendAt = foot; _friendYaw = yaw; _fresh = false; }
            _friendAt = Vector3.Lerp(_friendAt, foot, 1 - Mathf.Exp(-dt * 12));
            _friendYaw = Mathf.LerpAngle(_friendYaw, yaw, 1 - Mathf.Exp(-dt * 7));
            Put(_friend, _friendAt + Vector3.up * hop * _s, _friendYaw, _s * Tall);
            _friend.T.rotation *= Quaternion.Euler(bow + (lean ? 3 : 9), 0, Sway(1.4f, lean ? 1 : 0));
            _sweepArms.gameObject.SetActive(!lean);
            _leanArms.gameObject.SetActive(lean);
            Show(_friend, man);
            _host.Lake.Extra.Add(new LakeView.Decal { At = new Vector2(_friendAt.x, _friendAt.z), Size = 1.7f * _s, Kind = 3, Color = Palette.Lin(0xFFE2B4), Power = 0.16f * man });
        }

        void Puff(Vector3 at, int n, float speed)
        {
            for (int i = 0; i < n; i++)
            {
                var v = Random.insideUnitSphere * speed;
                v.y = Mathf.Abs(v.y) * 0.8f + 0.25f;
                _host.Lake.Mote(at + Random.insideUnitSphere * 0.18f * _s, v * _s, Palette.Lin(0xDCE9F8) * Random.Range(0.5f, 1.0f), Random.Range(0.05f, 0.12f) * _s, Random.Range(0.5f, 0.95f));
            }
        }

        // ─── 산벚을 심던 이 ───────────────────────────────────────────

        const int Trees = 3;
        Group _isle, _tree, _bud, _bloom, _gran;
        Group[] _garden = new Group[0], _plant;
        Transform _granBody, _granArms;
        float _grown, _grownV, _rim;
        int _planted;

        void MakePlanter()
        {
            _isle = Make("Islet");
            _isle.Wet = 0.5f;
            Part(_isle, "Ground", GuestMeshes.Islet());
            _tree = Make("Sapling");
            _bud = Make("Buds");
            _bloom = Make("Blossom");
            _bud.Emit = _bloom.Emit = Blush;
            Part(_tree, "Tree", GuestMeshes.Tree(1));
            Part(_bud, "Buds", GuestMeshes.Crown(1, Palette.Hex(0x9A4A5C), Palette.Hex(0xE79BB0), Palette.Hex(0x7A3E34), 0.3f, 4, 0.036f, 0.075f, 0, 0.12f));
            Part(_bloom, "Blossom", Crown(1, 0));
            _gran = Make("Planter");
            Part(_gran, "Skirt", GuestMeshes.PlanterSkirt());
            _granBody = Part(_gran, "Body", GuestMeshes.PlanterBody());
            _granBody.localPosition = new Vector3(0, 0.30f, 0.01f);
            _granArms = Part(_gran, "Arms", GuestMeshes.PlanterArms(), _granBody);
            _granArms.localPosition = new Vector3(0, 0.195f, 0.02f);
            _plant = new[] { _tree, _bud, _bloom };
            _garden = new[] { _isle, _tree, _bud, _bloom, _gran };
        }

        void Planter(Game g, in Game.GuestInfo q, bool on, float age, float dt)
        {
            if (!on)
            {
                if (_isle == null) return;
                foreach (var x in _garden) Vanish(x, dt);
                _grown = _grownV = 0;
                return;
            }
            if (_isle == null) MakePlanter();
            bool helped = q.Step >= Game.TreeSteps, leaving = q.Phase == GuestPhase.Leaving;
            float up = q.Phase == GuestPhase.Coming ? S(0, 2.7f, age) : leaving && !helped ? 1 - S(0.8f, 3.2f, age) : 1;
            float her = q.Phase == GuestPhase.Coming ? S(2.0f, 3.5f, age) : leaving ? 1 - S(0, 1.6f, age) : 1;
            // 다 자란 나무는 섬째로 물가까지 흘러가 자리를 잡는다
            float go = leaving && helped ? S(1.2f, GuestRule(q).Leaves - 0.3f, age) : 0;
            var shore = Shore(_planted, out float big);
            var at = Vector3.Lerp(new Vector3(q.X, 0, q.Y), shore, go);
            float scale = Mathf.Lerp(_s, big, go);
            at.y = Mathf.Lerp(-0.9f, 0, up) * _s + Sway(0.7f, 0.010f * _s);
            Put(_isle, at, 0, scale);
            Show(_isle, up > 0.02f ? 1 : 0);
            if (up < 1 && Random.value < dt * 14)
            {
                float a = Random.value * 6.283f;
                _host.Lake.AddRing(new Vector2(at.x + Mathf.Cos(a) * 0.9f * _s, at.z + Mathf.Sin(a) * 0.9f * _s), 0.1f, 1.1f * _s, 1.1f, 0.05f, 0.5f, Palette.Lin(0x9DB7E8) * 0.6f);
            }

            // 한 마디 자랄 때마다 살짝 넘쳤다가 돌아온다
            float want = q.Phase == GuestPhase.Coming ? 0 : q.Step / (float)Game.TreeSteps;
            _grownV += ((want - _grown) * 90 - _grownV * 11) * dt;
            _grown += _grownV * dt;
            float k = Mathf.Lerp(0.26f, 1.06f, _grown) * S(1.8f, 2.8f, q.Phase == GuestPhase.Coming ? age : 99);
            var foot = at + new Vector3(0.16f, 0.195f, 0.10f) * scale;
            var lean = Quaternion.Euler(Sway(0.9f, 1.2f), 40, Sway(0.7f, 1.0f, 1));
            foreach (var x in _plant)
            {
                x.T.SetPositionAndRotation(foot, lean);
                x.T.localScale = Vector3.one * (scale * k);
            }
            bool full = q.Phase == GuestPhase.Thanks || leaving && helped;
            float open = q.Phase == GuestPhase.Thanks ? S(0.1f, 1.5f, age) : full ? 1 : 0;
            Show(_tree, k > 0.02f && up > 0.3f ? 1 : 0);
            Show(_bud, full ? 1 - open : S(1.2f, 3f, _grown * Game.TreeSteps) * (up > 0.5f ? 1 : 0));
            Show(_bloom, open);
            if (full && Random.value < dt * 16) Petal(foot + Vector3.up * 1.5f * scale, 0.75f * scale);

            // 다독이는 손. 다음 다독임이 가까우면 미리 들어 올린다
            float pat = g.PatAge < 0 ? -1 : (g.PatAge + g.Alpha * LakeSim.Dt) / (2 * g.PatBeat);
            float down = !on || pat < 0 ? 0.35f : Mathf.Max(1 - S(0.05f, 0.30f, pat), S(0.86f, 1.0f, pat));
            bool looks = q.Phase != GuestPhase.Playing;
            float bend = looks ? Mathf.Lerp(26, -6, q.Phase == GuestPhase.Coming ? 0 : 1) : 26 + 9 * down;
            Put(_gran, at + new Vector3(-0.44f, 0.135f, -0.12f) * scale, 104, scale * 1.14f);
            _granBody.localRotation = Quaternion.Slerp(_granBody.localRotation, Quaternion.Euler(bend, 0, 0), 1 - Mathf.Exp(-dt * 18));
            _granArms.localRotation = Quaternion.Slerp(_granArms.localRotation, Quaternion.Euler(looks ? 22 : Mathf.Lerp(-46, 8, down), 0, 0), 1 - Mathf.Exp(-dt * 24));
            Show(_gran, her);

            float clear = up * (1 - S(0, 0.35f, go));
            _host.Lake.Clear(new Vector2(q.X, q.Y), Vector2.one * g.RimRadius * 1.10f, clear, true);
            if (go > 0) _host.Lake.Focus(new Vector2(at.x, at.z), 1.6f * _s, 0.9f);
            _host.Lake.Extra.Add(new LakeView.Decal { At = new Vector2(at.x, at.z), Size = 2.2f * _s, Kind = 3, Color = Palette.Lin(0xFFE2D0), Power = 0.18f * up });
            if (!Playing(q)) { _rim = 0; return; }

            // 물결이 닿을 테. 닿는 때가 가까울수록 또렷해진다
            _rim = Mathf.Max(0, _rim - dt * 2.4f);
            var c = new Vector2(q.X, q.Y);
            float far = g.PatAge < 0 ? 0 : (g.PatAge + g.Alpha * LakeSim.Dt) / g.PatBeat, near = Mathf.Clamp01(1 - Mathf.Abs(far - 1) * 3.2f);
            _host.Lake.Hoop(c, g.RimRadius, 0.034f * _s, Palette.Lin(Palette.Mark), 0.45f + 0.55f * near + _rim, 0);
            if (far <= 0 || far >= 1.7f) return;
            float gone = Mathf.Clamp01((far - 1) / 0.7f);
            _host.Lake.Hoop(c, Mathf.Lerp(0.95f * _s, g.RimRadius, Mathf.Min(1, far)) + gone * 0.5f * _s, 0.060f * _s, Palette.Lin(0xFFF1D2), 1.25f * (1 - gone), 0.55f * (1 - gone));
        }

        static GuestDef GuestRule(in Game.GuestInfo q) => Content.Guests[(int)q.Who];
        static bool Playing(in Game.GuestInfo q) => q.Phase == GuestPhase.Playing;

        void Petal(Vector3 around, float wide)
        {
            var from = around + new Vector3(Random.Range(-1f, 1f), Random.Range(-0.3f, 0.3f), Random.Range(-1f, 1f)) * wide;
            _host.Lake.Mote(from, new Vector3(Random.Range(0.10f, 0.45f), -Random.Range(0.25f, 0.5f), Random.Range(-0.2f, 0.2f)) * _s, Palette.Lin(0xFFC4D2) * 0.9f, Random.Range(0.045f, 0.075f) * _s, Random.Range(2.2f, 3.4f));
        }

        // ─── 편지를 못 부친 이 ────────────────────────────────────────

        Group _raft, _writer, _letter, _beacon;
        Group[] _post = new Group[0];
        Transform _writerArms;
        Vector3 _letterAt, _letterWas;
        float _letterYaw, _letterWake;
        bool _sent;

        void MakeWriter()
        {
            _raft = Make("Raft");
            Part(_raft, "Raft", GuestMeshes.Raft());
            _writer = Make("Writer");
            Part(_writer, "Body", GuestMeshes.Writer());
            _writerArms = Part(_writer, "Arms", GuestMeshes.WriterArms());
            _writerArms.localPosition = new Vector3(0, 0.51f, 0.03f);
            _letter = Make("Letter");
            _letter.Emit = Paper;
            Part(_letter, "Letter", GuestMeshes.PaperBoat());
            _beacon = Make("Beacon");
            Part(_beacon, "Beacon", GuestMeshes.Beacon());
            _post = new[] { _raft, _writer, _letter, _beacon };
        }

        void Writer(Game g, in Game.GuestInfo q, bool on, float age, float dt)
        {
            if (!on)
            {
                if (_raft == null) return;
                foreach (var x in _post) Vanish(x, dt);
                _sent = false;
                return;
            }
            if (_raft == null) MakeWriter();
            bool coming = q.Phase == GuestPhase.Coming, leaving = q.Phase == GuestPhase.Leaving;
            float her = coming ? S(0.2f, 2.0f, age) : leaving ? 1 - S(0.4f, 2.6f, age) : 1;
            var raft = new Vector3(q.X, 0.02f * _s + Sway(1.1f, 0.012f * _s), g.RaftY);
            Put(_raft, raft, 28, _s);
            _raft.T.rotation *= Quaternion.Euler(Sway(1.0f, 1.0f), 0, Sway(0.8f, 1.2f, 2));
            _writer.T.SetPositionAndRotation(_raft.T.TransformPoint(new Vector3(0, 0.105f, -0.14f)), _raft.T.rotation * Quaternion.Euler(_sent && !coming ? -4 : 5, 0, 0));
            _writer.T.localScale = Vector3.one * _s * 1.12f;
            // 부칠 때까지는 서안에 손을 얹고, 닿으면 두 손을 모아 올린다
            float raise = q.Phase == GuestPhase.Thanks ? S(1.0f, 2.2f, age) : _sent ? 1 : 0;
            _writerArms.localRotation = Quaternion.Euler(-58 * raise, 0, 0);
            Show(_raft, her);
            Show(_writer, her);

            // 건너편의 등. 편지를 받으면 하늘로 오른다
            float lit = coming ? S(1.2f, 2.8f, age) : leaving ? 1 - S(0.2f, 3.2f, age) : 1;
            float flown = q.Phase == GuestPhase.Thanks ? Mathf.Max(0, age - 1.7f) : leaving && _sent ? age + GuestRule(q).Thanks - 1.7f : 0;
            float high = 0.16f * flown * flown * _s;
            var lamp = new Vector3(q.X + (flown > 0 ? Mathf.Sin(flown * 0.9f) * 0.35f * _s : 0), high + 0.02f * _s + Sway(1.2f, 0.015f * _s, 3), g.BeaconY);
            Put(_beacon, lamp, 18 + flown * 9, _s * 1.15f);
            Show(_beacon, lit);
            _host.Lake.Extra.Add(new LakeView.Decal { At = new Vector2(lamp.x, lamp.z), Size = (2.4f + 0.2f * high) * _s, Kind = 3, Color = Palette.Lin(0xFFC98A), Power = 0.62f * lit / (1 + high * 0.6f) });
            _host.Lake.Clear(new Vector2(q.X, q.Y), new Vector2(g.LaneWide + 0.12f * _s, g.LaneHalf + 0.35f * _s), coming ? S(0, 1.4f, age) : leaving ? 1 - S(1.2f, 3.4f, age) : 1);

            // 손에서 물로 내려앉았다가, 다 가면 등 속으로 들어간다
            var water = new Vector3(g.LetterX, 0.03f * _s, g.LetterY);
            var hand = _raft.T.TransformPoint(new Vector3(0, 0.46f, 0.34f));
            float shown = 1, size = 1;
            if (coming)
            {
                float t = S(2.9f, 4.3f, age);
                water = Vector3.Lerp(hand, water, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.35f * _s);
                shown = S(2.1f, 2.7f, age);
                size = Mathf.Lerp(0.6f, 1, t);
                _letterAt = water;
                _letterYaw = 0;
            }
            else if (_sent)
            {
                float t = q.Phase == GuestPhase.Thanks ? S(0, 1.3f, age) : 1;
                water = Vector3.Lerp(water, lamp + Vector3.up * 0.3f * _s, t);
                size = 1 - 0.75f * t;
                shown = t >= 0.99f ? 0 : 1;
            }
            else if (leaving) shown = her;
            _letterAt = Vector3.Lerp(_letterAt, water, 1 - Mathf.Exp(-dt * 16));
            var ran = _letterAt - _letterWas;
            _letterWas = _letterAt;
            float speed = new Vector2(ran.x, ran.z).magnitude / Mathf.Max(dt, 1e-4f);
            if (speed > 0.25f * _s && !coming) _letterYaw = Mathf.LerpAngle(_letterYaw, Mathf.Clamp(Mathf.Atan2(ran.x, Mathf.Max(ran.z, 0.4f * Mathf.Abs(ran.x))) * Mathf.Rad2Deg, -55, 55), 1 - Mathf.Exp(-dt * 4));
            Put(_letter, _letterAt + Vector3.up * Sway(2.1f, 0.018f * _s), _letterYaw, _s * 1.3f * size);
            _letter.T.rotation *= Quaternion.Euler(Sway(1.9f, 3), 0, Sway(1.5f, 5));
            Show(_letter, shown);
            _host.Lake.Extra.Add(new LakeView.Decal { At = new Vector2(_letterAt.x, _letterAt.z), Size = 1.1f * _s, Kind = 3, Color = Palette.Lin(0xFFF1D2), Power = 0.34f * shown });
            _letterWake -= dt;
            if (coming || shown <= 0 || speed < 0.35f * _s || _letterWake > 0) return;
            _letterWake = 0.30f;
            _host.Lake.AddRing(new Vector2(_letterAt.x, _letterAt.z), 0.12f * _s, 0.75f * _s, 0.9f, 0.035f * _s, 0.25f, Palette.Lin(0xCFE0F4) * 0.6f);
        }

        // ─── 함께 늙은 개 ─────────────────────────────────────────────

        Group _dogSit, _dogSwim, _dogSleep, _stick;
        readonly Group[] _things = new Group[Game.LostThings];
        readonly float[] _glint = new float[Game.LostThings];
        Transform _sitHead, _sitTail, _swimHead;
        Vector3 _dogAt, _dogWas, _stickFrom, _stickTo;
        bool _dogHere;
        float _wade, _dogYaw, _headYaw, _wag, _stickAge = 9, _shake, _dogWake, _perk;
        int _stickState; // 0 없음, 1 날아가거나 떠 있음, 2 물려 있음

        void MakeDog()
        {
            _dogSit = Make("Dog");
            Part(_dogSit, "Body", GuestMeshes.DogSit());
            _sitHead = Part(_dogSit, "Head", GuestMeshes.DogHead());
            _sitHead.localPosition = new Vector3(0, 0.52f, 0.095f);
            _sitTail = Part(_dogSit, "Tail", GuestMeshes.DogTail());
            _sitTail.localPosition = new Vector3(0, 0.13f, -0.25f);
            _dogSwim = Make("Dog Swimming");
            Part(_dogSwim, "Back", GuestMeshes.DogSwim());
            Part(_dogSwim, "Tail", GuestMeshes.DogTail()).localPosition = new Vector3(0, 0.02f, -0.27f);
            _swimHead = Part(_dogSwim, "Head", GuestMeshes.DogHead());
            _swimHead.localPosition = new Vector3(0, 0.095f, 0.21f);
            _dogSleep = Make("Dog Asleep");
            Part(_dogSleep, "Body", GuestMeshes.DogSleep());
            _stick = Make("Stick");
            Part(_stick, "Stick", GuestMeshes.Stick());
            for (int i = 0; i < _things.Length; i++)
            {
                _things[i] = Make("Lost " + (i + 1));
                Part(_things[i], "Bundle", GuestMeshes.Bundle());
            }
        }

        float DogSize => 1.05f * _s;
        /// <summary>개가 물을 젓고 있는가와 그 자리. 소리가 따라다닌다.</summary>
        public bool DogSwims { get; private set; }
        public Vector3 DogAt => _dogAt;
        /// <summary>누각의 한 점. 누각은 비스듬히 앉아 있고 막마다 떠오른다.</summary>
        Vector3 On(float x, float y, float z) => _host.Pavilion.Root.TransformPoint(new Vector3(x, y, z));

        void Dog(Game g, in Game.GuestInfo q, bool on, float age, float dt)
        {
            bool lives = g.Helped(GuestId.Dog);
            if (!on && !lives && _dogSit == null) return;
            if (_dogSit == null) MakeDog();
            // 돌계단 위에 앉고, 놀이가 끝나면 문간에 몸을 만다
            Vector3 seat = On(0, 0.44f, -1.04f), bed = On(0.05f, 0.435f, -0.90f);
            if (!on)
            {
                DogSwims = _dogHere = false;
                Vanish(_dogSit, dt);
                Vanish(_dogSwim, dt);
                Vanish(_stick, dt);
                foreach (var x in _things) Vanish(x, dt);
                // 종이 울리면 고개를 든다
                _perk = Mathf.Max(0, _perk - dt);
                bool up = lives && _perk > 0 && _perk < 3.4f;
                Put(_dogSleep, bed, 30, DogSize);
                _dogSleep.T.localScale = new Vector3(1, 1 + Sway(1.25f, 0.035f), 1) * DogSize;
                Show(_dogSleep, lives && !up ? 1 : 0);
                if (up)
                {
                    Put(_dogSit, bed, 200, DogSize);
                    _sitHead.localRotation = Quaternion.Euler(-16, Sway(0.8f, 8), 0);
                    Show(_dogSit, 1);
                }
                _wade = 0;
                _stickState = 0;
                return;
            }
            Show(_dogSleep, 0);
            var d = g.Dog;
            bool coming = q.Phase == GuestPhase.Coming, playing = Playing(q), leaving = q.Phase == GuestPhase.Leaving, helped = q.Step >= Game.LostThings;
            var water = new Vector3(d.X, 0, d.Y);
            float shown = 1;
            if (coming && !q.Known)
            {
                // 처음에는 왼쪽 물가에서 헤엄쳐 온다
                float t = S(0, 3.9f, age);
                water = Vector3.Lerp(new Vector3(-g.LakeRadius - 0.6f * _s, 0, -g.LakeRadius * 0.30f), water, t);
                shown = S(0, 0.8f, age);
                _wade = age < 3.9f ? 1 : Mathf.MoveTowards(_wade, 0, dt * 2);
            }
            else if (leaving && !helped)
            {
                // 아무도 놀아 주지 않으면 온 길로 돌아간다
                float t = S(0.4f, 3f, age);
                water = Vector3.Lerp(water, new Vector3(-g.LakeRadius - 0.6f * _s, 0, -g.LakeRadius * 0.30f), t);
                _wade = Mathf.MoveTowards(_wade, 1, dt * 2);
                shown = lives ? 1 : 1 - S(2.2f, 3f, age);
            }
            else _wade = Mathf.MoveTowards(_wade, d.Act == Game.DogAct.Sit ? 0 : 1, dt * 2.6f);

            float wade = Mathf.SmoothStep(0, 1, _wade);
            if (playing && d.Act != Game.DogAct.Sit) water += (new Vector3(d.AimX, 0, d.AimY) - water).normalized * (g.GuestWaits ? 0 : g.Alpha * LakeSim.Dt * 2.9f * _s);
            var at = Vector3.Lerp(seat, water, wade) + Vector3.up * (Mathf.Sin(wade * Mathf.PI) * 0.42f * _s);
            if (!_dogHere) { _dogHere = true; _dogAt = _dogWas = at; }
            _dogAt = Vector3.Lerp(_dogAt, at, 1 - Mathf.Exp(-dt * 16));
            var ran = _dogAt - _dogWas;
            _dogWas = _dogAt;
            ran.y = 0;
            bool swims = _wade > 0.55f;
            if (swims && ran.sqrMagnitude > 1e-6f) _dogYaw = Mathf.LerpAngle(_dogYaw, Mathf.Atan2(ran.x, ran.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-dt * 7));
            else if (!swims) _dogYaw = Mathf.LerpAngle(_dogYaw, 204, 1 - Mathf.Exp(-dt * 8));

            // 앉아서는 손이 있는 쪽을 바라보고, 놀아 달라고 꼬리를 흔든다
            var look = _host.Lake.CursorOn ? new Vector3(_host.Lake.Cursor.x, 0, _host.Lake.Cursor.y) : new Vector3(0, 0, -g.LakeRadius);
            float to = Mathf.Clamp(Mathf.DeltaAngle(_dogYaw, Mathf.Atan2(look.x - _dogAt.x, look.z - _dogAt.z) * Mathf.Rad2Deg), -62, 62);
            _headYaw = Mathf.LerpAngle(_headYaw, to, 1 - Mathf.Exp(-dt * 6));
            _wag += dt * (q.Phase == GuestPhase.Thanks ? 19 : 11);
            _shake = Mathf.Max(0, _shake - dt);
            float shake = _calm ? 0 : Mathf.Sin(_shake * 56) * Mathf.Min(1, _shake * 2.4f) * 13;
            if (!_calm && _shake > 0.2f && Random.value < dt * 60)
                _host.Lake.Mote(_dogAt + Vector3.up * 0.4f * DogSize, new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.4f, 1.6f), Random.Range(-1.6f, 1.6f)) * _s, Palette.Lin(0xCFE0F4) * 0.9f, 0.06f * _s, 0.45f);
            if (swims)
            {
                Put(_dogSwim, _dogAt + Vector3.up * (0.05f * _s + Sway(4.2f, 0.018f * _s)), _dogYaw, DogSize * 1.38f);
                _dogSwim.T.rotation *= Quaternion.Euler(-4, 0, Sway(5, 3));
                _swimHead.localRotation = Quaternion.Euler(-12 + Sway(4.2f, 3), 0, 0);
                _dogWake -= dt;
                if (_dogWake <= 0 && ran.magnitude > dt * 0.4f)
                {
                    _dogWake = 0.20f;
                    _host.Lake.AddRing(new Vector2(_dogAt.x, _dogAt.z), 0.15f * _s, 1.05f * _s, 1.0f, 0.045f * _s, 0.4f, Palette.Lin(0xBFD3EE) * 0.55f);
                }
                _host.Lake.Hull(new Vector2(_dogAt.x, _dogAt.z), (_dogYaw - 90) * Mathf.Deg2Rad, 0.78f * _s);
            }
            else
            {
                Put(_dogSit, _dogAt, _dogYaw, DogSize);
                _dogSit.T.rotation *= Quaternion.Euler(0, 0, shake);
                bool asks = playing && q.Idle > 5 && Mathf.Repeat(_t, 5) < 1.6f;
                _sitHead.localRotation = Quaternion.Euler(-8, _headYaw, (asks ? 15 : 0) - shake);
                _sitTail.localRotation = Quaternion.Euler(0, 0, _calm ? 0 : Mathf.Sin(_wag) * 26);
            }
            DogSwims = swims && shown > 0.5f;
            Show(_dogSwim, swims ? shown : 0);
            Show(_dogSit, swims ? 0 : shown);
            _host.Lake.Extra.Add(new LakeView.Decal { At = new Vector2(_dogAt.x, _dogAt.z), Size = 1.5f * _s, Kind = 3, Color = Palette.Lin(0xFFE2B4), Power = 0.24f * shown });

            Things(g, q, d, swims, playing, leaving, dt);
        }

        void Things(Game g, in Game.GuestInfo q, in Game.DogInfo d, bool swims, bool playing, bool leaving, float dt)
        {
            var mouth = swims ? _swimHead.TransformPoint(new Vector3(0, 0.02f, 0.20f)) : _sitHead.TransformPoint(new Vector3(0, 0.02f, 0.20f));
            // 막대는 누각에서 날아가 그 자리에 떠 있는다
            float flown = _stickAge;
            if (!g.GuestWaits) _stickAge += dt;
            if (_stickState == 1)
            {
                float t = Mathf.Clamp01(_stickAge / 0.75f);
                var p = Vector3.Lerp(_stickFrom, _stickTo, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 2.6f * _s + 0.03f * _s);
                Put(_stick, p, 40 + _stickAge * (t >= 1 ? 8 : _calm ? 0 : 900), _s * 1.25f);
                if (t < 1) _stick.T.rotation *= Quaternion.Euler(0, 0, _calm ? 0 : _stickAge * 700);
                else if (flown < 0.75f)
                {
                    _host.Lake.AddRing(new Vector2(p.x, p.z), 0.1f, 1.3f * _s, 0.9f, 0.05f * _s, 0.8f, Palette.Lin(0xCFE0F4));
                    _host.Lake.Burst(p, 10, 1.5f * _s, Palette.Lin(0xCFE0F4) * 0.9f, 0.07f * _s, 0.6f);
                }
                Show(_stick, 1);
            }
            else if (_stickState == 2)
            {
                _stick.T.SetPositionAndRotation(mouth, Quaternion.Euler(0, _dogYaw, 0));
                Show(_stick, 1);
                if (d.Act == Game.DogAct.Sit) _stickState = 0;
            }
            else Vanish(_stick, dt);

            for (int i = 0; i < _things.Length; i++)
            {
                g.LostAt(i, out float x, out float y);
                bool found = g.LostFound(i), carried = d.Carry == i;
                float gone = leaving ? 1 - S(0, 1.4f, q.Age) : q.Phase == GuestPhase.Coming ? S(2.6f + i * 0.4f, 3.6f + i * 0.4f, q.Age) : 1;
                if (carried)
                {
                    _things[i].T.SetPositionAndRotation(mouth + Vector3.down * 0.12f * _s, Quaternion.Euler(0, _dogYaw, 0));
                    _things[i].T.localScale = Vector3.one * (_s * 1.05f);
                }
                else if (found) Put(_things[i], On((i - 1) * 0.30f - 0.02f, 0.245f, -1.33f), 24, _s * 0.86f);
                else
                {
                    // 물에 반쯤 잠겨 일렁인다. 이따금 반짝여 눈길을 끈다
                    Put(_things[i], new Vector3(x, (-0.035f + Sway(1.3f, 0.018f, i * 2)) * _s, y), 30 + i * 70, _s * 1.75f);
                    if (q.Phase != GuestPhase.Leaving)
                    {
                        _host.Lake.Clear(new Vector2(x, y), Vector2.one * 0.95f * _s, gone, true);
                        _host.Lake.Extra.Add(new LakeView.Decal { At = new Vector2(x, y), Size = 1.35f * _s, Kind = 3, Color = Palette.Lin(0xFFF1D2), Power = (0.36f + 0.16f * Mathf.Sin(_t * 1.7f + i * 2)) * gone });
                    }
                    if (playing && !g.GuestWaits && (_glint[i] -= dt) <= 0)
                    {
                        _glint[i] = Random.Range(1.3f, 2.1f);
                        _host.Lake.AddRing(new Vector2(x, y), 0.15f * _s, 1.0f * _s, 1.2f, 0.04f * _s, 0.2f, Palette.Lin(Palette.Mark) * 0.8f);
                        _host.Lake.Mote(new Vector3(x, 0.25f * _s, y), new Vector3(0, 0.5f * _s, 0), Palette.Lin(Palette.Mark) * 1.9f, 0.10f * _s, 0.9f);
                    }
                }
                Show(_things[i], gone);
            }
        }

        // ─── 두고 간 것 ───────────────────────────────────────────────

        Group _snowman;
        float _snowmanUp;
        readonly Group[] _shoreIsle = new Group[Trees], _shoreTree = new Group[Trees], _reply = new Group[3];
        readonly Group[,] _crown = new Group[Trees, 4];
        readonly float[] _stands = new float[Trees], _floats = new float[3];
        float _drop;

        /// <summary>물가의 한 점. 호수가 넓어지면 함께 물러난다.</summary>
        Vector3 Bank(float degrees, float beyond)
        {
            float a = degrees * Mathf.Deg2Rad, r = _host.ShownLakeRadius + beyond * _s;
            return new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
        }

        // 첫 그루는 달빛이 부서지는 왼쪽 뒤에, 나머지는 건너편에 나란히 선다
        static readonly float[] ShoreAt = { 141, 44, 58 };

        /// <summary>k번째 나무가 설 물가.</summary>
        Vector3 Shore(int k, out float scale)
        {
            scale = _s * (k == 0 ? 1.16f : k == 1 ? 1.02f : 0.84f);
            return Bank(ShoreAt[k % Trees], k == 2 ? 1.7f : 0.95f);
        }

        /// <summary>계절마다 다른 가지. 0 꽃, 1 푸른 잎, 2 단풍, 3 눈.</summary>
        static int CrownOf(int season) => season == 0 || season == 4 ? 1 : season == 1 ? 2 : season == 2 ? 3 : 0;

        static Mesh Crown(int seed, int kind)
        {
            switch (kind)
            {
                // 산벚은 꽃과 붉은 새잎이 함께 돋는다
                case 0: return GuestMeshes.Crown(seed, Palette.Hex(0xC98A9C), Palette.Hex(0xFFF0F2), Palette.Hex(0x8A4438), 0.09f, 24, 0.068f, 0.25f, 0, 0.17f);
                case 1: return GuestMeshes.Crown(seed, Palette.Hex(0x1F3A2C), Palette.Hex(0x7FA66C), Palette.Hex(0x4F7A58), 0.2f, 22, 0.078f, 0.27f, 0.15f, 0.05f);
                case 2: return GuestMeshes.Crown(seed, Palette.Hex(0x7A2A20), Palette.Hex(0xE8923E), Palette.Hex(0xC2412C), 0.25f, 17, 0.072f, 0.26f, 0.1f, 0.10f);
                default: return GuestMeshes.Crown(seed, Palette.Hex(0xA9BCD2), Palette.Hex(0xF4F8FD), Palette.Hex(0xDCE6F2), 0.2f, 9, 0.064f, 0.12f, 0.78f, 0.12f);
            }
        }

        // 글과 도구가 놓인 아래쪽을 비켜 물가를 떠돈다
        static readonly float[] ReplyAt = { 214, 338, 12 };

        void Left(Game g, in Game.GuestInfo q, float dt)
        {
            // 눈사람은 벗이 떠나며 물가에 세워 둔다
            bool sweeping = q.Phase != GuestPhase.Away && q.Phase != GuestPhase.Leaving && q.Who == GuestId.Sweeper && !q.Known;
            bool man = g.Helped(GuestId.Sweeper) && !sweeping;
            if (man && _snowman == null)
            {
                _snowman = Make("Snowman");
                Part(_snowman, "Snowman", GuestMeshes.Snowman());
            }
            if (_snowman != null)
            {
                _snowmanUp = Mathf.MoveTowards(_snowmanUp, man ? 1 : 0, dt * 0.5f);
                Put(_snowman, Bank(160, 0.55f) + Vector3.up * Sway(0.8f, 0.02f * _s), 152, _s * 0.98f);
                _snowman.T.rotation *= Quaternion.Euler(Sway(0.7f, 1.2f), 0, Sway(0.9f, 1.5f, 1));
                Show(_snowman, _snowmanUp);
            }

            int planted = Mathf.Min(Trees, g.Perm.guests[(int)GuestId.Planter]);
            bool carrying = q.Who == GuestId.Planter && (q.Phase == GuestPhase.Thanks || q.Phase == GuestPhase.Leaving && q.Step >= Game.TreeSteps);
            // 막 키운 나무는 섬에 실려 오는 동안 물가에 미리 서 있지 않는다. 자리가 다 찼으면 처음 자리로 겹쳐 온다
            int count = g.Perm.guests[(int)GuestId.Planter];
            _planted = Mathf.Max(0, count - (carrying ? 1 : 0)) % Trees;
            if (carrying && count <= Trees) planted--;
            int crown = CrownOf(g.SeasonNow);
            for (int k = 0; k < Trees; k++)
            {
                bool stands = k < planted;
                if (!stands && _shoreIsle[k] == null) continue;
                if (_shoreIsle[k] == null)
                {
                    _shoreIsle[k] = Make("Shore " + (k + 1));
                    _shoreIsle[k].Wet = 0.5f;
                    Part(_shoreIsle[k], "Ground", GuestMeshes.Islet(3 + k));
                    _shoreTree[k] = Make("Shore Tree " + (k + 1));
                    Part(_shoreTree[k], "Tree", GuestMeshes.Tree(1 + k));
                    // 섬이 막 닿은 자리라면 이어서 보이게 곧바로 세운다
                    if (k == 0 || _isle != null && _isle.Shown > 0) _stands[k] = _isle != null && _isle.Shown > 0 ? 1 : 0;
                }
                _stands[k] = Mathf.MoveTowards(_stands[k], stands ? 1 : 0, dt * 0.7f);
                var at = Shore(k, out float big);
                at.y = Sway(0.7f, 0.010f * _s);
                Put(_shoreIsle[k], at, 0, big);
                Show(_shoreIsle[k], _stands[k]);
                var foot = at + new Vector3(0.16f, 0.195f, 0.10f) * big;
                var lean = Quaternion.Euler(Sway(0.9f, 1.2f, k), 40, Sway(0.7f, 1.0f, 1 + k));
                _shoreTree[k].T.SetPositionAndRotation(foot, lean);
                _shoreTree[k].T.localScale = Vector3.one * (big * 1.06f);
                Show(_shoreTree[k], _stands[k]);
                for (int c = 0; c < 4; c++)
                {
                    var x = _crown[k, c];
                    bool on = stands && c == crown;
                    if (x == null)
                    {
                        if (!on) continue;
                        x = _crown[k, c] = Make("Crown " + (k + 1) + "-" + c);
                        x.Emit = c == 3 ? White : c == 2 ? Palette.Lin(0xFFD2A0) : Blush;
                        Part(x, "Crown", Crown(1 + k, c));
                        // 막 닿은 나무는 핀 채로 이어받고, 불러온 호수에서는 곧바로 제철의 모습이다. 철이 바뀐 것이면 서서히 번진다
                        bool dressed = false;
                        for (int o = 0; o < 4; o++) dressed |= o != c && _crown[k, o] != null && _crown[k, o].Shown > 0;
                        Show(x, !dressed && (_stands[k] >= 1 || _t < 2) ? 1 : 0);
                    }
                    x.T.SetPositionAndRotation(foot, lean);
                    x.T.localScale = Vector3.one * (big * 1.06f);
                    Show(x, Mathf.Min(_stands[k], Mathf.MoveTowards(Mathf.Max(0, x.Shown), on ? 1 : 0, dt * 0.35f)));
                }
                if (stands && crown == 0 && Random.value < dt * 1.5f) Petal(foot + Vector3.up * 1.6f * big, 0.8f * big);
            }

            // 답장. 부친 편지마다 한 척씩 물가를 돈다
            int replies = Mathf.Min(_reply.Length, g.Perm.guests[(int)GuestId.Writer] - (q.Who == GuestId.Writer && q.Phase == GuestPhase.Thanks ? 1 : 0));
            for (int k = 0; k < _reply.Length; k++)
            {
                bool on = k < replies;
                if (!on && _reply[k] == null) continue;
                if (_reply[k] == null)
                {
                    _reply[k] = Make("Reply " + (k + 1));
                    _reply[k].Emit = Paper;
                    Part(_reply[k], "Letter", GuestMeshes.PaperBoat());
                }
                _floats[k] = Mathf.MoveTowards(_floats[k], on ? 1 : 0, dt * 0.4f);
                float a = ReplyAt[k] + (_calm ? 0 : Mathf.Sin(_t * 0.021f + k * 2) * 9);
                Put(_reply[k], Bank(a, 0.40f + 0.18f * k) + Vector3.up * (0.03f * _s + Sway(1.7f, 0.018f * _s, k)), -a + 25 * k, _s * 1.05f);
                _reply[k].T.rotation *= Quaternion.Euler(Sway(1.3f, 4, k), 0, Sway(1.1f, 6, k * 2));
                Show(_reply[k], _floats[k]);
            }
        }

        // ─── 사건 ─────────────────────────────────────────────────────

        public void OnEvent(in GameEvent e)
        {
            if (e.Kind == GameEventKind.BellRung) { _perk = 3.6f; return; }
            if (e.Kind < GameEventKind.GuestCame) return;
            var g = _host.Game;
            var lake = _host.Lake;
            var at = new Vector3(e.X, 0.10f * _s, e.Y);
            var flat = new Vector2(e.X, e.Y);
            var who = (GuestId)Mathf.Max(0, e.Index);
            switch (e.Kind)
            {
                case GameEventKind.GuestActs when who == GuestId.Sweeper: Puff(at, 9, 1.3f); break;
                case GameEventKind.GuestActs when who == GuestId.Planter:
                    lake.Burst(new Vector3(e.X, 0.30f * _s, e.Y), 6, 0.7f * _s, Palette.Lin(0xC9B79A) * 0.8f, 0.05f * _s, 0.5f);
                    break;
                case GameEventKind.GuestActs when who == GuestId.Dog:
                    if (e.Value == 0)
                    {
                        _stickState = 1;
                        _stickAge = 0;
                        _stickFrom = On(0, 1.0f, -1.1f);
                        _stickTo = new Vector3(e.X, 0, e.Y);
                        break;
                    }
                    _stickState = e.Value == 1 ? 2 : 0;
                    lake.AddRing(flat, 0.2f * _s, 1.5f * _s, 0.9f, 0.05f * _s, 0.7f, Palette.Lin(0xCFE0F4));
                    lake.Burst(at, e.Value == 1 ? 8 : 26, 1.6f * _s, Palette.Lin(e.Value == 1 ? 0xCFE0F4 : 0xFFF1D2) * 1.5f, 0.09f * _s, 0.9f);
                    break;
                case GameEventKind.GuestHand when who == GuestId.Sweeper:
                    if (_t - _puff < 0.045f) break;
                    _puff = _t;
                    Puff(at, 5, 1.1f);
                    break;
                case GameEventKind.GuestHand when who == GuestId.Planter:
                {
                    _rim = 1.6f;
                    Color c = Palette.Lin(Palette.Tones[Game.TreeTone((int)e.Value)]);
                    lake.AddRing(flat, g.RimRadius, g.RimRadius + 0.9f * _s, 0.8f, 0.06f * _s, 0.4f, c * 1.6f);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i / 12f * 6.283f;
                        lake.Burst(new Vector3(e.X + Mathf.Cos(a) * g.RimRadius, 0.05f, e.Y + Mathf.Sin(a) * g.RimRadius), 2, 0.8f * _s, c * 1.7f, 0.075f * _s, 0.9f);
                    }
                    break;
                }
                case GameEventKind.GuestHand when who == GuestId.Writer:
                    lake.AddRing(flat, 0.25f * _s, 1.1f * _s, 0.7f, 0.05f * _s, 0.4f, Palette.Lin(0xFFF1D2) * 0.9f);
                    break;
                case GameEventKind.GuestHand when who == GuestId.Dog:
                    _shake = 0.9f;
                    lake.Burst(On(0, 0.6f, -1.3f), 24, 1.4f * _s, Palette.Lin(0xFFF1D2) * 1.7f, 0.09f * _s, 1.1f);
                    break;
                case GameEventKind.GuestMiss:
                    lake.AddRing(flat, g.RimRadius * 0.98f, g.RimRadius * 0.7f, 0.5f, 0.04f * _s, 0.1f, Palette.Lin(Palette.MarkFaint));
                    break;
                case GameEventKind.GuestHelped:
                {
                    var told = (GuestId)(e.Index < 0 ? -1 - e.Index : e.Index);
                    if (told == GuestId.Sweeper) _met = true;
                    if (told == GuestId.Writer)
                    {
                        _sent = true;
                        // 못 부친 편지들이 따라 오른다
                        for (int i = 0; i < 7; i++)
                        {
                            var p = new Vector3(e.X + Random.Range(-2.6f, 2.6f) * _s, 0.2f, g.BeaconY + Random.Range(-1.2f, 1.6f) * _s);
                            _host.Creatures.ReleaseLantern(p, Palette.Lin(0xFFC98A), 2.4f + i * 0.45f, 0.62f * _s);
                        }
                    }
                    lake.AddRing(flat, 0.4f, g.LakeRadius * 1.5f, 3f, 0.4f, 1.4f, Palette.Lin(Palette.Mark) * 1.5f);
                    if (told == GuestId.Planter)
                        for (int i = 0; i < 46; i++) Petal(new Vector3(e.X, 1.9f * _s, e.Y), 0.9f * _s);
                    break;
                }
            }
        }

        // ─── 매 프레임 ────────────────────────────────────────────────

        public void Snap()
        {
            foreach (var x in new[] { _ice, _snow, _friend, _isle, _tree, _bud, _bloom, _gran, _raft, _writer, _letter, _beacon, _dogSit, _dogSwim, _dogSleep, _stick, _snowman }) Show(x, 0);
            foreach (var x in _things) Show(x, 0);
            foreach (var x in _shoreIsle) Show(x, 0);
            foreach (var x in _shoreTree) Show(x, 0);
            foreach (var x in _reply) Show(x, 0);
            _snowIn = _grown = _grownV = _wade = _perk = 0;
            _met = _sent = _dogHere = false;
            _fresh = true;
            _stickState = 0;
            // 불러온 호수에는 두고 간 것이 처음부터 제자리에 있다
            var g = _host.Game;
            _snowmanUp = g.Helped(GuestId.Sweeper) ? 1 : 0;
            for (int k = 0; k < Trees; k++) _stands[k] = k < g.Perm.guests[(int)GuestId.Planter] ? 1 : 0;
            for (int k = 0; k < _floats.Length; k++) _floats[k] = k < g.Perm.guests[(int)GuestId.Writer] ? 1 : 0;
            foreach (var x in _crown) Show(x, 0);
        }

        public void Tick(float dt)
        {
            var g = _host.Game;
            _s = g.BoatScale;
            _t = _host.ViewTime;
            _calm = g.Data.settings.reduceMotion;
            var q = g.Guest;
            bool on = q.Phase != GuestPhase.Away;
            float age = q.Age + (g.GuestWaits || !on ? 0 : g.Alpha * LakeSim.Dt);
            Left(g, q, dt);
            Friend(g, q, on && q.Who == GuestId.Sweeper, age, dt);
            Planter(g, q, on && q.Who == GuestId.Planter, age, dt);
            Writer(g, q, on && q.Who == GuestId.Writer, age, dt);
            Dog(g, q, on && q.Who == GuestId.Dog, age, dt);
        }
    }
}
