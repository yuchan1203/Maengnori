using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Maengnori.Core;

namespace Maengnori
{
    /// <summary>연꽃과 물결, 붓길, 피어오르는 빛을 그린다. 규칙의 상태를 읽기만 한다.</summary>
    public sealed class LakeView : MonoBehaviour
    {
        [StructLayout(LayoutKind.Sequential)]
        struct LotusData
        {
            public Vector2 Pos;
            public float Tone, Seed, Age, Ready, Born, Streak, Mute, Scale, Loud;
            /// <summary>1이면 밭의 꽃이 아니라 따로 띄운 꽃이다. 둘레가 물러나거나 밭이 차도 여려지지 않는다.</summary>
            public float Alone;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct RingData
        {
            public Vector2 Center;
            public float Radius, Width;
            public Vector4 Color;
            public float Height, Kind;
            public Vector2 Pad;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MoteData
        {
            public Vector3 A;
            public float Age;
            public Vector3 B;
            public float Size;
            public Vector3 Color;
            public float Kind;
        }

        const int MaxRings = 4096, MaxDecals = 64, MaxMotes = 3072, MaxBlooms = 8;

        static readonly int IdLotus = Shader.PropertyToID("_Lotus"), IdRings = Shader.PropertyToID("_Rings"), IdMotes = Shader.PropertyToID("_Motes");
        static readonly int IdLotusSize = Shader.PropertyToID("_LotusSize"), IdGlowGain = Shader.PropertyToID("_GlowGain"), IdCrowd = Shader.PropertyToID("_Crowd");
        static readonly int IdSurface = Shader.PropertyToID("_SurfaceTex"), IdGlow = Shader.PropertyToID("_GlowTex");
        static readonly int IdFocus = Shader.PropertyToID("_Focus"), IdFieldDim = Shader.PropertyToID("_FieldDim");
        static readonly int IdPathColor = Shader.PropertyToID("_PathColor"), IdPathFlow = Shader.PropertyToID("_PathFlow");

        GameHost _host;
        ArtLibrary _art;
        Mesh _lotusHigh, _lotusLow, _pad, _ringMesh, _quad, _strip;
        Rows<LotusData> _lotusRows;
        Rows<RingData> _ringRows, _decalRows;
        Rows<MoteData> _moteRows;
        readonly LotusData[] _lotus = new LotusData[LakeSim.MaxLotus + MaxBlooms];
        readonly RingData[] _rings = new RingData[MaxRings];
        readonly RingData[] _decals = new RingData[MaxDecals];
        readonly MoteData[] _motes = new MoteData[MaxMotes];
        readonly float[] _moteLife = new float[MaxMotes];
        readonly float[] _px = new float[LakeSim.MaxLotus], _py = new float[LakeSim.MaxLotus];
        readonly float[] _mute = new float[LakeSim.MaxLotus];
        int _moteNext, _moteHigh, _shown, _drawn, _ringCount, _decalCount;
        CommandBuffer _cmd;
        MaterialPropertyBlock _lotusProps, _moteProps, _ringProps, _decalProps, _pathProps, _draftProps;

        public RenderTexture Surface { get; private set; }
        public RenderTexture Glow { get; private set; }
        /// <summary>수면 텍스처가 덮는 정사각형의 반폭.</summary>
        public float Half { get; private set; } = 12;

        Mesh _pathMesh, _draftMesh;
        bool _pathDirty = true;
        bool _draftOn;
        float _pathGlow;
        /// <summary>붓을 든 동안 길이 또렷해진다.</summary>
        public bool BrushMode;

        // 화면이 얹는 것
        public bool CursorOn;
        public Vector2 Cursor;
        public float CursorRadius, CursorCharge;
        public Color CursorColor = Color.white;
        readonly List<FreeRing> _free = new List<FreeRing>();

        struct FreeRing
        {
            public Vector2 C;
            public float Age, Life, From, To, Width, Height;
            public Color Color;
        }

        public void Init(GameHost host)
        {
            _host = host;
            _art = host.Art;
            _lotusHigh = MeshKit.Lotus(new[] { 8, 8, 6 }, 2, 5);
            _lotusLow = MeshKit.Lotus(new[] { 7, 5 }, 2, 3);
            _pad = MeshKit.Pad();
            _ringMesh = MeshKit.Ring();
            _quad = MeshKit.Quad();
            _strip = MeshKit.Strip(10);
            _lotusRows = new Rows<LotusData>("LotusRows", LakeSim.MaxLotus + MaxBlooms);
            _ringRows = new Rows<RingData>("RingRows", MaxRings);
            _decalRows = new Rows<RingData>("DecalRows", MaxDecals);
            _moteRows = new Rows<MoteData>("MoteRows", MaxMotes);
            for (int i = 0; i < MaxMotes; i++) _motes[i].Age = 1;
            _lotusProps = new MaterialPropertyBlock();
            _lotusProps.SetTexture(IdLotus, _lotusRows.Texture);
            _moteProps = new MaterialPropertyBlock();
            _moteProps.SetTexture(IdMotes, _moteRows.Texture);
            _ringProps = new MaterialPropertyBlock();
            _ringProps.SetTexture(IdRings, _ringRows.Texture);
            _decalProps = new MaterialPropertyBlock();
            _decalProps.SetTexture(IdRings, _decalRows.Texture);
            _pathProps = new MaterialPropertyBlock();
            _draftProps = new MaterialPropertyBlock();
            _cmd = new CommandBuffer { name = "Maengnori Lake Surface" };
            _pathMesh = new Mesh { name = "Path" };
            _pathMesh.MarkDynamic();
            _draftMesh = new Mesh { name = "Draft" };
            _draftMesh.MarkDynamic();
            CreateTargets();
        }

        void CreateTargets()
        {
            int size = _host.Quality > 0 ? 2048 : 1024;
            if (Surface != null && Surface.width == size) return;
            Release();
            Surface = new RenderTexture(size, size, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
                { name = "LakeSurface", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = true, autoGenerateMips = false };
            Glow = new RenderTexture(512, 512, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
                { name = "LakeGlow", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Surface.Create();
            Glow.Create();
            Shader.SetGlobalTexture(IdSurface, Surface);
            Shader.SetGlobalTexture(IdGlow, Glow);
        }

        void Release()
        {
            if (Surface != null) { Surface.Release(); Destroy(Surface); }
            if (Glow != null) { Glow.Release(); Destroy(Glow); }
        }

        void OnDestroy()
        {
            _lotusRows?.Dispose();
            _ringRows?.Dispose();
            _decalRows?.Dispose();
            _moteRows?.Dispose();
            _cmd?.Dispose();
            Release();
        }

        public void QualityChanged() => CreateTargets();

        // ─── 사건 ─────────────────────────────────────────────────────

        public void Snap()
        {
            _shown = 0;
            _pathDirty = true;
        }

        public void OnEvent(in GameEvent e)
        {
            switch (e.Kind)
            {
                case GameEventKind.LayoutChanged: _pathDirty = true; break;
                case GameEventKind.Tap:
                    AddRing(new Vector2(e.X, e.Y), 0.1f, _host.Game.TapRadius * 0.8f, 0.55f, 0.12f, 0.7f, Palette.Lin(0xFFF1D2) * 1.5f);
                    Burst(new Vector3(e.X, 0.05f, e.Y), 16, 1.7f, Palette.Lin(0xFFE7B8) * 1.7f, 0.11f, 0.7f);
                    Flash(new Vector3(e.X, 0.25f, e.Y), 1.15f, Palette.Lin(0xFFF1D2) * 1.3f, 0.24f);
                    break;
                case GameEventKind.Heavy:
                    AddRing(new Vector2(e.X, e.Y), 0.1f, _host.Game.TapRadius * 1.4f, 0.9f, 0.22f, 1.1f, Palette.Lin(0xFFD98A) * 1.4f);
                    Burst(new Vector3(e.X, 0.05f, e.Y), 34, 2.4f, Palette.Lin(0xFFD98A) * 1.8f, 0.15f, 1f);
                    Flash(new Vector3(e.X, 0.25f, e.Y), 1.8f, Palette.Lin(0xFFD98A) * 1.6f, 0.4f);
                    break;
                case GameEventKind.StoneBroken:
                    AddRing(new Vector2(e.X, e.Y), 0.3f, _host.Game.LakeRadius * 1.6f, 3.2f, 0.5f, 1.8f, Palette.Lin(0xFFC765) * 2f);
                    Burst(new Vector3(e.X, 0.4f, e.Y), 150, 4.2f, Palette.Lin(0xFFC765) * 2.4f, 0.20f, 1.8f);
                    Flash(new Vector3(e.X, 0.6f, e.Y), 5.5f, Palette.Lin(0xFFD98A) * 2.6f, 0.8f);
                    break;
                case GameEventKind.TargetProgress:
                    var touched = Palette.Lin(e.Index == 0 ? Palette.Frost : Palette.Sprout);
                    AddRing(new Vector2(e.X, e.Y), 0.3f, 1.2f, 0.5f, 0.08f, 0.6f, touched);
                    Burst(new Vector3(e.X, 0.35f, e.Y), 9, 1.4f, touched * 1.8f, 0.09f, 0.7f);
                    break;
                case GameEventKind.TargetDone:
                    Burst(new Vector3(e.X, 0.3f, e.Y), 60, 2.4f, Palette.Lin(0xCFE0FF) * 2f, 0.15f, 1.3f);
                    Flash(new Vector3(e.X, 0.4f, e.Y), 2.6f, Palette.Lin(0xCFE0FF) * 1.8f, 0.6f);
                    break;
                case GameEventKind.VisitorCaught:
                    Burst(new Vector3(e.X, 0.9f, e.Y), 70, 3f, Palette.Lin(0xFFE28A) * 2.2f, 0.16f, 1.2f);
                    Flash(new Vector3(e.X, 0.9f, e.Y), 2.8f, Palette.Lin(0xFFE7B8) * 2f, 0.5f);
                    break;
                case GameEventKind.Lightning:
                    Burst(new Vector3(e.X, 0.3f, e.Y), 40, 3.4f, Palette.Lin(0xD9E6FF) * 2.6f, 0.13f, 0.7f);
                    Flash(new Vector3(e.X, 0.5f, e.Y), 4.5f, Palette.Lin(0xD9E6FF) * 3f, 0.35f);
                    break;
                case GameEventKind.StreakRecord:
                    if (e.Value >= 2) Flash(new Vector3(e.X, 0.6f, e.Y), 1.6f + (float)e.Value * 0.12f, Palette.Lin(0xFFF1D2) * 2f, 0.5f);
                    break;
                case GameEventKind.FeverStart:
                    AddRing(Vector2.zero, 0.5f, _host.Game.LakeRadius * 1.3f, 2.2f, 0.7f, 1.6f, Palette.Lin(0xFFB24A) * 2f);
                    break;
                case GameEventKind.BellRung:
                    AddRing(Vector2.zero, 0.5f, _host.Game.LakeRadius * 1.8f, 3.6f, 0.8f, 2.2f, Palette.Lin(0xFFD27A) * 2.4f);
                    Burst(new Vector3(0, 1.2f, 0), 90, 4f, Palette.Lin(0xFFD27A) * 2.2f, 0.18f, 1.8f);
                    break;
                case GameEventKind.Still:
                case GameEventKind.ActStarted:
                    Snap();
                    break;
            }
        }

        public void OnNote(in NoteEvent n)
        {
            // 연쇄가 커질수록 한 송이가 내는 불티를 줄여 화면이 하얗게 타지 않게 한다
            int busy = _host.Game.Sim.Chain;
            float chance = Mathf.Clamp01(90f / Mathf.Max(90, busy)) * (_host.Quality > 0 ? 1 : 0.5f);
            Color c = Palette.Lin(Palette.Tones[Mathf.Min(n.Tone, Palette.Tones.Length - 1)]);
            if (n.Linked && UnityEngine.Random.value < chance * 1.4f)
                Link(new Vector3(n.Px, 0.32f, n.Py), new Vector3(n.X, 0.36f, n.Y), c * (1.1f + 0.12f * n.Streak), 0.045f + 0.004f * Mathf.Min(n.Streak, 12), 0.55f);
            if (UnityEngine.Random.value < chance)
            {
                int k = n.Overlap ? 1 : 2 + (n.Streak >= 3 ? 2 : 0);
                for (int i = 0; i < k; i++)
                {
                    var v = UnityEngine.Random.insideUnitSphere * 0.55f;
                    v.y = UnityEngine.Random.Range(0.7f, 1.7f) + n.Streak * 0.05f;
                    Mote(new Vector3(n.X, 0.3f, n.Y) + UnityEngine.Random.insideUnitSphere * 0.12f, v, c * 1.6f, UnityEngine.Random.Range(0.05f, 0.10f), UnityEngine.Random.Range(0.8f, 1.5f));
                }
            }
            if (n.Source == RippleKind.Rain && UnityEngine.Random.value < chance)
                AddRing(new Vector2(n.X, n.Y), 0.05f, 0.7f, 0.5f, 0.035f, 0.2f, Palette.Lin(0x9DB7E8) * 0.5f);
        }

        // ─── 빛 알갱이 ────────────────────────────────────────────────

        int NextMote()
        {
            int i = _moteNext;
            _moteNext = (_moteNext + 1) % MaxMotes;
            _moteHigh = Mathf.Max(_moteHigh, i + 1);
            return i;
        }

        public void Mote(Vector3 at, Vector3 velocity, Color c, float size, float life)
        {
            int i = NextMote();
            _motes[i] = new MoteData { A = at, B = velocity * life, Color = new Vector3(c.r, c.g, c.b), Size = size, Kind = 0 };
            _moteLife[i] = life;
        }

        public void Link(Vector3 from, Vector3 to, Color c, float size, float life)
        {
            int i = NextMote();
            _motes[i] = new MoteData { A = from, B = to, Color = new Vector3(c.r, c.g, c.b), Size = size, Kind = 1 };
            _moteLife[i] = life;
        }

        public void Flash(Vector3 at, float size, Color c, float life)
        {
            int i = NextMote();
            _motes[i] = new MoteData { A = at, B = Vector3.zero, Color = new Vector3(c.r, c.g, c.b), Size = size, Kind = 2 };
            _moteLife[i] = life;
        }

        public void Burst(Vector3 at, int count, float speed, Color c, float size, float life)
        {
            if (_host.Quality == 0) count = count / 2 + 1;
            for (int i = 0; i < count; i++)
            {
                var v = UnityEngine.Random.onUnitSphere * speed * UnityEngine.Random.Range(0.35f, 1f);
                v.y = Mathf.Abs(v.y) * 0.9f + 0.3f;
                Mote(at, v, c, size * UnityEngine.Random.Range(0.5f, 1.2f), life * UnityEngine.Random.Range(0.6f, 1.2f));
            }
        }

        public void AddRing(Vector2 at, float from, float to, float life, float width, float height, Color c)
        {
            if (_free.Count > 200) _free.RemoveAt(0);
            _free.Add(new FreeRing { C = at, From = from, To = to, Life = life, Width = width, Height = height, Color = c });
        }

        // ─── 붓길 ─────────────────────────────────────────────────────

        readonly List<CombineInstance> _combine = new List<CombineInstance>();

        void RebuildPath()
        {
            _pathDirty = false;
            var g = _host.Game;
            foreach (var c in _combine) Destroy(c.mesh);
            _combine.Clear();
            if (!g.BrushUnlocked) { _pathMesh.Clear(); return; }
            // 줄이 여럿이어도 붓 자국은 한 획의 굵기로 둔다. 넓히면 굽은 안쪽에서 띠가 겹친다
            const float half = 0.62f;
            foreach (var s in g.Layout.Paths)
            {
                var m = new Mesh();
                MeshKit.Path(m, s, 1, half);
                _combine.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity });
            }
            _pathMesh.Clear();
            _pathMesh.indexFormat = IndexFormat.UInt32;
            if (_combine.Count > 0) _pathMesh.CombineMeshes(_combine.ToArray(), true, false);
            _pathMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500);
        }

        /// <summary>긋고 있는 획을 미리 보인다. null이면 지운다.</summary>
        public void Draft(Stroke s)
        {
            _draftOn = s != null && s.Count > 1;
            if (_draftOn) MeshKit.Path(_draftMesh, s, _host.Game.LakeRadius, 0.55f);
        }

        // ─── 매 프레임 ────────────────────────────────────────────────

        public void Tick(float dt)
        {
            var g = _host.Game;
            var sim = g.Sim;
            Half = Mathf.Max(11f, g.LakeRadius + 3.2f);
            if (_pathDirty) RebuildPath();
            UpdateLotus(g, sim, dt);
            // 아직 물을 두드려 보지 않았으면 첫 연꽃으로 고리를 모아 누를 자리를 알린다
            if (g.Stats.taps < 3 && sim.Count > 0 && _host.Started && !_host.Story.Busy && (_beckon -= dt) <= 0)
            {
                _beckon = 1.6f;
                AddRing(new Vector2(sim.X[0], sim.Y[0]), 1.7f, 0.45f, 1.3f, 0.055f, 0.2f, Palette.Lin(Palette.Gold) * 1.6f);
            }
            UpdateRings(g, sim, dt);
            UpdateDecals(g);
            UpdateMotes(dt);
            _pathGlow = Mathf.MoveTowards(_pathGlow, BrushMode ? 1 : 0, dt * 3);
        }

        void UpdateLotus(Game g, LakeSim sim, float dt)
        {
            float alpha = g.Alpha;
            int n = sim.Count, tick = sim.Tick;
            float glide = 1 - Mathf.Exp(-dt * 5.5f);
            // 밭이 차면 저절로 도는 울림은 잔잔히 두고 손과 악기가 울린 꽃, 상생이 높은 꽃만 환하게 터뜨린다.
            // 맥놀이가 일어난 동안에는 온 호수가 함께 밝아진다
            _blaze = Mathf.MoveTowards(_blaze, g.Run.feverLeft > 0 ? 1 : 0, dt * 1.6f);
            float crowd = Crowd(n), cap = Mathf.Max(3, sim.P.StreakCap);
            for (int i = 0; i < n; i++)
            {
                if (i >= _shown) { _px[i] = sim.X[i]; _py[i] = sim.Y[i]; }
                else
                {
                    _px[i] += (sim.X[i] - _px[i]) * glide;
                    _py[i] += (sim.Y[i] - _py[i]) * glide;
                }
                float born = (tick - sim.BornTick[i] + alpha) * LakeSim.Dt;
                float grow = born > 1.2f ? 1 : EaseOutBack(born / 0.7f);
                float muteTo = sim.MutedUntil[i] > tick ? 1 : 0;
                _mute[i] = Mathf.MoveTowards(_mute[i], muteTo, dt * 5);
                bool ghost = sim.ToneOf[i] == (byte)Tone.Ghost;
                ref var d = ref _lotus[i];
                d.Pos = new Vector2(_px[i], _py[i]);
                d.Tone = sim.ToneOf[i];
                d.Seed = Frac(i * 0.61803399f + 0.137f);
                d.Age = Mathf.Min(1000, (tick - Mathf.Max(sim.LastResTick[i], sim.LastLightTick[i]) + alpha) * LakeSim.Dt);
                d.Ready = Mathf.Min(1000, (tick - sim.ReadyTick[i] + alpha) * LakeSim.Dt);
                d.Born = born;
                d.Streak = sim.StreakOf[i];
                d.Mute = _mute[i];
                d.Scale = grow * (ghost ? 1.32f : 0.92f + 0.16f * Frac(i * 0.7548777f));
                float high = Mathf.Min(1, d.Streak / cap);
                bool struck = sim.SourceOf[i] != RippleKind.Lotus && sim.SourceOf[i] != RippleKind.Echo;
                d.Loud = struck ? 1 + 0.25f * crowd : Mathf.Lerp(1, Mathf.Lerp(0.42f + 0.40f * high * high, 1, _blaze), crowd);
                d.Alone = 0;
                if (_clearing > 0) Part(ref d);
            }
            _shown = n;
            for (int i = 0; i < _blooms.Count; i++) _lotus[n + i] = _blooms[i];
            _drawn = n + _blooms.Count;
            _blooms.Clear();
            _clearing = _hullSize = 0;
            _rooms.Clear();
            if (_drawn > 0) _lotusRows.Set(_lotus, _drawn);
        }

        // ─── 따로 띄운 꽃과 배가 드는 자리 ────────────────────────────

        readonly List<LotusData> _blooms = new List<LotusData>();
        struct Room { public Vector2 At, Half; public float Power; public bool Round; }
        readonly List<Room> _rooms = new List<Room>();
        Vector2 _hullAt, _hullDir;
        float _clearing, _hullSize;

        /// <summary>밭에 없는 꽃 하나를 이번 프레임에 띄운다.</summary>
        /// <param name="age">울린 뒤 지난 시간.</param>
        /// <param name="ready">깨어난 뒤 지난 시간. 음수면 오므린다.</param>
        public void Bloom(Vector2 at, int tone, float age, float ready, float scale)
        {
            if (_blooms.Count >= MaxBlooms || scale <= 0.01f) return;
            _blooms.Add(new LotusData { Pos = at, Tone = tone, Seed = Frac(tone * 0.37f + 0.21f), Age = age, Ready = ready, Born = 9, Scale = scale, Loud = 1.2f, Alone = 1 });
        }

        /// <summary>네모난 자리의 연꽃을 물 밑으로 가라앉힌다. 울리는 것은 그대로다. 한 프레임에 여섯 곳까지 비운다.</summary>
        /// <param name="round">둥근 자리로 비운다.</param>
        public void Clear(Vector2 at, Vector2 half, float power, bool round = false)
        {
            if (power <= 0 || _rooms.Count >= 6) return;
            _clearing = 1;
            _rooms.Add(new Room { At = at, Half = half, Power = power, Round = round });
        }

        /// <summary>배가 지나는 자리의 연잎을 옆으로 밀어낸다.</summary>
        public void Hull(Vector2 at, float yaw, float size)
        {
            _clearing = 1;
            _hullAt = at;
            _hullDir = new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw));
            _hullSize = size;
        }

