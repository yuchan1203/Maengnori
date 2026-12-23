using UnityEngine;
using UnityEngine.UIElements;

namespace Maengnori.UI
{
    /// <summary>
    /// 돌이 깨질 때 펴지는 두루마리. 쪽빛 종이에 금으로 긋는 감지금니다.
    /// 막마다 그림 한 폭이 있고, 돌 하나가 깨질 때마다 한 겹씩 그어져 마지막 돌에서 다 이루어진다.
    /// </summary>
    public sealed class Scroll : VisualElement
    {
        const float W = 360, H = 150, OpenSeconds = 0.85f, DrawSeconds = 3.0f, Tall = 0.457f;
        static readonly Color Indigo = Palette.Hex(0x101A38), Silk = Palette.Hex(0x17322F), Wood = Palette.Hex(0x4A2D1C);

        readonly VisualElement _grain;
        int _act, _layer;
        float _open, _t;
        bool _want;

        public Scroll()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("scroll");
            generateVisualContent += Draw;
            // 종이와 비단의 결은 그림 위에 얹는다
            Add(_grain = Ui.Box("scroll__grain"));
            _grain.pickingMode = PickingMode.Ignore;
            this.Show(false);
        }

        public bool Shown => _want;
        /// <summary>아직 다 말리지 않았다.</summary>
        public bool Open_ => _want || _open > 0;

        public void Open(int act, int layer)
        {
            _act = act;
            _layer = layer;
            _want = true;
            _t = 0;
            this.Show(true);
        }

        public void Close() => _want = false;

        public void Tick(float dt)
        {
            if (!_want && _open <= 0) return;
            _open = Mathf.MoveTowards(_open, _want ? 1 : 0, dt / (_want ? OpenSeconds : 0.5f));
            if (_open >= 1) _t += dt;
            if (_open <= 0) this.Show(false);
            float w = contentRect.width;
            if (w > 1)
            {
                style.height = w * Tall;
                _grain.style.left = _grain.style.right = w * 0.5f * (1 - E(_open));
            }
            MarkDirtyRepaint();
        }

