using System;

namespace Maengnori.Core
{
    /// <summary>상생 순서. 앞의 음이 뒤의 음을 낳고, 치 다음은 다시 궁이다.</summary>
    public enum Tone : byte
    {
        Gung = 0, // 궁 · 토
        Sang = 1, // 상 · 금
        U = 2,    // 우 · 수
        Gak = 3,  // 각 · 목
        Chi = 4,  // 치 · 화
        Ghost = 5 // 여운꽃. 어떤 음이든 단수를 이어 준다
    }

    public enum RippleKind : byte
    {
        Lotus,
        Echo,      // 우의 되울림
        Tap,       // 두드리기
        Heavy,     // 모아 치기
        Wind,      // 풍경
        Rain,      // 운판
        Koi,       // 목어
        Drum,      // 법고
        Lightning, // 여름의 벼락
        Bell,      // 범종
        Silence,   // 침묵석이 내는 침묵파
        Song       // 정간보에 적은 가락
    }

    /// <summary>침묵석과 계절 목표물에 어떤 물결이 통하는지.</summary>
    public enum TargetRule : byte
    {
        Any,
        Moonlit,  // 달빛 안에서
        Overlap,  // 겹친 물결
        Streak,   // 상생 2단 이상
        Fever     // 맥놀이 중에
    }

    public struct Ripple
    {
        public float X, Y;
        public int BirthTick;
        public int EndTick;
        public float MaxRadius;
        public float Speed;
        public double Pay;
        public float Power;
        public int Origin;
        public byte Tone;
        public byte Streak;
        public RippleKind Kind;
        public bool Alive;
        public bool Piercing;   // 쉬고 있는 연꽃도 울린다
        public bool KeepsRest;  // 울려도 쉬는 시간을 건드리지 않는다
    }

    /// <summary>화면과 소리가 읽어 가는 울림 하나.</summary>
    public struct NoteEvent
    {
        public float X, Y;
        public int Row;
        public byte Tone;
        public byte Streak;
        public RippleKind Source;
        public bool Overlap;
        /// <summary>낳는 음에서 이어져 단수가 오른 울림. Px, Py는 낳은 연꽃의 자리다.</summary>
        public bool Linked;
        public float Px, Py;
    }

    public struct Target
    {
        public bool Active;
        public float X, Y, Radius;
        public TargetRule Rule;
        // 이번 틱까지 쌓인 결과. Game이 읽고 비운다
        public double Damage;
        public int Hits;
        public int GoodHits;
        // 겹침 판정
        public int LastHitTick;
        public int Combo;
    }

    /// <summary>강화가 반영된 호수의 수치. Game이 채우고 LakeSim은 읽기만 한다.</summary>
    public sealed class LakeParams
    {
        public const int Tones = 5;
        public const int Slots = 6;

        public float LakeRadius = 9f;
        public float InnerRadius = 1.8f;
        public float WaveSpeed = 2.4f;
        public readonly float[] Radius = new float[Slots];
        public readonly float[] Recharge = new float[Slots];
        public readonly double[] Value = new double[Slots];

        public float OverlapWindow = 0.5f;
        public int OverlapMax = 3;
        public double OverlapBonus = 0.25;

        public double StreakBase = 1.5;
        public int StreakCap = 5;
        /// <summary>다섯 단마다 한 번 더 곱해지는 「한 바퀴」 배율.</summary>
        public double LoopBonus = 1;

        public double ChainExp = 0.1;

        public float EchoDelay = 0.7f;
        public float IgniteSeconds = 0.25f;
        public float SilenceRest = 2.6f;

        // 달그림자(가을)
        public bool ZoneActive;
        public float ZoneX, ZoneY, ZoneRadius;
        public double ZoneMult = 1;

        /// <summary>맥놀이, 손님처럼 매 틱 바뀌는 전역 배율.</summary>
        public double LiveMult = 1;
        /// <summary>맥놀이 동안 회복을 앞당긴다.</summary>
        public float RechargeRate = 1f;
        public bool FeverActive;

        /// <summary>통하지 않는 물결이 목표물에 듣는 비율.</summary>
        public double WeakDamage = 0.12;
        public double TapPay = 1;
        public double HeavyPay = 1;
    }

    /// <summary>
    /// 연꽃과 물결의 연쇄를 계산한다. 고정 60Hz이고, 물결이 닿을 시각을 미리 계산해
    /// 틱별 바구니에 넣어 두므로 연꽃이 수천 송이여도 가볍다.
    /// </summary>
    public sealed class LakeSim
    {
        public const int TickRate = 60;
        public const float Dt = 1f / TickRate;
        public const byte Wild = 255;
        public const int MaxLotus = 4096;
        public const int MaxTargets = 8;
        public const float MinRecharge = 0.7f;

