using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>탁본 한 장. 먹을 두드린 바탕 둘레로 찢은 종이가 드러나고, 호수 위에 옅은 그늘을 드리운다.</summary>
    public sealed class Takbon : VisualElement
    {
        const float Step = 7, Tile = 1024, Reach = 34;

        readonly Texture2D _ground;
        readonly int _seed;
        readonly float _paper;

        /// <param name="paper">먹이 닿지 않은 종이 가장자리의 폭.</param>
        public Takbon(Texture2D ground, int seed, float paper = 9)
        {
            _ground = ground;
            _seed = seed;
            _paper = paper;
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            var shade = Ui.Box("fill");
            shade.generateVisualContent += Shade;
            Add(shade);
            var body = Ui.Box("fill").Rubbed(Rub.Torn, seed);
            body.generateVisualContent += Body;
            Add(body);
        }

        // 둘레를 따라가며 부드럽게 오르내리는 값
        static float Sway(int seed, float at)
        {
            int i = Mathf.FloorToInt(at);
            float t = at - i;
            t = t * t * (3 - 2 * t);
            return Mathf.Lerp(Hash(seed, i), Hash(seed, i + 1), t);
        }

        static float Hash(int seed, int i)
        {
            uint h = (uint)(i * 374761393 + seed * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }

        static void Shade(MeshGenerationContext ctx)
        {
            var r = ctx.visualElement.contentRect;
            if (r.width < 8 || r.height < 8) return;
            // 안쪽 네 모서리와 바깥 네 모서리를 잇는다. 모서리마다 한 번 꺾어 그늘을 둥글린다
            var m = ctx.Allocate(16, 48);
            float[] xs = { -Reach, 8, r.width - 8, r.width + Reach }, ys = { -Reach * 0.6f, 8, r.height - 8, r.height + Reach };
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
            {
                bool inside = x > 0 && x < 3 && y > 0 && y < 3;
                m.SetNextVertex(new Vertex { position = new Vector3(xs[x], ys[y], Vertex.nearZ), tint = new Color(0, 0, 0, inside ? 0.62f : 0) });
            }
            for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
            {
                if (x == 1 && y == 1) continue;
                ushort a = (ushort)(y * 4 + x), b = (ushort)(a + 1), c = (ushort)(a + 4), d = (ushort)(a + 5);
                // 그늘이 모서리에서 접히지 않게 안쪽 점을 지나는 대각선으로 가른다
                bool flip = x == y;
                if (flip) { m.SetNextIndex(a); m.SetNextIndex(b); m.SetNextIndex(d); m.SetNextIndex(a); m.SetNextIndex(d); m.SetNextIndex(c); }
                else { m.SetNextIndex(a); m.SetNextIndex(b); m.SetNextIndex(c); m.SetNextIndex(b); m.SetNextIndex(d); m.SetNextIndex(c); }
            }
        }

        void Body(MeshGenerationContext ctx)
        {
            float w = ctx.visualElement.contentRect.width, h = ctx.visualElement.contentRect.height;
            if (w < 30 || h < 30) return;
            int nx = Mathf.Max(2, Mathf.RoundToInt(w / Step)), ny = Mathf.Max(2, Mathf.RoundToInt(h / Step)), n = (nx + ny) * 2;
            var edge = new Vector2[n];
            var ink = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                // 왼쪽 위에서 시계 방향으로 돈다
                Vector2 at, inward;
                if (i < nx) { at = new Vector2(w * i / nx, 0); inward = Vector2.up; }
                else if (i < nx + ny) { at = new Vector2(w, h * (i - nx) / ny); inward = Vector2.left; }
                else if (i < nx * 2 + ny) { at = new Vector2(w * (1 - (i - nx - ny) / (float)nx), h); inward = Vector2.down; }
                else { at = new Vector2(0, h * (1 - (i - nx * 2 - ny) / (float)ny)); inward = Vector2.right; }
                float torn = 5 + 3.4f * Sway(_seed, i * 0.31f) + 1.6f * Hash(_seed + 5, i);
                // 종이가 거의 다 찢겨 나간 자리와 넓게 남은 자리가 번갈아 온다
                float paper = _paper * (0.35f + 1.05f * Sway(_seed + 9, i * 0.17f)) + 1.8f * Hash(_seed + 3, i);
                if (i == 0) inward = Vector2.one;
                else if (i == nx) inward = new Vector2(-1, 1);
                else if (i == nx + ny) inward = -Vector2.one;
                else if (i == nx * 2 + ny) inward = new Vector2(1, -1);
                edge[i] = at + inward * torn;
                ink[i] = at + inward * (torn + paper);
            }
            var m = ctx.Allocate(n * 2, n * 6);
            for (int i = 0; i < n; i++)
            {
                float k = 0.86f + 0.14f * Hash(_seed + 7, i);
                m.SetNextVertex(new Vertex { position = new Vector3(edge[i].x, edge[i].y, Vertex.nearZ), tint = Dim(Palette.Torn, k) });
                m.SetNextVertex(new Vertex { position = new Vector3(ink[i].x, ink[i].y, Vertex.nearZ), tint = Dim(Palette.Torn, k * 0.80f) });
            }
            for (int i = 0; i < n; i++)
            {
                int a = i * 2, b = (i + 1) % n * 2;
                m.SetNextIndex((ushort)a); m.SetNextIndex((ushort)b); m.SetNextIndex((ushort)(a + 1));
                m.SetNextIndex((ushort)b); m.SetNextIndex((ushort)(b + 1)); m.SetNextIndex((ushort)(a + 1));
            }
            var g = ctx.Allocate(n + 1, n * 3, _ground);
            var shift = new Vector2(Hash(_seed, 1), Hash(_seed, 2));
            Vertex On(Vector2 at)
            {
                return new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = Color.white, uv = new Vector2(at.x / Tile, -at.y / Tile) + shift };
            }
            for (int i = 0; i < n; i++) g.SetNextVertex(On(ink[i]));
            g.SetNextVertex(On(new Vector2(w, h) * 0.5f));
            for (int i = 0; i < n; i++) { g.SetNextIndex((ushort)n); g.SetNextIndex((ushort)i); g.SetNextIndex((ushort)((i + 1) % n)); }
        }

        static Color Dim(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    }

    /// <summary>
    /// 정간보처럼 칸을 짜 맞춘 표. 세로줄 하나가 물건 하나이고, 가로줄마다 같은 것을 적는다.
    /// 한 단에 다 들어가지 않으면 아래에 한 단을 더 놓는다. 남는 칸은 쉼표처럼 비워 둔다.
    /// </summary>
    public sealed class Jeonggan : VisualElement
    {
        const float Pad = 5, Thick = 3.2f, Thin = 1.4f;

        readonly float[] _cols, _rows;
        readonly float _gap, _high;
        readonly bool _blank;
        readonly VisualElement _cells, _lines;
        VisualElement _foot;
        float _footHigh;
        int _tiers = 1, _shown;

        /// <param name="cols">한 단에 놓는 세로줄의 폭.</param>
        /// <param name="rows">가로줄의 높이. 위에서부터.</param>
        /// <param name="blank">모자란 세로줄을 빈 칸으로 채운다. 거짓이면 있는 만큼만 긋는다.</param>
        /// <param name="afloat">종이 없이 호수 위에 바로 놓인다. 칸 뒤에 먹을 깔아 꽃빛이 글에 섞이지 않게 한다.</param>
        public Jeonggan(float seed, float[] cols, float[] rows, bool blank = true, bool afloat = false, float gap = 10)
        {
            _cols = cols;
            _rows = rows;
            _gap = gap;
            _blank = blank;
            foreach (float r in rows) _high += r;
            pickingMode = PickingMode.Ignore;
            AddToClassList("jeong");
            if (afloat) Add(Ui.Box("jeong__ink"));
            Add(_cells = Ui.Box("jeong__cells").Rubbed(Rub.Small, seed));
            Add(_lines = Ui.Box("jeong__lines").Rubbed(Rub.Line, seed + 0.5f));
            _lines.generateVisualContent += Draw;
            Fit(cols.Length);
        }

        /// <summary>같은 폭의 세로줄 n개.</summary>
        public static float[] Even(int n, float wide)
        {
            var c = new float[n];
            for (int i = 0; i < n; i++) c[i] = wide;
            return c;
        }

        /// <summary>세로줄 하나를 놓는다. 칸은 위에서부터 가로줄의 높이대로 담긴다.</summary>
        public VisualElement Put(params VisualElement[] cells)
        {
            var col = Ui.Box("col");
            col.style.width = _cols[_cells.childCount % _cols.Length];
            col.style.height = _high;
            col.style.marginBottom = _gap;
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i].AddToClassList("cell");
                cells[i].style.height = _rows[i];
                col.Add(cells[i]);
            }
            _cells.Add(col);
            return col;
        }

        /// <summary>표의 맨 아래에 너비를 다 쓰는 한 줄을 놓는다. 마지막 세로줄 자리에는 켜고 끈 것을 적는다.</summary>
        public VisualElement Foot(float high, VisualElement what, VisualElement state)
        {
            _footHigh = high;
            state.style.width = _cols[_cols.Length - 1];
            what.AddToClassList("cell");
            state.AddToClassList("cell");
            _foot = Ui.Box("jeong__foot", what, state);
            _foot.style.height = high;
            Insert(IndexOf(_lines), _foot.Rubbed(Rub.Small, 0.7f));
            _foot.Show(false);
            return _foot;
        }

        /// <summary>보이는 세로줄의 수에 맞춰 단을 늘리고 줄인다.</summary>
        public void Fit(int shown, bool foot = false)
        {
            shown = Mathf.Max(1, shown);
            int tiers = (shown + _cols.Length - 1) / _cols.Length;
            bool was = _foot != null && _foot.Shown();
            if (_shown == shown && was == foot) return;
            _shown = shown;
            _tiers = tiers;
            _foot?.Show(foot);
            style.width = Width;
            style.height = High;
            _lines.MarkDirtyRepaint();
        }

        int Across => _blank || _tiers > 1 ? _cols.Length : _shown;

        /// <summary>표의 폭과 높이. 배치를 기다리지 않고 셈한다.</summary>
        public float Width { get { float w = 0; for (int i = 0; i < Across; i++) w += _cols[i]; return w; } }
        public float High => _tiers * _high + (_tiers - 1) * _gap + (_foot != null && _foot.Shown() ? _footHigh : 0);

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.strokeColor = Palette.Mark;
            float w = Width;
            void Line(float x0, float y0, float x1, float y1, float wide)
            {
                p.lineWidth = wide;
                p.BeginPath();
                p.MoveTo(new Vector2(Pad + x0, Pad + y0));
                p.LineTo(new Vector2(Pad + x1, Pad + y1));
                p.Stroke();
            }
            for (int t = 0; t < _tiers; t++)
            {
                float top = t * (_high + _gap), foot = t == _tiers - 1 && _foot != null && _foot.Shown() ? _footHigh : 0, low = top + _high, y = top, x = 0;
                for (int i = 0; i < _rows.Length - 1; i++) Line(0, y += _rows[i], w, y, Thin);
                if (foot > 0)
                {
                    Line(0, low, w, low, Thin);
                    Line(w - _cols[_cols.Length - 1], low, w - _cols[_cols.Length - 1], low + foot, Thin);
                }
                for (int i = 0; i < Across - 1; i++) Line(x += _cols[i], top, x, low, Thin);
                // 바깥 줄은 모서리에서 조금씩 엇갈린다
                Line(-1.5f, top, w + 1.5f, top, Thick);
                Line(-1.5f, low + foot, w + 1.5f, low + foot, Thick);
                Line(0, top, 0, low + foot, Thick);
                Line(w, top, w, low + foot, Thick);
            }
        }
    }

    /// <summary>세로로 내려 쓴 글. 한 글자씩 놓고, 띄어 쓴 자리는 조금만 비운다.</summary>
    public sealed class Down : VisualElement
    {
        readonly float _step;
        string _text = "";

        /// <param name="step">한 글자가 차지하는 높이. 0이면 스타일에 맡긴다.</param>
        public Down(string cls, float step, string text = "")
        {
            _step = step;
            pickingMode = PickingMode.Ignore;
            Ui.Classes(this, "down " + cls);
            Set(text);
        }

        public void Set(string text)
        {
            if (_text == text) return;
            _text = text;
            Clear();
            foreach (char ch in text)
            {
                var e = ch == ' ' ? Ui.Box() : Ui.Text(ch.ToString());
                if (_step > 0) e.style.height = ch == ' ' ? _step * 0.34f : _step;
                Add(e);
            }
        }
    }

    /// <summary>인주로 찍은 동그라미. 지금 누를 수 있다는 표시는 이것 하나뿐이다.</summary>
    public sealed class Seal : VisualElement
    {
        readonly int _seed;

        public Seal(string cls = null, int seed = 0)
        {
            _seed = seed;
            pickingMode = PickingMode.Ignore;
            AddToClassList("seal");
            Ui.Classes(this, cls);
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            float s = Mathf.Min(contentRect.width, contentRect.height);
            if (s < 4) return;
            var p = ctx.painter2D;
            var c = contentRect.center;
            float r = s * 0.5f - 1;
            p.fillColor = Palette.Seal;
            p.BeginPath();
            // 붓을 한 바퀴 돌린 자국이라 굵기가 고르지 않다
            Ring(p, c, r, 0.10f, _seed * 1.7f);
            Ring(p, c + new Vector2(0.06f, -0.05f) * r, r * 0.50f, 0.16f, _seed * 2.3f + 2);
            p.Fill(FillRule.OddEven);
        }

        static void Ring(Painter2D p, Vector2 c, float r, float sway, float turn)
        {
            const int N = 18;
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2 / N, k = 1 + sway * (0.6f * Mathf.Sin(a * 2 + turn) + 0.4f * Mathf.Sin(a * 3 - turn * 1.3f));
                var q = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * k;
                if (i == 0) p.MoveTo(q);
                else p.LineTo(q);
            }
            p.ClosePath();
        }
    }

    /// <summary>수막새의 연꽃무늬. 위에서 내려다본 꽃으로, 음마다 꽃잎의 수와 끝의 생김새가 다르다.</summary>
    public sealed class Rosette : VisualElement
    {
        struct Shape { public int N; public float Long, Wide, Sharp, Lean; }

        // 궁 둥근 사발, 상 가는 별, 우 오므린 물방울, 각 넓은 잎, 치 한쪽으로 쏠린 불꽃
        static readonly Shape[] Shapes =
        {
            new Shape { N = 8, Long = 0.95f, Wide = 1.04f, Sharp = 0 },
            new Shape { N = 12, Long = 1.00f, Wide = 0.86f, Sharp = 0.9f },
            new Shape { N = 8, Long = 0.94f, Wide = 0.74f, Sharp = 0.25f },
            new Shape { N = 6, Long = 1.00f, Wide = 0.98f, Sharp = 0.62f },
            new Shape { N = 9, Long = 1.02f, Wide = 0.92f, Sharp = 1, Lean = 0.26f }
        };

        readonly int _tone;

        public Rosette(int tone, string cls = null)
        {
            _tone = tone;
            pickingMode = PickingMode.Ignore;
            Ui.Classes(this, cls);
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            float r = Mathf.Min(contentRect.width, contentRect.height) * 0.5f;
            if (r < 4) return;
            var p = ctx.painter2D;
            var c = contentRect.center;
            var s = Shapes[_tone];
            Color col = Palette.Tones[_tone], gap = Palette.Ground;
            p.lineJoin = LineJoin.Round;
            for (int layer = 0; layer < 2; layer++)
            for (int i = 0; i < s.N; i++)
            {
                float a = (i + (layer == 0 ? 0.5f : 0)) * Mathf.PI * 2 / s.N;
                Petal(p, c, a, r * (layer == 0 ? 1 : 0.94f), s);
                p.fillColor = layer == 0 ? Color.Lerp(gap, col, 0.34f) : col;
                p.Fill();
                p.strokeColor = gap;
                p.lineWidth = Mathf.Max(0.9f, r * 0.045f);
                p.Stroke();
            }
            // 연밥
            p.fillColor = gap;
            Disc(p, c, r * 0.31f);
            p.strokeColor = col;
            p.lineWidth = Mathf.Max(1, r * 0.06f);
            p.Stroke();
            p.fillColor = col;
            Disc(p, c, r * 0.065f);
            for (int i = 0; i < 6; i++) Disc(p, c + Turn(new Vector2(0, -r * 0.175f), i * Mathf.PI / 3), r * 0.055f);
        }

        static void Disc(Painter2D p, Vector2 c, float r)
        {
            p.BeginPath();
            p.Arc(c, r, 0, 360);
            p.Fill();
        }

        static Vector2 Turn(Vector2 v, float a) => new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));

        static void Petal(Painter2D p, Vector2 c, float a, float r, in Shape s)
        {
            float root = r * 0.24f, tip = r * s.Long, half = Mathf.PI * r * 0.66f / s.N * s.Wide, len = tip - root, lean = r * s.Lean;
            // 끝이 둥근 꽃잎은 끝에서 폭을 남기고, 뾰족한 꽃잎은 한 점으로 모은다
            float top = half * (1 - s.Sharp) * 0.62f, neck = root + len * Mathf.Lerp(0.98f, 0.62f, s.Sharp);
            Vector2 At(float x, float y) => c + Turn(new Vector2(x, -y), a);
            p.BeginPath();
            p.MoveTo(At(0, root));
            p.BezierCurveTo(At(-half * 0.9f, root + len * 0.22f), At(-half * 1.18f, neck), At(-top + lean, tip));
            if (top > 0.1f) p.BezierCurveTo(At(-top * 0.4f, tip + top * 0.55f), At(top * 0.4f, tip + top * 0.55f), At(top, tip));
            p.BezierCurveTo(At(half * 1.18f + lean * 0.5f, neck), At(half * 0.9f, root + len * 0.22f), At(0, root));
            p.ClosePath();
        }
    }
}
