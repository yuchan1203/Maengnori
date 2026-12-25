using System;
using System.Collections.Generic;

namespace Maengnori.Core
{
    /// <summary>붓으로 그은 획 하나. 좌표는 호수 반지름을 1로 본 값이라 호수가 넓어져도 모양이 유지된다.</summary>
    [Serializable]
    public sealed class Stroke
    {
        public List<float> x = new List<float>();
        public List<float> y = new List<float>();
        public bool closed;

        public int Count => x.Count;

        public Stroke Add(float px, float py)
        {
            x.Add(px);
            y.Add(py);
            return this;
        }

        public float Length(float scale)
        {
            float sum = 0;
            for (int i = 1; i < x.Count; i++) sum += Dist(i - 1, i);
            if (closed && x.Count > 2) sum += Dist(x.Count - 1, 0);
            return sum * scale;
        }

        float Dist(int a, int b)
        {
            float dx = x[a] - x[b], dy = y[a] - y[b];
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        public Stroke Clone()
        {
            var s = new Stroke { closed = closed };
            s.x.AddRange(x);
            s.y.AddRange(y);
            return s;
        }

        public static Stroke Circle(float cx, float cy, float r, bool clockwise = false, int points = 48, float phase = 0)
        {
            var s = new Stroke { closed = true };
            for (int i = 0; i < points; i++)
            {
                double a = phase + Math.PI * 2 * i / points * (clockwise ? -1 : 1);
                s.Add(cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r);
            }
            return s;
        }
    }

    /// <summary>연꽃을 심을 수 없는 자리(가운데 누각, 침묵석, 여운꽃).</summary>
    public struct Obstacle
    {
        public float X, Y, Radius;

        public Obstacle(float x, float y, float radius)
        {
            X = x;
            Y = y;
            Radius = radius;
        }
    }

    /// <summary>획을 따라 연꽃 자리를 정하고, 상생 순서로 음을 배열한다.</summary>
    public sealed class LotusLayout
    {
        public const float NominalSpacing = 0.86f;
        public const int MaxStrokes = 64;

        public readonly float[] X = new float[LakeSim.MaxLotus];
        public readonly float[] Y = new float[LakeSim.MaxLotus];
        public readonly byte[] ToneOf = new byte[LakeSim.MaxLotus];
        /// <summary>길을 따라간 줄 번호. 같은 줄은 같은 값이고, 가락의 음높이를 정한다.</summary>
        public readonly int[] Row = new int[LakeSim.MaxLotus];
        public readonly short[] StrokeOf = new short[LakeSim.MaxLotus];
        public readonly float[] Along = new float[LakeSim.MaxLotus];

        public int StrokeCount { get; private set; }
        public readonly float[] StrokeLength = new float[MaxStrokes];
        public readonly bool[] StrokeClosed = new bool[MaxStrokes];

        /// <summary>실제로 따라간 길(호수 좌표). 침묵석에 막힌 마디는 그 둘레로 비켜 간다.</summary>
        public readonly List<Stroke> Paths = new List<Stroke>();

        public int Placed { get; private set; }
        /// <summary>길을 따라 이웃한 줄 사이의 가장 넓은 간격. 물결 반경보다 크면 길이 끊긴다.</summary>
        public float WidestGap { get; private set; }
        public float TotalLength { get; private set; }
        public int Lanes { get; private set; }

        // 겹침 검사용 격자
        const int HashSize = 8192;
        readonly int[] _hashHead = new int[HashSize];
        readonly int[] _hashNext = new int[LakeSim.MaxLotus];
        float _hashCell = 1f;

        readonly List<float> _sx = new List<float>(), _sy = new List<float>(), _ss = new List<float>();