        const int BucketCount = 2048;
        const int BucketMask = BucketCount - 1;
        const int RippleEnd = -1;
        const int EchoSpawn = -2;
        const int TargetBase = -10;
        const int PierceGapTicks = 15;
        const int ChainWindow = 3 * TickRate;

        public readonly LakeParams P;

        // 연꽃
        public int Count { get; private set; }
        public readonly float[] X = new float[MaxLotus];
        public readonly float[] Y = new float[MaxLotus];
        public readonly byte[] ToneOf = new byte[MaxLotus];
        public readonly int[] ReadyTick = new int[MaxLotus];
        public readonly int[] LastResTick = new int[MaxLotus];
        /// <summary>쉬는 시간을 건드리지 않는 가벼운 울림이 마지막으로 닿은 때.</summary>
        public readonly int[] LastLightTick = new int[MaxLotus];
        public readonly int[] BornTick = new int[MaxLotus];
        public readonly int[] MutedUntil = new int[MaxLotus];
        public readonly byte[] StreakOf = new byte[MaxLotus];
        /// <summary>마지막으로 울린 물결의 갈래. 화면이 손으로 울린 꽃을 가려낼 때만 쓴다.</summary>
        public readonly RippleKind[] SourceOf = new RippleKind[MaxLotus];
        public readonly byte[] Overlaps = new byte[MaxLotus];
        public readonly int[] RowOf = new int[MaxLotus];
        public readonly short[] StrokeOf = new short[MaxLotus]; // -1이면 길 위가 아니다
        public readonly float[] AlongOf = new float[MaxLotus];
        readonly double[] _lastPay = new double[MaxLotus];
        readonly int[] _lastRipple = new int[MaxLotus];
        public readonly int[] ToneCount = new int[LakeParams.Slots];

        // 길
        public int StrokeCount { get; private set; }
        public readonly float[] StrokeLength = new float[64];
        public readonly bool[] StrokeClosed = new bool[64];

        // 목표물
        public readonly Target[] Targets = new Target[MaxTargets];

        // 물결
        public Ripple[] Ripples = new Ripple[1024];
        public int RippleHighWater { get; private set; }
        public int ActiveRipples { get; private set; }
        int[] _rippleFree = new int[1024];
        int _rippleFreeCount;

        // 도착 예정표
        readonly int[] _bucketHead = new int[BucketCount];
        int[] _nodeNext = new int[8192];
        int[] _nodeTarget = new int[8192];
        int[] _nodeRipple = new int[8192];
        int _nodeUsed;
        int _nodeFree = -1;

        // 이웃과 격자
        readonly int[] _adjStart = new int[MaxLotus + 1];
        int[] _adjIndex = new int[32768];
        float[] _adjDist = new float[32768];
        int _gridSize = 1;
        float _gridCell = 1.5f;
        float _gridHalf = 10f;
        int[] _cellStart = new int[2];
        readonly int[] _cellItems = new int[MaxLotus];
        int[] _cellFill = new int[1];
        bool _topologyDirty = true;
        readonly float[] _builtRadius = new float[LakeParams.Slots];
        float _maxRadius = 1f;

        readonly double[] _streakPow = new double[64];
        double _streakPowBase = -1, _streakPowLoop = -1;

        // 최근 3초 울림 수
        readonly int[] _chainRing = new int[ChainWindow];
        public int Chain { get; private set; }
        public double ChainMult { get; private set; } = 1;

        // 통계. Game이 읽고 비운다
        public int Tick { get; private set; }
        public int LastAnyResTick { get; private set; } = -100000;
        public double Earned;
        public double TapEarned; // 이 밤에 손으로 두드려 번 울림
        public int ResonancesThisTick;
        public int OverlapsThisTick;
        public int GhostRingsThisTick;
        public float GhostRingX, GhostRingY;
        public int BestStreakThisTick;
        public float BestStreakX, BestStreakY;
        public readonly long[] ToneResonances = new long[LakeParams.Slots];
        public long TotalResonances;
        public long TotalOverlaps;
        public double StreakSum;

        // 화면·소리용
        public readonly NoteEvent[] Notes = new NoteEvent[256];
        public int NoteCount;

        public LakeSim(LakeParams p)
        {
            P = p;
            Array.Fill(_bucketHead, -1);
        }

