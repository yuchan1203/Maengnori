using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>
    /// 그림말을 그리는 붓. 제 눈금 위에 그리면 놓일 자리와 크기, 기울기에 맞춰 옮긴다.
    /// 연꽃, 물결, 돌, 손처럼 되풀이해 나오는 것은 모두 여기 있는 것을 써서 어디서나 같은 모양으로 보이게 한다.
    /// </summary>
    public readonly struct Pen
    {
        /// <summary>비스듬히 내려다본 수면의 납작함. 게임 화면의 눈높이와 맞춘다.</summary>
        public const float Flat = 0.42f;

        public readonly Painter2D P;
        /// <summary>한 눈금의 크기(픽셀).</summary>
        public readonly float S;
        readonly MeshGenerationContext _ctx;
        readonly Vector2 _o;
        readonly float _cos, _sin, _turn, _fade;

        public Pen(MeshGenerationContext ctx, Vector2 origin, float scale, float fade = 1, float turn = 0)
        {
            _ctx = ctx;
            P = ctx.painter2D;
            S = scale;
            _o = origin;
            _turn = turn;
            _fade = fade;
            _cos = Mathf.Cos(turn * Mathf.Deg2Rad);
            _sin = Mathf.Sin(turn * Mathf.Deg2Rad);
            P.lineCap = LineCap.Round;
            P.lineJoin = LineJoin.Round;
        }

        /// <summary>한 자리를 새 원점으로 삼은 붓.</summary>
        public Pen At(float x, float y, float scale = 1, float fade = 1, float turn = 0) => new Pen(_ctx, V(x, y), S * scale, _fade * fade, _turn + turn);

        public Vector2 V(float x, float y) => new Vector2(_o.x + (x * _cos - y * _sin) * S, _o.y + (x * _sin + y * _cos) * S);

        Color C(Color c) => new Color(c.r, c.g, c.b, c.a * _fade);

        void Stroke(Color c, float w)
        {
            P.strokeColor = C(c);
            P.lineWidth = w * S;
            P.Stroke();
        }

        void Fill(Color c)
        {
            P.fillColor = C(c);
            P.Fill();
        }

        // ─── 선과 면 ──────────────────────────────────────────────────

        public void Line(Color c, float w, float ax, float ay, float bx, float by)
        {
            P.BeginPath();
            P.MoveTo(V(ax, ay));
            P.LineTo(V(bx, by));
            Stroke(c, w);
        }

        void Trace(float[] q, bool closed)
        {
            P.BeginPath();
            P.MoveTo(V(q[0], q[1]));
            for (int i = 2; i + 1 < q.Length; i += 2) P.LineTo(V(q[i], q[i + 1]));
            if (closed) P.ClosePath();
        }

        /// <summary>꺾은선. 끝 점이 첫 점과 같으면 닫는다.</summary>
        public void Poly(Color c, float w, params float[] q)
        {
            Trace(q, q[0] == q[q.Length - 2] && q[1] == q[q.Length - 1]);
            Stroke(c, w);
        }

        public void Area(Color c, params float[] q)
        {
            Trace(q, true);
            Fill(c);
        }

        // 구조체 안의 지역 함수는 this를 쓸 수 없어 따로 뺀다
        static Vector2 Pick(in Pen p, float[] q, bool loop, int i)
        {
            int n = q.Length / 2;
            i = loop ? (i % (n - 1) + n - 1) % (n - 1) : Mathf.Clamp(i, 0, n - 1);
            return p.V(q[i * 2], q[i * 2 + 1]);
        }

        // 점들을 부드럽게 잇는다. 첫 점과 끝 점이 같으면 고리로 본다
        void Smooth(float[] q)
        {
            int n = q.Length / 2;
            bool loop = q[0] == q[q.Length - 2] && q[1] == q[q.Length - 1];
            P.BeginPath();
            P.MoveTo(Pick(this, q, loop, 0));
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 a = Pick(this, q, loop, i - 1), b = Pick(this, q, loop, i), c = Pick(this, q, loop, i + 1), d = Pick(this, q, loop, i + 2);
                P.BezierCurveTo(b + (c - a) / 6, c - (d - b) / 6, c);
            }
            if (loop) P.ClosePath();
        }

        /// <summary>점들을 지나는 부드러운 선.</summary>
        public void Curve(Color c, float w, params float[] q)
        {
            Smooth(q);
            Stroke(c, w);
        }

        /// <summary>같은 선을 처음부터 u만큼만 긋는다. 그어지는 중인 획이다.</summary>
        public void Part(Color c, float w, float u, params float[] q)
        {
            if (u <= 0.001f) return;
            if (u >= 0.999f) { Curve(c, w, q); return; }
            int last = Walk(q, u);
            P.BeginPath();
            P.MoveTo(Track[0]);
            for (int i = 1; i <= last; i++) P.LineTo(Track[i]);
            Stroke(c, w);
        }

        // ─── 붓 획 ────────────────────────────────────────────────────

        const int Step = 10;
        static readonly Vector2[] Track = new Vector2[400];

        /// <summary>점들을 지나는 부드러운 길을 처음부터 u만큼 걸으며 자취를 남긴다. 남긴 수에서 하나를 뺀 것을 돌려준다.</summary>
        int Walk(float[] q, float u)
        {
            int n = q.Length / 2;
            bool loop = q[0] == q[q.Length - 2] && q[1] == q[q.Length - 1];
            float end = Mathf.Min(1, u) * (n - 1) * Step;
            int last = Mathf.Min(Track.Length - 1, Mathf.CeilToInt(end));
            for (int i = 0; i <= last; i++)
            {
                float at = Mathf.Min(i, end) / Step;
                int k = Mathf.Min((int)at, n - 2);
                float t = at - k;
                Vector2 a = Pick(this, q, loop, k - 1), b = Pick(this, q, loop, k), d = Pick(this, q, loop, k + 1), e = Pick(this, q, loop, k + 2);
                Track[i] = 0.5f * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t * t + (3 * b - a - 3 * d + e) * t * t * t);
            }
            return last;
        }

        /// <summary>붓으로 그은 획. 대고 떼는 곳이 가늘고 가운데가 굵다. 처음부터 u만큼만 긋는다.</summary>
        public void Brush(Color c, float w, float u, params float[] q)
        {
            if (u > 0.001f) Ribbon(c, w, Walk(q, u), 1f / ((q.Length / 2 - 1) * Step), u < 1);
        }

        /// <summary>붓으로 그은 활꼴. 클수록 잘게 나누어 모가 나지 않는다.</summary>
        public void BrushArc(Color c, float w, float u, float x, float y, float rx, float ry, float from, float sweep)
        {
            if (u <= 0.002f) return;
            int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(sweep) * Mathf.Deg2Rad * Mathf.Max(rx, ry) * S / 8), 6 + (int)(Mathf.Abs(sweep) / 24), 180);
            float end = Mathf.Min(1, u) * n;
            int last = Mathf.CeilToInt(end);
            for (int i = 0; i <= last; i++)
            {
                float a = (from + sweep * Mathf.Min(i, end) / n) * Mathf.Deg2Rad;
                Track[i] = V(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry);
            }
            Ribbon(c, w, last, 1f / n, u < 1);
        }

        /// <summary>자취를 따라 굵기가 바뀌는 띠. 가장자리를 스스로 흐려, 가는 획도 깨끗하게 보인다.</summary>
        void Ribbon(Color c, float w, int last, float step, bool going)
        {
            c = C(c);
            if (last < 1 || c.a < 0.004f) return;
            const float Soft = 0.7f;
            var clear = new Color(c.r, c.g, c.b, 0);
            var m = _ctx.Allocate((last + 1) * 4, last * 18);
            void Put(Vector2 at, Color tint) => m.SetNextVertex(new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = tint });
            for (int i = 0; i <= last; i++)
            {
                var way = (Track[Mathf.Min(last, i + 1)] - Track[Mathf.Max(0, i - 1)]).normalized;
                var side = new Vector2(-way.y, way.x);
                float s = i * step, lean = Mathf.Clamp01(Mathf.Min(s, 1 - s) * 5 + 0.02f);
                float half = w * S * 0.5f * (0.25f + 0.75f * Mathf.Sqrt(lean)) * (1 + 0.14f * Mathf.Sin(s * 17 + w * 5));
                // 긋고 있는 붓끝은 뾰족하다
                if (going) half *= Mathf.Clamp01((last - i) * 0.2f + 0.35f);
                half = Mathf.Max(0.4f, half);
                float core = Mathf.Max(0, half - Soft * 0.5f), rim = half + Soft;
                Put(Track[i] + side * rim, clear);
                Put(Track[i] + side * core, c);
                Put(Track[i] - side * core, c);
                Put(Track[i] - side * rim, clear);
            }
            for (int i = 0; i < last; i++)
            for (int k = 0; k < 3; k++)
            {
                int a = i * 4 + k, b = a + 4;
                m.SetNextIndex((ushort)a); m.SetNextIndex((ushort)(a + 1)); m.SetNextIndex((ushort)b);
                m.SetNextIndex((ushort)(a + 1)); m.SetNextIndex((ushort)(b + 1)); m.SetNextIndex((ushort)b);
            }
        }

        public void Blob(Color c, params float[] q)
        {
            Smooth(q);
            Fill(c);
        }

        const float K = 0.5523f;

        void Ellipse(float x, float y, float rx, float ry)
        {
            P.BeginPath();
            P.MoveTo(V(x + rx, y));
            P.BezierCurveTo(V(x + rx, y + ry * K), V(x + rx * K, y + ry), V(x, y + ry));
            P.BezierCurveTo(V(x - rx * K, y + ry), V(x - rx, y + ry * K), V(x - rx, y));
            P.BezierCurveTo(V(x - rx, y - ry * K), V(x - rx * K, y - ry), V(x, y - ry));
            P.BezierCurveTo(V(x + rx * K, y - ry), V(x + rx, y - ry * K), V(x + rx, y));
            P.ClosePath();
        }

        public void Oval(Color c, float w, float x, float y, float rx, float ry)
        {
            if (rx <= 0) return;
            Ellipse(x, y, rx, ry);
            Stroke(c, w);
        }

        public void Disc(Color c, float x, float y, float rx, float ry)
        {
            if (rx <= 0) return;
            Ellipse(x, y, rx, ry);
            Fill(c);
        }

        public void Dot(Color c, float x, float y, float r) => Disc(c, x, y, r, r);

        static readonly float[] GlowR = { 0.20f, 0.40f, 0.58f, 0.78f, 1 }, GlowA = { 0.78f, 0.41f, 0.145f, 0.022f, 0 };

        /// <summary>가장자리로 갈수록 스러지는 빛무리.</summary>
        public void Glow(Color c, float x, float y, float rx, float ry)
        {
            const int N = 20;
            c = C(c);
            if (c.a < 0.004f || rx * S < 1) return;
            int rings = GlowR.Length;
            var m = _ctx.Allocate(1 + N * rings, N * (rings * 6 - 3));
            void Put(Vector2 at, float a) => m.SetNextVertex(new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = new Color(c.r, c.g, c.b, c.a * a) });
            Put(V(x, y), 1);
            for (int k = 0; k < rings; k++)
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2 / N;
                Put(V(x + Mathf.Cos(a) * rx * GlowR[k], y + Mathf.Sin(a) * ry * GlowR[k]), GlowA[k]);
            }
            for (int i = 0; i < N; i++)
            {
                int j = (i + 1) % N;
                m.SetNextIndex(0);
                m.SetNextIndex((ushort)(1 + i));
                m.SetNextIndex((ushort)(1 + j));
                for (int k = 0; k < rings - 1; k++)
                {
                    int q = 1 + k * N;
                    m.SetNextIndex((ushort)(q + i)); m.SetNextIndex((ushort)(q + N + i)); m.SetNextIndex((ushort)(q + j));
                    m.SetNextIndex((ushort)(q + j)); m.SetNextIndex((ushort)(q + N + i)); m.SetNextIndex((ushort)(q + N + j));
                }
            }
        }

        /// <summary>납작한 활꼴. 각도는 오른쪽이 0이고 아래로 돈다.</summary>
        public void Arc(Color c, float w, float x, float y, float rx, float ry, float from, float to)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(to - from) / 12), 2, 40);
            P.BeginPath();
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad;
                var q = V(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry);
                if (i == 0) P.MoveTo(q);
                else P.LineTo(q);
            }
            Stroke(c, w);
        }

        /// <summary>끊어진 고리. 아직 닿지 않은 넓이나 빈자리를 나타낸다.</summary>
        public void Dashes(Color c, float w, float x, float y, float rx, float ry, int n = 16)
        {
            for (int i = 0; i < n; i++) Arc(c, w, x, y, rx, ry, i * 360f / n, (i + 0.5f) * 360f / n);
        }

        /// <summary>화살촉. turn이 0이면 오른쪽을 본다.</summary>
        public void Tip(Color c, float x, float y, float r, float turn)
        {
            var q = At(x, y, 1, 1, turn);
            q.Area(c, r, 0, -r * 0.7f, -r * 0.75f, -r * 0.7f, r * 0.75f);
        }

        public void Arrow(Color c, float w, float ax, float ay, float bx, float by, float head = 3)
        {
            Line(c, w, ax, ay, bx, by);
            Tip(c, bx, by, head, Mathf.Atan2(by - ay, bx - ax) * Mathf.Rad2Deg);
        }

        // ─── 되풀이해 나오는 것 ───────────────────────────────────────

        static readonly float[] Fan = { -74, 74, -46, 46, -21, 21, 0 };
        static readonly Color Pad = new Color(0.09f, 0.20f, 0.18f);

        /// <summary>음마다 색과 모양이 다른 연꽃. y는 꽃이 물에 닿는 자리다.</summary>
        public void Lotus(int tone, float x, float y, float s, float lit, bool rim = true)
        {
            var shape = Palette.ToneShapes[tone];
            var sleep = Ink.A(Color.Lerp(Palette.Asleep, Palette.Tones[tone], 0.30f), 1);
            var c = Color.Lerp(sleep, Palette.Tones[tone], Mathf.Clamp01(lit));
            float len = s * 0.62f * shape.x, wid = s * 0.155f * shape.y, bulge = Mathf.Lerp(0.62f, 0.42f, shape.w);
            for (int i = 0; i < Fan.Length; i++)
            {
                float a = Fan[i] * Mathf.Deg2Rad * Mathf.Lerp(0.75f, 1.05f, shape.z), wide = Mathf.Abs(Fan[i]);
                float l = len * (wide > 60 ? 0.80f : wide > 30 ? 0.94f : 1), dx = Mathf.Sin(a), dy = -Mathf.Cos(a), nx = -dy * wid, ny = dx * wid;
                Vector2 At(Pen p, float along, float side) => p.V(x + dx * l * along + nx * side, y + dy * l * along + ny * side);
                P.BeginPath();
                P.MoveTo(V(x, y));
                P.BezierCurveTo(At(this, 0.25f, 1.15f), At(this, bulge, 1.25f), At(this, 1, 0));
                P.BezierCurveTo(At(this, bulge, -1.25f), At(this, 0.25f, -1.15f), V(x, y));
                P.ClosePath();
                float k = 0.52f + 0.48f * (i / (float)(Fan.Length - 1));
                Fill(new Color(c.r * k, c.g * k, c.b * k, c.a));
                if (rim) Stroke(Ink.A(Palette.Outline, 0.55f), s * 0.022f);
            }
        }

        /// <summary>잎 위에 앉은 연꽃. 우는 동안 둘레가 밝다.</summary>
        public void Flower(int tone, float x, float y, float s, float lit)
        {
            Disc(Pad, x, y, s * 0.62f, s * 0.62f * Flat);
            if (lit > 0.03f)
            {
                // 흰 빛은 같은 세기에도 훨씬 밝아 보인다
                Glow(Ink.A(Palette.Tones[tone], (tone == 1 ? 0.30f : 0.60f) * lit), x, y - s * 0.18f, s * 1.25f, s * 0.92f);
            }
            Lotus(tone, x, y + s * 0.08f, s * (1 + 0.10f * lit), lit, false);
        }

        /// <summary>번지는 물결 하나. k는 0에서 1까지 자라며 옅어진다.</summary>
        public void Ring(Color c, float x, float y, float k, float reach, float w = 1.5f)
        {
            if (k <= 0 || k >= 1) return;
            float r = reach * (1 - (1 - k) * (1 - k));
            Oval(Ink.A(c, c.a * Mathf.Min(1, (1 - k) * 1.7f)), w, x, y, r, r * Flat);
        }

        /// <summary>떠오르는 울림. 알의 수가 곧 크기다.</summary>
        public void Motes(float x, float y, int n, float k, Color c)
        {
            if (k <= 0 || k >= 1) return;
            float a = Mathf.Min(1, k * 6) * Mathf.Min(1, (1 - k) * 2.4f), rise = 15 * (1 - (1 - k) * (1 - k));
            for (int i = 0; i < n; i++)
            {
                float side = (i - (n - 1) * 0.5f) * 5.4f, arch = Mathf.Abs(i - (n - 1) * 0.5f) * 1.3f;
                Glow(Ink.A(c, 0.55f * a), x + side, y - rise + arch, 5, 5);
                Dot(Ink.A(c, a), x + side, y - rise + arch, 1.8f);
            }
        }

        static readonly float[] StoneBody = { -.52f, 0, -.63f, -.34f, -.43f, -.88f, -.15f, -1.20f, .10f, -1.03f, .29f, -1.24f, .53f, -.70f, .61f, -.22f, .47f, 0 };
        static readonly float[] StoneLight = { -.43f, -.88f, -.15f, -1.20f, .10f, -1.03f, -.02f, -.52f, -.24f, -.30f };

        /// <summary>침묵석. crack은 금이 간 정도, flash는 방금 제대로 맞은 빛이다.</summary>
        public void Stone(float x, float y, float s, float crack, float flash = 0)
        {
            Disc(new Color(0, 0, 0, 0.45f), x, y, s * 0.74f, s * 0.24f);
            var q = At(x, y, s);
            if (flash > 0.02f) q.Glow(Ink.A(Palette.Gold, 0.75f * flash), 0, -.55f, 1.6f, 1.4f);
            q.Area(new Color(0.16f, 0.17f, 0.23f), StoneBody);
            q.Area(new Color(0.25f, 0.27f, 0.35f), StoneLight);
            if (flash > 0.02f) q.Area(Ink.A(Palette.Gold, 0.34f * flash), StoneBody);
            q.Poly(Ink.A(Palette.Paper, 0.62f), 1.1f / s, StoneBody);
            if (crack <= 0.01f) return;
            var gold = Color.Lerp(Palette.Gold, Palette.Paper, flash * 0.5f);
            float w = 1.7f / s;
            q.Poly(gold, w, .02f, -1.02f, -.10f, -.80f, .08f, -.66f);
            if (crack > 0.35f) q.Poly(gold, w, .08f, -.66f, -.06f, -.42f, .12f, -.24f);
            if (crack > 0.35f) q.Poly(gold, w * 0.8f, -.10f, -.80f, -.34f, -.64f);
            if (crack > 0.7f) q.Poly(gold, w, .12f, -.24f, .02f, -.02f);
            if (crack > 0.7f) q.Poly(gold, w * 0.8f, .08f, -.66f, .36f, -.52f, .46f, -.34f);
        }

        /// <summary>금이 가며 튀는 빛.</summary>
        public void Spark(Color c, float x, float y, float r, float k, int n = 8)
        {
            if (k <= 0 || k >= 1) return;
            float a = 1 - k, near = r * (0.35f + 0.55f * k), far = r * (0.55f + 0.75f * k);
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) * 360f / n * Mathf.Deg2Rad;
                Line(Ink.A(c, a), 1.5f, x + Mathf.Cos(t) * near, y + Mathf.Sin(t) * near, x + Mathf.Cos(t) * far, y + Mathf.Sin(t) * far);
            }
        }

        public void Cross(Color c, float x, float y, float r, float w = 1.8f)
        {
            Line(c, w, x - r, y - r, x + r, y + r);
            Line(c, w, x + r, y - r, x - r, y + r);
        }

        /// <summary>검지를 편 손. 손끝이 (x, y)에 닿는다. press는 누른 깊이다.</summary>
        public void Hand(float x, float y, float s, float press = 0)
        {
            var q = At(x, y, s * (1 - 0.06f * press), 1, -34);
            float lift = 5 * (1 - press);
            var skin = new Color(0.97f, 0.91f, 0.80f);
            var line = new Color(0.10f, 0.09f, 0.12f, 0.95f);
            var arm = q.At(0, lift);
            arm.Disc(new Color(0.07f, 0.08f, 0.13f), 7, 45.6f, 15.4f, 3.8f);
            arm.HandShape(skin, line);
            // 저고리 소매. 품이 넉넉하고 아래 배래가 둥글게 처지며, 끝에는 남빛 끝동을 두른다
            arm.Blob(new Color(0.60f, 0.60f, 0.63f), SleeveUnder);
            arm.Blob(new Color(0.80f, 0.79f, 0.76f), SleeveOver);
            arm.Area(new Color(0.23f, 0.35f, 0.62f), SleeveBand);
            arm.Curve(Ink.A(Palette.Paper, 0.55f), 0.9f, -8.4f, 45.6f, 0, 48.6f, 8, 49.3f, 16, 48.0f, 22.4f, 45.2f);
        }

        static readonly float[] SleeveBand =
        {
            -8.4f, 45.4f, -4.4f, 47.4f, 0, 48.6f, 4, 49.2f, 8, 49.3f, 12, 48.9f, 17, 47.6f, 22.4f, 45f, 23.5f, 54.4f, 19.4f, 56.3f, 15.6f, 57.4f, 11.6f, 58.1f, 7.6f, 58.4f, 3.4f, 58.4f, -1, 57.9f, -4.4f, 57.3f, -7.6f, 56.5f, -12.6f, 54.4f
        };
        static readonly float[] SleeveUnder = { -10, 51, -14.8f, 57, -17, 64, -15.4f, 71, -9.6f, 75.4f, 0, 76.6f, 6, 70, 2, 54, -10, 51 };
        static readonly float[] SleeveOver = { -7.6f, 52, -12, 59, -12.6f, 66, -9, 72, 0, 75.4f, 11, 76.4f, 21.6f, 75, 25.4f, 70, 24.6f, 62, 22, 50, 7, 53, -7.6f, 52 };

        void HandShape(Color skin, Color line)
        {
            P.BeginPath();
            P.MoveTo(V(-3.7f, 4));
            P.BezierCurveTo(V(-3.7f, -1.2f), V(3.7f, -1.2f), V(3.7f, 4));       // 손끝
            P.LineTo(V(4.0f, 19));
            P.BezierCurveTo(V(5.0f, 15.6f), V(10.4f, 16.0f), V(10.6f, 20.4f));  // 가운뎃손가락
            P.BezierCurveTo(V(12.0f, 17.6f), V(16.6f, 18.6f), V(16.6f, 22.8f)); // 약손가락
            P.BezierCurveTo(V(18.2f, 21.0f), V(21.8f, 22.4f), V(21.6f, 26.4f)); // 새끼손가락
            P.BezierCurveTo(V(21.6f, 35.0f), V(20.4f, 39.6f), V(17.2f, 46.4f)); // 손날
            P.LineTo(V(-2.8f, 47.2f));
            P.BezierCurveTo(V(-4.0f, 41.8f), V(-9.4f, 37.6f), V(-12.4f, 31.0f)); // 엄지 아래
            P.BezierCurveTo(V(-14.0f, 27.2f), V(-9.8f, 24.8f), V(-7.4f, 27.8f));
            P.BezierCurveTo(V(-6.0f, 29.6f), V(-5.0f, 31.0f), V(-3.9f, 31.6f));
            P.ClosePath();
            Fill(skin);
            Stroke(line, 1.7f);
            Line(Ink.A(line, 0.55f), 1.2f, 10.5f, 21, 10.2f, 27);
            Line(Ink.A(line, 0.55f), 1.2f, 16.5f, 23.4f, 16.0f, 28.6f);
            Curve(Ink.A(line, 0.40f), 1.0f, -1.8f, 5.6f, 0, 4.4f, 1.8f, 5.6f);
        }

        /// <summary>눈썹달. 고요와 밤의 표시다.</summary>
        public void Crescent(Color c, float x, float y, float r)
        {
            P.BeginPath();
            for (int i = 0; i <= 18; i++)
            {
                float a = Mathf.Lerp(-118, 118, i / 18f) * Mathf.Deg2Rad;
                var q = V(x - Mathf.Cos(a) * r + r * 0.18f, y + Mathf.Sin(a) * r);
                if (i == 0) P.MoveTo(q);
                else P.LineTo(q);
            }
            for (int i = 18; i >= 0; i--)
            {
                float a = Mathf.Lerp(-98, 98, i / 18f) * Mathf.Deg2Rad;
                P.LineTo(V(x - Mathf.Cos(a) * r * 0.80f + r * 0.50f, y + Mathf.Sin(a) * r * 0.90f));
            }
            P.ClosePath();
            Fill(c);
        }

        /// <summary>두 소리가 겹쳐 커졌다 작아지는 맥놀이 결. full은 찬 만큼이다.</summary>
        public void Beat(Color c, float w, float x, float y, float wide, float tall, float full, float t)
        {
            const int N = 72;
            int to = Mathf.FloorToInt(N * Mathf.Clamp01(full));
            if (to < 1) return;
            P.BeginPath();
            for (int i = 0; i <= to; i++)
            {
                float u = i / (float)N, v = (Mathf.Sin(u * 44 - t * 5) + Mathf.Sin(u * 38 - t * 4.2f)) * 0.5f * (0.4f + 0.6f * Mathf.Min(1, Mathf.Sin(u * Mathf.PI) * 1.6f));
                var q = V(x + u * wide, y + v * tall);
                if (i == 0) P.MoveTo(q);
                else P.LineTo(q);
            }
            Stroke(c, w);
        }

        /// <summary>붉은 잉어. heading은 헤엄치는 쪽이다.</summary>
        public void Carp(float x, float y, float s, float heading, float t)
        {
            var q = At(x, y, s, 1, heading);
            float wag = Mathf.Sin(t * 9) * 1.6f;
            q.Blob(new Color(0.96f, 0.42f, 0.26f), 8, 0, 3, -3.2f, -4, -1.9f, -7, wag * 0.4f, -4, 1.9f, 3, 3.2f, 8, 0);
            q.Area(new Color(0.96f, 0.42f, 0.26f), -6.4f, wag * 0.4f, -11.4f, -3.2f + wag, -9.6f, wag, -11.4f, 3.2f + wag);
            q.Dot(Palette.Paper, 1.5f, -0.6f, 1.3f);
            q.Dot(Palette.Outline, 6.0f, -1.1f, 0.6f);
        }

        /// <summary>날개를 편 손님.</summary>
        public void Wings(Color c, float x, float y, float s, float t)
        {
            var q = At(x, y, s);
            float f = Mathf.Sin(t * 7) * 2.2f;
            q.Blob(c, 0, 1.6f, -3.6f, -2.6f + f * 0.5f, -9.6f, -3.2f + f, -4.6f, 0.4f + f * 0.4f, 0, 1.6f);
            q.Blob(c, 0, 1.6f, 3.6f, -2.6f + f * 0.5f, 9.6f, -3.2f + f, 4.6f, 0.4f + f * 0.4f, 0, 1.6f);
            q.Blob(c, 0, -1.8f, 1.2f, 0.8f, 0, 4.6f, -1.2f, 0.8f, 0, -1.8f);
        }

        /// <summary>종. 여음은 바깥에서 따로 그린다.</summary>
        public void Bell(Color c, float w, float x, float y, float s, float turn = 0)
        {
            var q = At(x, y, s, 1, turn);
            q.P.BeginPath();
            q.P.MoveTo(q.V(-6.6f, 14));
            q.P.BezierCurveTo(q.V(-4.6f, 11), q.V(-6.4f, 1.6f), q.V(0, 1.6f));
            q.P.BezierCurveTo(q.V(6.4f, 1.6f), q.V(4.6f, 11), q.V(6.6f, 14));
            q.P.ClosePath();
            q.Stroke(c, w / s);
            q.Arc(c, w / s, 0, 0, 1.6f, 1.6f, 0, 360);
            q.Line(Ink.A(c, c.a * 0.6f), w * 0.8f / s, -5.3f, 10.6f, 5.3f, 10.6f);
        }
    }
}
