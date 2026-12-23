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
        const float W = 360, H = 150, OpenSeconds = 0.85f, DrawSeconds = 3.0f;
        static readonly Color Indigo = Palette.Hex(0x111A33), Mount = Palette.Hex(0x0A1020), Wood = Palette.Hex(0x3A2418);

        int _act, _layer;
        float _open, _t;
        bool _want;

        public Scroll()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("scroll");
            generateVisualContent += Draw;
            this.Show(false);
        }

        public bool Shown => _want;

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
            MarkDirtyRepaint();
        }

        static float E(float k) => k * k * (3 - 2 * k);

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height;
            if (w < 40 || _open <= 0) return;
            float half = w * 0.5f * E(_open), cx = w * 0.5f;
            var p = new Pen(ctx, Vector2.zero, 1);
            p.Area(Mount, cx - half, 0, cx + half, 0, cx + half, h, cx - half, h);
            float band = h * 0.055f, in_ = Mathf.Max(0, half - 22);
            p.Area(Indigo, cx - in_, band, cx + in_, band, cx + in_, h - band, cx - in_, h - band);
            p.Glow(Ink.A(Palette.Hex(0x2C4378), 0.55f), cx, h * 0.46f, in_ * 1.05f, h * 0.62f);
            p.Poly(Ink.A(Palette.Gold, 0.55f), 1.4f, cx - in_, band, cx + in_, band, cx + in_, h - band, cx - in_, h - band, cx - in_, band);
            if (in_ > 10) p.Poly(Ink.A(Palette.Gold, 0.25f), 0.8f, cx - in_ + 6, band + 6, cx + in_ - 6, band + 6, cx + in_ - 6, h - band - 6, cx - in_ + 6, h - band - 6, cx - in_ + 6, band + 6);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = cx + s * half;
                p.Line(Wood, 15, x, -8, x, h + 8);
                p.Line(Ink.A(Palette.Paper, 0.18f), 2, x - 3, -6, x - 3, h + 6);
                p.Line(Palette.GoldDeep, 9, x, -13, x, -10);
                p.Line(Palette.GoldDeep, 9, x, h + 10, x, h + 13);
            }
            float k = Mathf.Min((w - 60) / W, (h - band * 2 - 16) / H), show = Mathf.Clamp01((_open - 0.75f) * 4);
            if (show <= 0) return;
            var q = p.At(cx - W * k * 0.5f, (h - H * k) * 0.5f, k, show);
            // 앞서 그어진 겹은 한 걸음 물러나 있다
            for (int i = 0; i < _layer; i++) Paintings.Draw(new Gilt(q, 1, 0.42f), _act, i, 9 + _t);
            Paintings.Draw(new Gilt(q, _t / DrawSeconds, 1), _act, _layer, _t);
        }
    }

    /// <summary>그어지는 중인 금선. 획마다 그림 전체의 때 가운데 제 몫이 있다.</summary>
    public readonly struct Gilt
    {
        public readonly Pen P;
        readonly float _k, _a;

        public Gilt(in Pen p, float k, float alpha)
        {
            P = p;
            _k = k;
            _a = alpha;
        }

        public float U(float from, float to)
        {
            float u = Mathf.Clamp01((_k - from) / (to - from));
            return u * u * (3 - 2 * u);
        }

        public Color Gold(float a = 1) => Ink.A(Palette.Gold, a * _a);
        public Color Paper(float a = 1) => Ink.A(Palette.Paper, a * _a);

        public void Line(float from, float to, float w, params float[] q) => P.Part(Gold(), w, U(from, to), q);
        public void Thin(float from, float to, float w, params float[] q) => P.Part(Gold(0.6f), w, U(from, to), q);

        public void Glow(float from, float to, float a, float x, float y, float rx, float ry)
        {
            float u = U(from, to);
            if (u > 0) P.Glow(Gold(a * u), x, y, rx, ry);
        }

        public void Dot(float from, float to, float x, float y, float r, float a = 1)
        {
            float u = U(from, to);
            if (u > 0) P.Dot(Gold(a * u), x, y, r * u);
        }

        public void Ring(float from, float to, float w, float x, float y, float rx, float ry, float a = 1, float start = -90, float sweep = 359.9f)
        {
            float u = U(from, to);
            if (u > 0.002f) P.Arc(Gold(a), w, x, y, rx, ry, start, start + sweep * u);
        }
    }

    /// <summary>다섯 폭, 스무 겹. 가로 360, 세로 150칸에 긋는다.</summary>
    public static class Paintings
    {
        public static void Draw(in Gilt g, int act, int layer, float t)
        {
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
                    g.Line(0, 0.35f, 1.8f, 238, 122, 262, 100, 280, 112, 300, 88, 322, 110, 336, 101, 354, 118);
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
                    Snow(g, 0.35f, t, 7, 0, 360);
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
                    g.Ring(0.5f, 0.9f, 1.1f, 60, 32, 14, 14, 0.45f);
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
                    g.Thin(0, 0.6f, 1.2f, 250, 72, 214, 84, 186, 70, 166, 52, x, y + 12);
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
                    g.Line(0.3f, 0.6f, 1.6f, 150, 134, 190, 130, 236, 133, 290, 130, 356, 134);
                    Snow(g, 0.3f, t, 11, 0, 360);
                    break;
                case 9: // 언 손
                    Keeper(g, 190, 131, 1.2f, 0, 0.55f, true);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = (i * 60 + 15) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        g.Line(0.55f + i * 0.03f, 0.78f + i * 0.03f, 1.5f, 230, 92, 230 + c * 15, 92 + s * 15);
                        g.Thin(0.7f + i * 0.03f, 0.85f + i * 0.02f, 1.1f, 230 + c * 9 - s * 4, 92 + s * 9 + c * 4, 230 + c * 11, 92 + s * 11, 230 + c * 9 + s * 4, 92 + s * 9 - c * 4);
                    }
                    break;
                case 10: // 호수를 건너는 소리
                    g.Thin(0, 0.3f, 1.4f, 0, 74, 22, 62, 44, 72, 66, 56, 92, 74);
                    g.Thin(0.1f, 0.4f, 1.2f, 0, 78, 140, 78);
                    for (int i = 0; i < 6; i++) g.Ring(0.25f + i * 0.09f, 0.55f + i * 0.09f, 2.1f - i * 0.22f, 214, 104, 30 + i * 32, 9 + i * 9.4f, 1 - i * 0.11f, 112, 136);
                    break;
                case 11: // 제 이름
                    g.Glow(0, 0.6f, 0.75f, 190, 96, 66, 60);
                    g.Ring(0, 0.6f, 1.8f, 190, 100, 50, 50);
                    g.Ring(0.35f, 0.9f, 1, 190, 100, 57, 57, 0.6f);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 30 * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        g.Thin(0.6f + i * 0.02f, 0.78f + i * 0.02f, 1.2f, 190 + c * 62, 100 + s * 62, 190 + c * 70, 100 + s * 70);
                    }
                    break;

                // ─── 봄: 울지 못한 종 ───
                case 12: // 밤이 붙들린다
                    Bell(g, 180, 26, 3.0f, 0, 0.35f);
                    for (int i = 0; i < 5; i++)
                    {
                        float y = 34 + i * 13, d = i % 2 == 0 ? 1 : -1;
                        g.Line(0.25f + i * 0.1f, 0.6f + i * 0.09f, 1.7f, 180 - d * 124, y + 10, 180 - d * 74, y - 7, 180 - d * 36, y + 4, 180, y + 9, 180 + d * 36, y + 1, 180 + d * 48, y - 12, 180 + d * 36, y - 17, 180 + d * 30, y - 9);
                    }
                    break;
                case 13: // 오지 않는 해
                    g.Line(0, 0.4f, 1.8f, 0, 108, 96, 106, 180, 108, 264, 106, 360, 108);
                    for (int i = 0; i < 14; i++) g.Ring(0.35f + i * 0.03f, 0.5f + i * 0.03f, 1.8f, 296, 128, 17, 17, 0.75f, i * 360f / 14, 14);
                    g.Thin(0.7f, 1, 1.1f, 262, 116, 280, 114, 312, 114, 330, 116);
                    break;
                case 14: // 가라앉는 누각
                    Hall(g, 92, 0, 0.55f, 14, 26);
                    for (int i = 0; i < 4; i++) g.Thin(0.5f + i * 0.08f, 0.8f + i * 0.06f, 1.4f, 34 + i * 7, 114 + i * 9, 66, 111 + i * 9, 98, 115 + i * 9, 130, 111 + i * 9, 158 - i * 7, 114 + i * 9);
                    break;
                case 15: // 멀어지는 소리
                    for (int i = 0; i < 7; i++) g.Ring(i * 0.1f, 0.35f + i * 0.1f, 1.8f - i * 0.2f, 180, 66, 60 + i * 24, 40 + i * 13, 0.85f - i * 0.11f, -90, 360);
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
                    Lotus(g, 246, 118, 1.15f, 0, 0.7f, sway);
                    g.Thin(0.6f, 0.85f, 1.3f, 208, 74, 200, 86, 206, 98);
                    g.Thin(0.65f, 0.9f, 1.3f, 284, 74, 292, 86, 286, 98);
                    break;
                }
                case 18: // 물을 두드린다
                    g.Thin(0, 0.25f, 1.3f, 58, 54, 70, 74, 80, 100, 86, 120);
                    g.Glow(0.2f, 0.45f, 0.9f, 88, 124, 46, 20);
                    for (int i = 0; i < 4; i++) g.Ring(0.25f + i * 0.13f, 0.55f + i * 0.13f, 2 - i * 0.3f, 88, 126, 14 + i * 17, 4.4f + i * 5.2f, 1 - i * 0.18f);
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

        static void Roof(in Gilt g, in Gilt at, float a0, float a1, float b0, float b1, float c0, float c1, bool sunk)
        {
            var p = at.P;
            p.Part(g.Gold(), 2.2f, g.U(a0, a1), -66, -96, -46, -106, -20, -118, 0, -121, 20, -118, 46, -106, 66, -96);
            p.Part(g.Gold(0.6f), 1.4f, g.U(b0, b1), -60, -91, -30, -98, 0, -100, 30, -98, 60, -91);
            float foot = sunk ? -38 : 0;
            p.Part(g.Gold(0.75f), 1.8f, g.U(c0, c1), -48, -94, -48, foot);
            p.Part(g.Gold(0.75f), 1.8f, g.U(c0, c1), 48, -94, 48, foot);
            if (!sunk) p.Part(g.Gold(0.75f), 1.6f, g.U(c0, c1), -60, 0, 60, 0);
        }

        static void Keeper(in Gilt g, float x, float y, float s, float from, float to, bool reach)
        {
            float d = to - from;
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