        public float Time => Tick * Dt;

        // ─── 연꽃 관리 ────────────────────────────────────────────────

        public void Clear()
        {
            Count = 0;
            StrokeCount = 0;
            Array.Clear(ToneCount, 0, ToneCount.Length);
            Array.Clear(ToneResonances, 0, ToneResonances.Length);
            Array.Fill(_bucketHead, -1);
            _nodeUsed = 0;
            _nodeFree = -1;
            for (int i = 0; i < RippleHighWater; i++) Ripples[i].Alive = false;
            RippleHighWater = 0;
            ActiveRipples = 0;
            _rippleFreeCount = 0;
            for (int i = 0; i < MaxTargets; i++) Targets[i] = default;
            Array.Clear(_chainRing, 0, _chainRing.Length);
            Chain = 0;
            ChainMult = 1;
            Earned = TapEarned = 0;
            StreakSum = 0;
            NoteCount = 0;
            LastAnyResTick = Tick - 100000;
            _topologyDirty = true;
        }

        void InitLotus(int i, bool instant)
        {
            ReadyTick[i] = instant ? Tick - 2 * TickRate : Tick;
            LastResTick[i] = LastLightTick[i] = Tick - 100000;
            MutedUntil[i] = Tick;
            BornTick[i] = instant ? Tick - 100000 : Tick;
            StreakOf[i] = 0;
            Overlaps[i] = 0;
            StrokeOf[i] = -1;
            _lastPay[i] = 0;
            _lastRipple[i] = -1;
        }

        /// <summary>
        /// 여운꽃과 배치를 통째로 반영한다. 이미 있던 연꽃은 순번을 따라 자리와 음만 옮기므로
        /// 돌고 있던 물결은 끊기지 않는다.
        /// </summary>
        public void ApplyLayout(LotusLayout layout, float[] ghostX, float[] ghostY, int ghosts, bool instant = false)
        {
            int total = Math.Min(MaxLotus, ghosts + layout.Placed);
            for (int i = Count; i < total; i++) InitLotus(i, instant);
            Count = total;
            Array.Clear(ToneCount, 0, ToneCount.Length);
            for (int i = 0; i < ghosts; i++)
            {
                X[i] = ghostX[i];
                Y[i] = ghostY[i];
                ToneOf[i] = (byte)Tone.Ghost;
                StrokeOf[i] = -1;
                RowOf[i] = i * 3;
            }
            for (int i = ghosts; i < total; i++)
            {
                int k = i - ghosts;
                X[i] = layout.X[k];
                Y[i] = layout.Y[k];
                ToneOf[i] = layout.ToneOf[k];
                RowOf[i] = layout.Row[k];
                StrokeOf[i] = layout.StrokeOf[k];
                AlongOf[i] = layout.Along[k];
            }
            for (int i = 0; i < total; i++) ToneCount[ToneOf[i]]++;
            StrokeCount = Math.Min(layout.StrokeCount, StrokeLength.Length);
            for (int i = 0; i < StrokeCount; i++)
            {
                StrokeLength[i] = layout.StrokeLength[i];
                StrokeClosed[i] = layout.StrokeClosed[i];
            }
            _topologyDirty = true;
        }