        void Part(ref LotusData d)
        {
            if (_hullSize > 0)
            {
                // 배의 등줄기에서 가장 가까운 곳으로부터 밀려난다
                Vector2 to = d.Pos - _hullAt;
                float along = Mathf.Clamp(Vector2.Dot(to, _hullDir), -1.15f * _hullSize, 1.15f * _hullSize), reach = 0.95f * _hullSize;
                Vector2 off = to - _hullDir * along;
                float far = off.magnitude;
                if (far < reach) d.Pos += (far > 0.01f ? off / far : new Vector2(-_hullDir.y, _hullDir.x)) * (reach - far) * 0.8f;
            }
            foreach (var r in _rooms)
            {
                float x = Mathf.Abs(d.Pos.x - r.At.x) / r.Half.x, y = Mathf.Abs(d.Pos.y - r.At.y) / r.Half.y;
                float inside = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.86f, 1.12f, r.Round ? Mathf.Sqrt(x * x + y * y) : Mathf.Max(x, y)));
                d.Scale *= 1 - inside * r.Power;
            }
        }

        static float Frac(float v) => v - Mathf.Floor(v);

        /// <summary>밭이 찬 정도.</summary>
        static float Crowd(int n) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(180, 900, n));
        float _blaze, _beckon;

        static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t) - 1;
            return 1 + 2.7f * t * t * t + 1.7f * t * t;
        }

        void PushRing(Vector2 c, float radius, float width, Color color, float power, float height, float kind = 0)
        {
            if (_ringCount >= MaxRings) return;
            _rings[_ringCount++] = new RingData
            {
                Center = c, Radius = radius, Width = width, Color = new Vector4(color.r, color.g, color.b, power), Height = height, Kind = kind
            };
        }

        struct Band { public Vector2 C; public float Radius, Width, Power, Height; public Color Color; }
        readonly List<Band> _hoops = new List<Band>();

        /// <summary>이번 프레임에 수면에 그을 둥근 선. 스스로 번지거나 사라지지 않는다.</summary>
        public void Hoop(Vector2 c, float radius, float width, Color color, float power, float height)
        {
            if (power > 0.01f && _hoops.Count < 16) _hoops.Add(new Band { C = c, Radius = radius, Width = width, Power = power, Height = height, Color = color });
        }

        int _every = 1;

        void UpdateRings(Game g, LakeSim sim, float dt)
        {
            _ringCount = 0;
            float alpha = g.Alpha;
            int active = sim.ActiveRipples;
            // 물결이 많을수록 한 줄 한 줄은 여려진다. 또렷한 선은 손과 악기에만
            float dim = 1f / (1f + Mathf.Pow(active / 55f, 1.15f));
            float swell = 1f / (1f + active / 260f);
            // 물결이 아주 많으면 고르게 골라 그리고, 물이 일렁이는 결이 그대로이도록 남은 것을 진하게 한다. 한 줄 한 줄은 이미 보이지 않을 만큼 옅다
            int most = _host.Quality == 0 ? 600 : 1000;
            if (active > _every * most * 1.1f) _every++;
            else if (_every > 1 && active < (_every - 1) * most * 0.9f) _every--;
            var r = sim.Ripples;
            for (int i = 0; i < sim.RippleHighWater; i++)
            {
                if (!r[i].Alive) continue;
                bool lotus = r[i].Kind == RippleKind.Lotus || r[i].Kind == RippleKind.Echo;
                if (lotus && i % _every != 0) continue;
                float age = (sim.Tick - r[i].BirthTick + alpha) * LakeSim.Dt;
                float radius = Mathf.Min(age * r[i].Speed, r[i].MaxRadius);
                float t = radius / Mathf.Max(0.01f, r[i].MaxRadius);
                float fade = (1 - t) * (1 - t * 0.35f) * Mathf.Clamp01(age * 12);
                float width = 0.055f, power = 0.62f * dim, height = 0.24f * swell;
                Color c = Palette.RippleColor(r[i]);
                switch (r[i].Kind)
                {
                    case RippleKind.Lotus:
                        power *= 1 + 0.12f * r[i].Streak;
                        width += 0.004f * r[i].Streak;
                        break;
                    case RippleKind.Echo: power *= 0.6f; break;
                    case RippleKind.Tap: width = 0.085f; power = 1.15f; height = 0.5f; break;
                    // 악보가 울린 물결은 그 음의 색으로 또렷하게 번진다
                    case RippleKind.Song: width = 0.075f; power = 0.95f; height = 0.4f; break;
                    case RippleKind.Heavy: width = 0.17f; power = 1.6f; height = 0.95f; break;
                    case RippleKind.Wind: width = 0.05f; power = 0.55f; height = 0.22f; break;
                    case RippleKind.Rain: width = 0.035f; power = 0.42f; height = 0.22f; break;
                    case RippleKind.Koi: width = 0.05f; power = 0.55f; height = 0.3f; break;
                    case RippleKind.Drum: width = 0.30f; power = 0.95f; height = 1.0f; fade = Mathf.Pow(1 - t, 0.6f); break;
                    case RippleKind.Lightning: width = 0.12f; power = 1.5f; height = 0.8f; break;
                    case RippleKind.Bell: width = 0.42f; power = 1.5f; height = 1.5f; fade = Mathf.Pow(1 - t, 0.6f); break;
                    case RippleKind.Silence: width = 0.24f; power = 1; height = 0.6f; c = Palette.Hush; break;
                }
                if (lotus) fade *= Mathf.Sqrt(_every);
                PushRing(new Vector2(r[i].X, r[i].Y), radius, width, c, power * fade, height * fade);
            }
            for (int i = _free.Count - 1; i >= 0; i--)
            {
                var f = _free[i];
                f.Age += dt;
                if (f.Age >= f.Life) { _free.RemoveAt(i); continue; }
                _free[i] = f;
                float t = f.Age / f.Life, e = 1 - (1 - t) * (1 - t);
                PushRing(f.C, Mathf.Lerp(f.From, f.To, e), f.Width * (0.6f + t * 0.8f), f.Color, (1 - t) * (1 - t), f.Height * (1 - t));
            }
            foreach (var h in _hoops) PushRing(h.C, h.Radius, h.Width, h.Color, h.Power, h.Height);
            _hoops.Clear();
            if (CursorOn)
            {
                PushRing(Cursor, CursorRadius, 0.030f, CursorColor, 0.42f, 0, 1);
                if (CursorCharge > 0)
                {
                    PushRing(Cursor, Mathf.Lerp(CursorRadius, 0.35f, CursorCharge), 0.06f + CursorCharge * 0.05f, Palette.Lin(Palette.Gold), 0.6f + CursorCharge, 0.25f * CursorCharge);
                }
            }
            if (_ringCount > 0) _ringRows.Set(_rings, _ringCount);
        }

        public readonly List<Decal> Extra = new List<Decal>();
        public struct Decal { public Vector2 At; public float Size, Value, Kind; public Color Color; public float Power; }

        void PushDecal(Vector2 c, float size, float value, float kind, Color color, float power)
        {
            if (_decalCount >= MaxDecals) return;
            _decals[_decalCount++] = new RingData
            {
                Center = c, Radius = size, Width = value, Kind = kind, Color = new Vector4(color.r, color.g, color.b, power)
            };
        }

        const int MaxFocus = 4;
        readonly Vector4[] _focus = new Vector4[MaxFocus];
        int _focusCount;

        /// <summary>이 자리의 것이 또렷이 보이게 둘레의 연꽃을 물러나게 한다. 매 프레임 부른다.</summary>
        public void Focus(Vector2 at, float radius, float power)
        {
            if (_focusCount < MaxFocus) _focus[_focusCount++] = new Vector4(at.x, at.y, radius, power);
        }

        float _zone;

        void UpdateDecals(Game g)
        {
            _decalCount = 0;
            _zone = Mathf.MoveTowards(_zone, g.P.ZoneActive && !g.Perm.finished ? 1 : 0, Time.deltaTime);
            if (_zone > 0) PushDecal(new Vector2(g.P.ZoneX, g.P.ZoneY), g.P.ZoneRadius, 0, 0, _host.Sky.Look.Moon, _zone * 0.62f);
            foreach (var d in Extra) PushDecal(d.At, d.Size, d.Value, d.Kind, d.Color, d.Power);
            Extra.Clear();
            if (_decalCount > 0) _decalRows.Set(_decals, _decalCount);
        }

        void UpdateMotes(float dt)
        {
            if (_moteHigh == 0) return;
            int top = 0;
            for (int i = 0; i < _moteHigh; i++)
            {
                if (_motes[i].Age >= 1) continue;
                _motes[i].Age += dt / Mathf.Max(0.05f, _moteLife[i]);
                if (_motes[i].Age < 1) top = i + 1;
            }
            _moteRows.Set(_motes, _moteHigh);
            // 뒤쪽이 다 스러졌으면 거기서부터 다시 채운다. 빈 자리까지 그리지 않는다
            _moteHigh = top;
            if (_moteNext > top) _moteNext = top;
        }

        /// <summary>수면 텍스처를 그리고 연꽃을 화면에 올린다. 카메라가 움직인 뒤에 부른다.</summary>
        public void Draw()
        {
            var g = _host.Game;
            int n = g.Sim.Count, all = _drawn;
            float size = 0.80f;
            Shader.SetGlobalFloat(IdLotusSize, size);
            Shader.SetGlobalFloat(IdGlowGain, 0.72f / (1f + n / 420f));
            Shader.SetGlobalFloat(IdCrowd, Crowd(n));
            for (int i = _focusCount; i < MaxFocus; i++) _focus[i] = Vector4.zero;
            _focusCount = 0;
            Shader.SetGlobalVectorArray(IdFocus, _focus);
            Shader.SetGlobalFloat(IdFieldDim, _pathGlow * 0.55f);

            _cmd.Clear();
            _cmd.SetRenderTarget(Surface);
            _cmd.ClearRenderTarget(false, true, Color.clear);
            if (_decalCount > 0) _cmd.DrawMeshInstancedProcedural(_quad, 0, _art.decal, 0, _decalCount, _decalProps);
            if (_combine.Count > 0)
            {
                float flow = 2.4f;
                // 붓을 들면 길이 금빛으로 살아나 물결과 헷갈리지 않는다
                Color ink = Color.Lerp(Palette.Lin(0xBFD0E6), Palette.Lin(Palette.Gold), _pathGlow * 0.85f);
                _pathProps.SetVector(IdPathColor, new Vector4(ink.r, ink.g, ink.b, Mathf.Lerp(0.20f, 0.9f, _pathGlow)));
                _pathProps.SetVector(IdPathFlow, new Vector4(flow, _pathGlow, 0, 0));
                _cmd.DrawMesh(_pathMesh, Matrix4x4.identity, _art.path, 0, 0, _pathProps);
            }
            if (_draftOn)
            {
                Color ink = Palette.Lin(Palette.Gold);
                _draftProps.SetVector(IdPathColor, new Vector4(ink.r, ink.g, ink.b, 1.3f));
                _draftProps.SetVector(IdPathFlow, new Vector4(2.4f, 1, 0, 0));
                _cmd.DrawMesh(_draftMesh, Matrix4x4.identity, _art.path, 0, 0, _draftProps);
            }
            if (_ringCount > 0) _cmd.DrawMeshInstancedProcedural(_ringMesh, 0, _art.ring, 0, _ringCount, _ringProps);
            _cmd.GenerateMips(Surface);
            _cmd.SetRenderTarget(Glow);
            _cmd.ClearRenderTarget(false, true, Color.clear);
            if (all > 0) _cmd.DrawMeshInstancedProcedural(_quad, 0, _art.glow, 0, all, _lotusProps);
            Graphics.ExecuteCommandBuffer(_cmd);

            var bounds = new Bounds(Vector3.zero, Vector3.one * 120);
            if (all > 0)
            {
                bool low = n > (_host.Quality == 0 ? 200 : _host.Quality == 1 ? 700 : 1500);
                var rp = new RenderParams(_art.lotus) { worldBounds = bounds, matProps = _lotusProps, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
                Graphics.RenderMeshPrimitives(rp, low ? _lotusLow : _lotusHigh, 0, all);
                var pp = new RenderParams(_art.pad) { worldBounds = bounds, matProps = _lotusProps, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
                Graphics.RenderMeshPrimitives(pp, _pad, 0, all);
            }
            if (_moteHigh > 0)
            {
                var mp = new RenderParams(_art.mote) { worldBounds = bounds, matProps = _moteProps, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
                Graphics.RenderMeshPrimitives(mp, _strip, 0, _moteHigh);
            }
        }
    }
}