        public void Build(IReadOnlyList<Stroke> strokes, int count, float lakeRadius, float innerRadius,
            IReadOnlyList<Obstacle> obstacles, ref Rng rng)
        {
            Placed = 0;
            WidestGap = 0;
            Lanes = 1;
            StrokeCount = 0;
            TotalLength = 0;
            Paths.Clear();
            count = Math.Min(count, LakeSim.MaxLotus);

            if (strokes != null)
                for (int i = 0; i < strokes.Count && StrokeCount < MaxStrokes; i++)
                {
                    if (strokes[i].Count < 2) continue;
                    var path = Detour(strokes[i], lakeRadius, obstacles);
                    float len = path.Length(1);
                    if (path.Count < 2 || len < 0.3f) continue;
                    Paths.Add(path);
                    StrokeLength[StrokeCount] = len;
                    StrokeClosed[StrokeCount] = path.closed;
                    StrokeCount++;
                    TotalLength += len;
                }
            if (count <= 0) return;

            if (TotalLength > 0.5f)
            {
                float d = NominalSpacing;
                // 한 줄로 모자라면 차로를 덧대고, 호수가 꽉 차면 간격을 좁힌다
                for (int attempt = 0; attempt < 8; attempt++)
                {
                    PlaceAlong(count, d, lakeRadius, innerRadius, obstacles);
                    if (Placed >= count) break;
                    d *= 0.92f;
                }
            }
            else ResetHash(NominalSpacing);

            // 남은 연꽃은 빈 곳에 흩뿌린다
            while (Placed < count)
            {
                Scatter(ref rng, lakeRadius, innerRadius, obstacles, 6, out float x, out float y);
                Row[Placed] = Placed;
                StrokeOf[Placed] = -1;
                Along[Placed] = 0;
                Push(x, y);
            }
        }

        /// <summary>한가운데부터 바깥으로 번지는 무더기. 해바라기 씨처럼 돌며 자리를 잡는다.</summary>
        public void BuildCluster(int count, float cx, float cy, float spacing, float lakeRadius, float innerRadius,
            IReadOnlyList<Obstacle> obstacles, ref Rng rng)
        {
            WidestGap = 0;
            Lanes = 1;
            StrokeCount = 0;
            TotalLength = 0;
            Paths.Clear();
            count = Math.Min(count, LakeSim.MaxLotus);
            ResetHash(spacing);
            for (int k = 0; k < count * 6 && Placed < count; k++)
            {
                double a = k * 2.399963, r = spacing * 0.60 * Math.Sqrt(k + 0.4);
                float x = cx + (float)(Math.Cos(a) * r) + rng.Range(-0.12f, 0.12f);
                float y = cy + (float)(Math.Sin(a) * r) + rng.Range(-0.12f, 0.12f);
                if (!Free(x, y, spacing * 0.62f, lakeRadius, innerRadius, obstacles)) continue;
                Row[Placed] = k;
                StrokeOf[Placed] = -1;
                Along[Placed] = 0;
                Push(x, y);
            }
            while (Placed < count)
            {
                Scatter(ref rng, lakeRadius, innerRadius, obstacles, 6, out float x, out float y);
                Row[Placed] = Placed;
                StrokeOf[Placed] = -1;
                Along[Placed] = 0;
                Push(x, y);
            }
        }

        // 획 위의 줄들. 자리를 찾는 동안만 쓴다
        readonly List<RowInfo> _rows = new List<RowInfo>();
        readonly int[] _order = new int[LakeSim.MaxLotus];
        readonly long[] _keys = new long[LakeSim.MaxLotus];
        readonly float[] _tx = new float[LakeSim.MaxLotus], _ty = new float[LakeSim.MaxLotus];
        readonly int[] _rowIndex = new int[LakeSim.MaxLotus];

        struct RowInfo
        {
            public float X, Y, Nx, Ny, S;
            public short Stroke;
        }