        void RebuildTopologyIfNeeded()
        {
            for (int t = 0; t < LakeParams.Slots && !_topologyDirty; t++)
                if (Math.Abs(_builtRadius[t] - P.Radius[t]) > 1e-4f) _topologyDirty = true;
            if (!_topologyDirty) return;
            _topologyDirty = false;

            _maxRadius = 0.5f;
            for (int t = 0; t < LakeParams.Slots; t++)
            {
                _builtRadius[t] = P.Radius[t];
                if (ToneCount[t] > 0) _maxRadius = Math.Max(_maxRadius, P.Radius[t]);
            }

            _gridHalf = P.LakeRadius + 1f;
            _gridCell = Math.Max(0.8f, Math.Min(2.2f, _maxRadius));
            _gridSize = Math.Max(1, (int)Math.Ceiling(_gridHalf * 2f / _gridCell));
            int cells = _gridSize * _gridSize;
            if (_cellStart.Length < cells + 1)
            {
                _cellStart = new int[cells + 1];
                _cellFill = new int[cells];
            }
            Array.Clear(_cellStart, 0, cells + 1);
            Array.Clear(_cellFill, 0, cells);
            for (int i = 0; i < Count; i++) _cellStart[CellOf(X[i], Y[i]) + 1]++;
            for (int c = 0; c < cells; c++) _cellStart[c + 1] += _cellStart[c];
            for (int i = 0; i < Count; i++)
            {
                int c = CellOf(X[i], Y[i]);
                _cellItems[_cellStart[c] + _cellFill[c]++] = i;
            }

            int used = 0;
            for (int i = 0; i < Count; i++)
            {
                _adjStart[i] = used;
                float r = P.Radius[ToneOf[i]];
                float r2 = r * r;
                int cx0 = CellCoord(X[i] - r), cx1 = CellCoord(X[i] + r);
                int cy0 = CellCoord(Y[i] - r), cy1 = CellCoord(Y[i] + r);
                for (int cy = cy0; cy <= cy1; cy++)
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    int c = cy * _gridSize + cx;
                    for (int k = _cellStart[c]; k < _cellStart[c + 1]; k++)
                    {
                        int j = _cellItems[k];
                        if (j == i) continue;
                        float dx = X[j] - X[i], dy = Y[j] - Y[i];
                        float d2 = dx * dx + dy * dy;
                        if (d2 > r2) continue;
                        if (used == _adjIndex.Length)
                        {
                            Array.Resize(ref _adjIndex, used * 2);
                            Array.Resize(ref _adjDist, used * 2);
                        }
                        _adjIndex[used] = j;
                        _adjDist[used] = (float)Math.Sqrt(d2);
                        used++;
                    }
                }
            }
            _adjStart[Count] = used;
        }

        int CellCoord(float v)
        {
            int c = (int)((v + _gridHalf) / _gridCell);
            return c < 0 ? 0 : c >= _gridSize ? _gridSize - 1 : c;
        }

        int CellOf(float x, float y) => CellCoord(y) * _gridSize + CellCoord(x);

        public float AverageNeighbors()
        {
            RebuildTopologyIfNeeded();
            return Count == 0 ? 0 : (float)_adjStart[Count] / Count;
        }

        /// <summary>점에서 가장 가까운 연꽃. 없으면 -1.</summary>
        public int Nearest(float x, float y, float within, bool onPathOnly = false)
        {
            RebuildTopologyIfNeeded();
            int best = -1;
            float bestD = within * within;
            int cx0 = CellCoord(x - within), cx1 = CellCoord(x + within);
            int cy0 = CellCoord(y - within), cy1 = CellCoord(y + within);
            for (int cy = cy0; cy <= cy1; cy++)
            for (int cx = cx0; cx <= cx1; cx++)
            {
                int c = cy * _gridSize + cx;
                for (int k = _cellStart[c]; k < _cellStart[c + 1]; k++)
                {
                    int j = _cellItems[k];
                    if (onPathOnly && StrokeOf[j] < 0) continue;
                    float dx = X[j] - x, dy = Y[j] - y;
                    float d = dx * dx + dy * dy;
                    if (d <= bestD)
                    {
                        bestD = d;
                        best = j;
                    }
                }
            }
            return best;
        }

        /// <summary>점 주위에서 지금 울릴 수 있는 연꽃 수.</summary>
        public int CountReady(float x, float y, float radius)
        {
            RebuildTopologyIfNeeded();
            int n = 0;
            float r2 = radius * radius;
            int cx0 = CellCoord(x - radius), cx1 = CellCoord(x + radius);
            int cy0 = CellCoord(y - radius), cy1 = CellCoord(y + radius);
            for (int cy = cy0; cy <= cy1; cy++)
            for (int cx = cx0; cx <= cx1; cx++)
            {
                int c = cy * _gridSize + cx;
                for (int k = _cellStart[c]; k < _cellStart[c + 1]; k++)
                {
                    int j = _cellItems[k];
                    float dx = X[j] - x, dy = Y[j] - y;
                    if (dx * dx + dy * dy <= r2 && ReadyTick[j] <= Tick) n++;
                }
            }
            return n;
        }

        public bool IsReady(int i) => ReadyTick[i] <= Tick;

        // ─── 물결 ─────────────────────────────────────────────────────

        int NewRipple()
        {
            int i;
            if (_rippleFreeCount > 0) i = _rippleFree[--_rippleFreeCount];
            else
            {
                if (RippleHighWater == Ripples.Length)
                {
                    Array.Resize(ref Ripples, Ripples.Length * 2);
                    Array.Resize(ref _rippleFree, Ripples.Length);
                }
                i = RippleHighWater++;
            }
            ActiveRipples++;
            return i;
        }