        static float E(float k) => k * k * (3 - 2 * k);

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height;
            if (!(w >= 40) || _open <= 0) return;
            float half = w * 0.5f * E(_open), cx = w * 0.5f;
            var p = new Pen(ctx, Vector2.zero, 1);
            float band = h * 0.085f, in_ = Mathf.Max(0, half - 30);
            p.Area(Silk, cx - half, 0, cx + half, 0, cx + half, h, cx - half, h);
            Weave(p, cx, half, band * 0.5f, band * 0.62f);
            Weave(p, cx, half, h - band * 0.5f, band * 0.62f);
            p.Area(Indigo, cx - in_, band, cx + in_, band, cx + in_, h - band, cx - in_, h - band);
            p.Glow(Ink.A(Palette.Hex(0x33508F), 0.50f), cx, h * 0.46f, in_ * 1.05f, h * 0.60f);
            Flecks(p, cx, in_, w, band, h);
            p.Poly(Ink.A(Palette.Gold, 0.70f), 1.8f, cx - in_, band, cx + in_, band, cx + in_, h - band, cx - in_, h - band, cx - in_, band);
            if (in_ > 10) p.Poly(Ink.A(Palette.Gold, 0.30f), 0.9f, cx - in_ + 7, band + 7, cx + in_ - 7, band + 7, cx + in_ - 7, h - band - 7, cx - in_ + 7, h - band - 7, cx - in_ + 7, band + 7);
            for (int s = -1; s <= 1; s += 2)
            {
                // 축. 나무 막대 끝에 놋쇠 마구리를 씌운다
                float x = cx + s * half;
                p.Line(new Color(0, 0, 0, 0.35f), 20, x - s * 5, 0, x - s * 5, h);
                p.Line(Wood, 17, x, -10, x, h + 10);
                p.Line(Ink.A(Palette.Gold, 0.22f), 3, x - 4, -8, x - 4, h + 8);
                p.Line(new Color(0, 0, 0, 0.30f), 4, x + 5, -8, x + 5, h + 8);
                p.Line(Palette.GoldDeep, 12, x, -17, x, -13);
                p.Line(Palette.GoldDeep, 12, x, h + 13, x, h + 17);
                p.Line(Ink.A(Palette.Paper, 0.5f), 2, x - 3, -18, x - 3, -13);
                p.Line(Ink.A(Palette.Paper, 0.5f), 2, x - 3, h + 13, x - 3, h + 18);
            }
            float k = Mathf.Min((w - 84) / W, (h - band * 2 - 18) / H), show = Mathf.Clamp01((_open - 0.75f) * 4);
            if (show <= 0) return;
            var q = p.At(cx - W * k * 0.5f, (h - H * k) * 0.5f, k, show);
            // 앞서 그어진 겹은 한 걸음 물러나 있다
            for (int i = 0; i < _layer; i++) Paintings.Draw(new Gilt(q, 1, 0.46f), _act, i, 9 + _t);
            Paintings.Draw(new Gilt(q, _t / DrawSeconds, 1), _act, _layer, _t);
        }

        /// <summary>표구한 비단의 마름꽃 무늬.</summary>
        static void Weave(in Pen p, float cx, float half, float y, float tall)
        {
            float gap = tall * 1.5f, r = tall * 0.5f;
            int n = Mathf.FloorToInt((half - 12) / gap);
            var d = p.P;
            d.BeginPath();
            for (int i = -n; i <= n; i++)
            {
                float x = cx + i * gap;
                d.MoveTo(new Vector2(x - gap * 0.5f, y));
                d.LineTo(new Vector2(x, y - r));
                d.LineTo(new Vector2(x + gap * 0.5f, y));
                d.LineTo(new Vector2(x, y + r));
                d.ClosePath();
            }
            d.lineWidth = 1;
            d.strokeColor = Ink.A(Palette.Gold, 0.30f);
            d.Stroke();
            d.BeginPath();
            for (int i = -n; i <= n; i++)
            {
                float x = cx + i * gap, k = r * 0.42f;
                d.MoveTo(new Vector2(x - k * 1.4f, y));
                d.LineTo(new Vector2(x, y - k));
                d.LineTo(new Vector2(x + k * 1.4f, y));
                d.LineTo(new Vector2(x, y + k));
                d.ClosePath();
            }
            d.fillColor = Ink.A(Palette.Gold, 0.34f);
            d.Fill();
        }

        /// <summary>종이에 뿌린 금가루.</summary>
        static void Flecks(in Pen p, float cx, float reach, float w, float band, float h)
        {
            var rng = new Core.Rng(29);
            var d = p.P;
            for (int k = 0; k < 3; k++)
            {
                d.BeginPath();
                for (int i = 0; i < 46; i++)
                {
                    float x = cx + rng.Range(-0.5f, 0.5f) * (w - 80), y = rng.Range(band + 12, h - band - 12), r = rng.Range(0.7f, 1.3f + k), t = rng.Range(0f, 3.1f);
                    if (Mathf.Abs(x - cx) > reach - 12) continue;
                    Vector2 a = new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * r, b = new Vector2(-a.y, a.x) * 0.7f;
                    d.MoveTo(new Vector2(x, y) + a);
                    d.LineTo(new Vector2(x, y) + b);
                    d.LineTo(new Vector2(x, y) - a);
                    d.LineTo(new Vector2(x, y) - b);
                    d.ClosePath();
                }
                d.fillColor = Ink.A(Palette.Gold, 0.34f - k * 0.10f);
                d.Fill();
            }
        }
    }

    /// <summary>그어지는 중인 획. 획마다 그림 전체의 때 가운데 제 몫이 있다. 사람과 종은 금으로, 물과 눈과 바람은 은으로 긋는다.</summary>
    public readonly struct Gilt
    {
        static readonly Color SilverInk = Palette.Hex(0xB9C9E6);

        public readonly Pen P;
        readonly float _k, _a;
        readonly bool _silver;

        public Gilt(in Pen p, float k, float alpha, bool silver = false)
        {
            P = p;
            _k = k;
            _a = alpha;
            _silver = silver;
        }

        public Gilt Silver => new Gilt(P, _k, _a, true);

        public float U(float from, float to)
        {
            float u = Mathf.Clamp01((_k - from) / (to - from));
            return u * u * (3 - 2 * u);
        }

        public Color Metal(float a = 1) => Ink.A(_silver ? SilverInk : Palette.Gold, a * _a);

        public void Line(float from, float to, float w, params float[] q) => P.Brush(Metal(), w, U(from, to), q);
        public void Thin(float from, float to, float w, params float[] q) => P.Brush(Metal(0.7f), w, U(from, to), q);

        /// <summary>획 안쪽에 엷게 먹이는 빛.</summary>
        public void Wash(float from, float to, float a, params float[] q)
        {
            float u = U(from, to);
            if (u > 0) P.Blob(Metal(a * u), q);
        }

        public void Glow(float from, float to, float a, float x, float y, float rx, float ry)
        {
            float u = U(from, to);
            if (u > 0) P.Glow(Metal(a * u), x, y, rx, ry);
        }

        public void Dot(float from, float to, float x, float y, float r, float a = 1)
        {
            float u = U(from, to);
            if (u > 0) P.Dot(Metal(a * u), x, y, r * u);
        }

        public void Ring(float from, float to, float w, float x, float y, float rx, float ry, float a = 1, float start = -90, float sweep = 359.9f)
        {
            P.BrushArc(Metal(a), w, U(from, to), x, y, rx, ry, start, sweep);
        }
    }

    /// <summary>다섯 폭, 스무 겹. 가로 360, 세로 150칸에 긋는다.</summary>
    public static class Paintings
    {
        public static void Draw(in Gilt g, int act, int layer, float t)
        {
            var m = g.Silver;
            switch (act * 4 + layer)
            {
                // ─── 늦여름: 해마다 울리던 종 ───
                case 0: // 종이 울린다
                    Hall(g, 180, 0, 0.35f);
                    Bell(g, 180, 38, 3.5f, 0.15f, 0.55f);
                    for (int i = 0; i < 3; i++)
                    {
                        float r = 46 + i * 15, a = 0.9f - i * 0.25f;
                        g.Ring(0.55f + i * 0.1f, 0.85f + i * 0.07f, 1.5f, 180, 72, r, r * 0.8f, a, -38, 76);
                        g.Ring(0.55f + i * 0.1f, 0.85f + i * 0.07f, 1.5f, 180, 72, r, r * 0.8f, a, 142, 76);
                    }
                    break;
                case 1: // 새해가 뜬다
                    m.Line(0, 0.35f, 1.8f, 238, 122, 262, 100, 280, 112, 300, 88, 322, 110, 336, 101, 354, 118);
                    m.Wash(0.1f, 0.5f, 0.10f, 238, 124, 262, 100, 280, 112, 300, 88, 322, 110, 336, 101, 354, 120, 300, 128, 238, 124);
                    g.Glow(0.3f, 0.7f, 0.5f, 312, 74, 62, 46);
                    g.Ring(0.3f, 0.6f, 2, 312, 74, 17, 17);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = (-172 + i * 20.5f) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        g.Thin(0.55f + i * 0.03f, 0.75f + i * 0.03f, 1.4f, 312 + c * 24, 74 + s * 24, 312 + c * 36, 74 + s * 36);
                    }
                    break;
                case 2: // 손으로 듣는 종지기
                    Keeper(g, 112, 128, 1.25f, 0, 0.7f, true);
                    g.Glow(0.6f, 0.9f, 0.8f, 152, 88, 16, 16);
                    for (int i = 0; i < 3; i++) g.Ring(0.7f + i * 0.08f, 0.88f + i * 0.06f, 1.1f, 152, 88, 6 + i * 5, 6 + i * 5, 0.9f - i * 0.25f);
                    break;
                case 3: // 긴 겨울
                    g.Line(0, 0.4f, 2.2f, 0, 40, 24, 46, 46, 36, 70, 42);
                    g.Thin(0.25f, 0.5f, 1.5f, 24, 46, 36, 60, 52, 64);
                    g.Thin(0.3f, 0.5f, 1.4f, 46, 36, 56, 22, 70, 18);
                    Snow(m, 0.35f, t, 7, 0, 360);
                    break;

                // ─── 가을: 이름을 부르던 밤 ───
                case 4: // 홀로 오르는 계단
                    for (int i = 0; i < 9; i++)
                    {
                        float x = 14 + i * 23, y = 142 - i * 9.4f;
                        g.Line(i * 0.05f, 0.18f + i * 0.05f, 1.8f, x, y, x + 23, y);
                        g.Thin(0.04f + i * 0.05f, 0.18f + i * 0.05f, 1.3f, x + 23, y, x + 23, y - 9.4f);
                    }
                    Keeper(g, 72, 118, 0.8f, 0.45f, 0.8f, false);
                    g.Glow(0.75f, 1, 0.9f, 92, 98, 17, 17);
                    g.Dot(0.75f, 0.95f, 92, 98, 3);
                    m.Glow(0.5f, 0.9f, 0.35f, 60, 32, 30, 30);
                    m.Ring(0.5f, 0.9f, 1.3f, 60, 32, 14, 14, 0.8f);
                    break;
                case 5: // 치고 이름을 부른다
                    Hall(g, 282, 0, 0.35f);
                    Bell(g, 282, 40, 2.8f, 0.2f, 0.5f);
                    g.Line(0.45f, 0.6f, 5, 222, 76, 256, 74);
                    g.Thin(0.4f, 0.55f, 1.2f, 230, 34, 228, 74);
                    g.Thin(0.4f, 0.55f, 1.2f, 250, 34, 250, 73);
                    for (int i = 0; i < 4; i++) g.Ring(0.6f + i * 0.07f, 0.85f + i * 0.05f, 1.4f, 282, 66, 34 + i * 13, 27 + i * 10, 0.9f - i * 0.2f, 118, 124);
                    break;
                case 6: // 떠난 이 서른셋
                    for (int i = 0; i < 33; i++)
                    {
                        float a = i * 2.39996f, r = Mathf.Sqrt((i + 0.6f) / 33f);
                        float x = 156 + Mathf.Cos(a) * r * 118, y = 50 + Mathf.Sin(a) * r * 38 + 1.4f * Mathf.Sin(t * 1.3f + i);
                        g.Glow(i * 0.024f, 0.14f + i * 0.024f, 0.65f, x, y, 8, 8);
                        g.Dot(i * 0.024f, 0.12f + i * 0.024f, x, y, 1.9f);
                    }
                    break;
                case 7: // 한 번에 한 사람씩
                {
                    float x = 156, y = 34 + 2 * Mathf.Sin(t * 1.2f);
                    m.Thin(0, 0.6f, 1.2f, 250, 72, 214, 84, 186, 70, 166, 52, x, y + 12);
                    g.Glow(0.45f, 0.9f, 1, x, y, 40, 34);
                    g.Line(0.5f, 0.85f, 2, x - 9, y - 10, x - 11, y + 2, x - 7, y + 12, x + 7, y + 12, x + 11, y + 2, x + 9, y - 10, x - 9, y - 10);
                    g.Dot(0.8f, 1, x, y + 2, 3.4f);
                    g.Ring(0.7f, 1, 1.2f, x, y, 26, 26, 0.7f);
                    break;
                }

                // ─── 겨울: 마지막 밤 ───
                case 8: // 눈 내리는 밤
                    Hall(g, 262, 0, 0.35f);
                    Bell(g, 262, 40, 2.9f, 0.2f, 0.5f);
                    m.Line(0.3f, 0.6f, 1.8f, 120, 137, 170, 133, 226, 139, 290, 136, 356, 139);
                    Snow(m, 0.3f, t, 11, 0, 360);
                    break;
                case 9: // 언 손
                    Keeper(g, 190, 131, 1.2f, 0, 0.55f, true);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = (i * 60 + 15) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        m.Line(0.55f + i * 0.03f, 0.78f + i * 0.03f, 1.6f, 230, 92, 230 + c * 15, 92 + s * 15);
                        m.Line(0.7f + i * 0.03f, 0.85f + i * 0.02f, 1.1f, 230 + c * 9 - s * 4, 92 + s * 9 + c * 4, 230 + c * 11, 92 + s * 11, 230 + c * 9 + s * 4, 92 + s * 9 - c * 4);
                    }
                    break;
                case 10: // 호수를 건너는 소리
                    m.Line(0, 0.3f, 1.4f, 2, 66, 22, 54, 44, 64, 66, 48, 92, 66);
                    m.Wash(0.1f, 0.4f, 0.10f, 2, 68, 22, 54, 44, 64, 66, 48, 92, 68, 46, 71, 2, 68);
                    m.Thin(0.1f, 0.4f, 1.2f, 2, 71, 60, 72, 140, 71);
                    for (int i = 0; i < 6; i++) g.Ring(0.25f + i * 0.09f, 0.55f + i * 0.09f, 2.1f - i * 0.22f, 206, 106, 30 + i * 31, 8 + i * 6.6f, 1 - i * 0.11f, 112, 136);
                    break;
                case 11: // 제 이름
                    g.Glow(0, 0.6f, 0.75f, 190, 94, 58, 54);
                    g.Ring(0, 0.6f, 2, 190, 90, 46, 46);
                    g.Ring(0.35f, 0.9f, 1, 190, 90, 52, 52, 0.6f);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 30 * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        g.Thin(0.6f + i * 0.02f, 0.78f + i * 0.02f, 1.3f, 190 + c * 56, 90 + s * 56, 190 + c * 60, 90 + s * 60);
                    }
                    break;

                // ─── 봄: 울지 못한 종 ───
                case 12: // 밤이 붙들린다
                    Bell(g, 216, 26, 3.0f, 0, 0.35f);
                    for (int i = 0; i < 5; i++)
                    {
                        float y = 34 + i * 13, d = i % 2 == 0 ? 1 : -1;
                        m.Line(0.25f + i * 0.1f, 0.6f + i * 0.09f, 1.9f, 216 - d * 124, y + 10, 216 - d * 74, y - 7, 216 - d * 36, y + 4, 216, y + 9, 216 + d * 36, y + 1, 216 + d * 48, y - 12, 216 + d * 36, y - 17, 216 + d * 30, y - 9);
                    }
                    break;
                case 13: // 오지 않는 해
                    m.Line(0, 0.4f, 1.8f, 4, 112, 96, 110, 180, 112, 264, 110, 356, 112);
                    for (int i = 0; i < 14; i++) g.Ring(0.35f + i * 0.03f, 0.5f + i * 0.03f, 2.2f, 296, 131, 15, 15, 0.8f, i * 360f / 14, 15);
                    m.Thin(0.7f, 1, 1.1f, 262, 119, 280, 117, 312, 117, 330, 119);
                    break;
                case 14: // 가라앉는 누각
                    Hall(g, 84, 0, 0.55f, 14, 26);
                    for (int i = 0; i < 4; i++) m.Line(0.5f + i * 0.08f, 0.8f + i * 0.06f, 1.5f, 34 + i * 7, 114 + i * 9, 66, 111 + i * 9, 98, 115 + i * 9, 130, 111 + i * 9, 158 - i * 7, 114 + i * 9);
                    break;
                case 15: // 멀어지는 소리
                    for (int i = 0; i < 6; i++) g.Ring(i * 0.1f, 0.35f + i * 0.1f, 2.2f - i * 0.24f, 212, 52, 34 + i * 18, 28 + i * 6.6f, 0.95f - i * 0.12f, -46, 84);
                    g.Glow(0.75f, 1, 1, 344, 34, 14, 14);
                    g.Dot(0.75f, 1, 344, 34, 2.6f);
                    break;

                // ─── 여름: 돌아온 소리 ───
                case 16: // 떠도는 소리
                    g.Line(0, 0.9f, 1.9f, 350, 30, 316, 20, 292, 40, 314, 56, 330, 38, 292, 24, 244, 44, 206, 26, 168, 40, 128, 22, 92, 44, 116, 62, 134, 42, 100, 30, 58, 54);
                    g.Glow(0.85f, 1, 1, 58, 54, 15, 15);
                    g.Dot(0.85f, 1, 58, 54, 3.2f);
                    break;
                case 17: // 흔들리는 꽃 한 송이
                {
                    float sway = 5 * Mathf.Sin(t * 1.5f);
                    Lotus(g, 292, 120, 1.15f, 0, 0.7f, sway);
                    m.Line(0.6f, 0.85f, 1.4f, 254, 76, 246, 88, 252, 100);
                    m.Line(0.65f, 0.9f, 1.4f, 330, 76, 338, 88, 332, 100);
                    break;
                }
                case 18: // 물을 두드린다
                    g.Thin(0, 0.25f, 1.3f, 58, 54, 70, 74, 80, 100, 86, 120);
                    g.Glow(0.2f, 0.45f, 0.9f, 88, 124, 46, 20);
                    for (int i = 0; i < 4; i++) m.Ring(0.25f + i * 0.13f, 0.55f + i * 0.13f, 2.2f - i * 0.3f, 88, 126, 14 + i * 17, 4.4f + i * 5.2f, 1 - i * 0.18f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (-150 + i * 30) * Mathf.Deg2Rad;
                        g.Thin(0.3f + i * 0.04f, 0.5f + i * 0.04f, 1.6f, 88 + Mathf.Cos(a) * 9, 118 + Mathf.Sin(a) * 9, 88 + Mathf.Cos(a) * 20, 118 + Mathf.Sin(a) * 22);
                    }
                    break;
                default: // 물 위로 오르는 종
                    g.Glow(0, 0.6f, 0.9f, 166, 74, 88, 74);
                    Bell(g, 166, 34, 3.4f, 0.05f, 0.5f);
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * 22.5f * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        g.Thin(0.45f + i * 0.02f, 0.65f + i * 0.02f, 1.5f, 166 + c * 46, 66 + s * 46, 166 + c * (i % 2 == 0 ? 66 : 57), 66 + s * (i % 2 == 0 ? 66 : 57));
                    }
                    break;
            }
        }

        // ─── 되풀이해 나오는 것 ───────────────────────────────────────

        static void Bell(in Gilt g, float x, float y, float s, float from, float to)
        {
            float d = to - from;
            g.Wash(from + d * 0.3f, from + d * 0.9f, 0.16f, x - 6.4f * s, y + 13.8f * s, x - 5.2f * s, y + 9.6f * s, x - 4.8f * s, y + 4.4f * s, x, y + 1.4f * s, x + 4.8f * s, y + 4.4f * s, x + 5.2f * s, y + 9.6f * s, x + 6.4f * s, y + 13.8f * s, x, y + 14.8f * s, x - 6.4f * s, y + 13.8f * s);
            g.Line(from, from + d * 0.5f, 2, x - 6.6f * s, y + 14 * s, x - 5.2f * s, y + 9.6f * s, x - 4.8f * s, y + 4.4f * s, x, y + 1.4f * s, x + 4.8f * s, y + 4.4f * s, x + 5.2f * s, y + 9.6f * s, x + 6.6f * s, y + 14 * s);
            g.Line(from + d * 0.4f, from + d * 0.7f, 2, x - 6.6f * s, y + 14 * s, x, y + 14.8f * s, x + 6.6f * s, y + 14 * s);
            g.Thin(from + d * 0.5f, from + d * 0.8f, 1.3f, x - 5.3f * s, y + 10.6f * s, x, y + 11.2f * s, x + 5.3f * s, y + 10.6f * s);
            g.Thin(from + d * 0.55f, from + d * 0.85f, 1.2f, x - 4.4f * s, y + 4.6f * s, x, y + 5.2f * s, x + 4.4f * s, y + 4.6f * s);
            g.Ring(from + d * 0.6f, to, 1.8f, x, y, 1.6f * s, 1.6f * s);
            g.Ring(from + d * 0.75f, to, 1.2f, x, y + 8 * s, 1.5f * s, 1.5f * s);
        }

        /// <summary>종각. 물에 잠기는 그림에서는 기울고 다리가 짧다.</summary>
        static void Hall(in Gilt g, float x, float from, float to, float turn = 0, float down = 0)
        {
            var q = new Gilt(g.P.At(x, 132 + down, 1, 1, turn), 1, 1);
            float d = to - from;
            float A(float k) => from + d * k;
            Roof(g, q, A(0), A(0.55f), A(0.3f), A(0.8f), A(0.5f), A(1), down > 0);
        }

        /// <summary>용마루가 살짝 처지고 처마 끝이 들린 팔작지붕.</summary>
        static void Roof(in Gilt g, in Gilt at, float a0, float a1, float b0, float b1, float c0, float c1, bool sunk)
        {
            var p = at.P;
            float wash = g.U(b0, b1);
            if (wash > 0) p.Area(g.Metal(0.13f * wash), -23, -122, 0, -120, 23, -122, 36, -111, 52, -102, 69, -99, 40, -93, 0, -91, -40, -93, -69, -99, -52, -102, -36, -111);
            p.Brush(g.Metal(), 2.4f, g.U(a0, a1), -69, -99, -52, -102, -36, -111, -23, -122, 0, -120, 23, -122, 36, -111, 52, -102, 69, -99);
            p.Brush(g.Metal(0.9f), 2, g.U(b0, b1), -69, -99, -40, -93, 0, -91, 40, -93, 69, -99);
            for (int i = -5; i <= 5; i++)
            {
                float e = i * 11.4f / 68;
                p.Brush(g.Metal(0.42f), 1, g.U(b0 + (b1 - b0) * 0.3f, b1), i * 3.9f, -118.5f, i * 7.2f, -106 + Mathf.Abs(i) * 0.4f, i * 11.4f, -92.5f - 7 * e * e);
            }
            float foot = sunk ? -38 : 0;
            for (int s = -1; s <= 1; s += 2)
            {
                p.Brush(g.Metal(0.8f), 1.7f, g.U(c0, c1), s * 49, -92, s * 49, foot);
                p.Brush(g.Metal(0.45f), 1.1f, g.U(c0, c1), s * 45, -92, s * 45, foot);
            }
            p.Brush(g.Metal(0.6f), 1.3f, g.U(c0, c1), -49, -84, 0, -83.4f, 49, -84);
            if (sunk) return;
            p.Brush(g.Metal(0.8f), 1.8f, g.U(c0, c1), -60, 0, 60, 0);
            p.Brush(g.Metal(0.5f), 1.4f, g.U(c0, c1), -67, 5, 67, 5);
        }

        static void Keeper(in Gilt g, float x, float y, float s, float from, float to, bool reach)
        {
            float d = to - from;
            g.Wash(from + d * 0.4f, from + d * 0.9f, 0.17f, x - 3.6f * s, y - 30 * s, x - 9 * s, y - 20 * s, x - 12 * s, y - 8 * s, x - 13.5f * s, y, x, y + 1.4f * s, x + 11.5f * s, y, x + 10 * s, y - 8 * s, x + 8 * s, y - 20 * s, x + 3.6f * s, y - 30 * s, x - 3.6f * s, y - 30 * s);
            g.Ring(from, from + d * 0.35f, 1.8f, x, y - 37 * s, 5 * s, 5.8f * s);
            g.Line(from + d * 0.2f, from + d * 0.75f, 2, x - 3.6f * s, y - 30 * s, x - 9 * s, y - 20 * s, x - 12 * s, y - 8 * s, x - 13.5f * s, y);
            g.Line(from + d * 0.3f, from + d * 0.8f, 2, x + 3.6f * s, y - 30 * s, x + 8 * s, y - 20 * s, x + 10 * s, y - 8 * s, x + 11.5f * s, y);
            g.Line(from + d * 0.6f, from + d * 0.9f, 1.8f, x - 13.5f * s, y, x, y + 1.4f * s, x + 11.5f * s, y);
            g.Thin(from + d * 0.6f, to, 1.3f, x - 3 * s, y - 29 * s, x + 1 * s, y - 18 * s, x - 1 * s, y - 2 * s);
            // 삿갓
            g.Line(from + d * 0.45f, from + d * 0.8f, 1.8f, x - 11 * s, y - 40 * s, x, y - 48 * s, x + 11 * s, y - 40 * s, x, y - 41.6f * s, x - 11 * s, y - 40 * s);
            if (reach) g.Line(from + d * 0.65f, to, 2, x + 4 * s, y - 28 * s, x + 16 * s, y - 25 * s, x + 31 * s, y - 32 * s);
            else g.Line(from + d * 0.65f, to, 2, x + 4 * s, y - 27 * s, x + 14 * s, y - 20 * s, x + 24 * s, y - 28 * s);
        }

        static readonly float[] PetalAt = { -58, 58, -32, 32, 0 };

        static void Lotus(in Gilt g, float x, float y, float s, float from, float to, float sway)
        {
            float d = to - from;
            for (int i = 0; i < 5; i++)
            {
                float a = (PetalAt[i] + sway) * Mathf.Deg2Rad, c = Mathf.Cos(a), n = Mathf.Sin(a), l = (i == 4 ? 46 : i > 1 ? 43 : 36) * s, w = 9 * s;
                float A = from + d * i * 0.13f;
                g.Line(A, A + d * 0.4f, 1.9f, x, y, x + n * l * 0.45f - c * w, y - c * l * 0.45f - n * w, x + n * l, y - c * l, x + n * l * 0.45f + c * w, y - c * l * 0.45f + n * w, x, y);
            }
            g.Thin(from + d * 0.7f, to, 1.5f, x - 46 * s, y + 4, x - 18 * s, y + 8, x + 18 * s, y + 8, x + 46 * s, y + 4);
        }

        static void Snow(in Gilt g, float from, float t, int seed, float x0, float x1)
        {
            var rng = new Core.Rng((uint)seed);
            for (int i = 0; i < 46; i++)
            {
                float x = rng.Range(x0, x1), y = rng.Range(0f, 150f), r = rng.Range(0.8f, 1.9f), v = rng.Range(5f, 10f), at = rng.Range(0f, 0.4f);
                float fall = Mathf.Repeat(y + t * v, 150);
                g.Dot(from + at, from + at + 0.2f, x + 3 * Mathf.Sin(t * 0.8f + i), fall, r, 0.8f * Mathf.Clamp01(fall / 12) * Mathf.Clamp01((150 - fall) / 12));
            }
        }
    }
}