        /// <summary>
        /// 줄 간격을 고정하고 가운데 차로부터 바깥으로 채운다. 연꽃이 늘어도 이미 심긴 자리는 그대로라서
        /// 돌고 있던 물결이 흐트러지지 않는다.
        /// </summary>
        void PlaceAlong(int count, float d, float lake, float inner, IReadOnlyList<Obstacle> obstacles)
        {
            ResetHash(d);
            _rows.Clear();
            WidestGap = 0;
            Lanes = 1;
            bool single = count * d <= TotalLength;
            float used = 0;
            for (int si = 0; si < StrokeCount; si++)
            {
                var stroke = Paths[si];
                float len = StrokeLength[si];
                int rows;
                if (single)
                {
                    rows = (int)Math.Round(count * (used + len) / TotalLength) - (int)Math.Round(count * used / TotalLength);
                    used += len;
                    if (rows <= 0) continue;
                }
                else rows = Math.Max(1, (int)(len / d));

                float step = stroke.closed ? len / rows : rows > 1 ? len / (rows - 1) : 0;
                WidestGap = Math.Max(WidestGap, step);
                Sample(stroke);
                int seg = 0;
                for (int r = 0; r < rows; r++)
                {
                    At(step * r, ref seg, out float px, out float py, out float tx, out float ty);
                    _rows.Add(new RowInfo { X = px, Y = py, Nx = -ty, Ny = tx, S = step * r, Stroke = (short)si });
                }
            }
            if (_rows.Count == 0) return;

            int maxLane = (int)(lake * 2.2f / d);
            for (int lane = 0; lane <= maxLane * 2 && Placed < count; lane++)
            {
                int side = (lane + 1) / 2 * ((lane & 1) == 1 ? 1 : -1);
                int before = Placed;
                for (int pass = 0; pass < (lane == 0 ? 1 : 2) && Placed < count; pass++)
                {
                    // 다 채우지 못하는 마지막 차로는 길 전체에 고르게 흩어 놓는다
                    int left = count - Placed;
                    int stride = pass == 0 && lane > 0 && left < _rows.Count ? Math.Max(1, _rows.Count / Math.Max(1, left)) : 1;
                    for (int r = 0; r < _rows.Count && Placed < count; r += stride)
                    {
                        var row = _rows[r];
                        float stagger = lane == 0 ? 0f : (r & 1) == 1 ? 0.22f : -0.22f;
                        float off = (side + stagger) * d;
                        float x = row.X + row.Nx * off, y = row.Y + row.Ny * off;
                        if (!Free(x, y, d * 0.66f, lake, inner, obstacles)) continue;
                        _rowIndex[Placed] = r;
                        Push(x, y);
                    }
                    if (stride == 1) break;
                }
                if (Placed > before) Lanes = lane + 1;
            }

            // 길을 따라간 차례로 다시 늘어놓는다. 음의 띠와 가락이 이 순서를 따른다
            int n = Placed;
            for (int i = 0; i < n; i++)
            {
                _keys[i] = (long)_rowIndex[i] << 20 | (uint)i;
                _order[i] = i;
                _tx[i] = X[i];
                _ty[i] = Y[i];
            }
            Array.Sort(_keys, _order, 0, n);
            for (int i = 0; i < n; i++)
            {
                int o = _order[i];
                X[i] = _tx[o];
                Y[i] = _ty[o];
                var row = _rows[_rowIndex[o]];
                Row[i] = _rowIndex[o];
                StrokeOf[i] = row.Stroke;
                Along[i] = row.S;
            }
            RebuildHash(n);
        }

        void RebuildHash(int n)
        {
            Array.Fill(_hashHead, -1);
            for (int i = 0; i < n; i++)
            {
                int h = Hash((int)Math.Floor(X[i] / _hashCell), (int)Math.Floor(Y[i] / _hashCell));
                _hashNext[i] = _hashHead[h];
                _hashHead[h] = i;
            }
        }

        // 이보다 작은 것은 물결이 건너뛰므로 길을 굽히지 않는다
        const float DetourFrom = 0.9f, PathStep = 0.25f;