        void Schedule(int tick, int target, int ripple)
        {
            int n;
            if (_nodeFree >= 0)
            {
                n = _nodeFree;
                _nodeFree = _nodeNext[n];
            }
            else
            {
                if (_nodeUsed == _nodeNext.Length)
                {
                    int size = _nodeUsed * 2;
                    Array.Resize(ref _nodeNext, size);
                    Array.Resize(ref _nodeTarget, size);
                    Array.Resize(ref _nodeRipple, size);
                }
                n = _nodeUsed++;
            }
            int b = tick & BucketMask;
            _nodeTarget[n] = target;
            _nodeRipple[n] = ripple;
            _nodeNext[n] = _bucketHead[b];
            _bucketHead[b] = n;
        }

        static int TravelTicks(float distance, float speed)
        {
            int t = (int)Math.Ceiling(distance / speed * TickRate);
            return t < 1 ? 1 : t > BucketCount - 8 ? BucketCount - 8 : t;
        }

        void ScheduleTargets(int id)
        {
            ref Ripple r = ref Ripples[id];
            if (r.Kind == RippleKind.Silence) return;
            for (int k = 0; k < MaxTargets; k++)
            {
                if (!Targets[k].Active) continue;
                float dx = Targets[k].X - r.X, dy = Targets[k].Y - r.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy) - Targets[k].Radius;
                if (d > r.MaxRadius) continue;
                Schedule(Tick + TravelTicks(Math.Max(0f, d), r.Speed), TargetBase - k, id);
            }
        }

        int EmitFromLotus(int i, byte streak, RippleKind kind, double pay)
        {
            byte tone = ToneOf[i];
            int id = NewRipple();
            float radius = _builtRadius[tone];
            Ripples[id] = new Ripple
            {
                X = X[i], Y = Y[i],
                BirthTick = Tick,
                EndTick = Tick + TravelTicks(radius, P.WaveSpeed) + 1,
                MaxRadius = radius,
                Speed = P.WaveSpeed,
                Pay = pay,
                Power = 1f,
                Origin = i,
                Tone = tone,
                Streak = streak,
                Kind = kind,
                Alive = true
            };
            for (int k = _adjStart[i]; k < _adjStart[i + 1]; k++)
                Schedule(Tick + TravelTicks(_adjDist[k], P.WaveSpeed), _adjIndex[k], id);
            ScheduleTargets(id);
            Schedule(Ripples[id].EndTick, RippleEnd, id);
            return id;
        }

        /// <summary>연꽃이 아닌 곳에서 물결을 일으킨다. 모든 방향으로 퍼진다.</summary>
        public int EmitAt(float x, float y, float radius, float speed, RippleKind kind,
            double pay = 0, float power = 1f, bool piercing = false, bool keepsRest = false,
            byte tone = Wild, byte streak = 0)
        {
            int id = BeginFree(x, y, radius, speed, kind, pay, power, piercing, keepsRest, tone, streak);
            ScheduleDisc(id, -1);
            ScheduleTargets(id);
            Schedule(Ripples[id].EndTick, RippleEnd, id);
            return id;
        }

        int BeginFree(float x, float y, float radius, float speed, RippleKind kind, double pay, float power,
            bool piercing, bool keepsRest, byte tone, byte streak)
        {
            RebuildTopologyIfNeeded();
            int id = NewRipple();
            Ripples[id] = new Ripple
            {
                X = x, Y = y,
                BirthTick = Tick,
                EndTick = Tick + TravelTicks(radius, speed) + 1,
                MaxRadius = radius,
                Speed = speed,
                Pay = pay,
                Power = power,
                Origin = -1,
                Tone = tone,
                Streak = streak,
                Kind = kind,
                Alive = true,
                Piercing = piercing,
                KeepsRest = keepsRest
            };
            return id;
        }

        void ScheduleDisc(int id, int exceptStroke)
        {
            Ripple r = Ripples[id];
            float r2 = r.MaxRadius * r.MaxRadius;
            int cx0 = CellCoord(r.X - r.MaxRadius), cx1 = CellCoord(r.X + r.MaxRadius);
            int cy0 = CellCoord(r.Y - r.MaxRadius), cy1 = CellCoord(r.Y + r.MaxRadius);
            for (int cy = cy0; cy <= cy1; cy++)
            for (int cx = cx0; cx <= cx1; cx++)
            {
                int c = cy * _gridSize + cx;
                for (int k = _cellStart[c]; k < _cellStart[c + 1]; k++)
                {
                    int j = _cellItems[k];
                    if (exceptStroke >= 0 && StrokeOf[j] == exceptStroke) continue;
                    float dx = X[j] - r.X, dy = Y[j] - r.Y;
                    float d2 = dx * dx + dy * dy;
                    if (d2 <= r2) Schedule(Tick + TravelTicks((float)Math.Sqrt(d2), r.Speed), j, id);
                }
            }
        }

        /// <summary>길 위의 두 연꽃 사이 거리. 앞쪽이면 양수, 뒤쪽이면 음수다.</summary>
        internal float AlongDelta(int stroke, float from, float to)
        {
            float d = to - from;
            if (!StrokeClosed[stroke]) return d;
            float len = StrokeLength[stroke];
            if (d > len * 0.5f) d -= len;
            else if (d < -len * 0.5f) d += len;
            return d;
        }

        /// <summary>
        /// 붓길 위를 두드린다. 앞쪽 줄은 폭 전체가 함께 울리고, 뒤쪽 줄은 물러난 물에 잠겨 잠시 쉰다.
        /// 그래서 물결이 그은 방향으로만 흐른다. 이미 물결이 지나고 있는 자리라면 깨어 있는 연꽃만
        /// 가볍게 울리고 흐름은 건드리지 않는다. 마구 두드려도 손해가 되지 않는다.
        /// </summary>
        public int EmitAlongPath(int nearLotus, float x, float y, float radius, float speed, RippleKind kind,
            double pay, float power, byte tone = Wild, byte streak = 0)
        {
            RebuildTopologyIfNeeded();
            int stroke = StrokeOf[nearLotus];
            if (stroke < 0 || stroke >= StrokeCount)
                return EmitAt(x, y, radius, speed, kind, pay, power, tone: tone, streak: streak);

            float s0 = AlongOf[nearLotus];
            float reach = _maxRadius;
            float ahead = Math.Min(radius, StrokeClosed[stroke] ? StrokeLength[stroke] * 0.3f : radius);
            float behind = ahead + reach;
            if (StrokeClosed[stroke]) behind = Math.Min(behind, StrokeLength[stroke] * 0.5f);

            int zone = 0, ready = 0;
            for (int j = 0; j < Count; j++)
            {
                if (StrokeOf[j] != stroke) continue;
                float ds = AlongDelta(stroke, s0, AlongOf[j]);
                if (ds < -behind || ds > ahead) continue;
                zone++;
                if (ReadyTick[j] <= Tick) ready++;
            }
            if (ready < zone * 0.7f)
                return EmitAt(x, y, radius, speed, kind, pay, power, false, keepsRest: true, tone, streak);

            int id = BeginFree(x, y, radius, speed, kind, pay, power, false, false, tone, streak);
            ScheduleDisc(id, stroke);
            int restTicks = (int)((2.2f * reach / P.WaveSpeed + 0.15f) * TickRate);
            for (int j = 0; j < Count; j++)
            {
                if (StrokeOf[j] != stroke) continue;
                float ds = AlongDelta(stroke, s0, AlongOf[j]);
                if (ds >= -0.01f && ds <= ahead) Schedule(Tick + TravelTicks(ds, speed), j, id);
                else if (ds < 0 && ds >= -behind) ReadyTick[j] = Math.Max(ReadyTick[j], Tick + restTicks);
            }
            ScheduleTargets(id);
            Schedule(Ripples[id].EndTick, RippleEnd, id);
            return id;
        }

        // ─── 진행 ─────────────────────────────────────────────────────

        void PrepareStreakTable()
        {
            if (_streakPowBase == P.StreakBase && _streakPowLoop == P.LoopBonus) return;
            _streakPowBase = P.StreakBase;
            _streakPowLoop = P.LoopBonus;
            double v = 1;
            for (int i = 0; i < _streakPow.Length; i++)
            {
                if (i > 0 && i % LakeParams.Tones == 0) v *= P.LoopBonus;
                _streakPow[i] = v;
                v *= P.StreakBase;
            }
        }

        public double StreakMult(int streak)
        {
            PrepareStreakTable();
            return _streakPow[Math.Min(streak, _streakPow.Length - 1)];
        }

        public void Step()
        {
            Tick++;
            ResonancesThisTick = 0;
            OverlapsThisTick = 0;
            GhostRingsThisTick = 0;
            BestStreakThisTick = 0;
            RebuildTopologyIfNeeded();
            PrepareStreakTable();
            ChainMult = Math.Pow(1.0 + Chain, P.ChainExp);

            int b = Tick & BucketMask;
            int n = _bucketHead[b];
            _bucketHead[b] = -1;
            while (n >= 0)
            {
                int next = _nodeNext[n];
                int target = _nodeTarget[n];
                int ripple = _nodeRipple[n];
                _nodeNext[n] = _nodeFree;
                _nodeFree = n;

                if (target >= 0)
                {
                    if (target < Count) Arrive(target, ripple);
                }
                else if (target == RippleEnd) FreeRipple(ripple);
                else if (target == EchoSpawn)
                {
                    if (ripple < Count) EmitFromLotus(ripple, StreakOf[ripple], RippleKind.Echo, _lastPay[ripple] * 0.5);
                }
                else HitTarget(TargetBase - target, ripple);

                n = next;
            }

            int slot = Tick % ChainWindow;
            Chain += ResonancesThisTick - _chainRing[slot];
            _chainRing[slot] = ResonancesThisTick;
        }

        void FreeRipple(int ripple)
        {
            Ripples[ripple].Alive = false;
            if (_rippleFreeCount == _rippleFree.Length) Array.Resize(ref _rippleFree, _rippleFree.Length * 2);
            _rippleFree[_rippleFreeCount++] = ripple;
            ActiveRipples--;
        }

        void HitTarget(int k, int rippleId)
        {
            ref Target t = ref Targets[k];
            if (!t.Active) return;
            Ripple r = Ripples[rippleId];
            bool together = Tick - t.LastHitTick <= (int)(0.3f * TickRate);
            t.Combo = together ? Math.Min(t.Combo + 1, 8) : 0;
            t.LastHitTick = Tick;

            bool good = true;
            switch (t.Rule)
            {
                case TargetRule.Moonlit:
                    float dx = t.X - P.ZoneX, dy = t.Y - P.ZoneY;
                    good = P.ZoneActive && dx * dx + dy * dy <= P.ZoneRadius * P.ZoneRadius;
                    break;
                case TargetRule.Overlap: good = t.Combo >= 1; break;
                // 「파음」 화두에서는 상생이 없으므로 어긋나 겹친 소리가 대신 통한다
                case TargetRule.Streak: good = r.Streak >= 2 || (P.StreakCap == 0 && t.Combo >= 1); break;
                case TargetRule.Fever: good = P.FeverActive; break;
            }
            double dmg = r.Pay * (1.0 + 0.25 * t.Combo);
            if (!good) dmg *= P.WeakDamage;
            else t.GoodHits++;
            t.Damage += dmg;
            t.Hits++;
        }

        void Arrive(int j, int rippleId)
        {
            Ripple r = Ripples[rippleId];
            if (r.Kind == RippleKind.Silence)
            {
                int until = Tick + (int)(P.SilenceRest * TickRate);
                ReadyTick[j] = Math.Max(ReadyTick[j], until);
                MutedUntil[j] = until;
                return;
            }

            int since = Tick - LastResTick[j], quiet = Tick - Math.Max(LastResTick[j], LastLightTick[j]);
            // 가볍게 울린 연꽃은 절반쯤 쉬어야 다시 가볍게 울린다
            if (r.KeepsRest && (r.Kind == RippleKind.Tap || r.Kind == RippleKind.Wind || r.Kind == RippleKind.Song)
                && quiet < (int)(P.Recharge[ToneOf[j]] * 0.5f * TickRate)) return;
            bool ready = ReadyTick[j] <= Tick, apart = quiet >= PierceGapTicks;
            if (ready && (apart || !r.KeepsRest) || r.Piercing && apart && MutedUntil[j] <= Tick)
            {
                Resonate(j, r);
                return;
            }

            // 치는 이웃의 회복을 앞당긴다. 최소 휴식은 지켜야 물결이 제자리에서 타오르지 않는다
            if (r.Tone == (byte)Tone.Chi && P.IgniteSeconds > 0f && MutedUntil[j] <= Tick)
                ReadyTick[j] = Math.Max(ReadyTick[j] - (int)(P.IgniteSeconds * TickRate),
                    LastResTick[j] + (int)(MinRecharge * TickRate));

            if (since > (int)(P.OverlapWindow * TickRate) || Overlaps[j] >= P.OverlapMax) return;

            // 겹물결
            Overlaps[j]++;
            OverlapsThisTick++;
            TotalOverlaps++;
            double pay = _lastPay[j] * P.OverlapBonus;

            // 나를 낳는 음이 겹치면 상생이 이어진다
            int streak = NextStreak(r.Tone, r.Streak, ToneOf[j]);
            if (streak > StreakOf[j])
            {
                double up = _streakPow[streak] / _streakPow[StreakOf[j]];
                pay += _lastPay[j] * (up - 1.0);
                _lastPay[j] *= up;
                StreakOf[j] = (byte)streak;
                int own = _lastRipple[j];
                if (own >= 0 && Ripples[own].Alive && Ripples[own].Origin == j)
                {
                    Ripples[own].Streak = (byte)streak;
                    Ripples[own].Pay = _lastPay[j];
                }
                NoteStreak(streak, j);
                Earned += pay;
                PushNote(j, r, true, true);
                return;
            }
            Earned += pay;
            PushNote(j, r, true, false);
        }

        int NextStreak(byte parentTone, byte parentStreak, byte childTone)
        {
            if (parentTone == Wild) return Math.Min(parentStreak, P.StreakCap);
            if (parentTone == (byte)Tone.Ghost || childTone == (byte)Tone.Ghost) return Math.Min(parentStreak + 1, P.StreakCap);
            if (parentTone == childTone) return Math.Min(parentStreak, P.StreakCap);
            int child = parentTone + 1;
            if (child == LakeParams.Tones) child = 0;
            return child == childTone ? Math.Min(parentStreak + 1, P.StreakCap) : 0;
        }

        void NoteStreak(int streak, int j)
        {
            if (streak <= BestStreakThisTick) return;
            BestStreakThisTick = streak;
            BestStreakX = X[j];
            BestStreakY = Y[j];
        }

        void Resonate(int j, in Ripple r)
        {
            byte tone = ToneOf[j];
            int streak = NextStreak(r.Tone, r.Streak, tone);
            double pay = P.Value[tone] * _streakPow[streak] * P.LiveMult * ChainMult * r.Power;
            if (P.ZoneActive)
            {
                float dx = X[j] - P.ZoneX, dy = Y[j] - P.ZoneY;
                if (dx * dx + dy * dy <= P.ZoneRadius * P.ZoneRadius) pay *= P.ZoneMult;
            }

            Earned += pay;
            if (r.Kind == RippleKind.Tap || r.Kind == RippleKind.Heavy) TapEarned += pay;
            ResonancesThisTick++;
            TotalResonances++;
            ToneResonances[tone]++;
            StreakSum += streak;
            LastAnyResTick = Tick;
            SourceOf[j] = r.Kind;
            if (tone == (byte)Tone.Ghost)
            {
                GhostRingsThisTick++;
                GhostRingX = X[j];
                GhostRingY = Y[j];
            }

            if (r.KeepsRest)
            {
                // 북과 종은 울리기만 하고 돌고 있는 물결을 건드리지 않는다
                PushNote(j, r, false, false);
                LastLightTick[j] = Tick;
                return;
            }

            _lastPay[j] = pay;
            StreakOf[j] = (byte)streak;
            Overlaps[j] = 0;
            LastResTick[j] = Tick;
            float rest = Math.Max(MinRecharge, P.Recharge[tone] / P.RechargeRate);
            ReadyTick[j] = Tick + (int)(rest * TickRate);
            if (streak > 0) NoteStreak(streak, j);
            PushNote(j, r, false, streak > r.Streak && r.Origin >= 0);

            _lastRipple[j] = EmitFromLotus(j, (byte)streak, RippleKind.Lotus, pay);

            if (tone == (byte)Tone.U && P.EchoDelay > 0f)
                Schedule(Tick + Math.Max(1, (int)(P.EchoDelay * TickRate)), EchoSpawn, j);
        }

        void PushNote(int j, in Ripple r, bool overlap, bool linked)
        {
            if (NoteCount >= Notes.Length) return;
            linked &= r.Origin >= 0 && r.Origin < Count;
            Notes[NoteCount++] = new NoteEvent
            {
                X = X[j], Y = Y[j], Row = RowOf[j], Tone = ToneOf[j], Streak = StreakOf[j],
                Source = r.Kind, Overlap = overlap, Linked = linked, Px = r.X, Py = r.Y
            };
        }

        /// <summary>호수가 낼 수 있는 울림 가운데 지금 실제로 나는 비율.</summary>
        public float Saturation()
        {
            double max = 0;
            for (int t = 0; t < LakeParams.Slots; t++)
                if (ToneCount[t] > 0) max += ToneCount[t] / Math.Max(MinRecharge, P.Recharge[t] / P.RechargeRate);
            return max <= 0 ? 0 : (float)Math.Min(1.0, Chain / 3.0 / max);
        }
    }
}
