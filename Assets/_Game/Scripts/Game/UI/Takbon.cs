using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>
    /// 탁본 한 장. 먹을 두드린 바탕 둘레로 찢은 종이가 드러난다. 호수와는 이 흰 가장자리로 갈리므로 그늘을 따로 드리우지 않는다.
    /// 해가 뜬 뒤에는 흑백이 뒤집혀 흰 종이가 된다. 그 위에는 먹으로 찍은 글을 놓는다.
    /// </summary>
    public sealed class Takbon : VisualElement
    {
        const float Step = 7, Tile = 1024;

        readonly Texture2D _ground;
        readonly int _seed;
        readonly float _paper;
        readonly bool _day;

        /// <param name="paper">먹이 닿지 않은 종이 가장자리의 폭.</param>
        /// <param name="day">먹을 두드리지 않은 흰 종이.</param>
        public Takbon(Texture2D ground, int seed, float paper = 9, bool day = false)
        {
            _ground = ground;
            _seed = seed;
            _paper = paper;
            _day = day;
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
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

        void Body(MeshGenerationContext ctx)
        {
            float w = ctx.visualElement.contentRect.width, h = ctx.visualElement.contentRect.height;
            if (w < 30 || h < 30) return;
            int nx = Mathf.Max(2, Mathf.RoundToInt(w / Step)), ny = Mathf.Max(2, Mathf.RoundToInt(h / Step)), n = (nx + ny) * 2;
            var edge = new Vector2[n];
            var ink = new Vector2[n];
            // 모서리 둘레의 점들이 이웃한 변을 넘지 않게 안쪽으로 모은다
            Vector2 Within(Vector2 v, float m) => new Vector2(Mathf.Clamp(v.x, m, w - m), Mathf.Clamp(v.y, m, h - m));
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
                edge[i] = Within(at + inward * torn, 5);
                ink[i] = Within(at + inward * (torn + paper), 6 + _paper * 0.8f);
            }
            var rim = _day ? Palette.Leaf : Palette.Torn;
            var m = ctx.Allocate(n * 2, n * 6);
            for (int i = 0; i < n; i++)
            {
                float k = 0.86f + 0.14f * Hash(_seed + 7, i);
                m.SetNextVertex(new Vertex { position = new Vector3(edge[i].x, edge[i].y, Vertex.nearZ), tint = Dim(rim, k) });
                m.SetNextVertex(new Vertex { position = new Vector3(ink[i].x, ink[i].y, Vertex.nearZ), tint = _day ? rim : Dim(rim, k * 0.80f) });
            }
            for (int i = 0; i < n; i++)
            {
                int a = i * 2, b = (i + 1) % n * 2;
                m.SetNextIndex((ushort)a); m.SetNextIndex((ushort)b); m.SetNextIndex((ushort)(a + 1));
                m.SetNextIndex((ushort)b); m.SetNextIndex((ushort)(b + 1)); m.SetNextIndex((ushort)(a + 1));
            }
            var g = ctx.Allocate(n + 1, n * 3, _day ? null : _ground);
            var shift = new Vector2(Hash(_seed, 1), Hash(_seed, 2));
            Vertex On(Vector2 at)
            {
                return new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = _day ? rim : Color.white, uv = new Vector2(at.x / Tile, -at.y / Tile) + shift };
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
        ulong _bars;

        /// <summary>선을 긋는 색. 흰 종이에는 먹으로 긋는다.</summary>
        public Color Line = Palette.Mark;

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

        /// <summary>선의 색을 바꾼 뒤에 다시 긋는다.</summary>
        public void Repaint() => _lines.MarkDirtyRepaint();

        /// <summary>옛 악보가 박을 묶던 굵은 줄을 이 세로줄들의 왼쪽에 긋는다. 켠 비트의 자리가 보이는 차례다.</summary>
        public void Bars(ulong at)
        {
            if (_bars == at) return;
            _bars = at;
            Repaint();
        }

        /// <summary>같은 폭의 세로줄 n개.</summary>
        public static float[] Even(int n, float wide)
        {
            var c = new float[n];
            for (int i = 0; i < n; i++) c[i] = wide;
            return c;
        }

        /// <summary>세로줄 하나를 놓는다. 칸은 위에서부터 가로줄의 높이대로 담긴다.</summary>
        public VisualElement Put(params VisualElement[] cells) => Put(null, cells);

        /// <param name="span">한 칸이 차지하는 가로줄의 수. 여러 줄에 걸치는 것이 있을 때만 적는다.</param>
        public VisualElement Put(int[] span, params VisualElement[] cells)
        {
            var col = Ui.Box("col");
            col.style.width = _cols[_cells.childCount % _cols.Length];
            col.style.height = _high;
            col.style.marginBottom = _gap;
            for (int i = 0, row = 0; i < cells.Length; i++)
            {
                float high = 0;
                for (int k = span == null ? 1 : span[i]; k > 0; k--) high += _rows[row++];
                cells[i].AddToClassList("cell");
                cells[i].style.height = high;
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
            p.strokeColor = Line;
            float w = Width;
            void Rule(float x0, float y0, float x1, float y1, float wide)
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
                for (int i = 0; i < _rows.Length - 1; i++) Rule(0, y += _rows[i], w, y, Thin);
                if (foot > 0)
                {
                    Rule(0, low, w, low, Thin);
                    Rule(w - _cols[_cols.Length - 1], low, w - _cols[_cols.Length - 1], low + foot, Thin);
                }
                for (int i = 0; i < Across - 1; i++) Rule(x += _cols[i], top, x, low, (_bars >> t * _cols.Length + i + 1 & 1) > 0 ? Thick : Thin);
                // 바깥 줄은 모서리에서 조금씩 엇갈린다
                Rule(-1.5f, top, w + 1.5f, top, Thick);
                Rule(-1.5f, low + foot, w + 1.5f, low + foot, Thick);
                Rule(0, top, 0, low + foot, Thick);
                Rule(w, top, w, low + foot, Thick);
            }
        }
    }

    /// <summary>
    /// 크기가 저마다 다른 칸을 짜 맞춘 표. 칸은 자리와 크기로 놓고 사이에는 가는 선을 긋는다.
    /// 옛 악보가 박을 굵은 선으로 묶던 법을 따라, 함께 읽을 칸들의 둘레에는 굵은 선을 긋는다.
    /// </summary>
    public sealed class Board : VisualElement
    {
        const float Pad = 5, Thick = 3.2f, Thin = 1.4f;

        readonly float _w, _h;
        readonly List<(Vector2 a, Vector2 b)> _thin = new List<(Vector2, Vector2)>(), _thick = new List<(Vector2, Vector2)>();
        readonly VisualElement _cells;
        /// <summary>선을 긋는 색. 흰 종이에는 먹으로 긋는다.</summary>
        public Color Line = Palette.Mark;

        public Board(float seed, float w, float h)
        {
            _w = w;
            _h = h;
            pickingMode = PickingMode.Ignore;
            AddToClassList("jeong");
            style.width = w;
            style.height = h;
            Add(_cells = Ui.Box("fill").Rubbed(Rub.Small, seed));
            var lines = Ui.Box("jeong__lines").Rubbed(Rub.Line, seed + 0.5f);
            lines.generateVisualContent += Draw;
            Add(lines);
        }

        public T Put<T>(float x, float y, float w, float h, T cell) where T : VisualElement
        {
            cell.AddToClassList("cell");
            cell.AddToClassList("board__cell");
            cell.style.left = x;
            cell.style.top = y;
            cell.style.width = w;
            cell.style.height = h;
            _cells.Add(cell);
            // 이웃한 칸이 같은 선을 겹쳐 긋지 않게 오른쪽과 아래만 긋는다
            if (x + w < _w - 1) _thin.Add((new Vector2(x + w, y), new Vector2(x + w, y + h)));
            if (y + h < _h - 1) _thin.Add((new Vector2(x, y + h), new Vector2(x + w, y + h)));
            return cell;
        }

        /// <summary>묶음을 가르는 굵은 선.</summary>
        public void Bar(float x0, float y0, float x1, float y1) => _thick.Add((new Vector2(x0, y0), new Vector2(x1, y1)));

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.strokeColor = Line;
            void Rule(Vector2 a, Vector2 b, float wide)
            {
                p.lineWidth = wide;
                p.BeginPath();
                p.MoveTo(a + new Vector2(Pad, Pad));
                p.LineTo(b + new Vector2(Pad, Pad));
                p.Stroke();
            }
            foreach (var (a, b) in _thin) Rule(a, b, Thin);
            foreach (var (a, b) in _thick) Rule(a, b, Thick);
            Rule(new Vector2(-1.5f, 0), new Vector2(_w + 1.5f, 0), Thick);
            Rule(new Vector2(-1.5f, _h), new Vector2(_w + 1.5f, _h), Thick);
            Rule(Vector2.zero, new Vector2(0, _h), Thick);
            Rule(new Vector2(_w, 0), new Vector2(_w, _h), Thick);
        }
    }

    /// <summary>이름과 값 한 줄. 밑에 가는 줄을 긋고, 온 만큼 왼쪽부터 굵게 찬다.</summary>
    public sealed class Way : VisualElement
    {
        readonly VisualElement _fill;
        readonly Label _name, _by;

        public Way()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("way");
            Add(_name = Ui.Text("", "way__k"));
            Add(_by = Ui.Text("", "way__v"));
            Add(_fill = Ui.Box("way__fill"));
        }

        public void Set(string name, string by, float k)
        {
            _name.Set(name);
            _by.Set(by);
            _fill.style.width = Length.Percent(Mathf.Clamp01(k) * 100);
        }
    }

    /// <summary>세로로 내려 쓴 글. 한 글자씩 놓고, 띄어 쓴 자리는 조금만 비운다. 비문처럼 마침표를 쓰지 않고 쉼표 자리는 비워 둔다.</summary>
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
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch == '.') continue;
                bool gap = ch == ' ' || ch == ',';
                // 세 자리까지의 수는 한 칸에 나란히 적는다
                int n = 1;
                while (n < 3 && char.IsDigit(ch) && i + n < text.Length && char.IsDigit(text[i + n])) n++;
                var e = gap ? Ui.Box("down__gap") : Ui.Text(text.Substring(i, n));
                if (n == 3) e.style.scale = new Scale(Vector2.one * 0.72f);
                i += n - 1;
                if (_step > 0) e.style.height = gap ? _step * 0.34f : _step;
                Add(e);
            }
        }
    }

    /// <summary>
    /// 붓으로 내려 쓴 이름. 글자마다 획이 차지한 높이가 달라, 글줄이 아니라 먹이 닿은 자리를 재어 고르게 띄운다.
    /// 그래서 어느 이름이든 첫 획이 정한 높이에서 시작한다. 크기를 정하지 않으면 글자 수에 맞춰 늘 비슷한 높이를 차지한다.
    /// </summary>
    public sealed class BrushName : VisualElement
    {
        // 동해 독도 글꼴에서 잰 획의 위끝과 아래끝. 글줄에서 떨어진 거리를 글자 크기의 천분의 몇으로 적는다
        const string Letters = "고요업적설정천문도봄여름가을겨울제야늦맥놀이번째밤약속은지켜졌다0123456789탁본새해";
        static readonly short[] Top = { 493, 521, 573, 533, 581, 533, 578, 587, 496, 687, 458, 532, 436, 566, 478, 664, 459, 490, 501, 551, 681, 441, 523, 525, 597, 568, 688, 456, 451, 488, 583, 446, 420, 459, 432, 452, 461, 475, 461, 454, 454, 454, 567, 687, 495, 536 };
        static readonly short[] Low = { 128, 104, 177, 161, 171, 119, 112, 153, 104, 252, 103, 132, 64, 152, 83, 238, 116, 67, 130, 161, 254, 50, 122, 88, 247, 171, 271, 96, 61, 73, 257, 54, 3, 36, 11, 23, 238, 22, 19, 37, 23, 35, 181, 242, 118, 138 };
        const float Ascent = 0.706f, Gap = 0.055f, Blank = 0.17f;

        readonly float _size;
        string _text = "";

        /// <param name="seed">자국의 씨. 0보다 작으면 뜨지 않는다. 바깥에서 이미 통째로 뜨는 자리에 쓴다.</param>
        /// <param name="size">글자 크기. 0이면 글자 수에 맞춘다.</param>
        public BrushName(float seed, string text = "", float size = 0)
        {
            _size = size;
            pickingMode = PickingMode.Ignore;
            AddToClassList("brush");
            if (seed >= 0) this.Rubbed(Rub.Big, seed);
            Set(text);
        }

        public void Set(string text)
        {
            if (_text == text) return;
            _text = text;
            Clear();
            float size = _size > 0 ? _size : text.Length == 1 ? 168 : text.Length == 2 ? 112 : 84, y = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '.') continue;
                if (text[i] == ' ') { y += Blank * size; continue; }
                // 세 자리까지의 수는 나란히 적는다
                int n = 1, top = 0, low = 0;
                while (n < 3 && char.IsDigit(text[i]) && i + n < text.Length && char.IsDigit(text[i + n])) n++;
                float s = n == 3 ? size * 0.72f : size;
                for (int k = 0; k < n; k++)
                {
                    int at = Letters.IndexOf(text[i + k]);
                    top = Mathf.Max(top, at < 0 ? 530 : Top[at]);
                    low = Mathf.Max(low, at < 0 ? 130 : Low[at]);
                }
                if (childCount > 0) y += Gap * size;
                var e = Ui.Text(text.Substring(i, n), "brush__letter");
                e.style.fontSize = s;
                e.style.top = y - (Ascent - top * 0.001f) * s;
                Add(e);
                y += (top + low) * 0.001f * s;
                i += n - 1;
            }
            style.width = size * (text.Length == 1 ? 0.74f : 0.88f);
            style.height = y;
        }
    }

    /// <summary>위에 글쇠, 아래에 이름을 적은 누름 칸. 놀이 화면의 도구와 창의 닫기가 모두 이 칸이다.</summary>
    public static class KeyCell
    {
        public const float Wide = 58, KeyHigh = 26, NameHigh = 70;

        /// <param name="high">이름 칸의 높이. 네 글자를 내려 적으려면 늘린다.</param>
        public static Jeonggan Table(float seed, int n, float high = NameHigh) => new Jeonggan(seed, Jeonggan.Even(n, Wide), new[] { KeyHigh, high }, false, true);

        /// <param name="seal">지금 누를 수 있다는 표시. 숨긴 채로 놓는다.</param>
        public static VisualElement Put(Jeonggan table, string key, string word, out Seal seal)
        {
            seal = new Seal("key-cell__seal", table.childCount);
            seal.Show(false);
            bool two = word.Length < 3;
            return table.Put(Ui.Box("key-cell", key == "" ? null : Ui.Text(key, "key-cell__k"), seal), Ui.Box("tool", new Down(two ? "tool__name" : "tool__name tool__name--long", two ? 28 : 19, word)));
        }
    }

    /// <summary>값 한 칸. 살 수 있으면 붉은 동그라미를 찍고, 모자라면 모인 만큼 아래 줄이 차오른다.</summary>
    public sealed class PriceCell : VisualElement
    {
        readonly VisualElement _seal, _fill;
        readonly Label _when, _n, _unit;

        public PriceCell(int seed)
        {
            AddToClassList("price");
            pickingMode = PickingMode.Ignore;
            Add(Ui.Box("price__top", _seal = new Seal(null, seed), _when = Ui.Text("", "price__when")));
            Add(_n = Ui.Text("", "price__n"));
            Add(_unit = Ui.Text("", "price__unit"));
            Add(_fill = Ui.Box("price__fill"));
        }

        /// <param name="count">한 번에 사는 수. 하나면 적지 않는다.</param>
        public void Set(double cost, double have, double rate, int count = 1)
        {
            bool can = have >= cost;
            EnableInClassList("price--can", can);
            _seal.Show(can);
            _when.Set(can ? count > 1 ? "+" + count : "" : rate > 0 ? Num.Wait((cost - have) / rate) : "");
            var (n, unit) = Cut(Num.Format(cost));
            _n.Set(n);
            _n.EnableInClassList("price__n--long", n.Length > 5);
            _unit.Set(unit);
            _unit.EnableInClassList("price__unit--long", unit.Length > 3);
            _unit.Show(unit != "");
            _fill.style.width = Length.Percent(can ? 0 : (float)(100 * have / Math.Max(1, cost)));
        }

        /// <summary>값 대신 말을 적는다.</summary>
        public void Say(string word)
        {
            RemoveFromClassList("price--can");
            _seal.Show(false);
            _when.Set("");
            _n.Set(word);
            _n.RemoveFromClassList("price__n--long");
            _unit.Show(false);
            _fill.style.width = 0;
        }

        /// <summary>큰 수를 숫자와 단위로 가른다. 단위는 아랫줄에 적는다.</summary>
        static (string, string) Cut(string s)
        {
            for (int i = 0; i < s.Length; i++)
                if (s[i] >= '가' || s[i] == '×' || s[i] == 'e') return (s.Substring(0, i), s.Substring(i));
            return (s, "");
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

        /// <summary>책에 붉은 먹으로 두르듯 무엇 하나를 크게 에워싼다.</summary>
        public static void Loop(Painter2D p, Vector2 c, float r, float thick, int seed)
        {
            p.fillColor = Palette.Seal;
            p.BeginPath();
            Ring(p, c, r, 0.035f, seed * 1.7f);
            Ring(p, c + new Vector2(0.02f, -0.015f) * r, r - thick, 0.045f, seed * 2.3f + 2);
            p.Fill(FillRule.OddEven);
        }

        static void Ring(Painter2D p, Vector2 c, float r, float sway, float turn)
        {
            int N = r > 20 ? 40 : 18;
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

    /// <summary>
    /// 범종에서 당목이 닿는 자리에 새긴 연꽃(당좌). 구슬을 두른 둥근 테 안에 꽃잎 여덟 장이 핀다.
    /// 여운꽃이 필 밤에는 꽃잎이 희게 차고, 아니면 새긴 윤곽만 남는다.
    /// </summary>
    public sealed class Seat : VisualElement
    {
        const int Petals = 8, Beads = 32;
        bool _full = true;

        public Seat()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("seat");
            generateVisualContent += Draw;
        }

        public bool Full
        {
            set { if (_full != value) { _full = value; MarkDirtyRepaint(); } }
        }

        void Draw(MeshGenerationContext ctx)
        {
            float R = Mathf.Min(contentRect.width, contentRect.height) * 0.5f - 2;
            if (R < 20) return;
            var p = ctx.painter2D;
            var c = contentRect.center;
            Color on = _full ? Palette.Mark : Palette.MarkFaint;
            p.lineJoin = LineJoin.Round;
            void Ring(float r, float w) { p.lineWidth = w; p.strokeColor = on; p.BeginPath(); p.Arc(c, r, 0, 360); p.Stroke(); }
            void Disc(Vector2 at, float r, Color col) { p.fillColor = col; p.BeginPath(); p.Arc(at, r, 0, 360); p.Fill(); }
            void Leaf(float a, float root, float tip, float half, bool fill, Color col, float w)
            {
                Vector2 At(float x, float y) => c + Rosette.Turn(new Vector2(x, -y), a);
                float len = tip - root;
                p.BeginPath();
                p.MoveTo(At(0, root));
                p.BezierCurveTo(At(-half * 0.9f, root + len * 0.12f), At(-half * 1.35f, root + len * 0.74f), At(0, tip));
                p.BezierCurveTo(At(half * 1.35f, root + len * 0.74f), At(half * 0.9f, root + len * 0.12f), At(0, root));
                p.ClosePath();
                if (fill) { p.fillColor = col; p.Fill(); return; }
                p.strokeColor = col;
                p.lineWidth = w;
                p.Stroke();
            }
            Ring(R, 3.2f);
            Ring(R * 0.84f, 1.4f);
            for (int i = 0; i < Beads; i++) Disc(c + Rosette.Turn(new Vector2(0, -R * 0.92f), i * Mathf.PI * 2 / Beads), R * 0.034f, on);
            for (int i = 0; i < Petals; i++)
            {
                float a = i * Mathf.PI * 2 / Petals, b = a + Mathf.PI / Petals;
                // 뒤에서 받치는 꽃잎은 끝만 보인다
                Leaf(b, R * 0.52f, R * 0.79f, R * 0.13f, true, on, 0);
                Leaf(a, R * 0.27f, R * 0.80f, R * 0.255f, true, Palette.Ground, 0);
                Leaf(a, R * 0.30f, R * 0.77f, R * 0.225f, _full, on, 2);
                // 꽃잎마다 도드라진 잎살 두 갈래
                for (int k = -1; k <= 1; k += 2) Leaf(a + k * 0.115f, R * 0.40f, R * 0.66f, R * 0.052f, true, _full ? Palette.Ground : on, 0);
            }
            Disc(c, R * 0.285f, Palette.Ground);
            Ring(R * 0.245f, 3.2f);
            Disc(c, R * 0.042f, on);
            for (int i = 0; i < 8; i++) Disc(c + Rosette.Turn(new Vector2(0, -R * 0.145f), i * Mathf.PI / 4), R * 0.036f, on);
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

        internal static Vector2 Turn(Vector2 v, float a) => new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));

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