        /// <summary>획을 호수 좌표로 옮기고, 침묵석을 지나는 마디는 지나던 쪽 둘레로 돌린다. 그래야 고리가 돌 하나에 끊기지 않는다.</summary>
        static Stroke Detour(Stroke s, float scale, IReadOnlyList<Obstacle> obstacles)
        {
            var path = new Stroke { closed = s.closed && s.Count > 2 };
            int n = s.Count, parts = path.closed ? n : n - 1;
            for (int i = 0; i < parts; i++)
            {
                float ax = s.x[i] * scale, ay = s.y[i] * scale;
                float dx = s.x[(i + 1) % n] * scale - ax, dy = s.y[(i + 1) % n] * scale - ay;
                int cut = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx * dx + dy * dy) / PathStep));
                for (int k = 0; k < cut; k++) path.Add(ax + dx * k / cut, ay + dy * k / cut);
            }
            if (!path.closed) path.Add(s.x[n - 1] * scale, s.y[n - 1] * scale);
            if (obstacles != null)
                for (int i = 0; i < obstacles.Count; i++)
                    if (obstacles[i].Radius >= DetourFrom) path = Around(path, obstacles[i]);
            return path;
        }

        static Stroke Around(Stroke p, Obstacle o)
        {
            float rim = o.Radius + 0.03f;
            int n = p.Count, inside = 0;
            bool In(int i)
            {
                float dx = p.x[i] - o.X, dy = p.y[i] - o.Y;
                return dx * dx + dy * dy < rim * rim;
            }
            double Angle(int i) => Math.Atan2(p.y[i] - o.Y, p.x[i] - o.X);
            for (int i = 0; i < n; i++) if (In(i)) inside++;
            if (inside == 0) return p;

            var r = new Stroke { closed = p.closed };
            void OnRim(double a) => r.Add(o.X + (float)Math.Cos(a) * rim, o.Y + (float)Math.Sin(a) * rim);
            if (inside == n)
            {
                for (int i = 0; i < n; i++) OnRim(Angle(i));
                return r;
            }
            int start = 0;
            if (p.closed) while (In(start)) start++;
            for (int i = 0; i < n;)
            {
                int at = (start + i) % n;
                if (!In(at)) { r.Add(p.x[at], p.y[at]); i++; continue; }
                int j = i;
                while (j < n && In((start + j) % n)) j++;
                // 열린 획이 돌 안에서 시작하거나 끝나면 그 토막은 버린다
                if (p.closed || (i > 0 && j < n))
                {
                    double from = Angle((start + i - 1 + n) % n), prev = from, sweep = 0;
                    for (int k = i; k <= j; k++)
                    {
                        double a = Angle((start + k) % n);
                        sweep += Math.IEEERemainder(a - prev, Math.PI * 2);
                        prev = a;
                    }
                    sweep = Math.IEEERemainder(sweep, Math.PI * 4) % (Math.PI * 2);
                    int steps = Math.Max(2, (int)Math.Ceiling(Math.Abs(sweep) * rim / PathStep));
                    for (int k = 1; k < steps; k++) OnRim(from + sweep * k / steps);
                }
                i = j;
            }
            Smooth(r, o, rim);
            return r;
        }

        // 길이 둘레를 만나는 모서리를 붓질처럼 굴린다
        static void Smooth(Stroke r, Obstacle o, float rim)
        {
            int n = r.Count;
            for (int pass = 0; pass < 6; pass++)
                for (int i = r.closed ? 0 : 1; i < (r.closed ? n : n - 1); i++)
                {
                    float dx = r.x[i] - o.X, dy = r.y[i] - o.Y;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d > rim + 1.1f) continue;
                    int a = (i - 1 + n) % n, b = (i + 1) % n;
                    float x = r.x[i] * 0.5f + (r.x[a] + r.x[b]) * 0.25f, y = r.y[i] * 0.5f + (r.y[a] + r.y[b]) * 0.25f;
                    dx = x - o.X;
                    dy = y - o.Y;
                    d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d < rim && d > 1e-4f) { x = o.X + dx / d * rim; y = o.Y + dy / d * rim; }
                    r.x[i] = x;
                    r.y[i] = y;
                }
        }

        void Sample(Stroke s)
        {
            _sx.Clear();
            _sy.Clear();
            _ss.Clear();
            float acc = 0;
            int n = s.Count + (s.closed && s.Count > 2 ? 1 : 0);
            for (int i = 0; i < n; i++)
            {
                float x = s.x[i % s.Count], y = s.y[i % s.Count];
                if (i > 0)
                {
                    float dx = x - _sx[i - 1], dy = y - _sy[i - 1];
                    acc += (float)Math.Sqrt(dx * dx + dy * dy);
                }
                _sx.Add(x);
                _sy.Add(y);
                _ss.Add(acc);
            }
        }

        void At(float s, ref int seg, out float x, out float y, out float tx, out float ty)
        {
            int last = _ss.Count - 2;
            while (seg < last && _ss[seg + 1] < s) seg++;
            float a = _ss[seg], b = _ss[seg + 1];
            float t = b - a > 1e-5f ? Math.Min(1f, Math.Max(0f, (s - a) / (b - a))) : 0;
            float dx = _sx[seg + 1] - _sx[seg], dy = _sy[seg + 1] - _sy[seg];
            x = _sx[seg] + dx * t;
            y = _sy[seg] + dy * t;
            float m = (float)Math.Sqrt(dx * dx + dy * dy);
            if (m < 1e-5f) { tx = 1; ty = 0; }
            else { tx = dx / m; ty = dy / m; }
        }

        // ─── 음 배열 ──────────────────────────────────────────────────

        /// <summary>
        /// 길을 따라 궁→상→우→각→치 띠가 되풀이되도록 음을 나눈다.
        /// 가장 적은 음의 수가 되풀이 횟수를 정하므로, 고르게 살수록 상생이 길어진다.
        /// 획이 여럿이면 획마다 띠가 온전히 닫히도록 따로 배열한다.
        /// </summary>
        public void AssignTones(int[] counts, bool ordered, ref Rng rng)
        {
            int n = Placed, total = 0;
            for (int t = 0; t < LakeParams.Tones; t++) total += counts[t];
            if (total == 0 || n == 0) return;

            if (!ordered || StrokeCount == 0)
            {
                int w = 0;
                for (int t = 0; t < LakeParams.Tones; t++)
                    for (int k = 0; k < counts[t] && w < n; k++) ToneOf[w++] = (byte)t;
                while (w < n) ToneOf[w++] = 0;
                for (int i = n - 1; i > 0; i--)
                {
                    int j = rng.Range(i + 1);
                    (ToneOf[i], ToneOf[j]) = (ToneOf[j], ToneOf[i]);
                }
                return;
            }

            // 획별 구간마다 전체 비율대로 음을 나눠 준다
            Span<int> left = stackalloc int[LakeParams.Tones];
            Span<int> part = stackalloc int[LakeParams.Tones];
            for (int t = 0; t < LakeParams.Tones; t++) left[t] = counts[t];
            int leftTotal = total;
            int start = 0;
            while (start < n)
            {
                int end = start + 1;
                while (end < n && StrokeOf[end] == StrokeOf[start]) end++;
                int size = end - start;

                int given = 0;
                for (int t = 0; t < LakeParams.Tones; t++)
                {
                    part[t] = leftTotal > 0 ? (int)((long)left[t] * size / leftTotal) : 0;
                    given += part[t];
                }
                // 내림으로 남은 몫은 많이 남은 음부터 채운다
                while (given < size)
                {
                    int best = -1;
                    double bestGap = -1;
                    for (int t = 0; t < LakeParams.Tones; t++)
                    {
                        if (left[t] - part[t] <= 0) continue;
                        double gap = (double)left[t] * size / Math.Max(1, leftTotal) - part[t];
                        if (gap > bestGap) { bestGap = gap; best = t; }
                    }
                    if (best < 0) break;
                    part[best]++;
                    given++;
                }
                FillBand(start, end, part);
                for (int t = 0; t < LakeParams.Tones; t++)
                {
                    left[t] -= part[t];
                    leftTotal -= part[t];
                }
                start = end;
            }
        }

        void FillBand(int start, int end, Span<int> part)
        {
            int size = end - start;
            int min = int.MaxValue;
            for (int t = 0; t < LakeParams.Tones; t++) if (part[t] > 0) min = Math.Min(min, part[t]);
            if (min == int.MaxValue) min = 1;
            int rows = 1;
            for (int i = start + 1; i < end; i++) if (Row[i] != Row[i - 1]) rows++;
            int lanes = Math.Max(1, (int)Math.Round(size / (double)rows));
            int cycles = Math.Max(1, min / lanes);
            int w = start;
            for (int c = 0; c < cycles; c++)
            for (int t = 0; t < LakeParams.Tones; t++)
            {
                long a = (long)part[t] * c / cycles, b = (long)part[t] * (c + 1) / cycles;
                for (long k = a; k < b && w < end; k++) ToneOf[w++] = (byte)t;
            }
            while (w < end) ToneOf[w++] = 0;
        }

        // ─── 자리 찾기 ────────────────────────────────────────────────

        void ResetHash(float spacing)
        {
            _hashCell = Math.Max(0.4f, spacing);
            Array.Fill(_hashHead, -1);
            Placed = 0;
        }

        static int Hash(int cx, int cy) => ((cx * 73856093) ^ (cy * 19349663)) & (HashSize - 1);

        void Push(float x, float y)
        {
            int i = Placed++;
            X[i] = x;
            Y[i] = y;
            int h = Hash((int)Math.Floor(x / _hashCell), (int)Math.Floor(y / _hashCell));
            _hashNext[i] = _hashHead[h];
            _hashHead[h] = i;
        }

        bool Free(float x, float y, float minDist, float lake, float inner, IReadOnlyList<Obstacle> obstacles)
        {
            float r2 = x * x + y * y;
            if (r2 > lake * lake || r2 < inner * inner) return false;
            if (obstacles != null)
                for (int i = 0; i < obstacles.Count; i++)
                {
                    float dx = obstacles[i].X - x, dy = obstacles[i].Y - y;
                    if (dx * dx + dy * dy < obstacles[i].Radius * obstacles[i].Radius) return false;
                }
            int cx = (int)Math.Floor(x / _hashCell), cy = (int)Math.Floor(y / _hashCell);
            float m2 = minDist * minDist;
            for (int gy = cy - 1; gy <= cy + 1; gy++)
            for (int gx = cx - 1; gx <= cx + 1; gx++)
                for (int k = _hashHead[Hash(gx, gy)]; k >= 0; k = _hashNext[k])
                {
                    float dx = X[k] - x, dy = Y[k] - y;
                    if (dx * dx + dy * dy < m2) return false;
                }
            return true;
        }

        void Scatter(ref Rng rng, float lake, float inner, IReadOnlyList<Obstacle> obstacles, int candidates,
            out float bx, out float by)
        {
            bx = by = 0;
            float best = -1;
            float i2 = inner * inner, span = Math.Max(0.01f, lake * lake - i2);
            for (int c = 0; c < candidates; c++)
            {
                float r = (float)Math.Sqrt(i2 + span * rng.NextFloat());
                double a = rng.NextFloat() * Math.PI * 2;
                float x = (float)(Math.Cos(a) * r), y = (float)(Math.Sin(a) * r);
                float near = float.MaxValue;
                if (obstacles != null)
                    for (int i = 0; i < obstacles.Count; i++)
                    {
                        float ox = obstacles[i].X - x, oy = obstacles[i].Y - y;
                        if (ox * ox + oy * oy < obstacles[i].Radius * obstacles[i].Radius) near = 0.0001f;
                    }
                for (int i = 0; i < Placed; i++)
                {
                    float dx = X[i] - x, dy = Y[i] - y;
                    near = Math.Min(near, dx * dx + dy * dy);
                    // 앞서 뽑은 자리보다 이미 가까우면 더 재지 않는다. 고르는 자리는 그대로다
                    if (near <= best) break;
                }
                if (near > best)
                {
                    best = near;
                    bx = x;
                    by = y;
                }
            }
        }
    }
}
