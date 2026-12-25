using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>움직이는 그림 풀이 하나하나. 규칙 하나를 작은 호수에서 그대로 벌어지는 일로 보여 준다.</summary>
    public enum Scene
    {
        // 기예. 순서는 ArtId와 같다
        Clear, Strike, Wide, Breath, Overlap, Ensemble, Harmony, Loop,
        // 악기. 순서는 InstrumentId와 같다
        WindBell, Rain, Koi, Drum,
        // 침묵석이 깨지는 규칙
        StoneAny, StoneMoon, StoneOverlap, StoneStreak, StoneFever,
        // 음마다 다른 결. 순서는 Tone과 같다
        Root, Far, Twice, Grow, Wake,
        // 별이 하는 일
        Dawn, AutoPlant, Deep, Harvest, AutoLearn, Hold, Twin, Layers, Away, Fill, Cheap, Milestone, Guest, FeverUp, FeverLong, Band,
        // 손이 하는 일
        Heavy, Path, Fever, Rest, Kindle,
        // 악보에 적은 대로 울리는 호수
        Song
    }

    /// <summary>그림 풀이를 돌리는 요소. 보이는 동안만 다시 그린다.</summary>
    public sealed class Picto : VisualElement
    {
        /// <summary>그림 칸. 아래의 Foot는 누르는 손의 소매가 잘리지 않게 두는 자리다.</summary>
        public const float W = 132, H = 64, Foot = 6;

        Scene _scene;
        int _tone;
        float _t;
        bool _tinted;

        public Picto(Scene scene = Scene.Clear, int tone = 0)
        {
            _scene = scene;
            _tone = tone;
            pickingMode = PickingMode.Ignore;
            AddToClassList("picto");
            generateVisualContent += Draw;
            schedule.Execute(s =>
            {
                if (!(contentRect.width >= 4)) return;
                _t += Mathf.Min(0.1f, s.deltaTime * 0.001f);
                MarkDirtyRepaint();
            }).Every(33);
        }

        /// <summary>장면을 바꾸면 처음부터 다시 돈다.</summary>
        /// <param name="tinted">꽃을 제 음의 빛깔로 그린다. 음의 결을 풀이할 때만 쓴다.</param>
        public void Set(Scene scene, int tone = 0, bool tinted = false)
        {
            if (_scene == scene && _tone == tone && _tinted == tinted) return;
            _scene = scene;
            _tone = tone;
            _tinted = tinted;
            _t = 0;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height, s = Mathf.Min(w / W, h / (H + Foot));
            if (s < 0.05f) return;
            Scenes.Draw(new Pen(ctx, new Vector2((w - W * s) * 0.5f, (h - (H + Foot) * s) * 0.5f), s, tinted: _tinted), _scene, _tone, _t);
        }
    }

    public static class Scenes
    {
        public static Scene Of(ArtId art) => Scene.Clear + (int)art;
        public static Scene Of(InstrumentId i) => Scene.WindBell + (int)i;
        /// <summary>음마다 다른 결을 보여 주는 장면.</summary>
        public static Scene Trait(int tone) => Scene.Root + tone;
        public static Scene Rule(TargetRule rule)
        {
            switch (rule)
            {
                case TargetRule.Moonlit: return Scene.StoneMoon;
                case TargetRule.Overlap: return Scene.StoneOverlap;
                case TargetRule.Streak: return Scene.StoneStreak;
                case TargetRule.Fever: return Scene.StoneFever;
                default: return Scene.StoneAny;
            }
        }

        // 힘준 것과 곁들인 것. 앞뒤를 견줄 때는 이제까지를 옅게, 달라진 것을 희게 그린다
        static readonly Color High = Palette.Mark, Low = Palette.MarkDim;

        // ─── 때 ───────────────────────────────────────────────────────

        static float R(float t, float period) => Mathf.Repeat(t / period, 1);
        static float K(float u, float a, float b) => Mathf.Clamp01((u - a) / (b - a));
        static float E(float k) => k * k * (3 - 2 * k);
        /// <summary>끝자락에서 처음 모습으로 돌려놓는 몫. 이것을 곱하면 되풀이되는 순간이 끊기지 않는다.</summary>
        static float Back(float u) => 1 - K(u, 0.94f, 1);
        /// <summary>울린 순간 켜졌다가 사위는 빛. 한 바퀴가 끝나기 전에 다 꺼진다.</summary>
        static float Hit(float u, float at, float fall = 0.12f) => u < at ? 0 : Mathf.Exp(-(u - at) / fall) * Back(u);
        static float Span(float u, float a, float b, float edge = 0.05f) => Mathf.Clamp01((u - a) / edge) * Mathf.Clamp01((b - u) / edge);
        /// <summary>튀어 오르며 돋는 크기.</summary>
        static float Pop(float k) => k <= 0 ? 0 : 1 - Mathf.Exp(-k * 6) * Mathf.Cos(k * 9);
        static float Max(float a, float b) => a > b ? a : b;

        // ─── 자주 쓰는 움직임 ─────────────────────────────────────────

        static void Tap(in Pen p, float x, float y, float u, float at, float s = 0.44f)
        {
            float near = Span(u, Max(0, at - 0.12f), at + 0.17f, 0.07f);
            if (near <= 0) return;
            float press = u < at ? E(K(u, at - 0.06f, at)) : 1 - E(K(u, at + 0.04f, at + 0.12f));
            p.At(0, 0, 1, near).Hand(x, y, s, press);
        }

        /// <summary>쉬는 연꽃이 깨어나기까지 남은 때.</summary>
        static void Rest(in Pen p, float x, float y, float r, float k, Color c)
        {
            p.Oval(Ink.A(Low, 0.20f), 2.2f, x, y, r, r);
            if (k > 0.01f) p.Arc(c, 2.4f, x, y, r, r, -90, -90 + 360 * Mathf.Min(0.999f, k));
        }

        // 맞는 길과 빗나간 길. 누구나 아는 동그라미와 가위표로 나눈다
        static void Mark(in Pen p, float x, float y, float good, float bad)
        {
            if (good > 0.02f)
            {
                p.Oval(Ink.A(High, good), 2.6f, x, y, 5.6f, 5.6f);
            }
            if (bad > 0.02f) p.Cross(Ink.A(High, bad), x, y, 4.4f, 2.4f);
        }

        static void Pips(in Pen p, float x, float y, int full, int of, Color c, float gap = 7)
        {
            float from = x - (of - 1) * gap * 0.5f;
            for (int i = 0; i < of; i++)
            {
                if (i < full) p.Dot(c, from + i * gap, y, 2.4f);
                else p.Oval(Ink.A(c, 0.5f), 1.1f, from + i * gap, y, 2.2f, 2.2f);
            }
        }

        static void SignAt(in Pen p, Sign s, float x, float y, float size, Color c, float turn = 0)
        {
            var q = p.At(x, y, 1, 1, turn);
            Signs.Draw(q.At(-size * 0.5f, -size * 0.5f, size / 30f), s, c);
        }

        /// <summary>붓길이 지나는 높이.</summary>
        static float Way(float x) => 44 + Mathf.Sin(x * .052f) * 9;

        // 길을 따라 흐르는 물결 한 줄. 꼬리를 달면 붓질로 보이므로 앞면만 그린다
        static void Flow(in Pen p, Color c, float k)
        {
            float x = Mathf.Lerp(16, 134, k);
            if (k <= 0 || x > 127) return;
            float y = Way(x) + 1, turn = Mathf.Atan(Mathf.Cos(x * .052f) * .47f) * Mathf.Rad2Deg;
            var q = p.At(x, y, 1, 1, turn);
            q.Arc(c, 2.8f, -9, 0, 13, 15, -56, 56);
            q.Arc(Ink.A(c, .45f), 1.6f, -15, 0, 12, 13, -50, 50);
        }

        internal static void Drop(in Pen p, Color c, float x, float y, float s) =>
            p.Area(c, x, y - 3.4f * s, x + 1.7f * s, y, x + 1.3f * s, y + 1.6f * s, x, y + 2.2f * s, x - 1.3f * s, y + 1.6f * s, x - 1.7f * s, y);

        /// <summary>구름 모양 쇠판. 가로세로 30칸에 그린다.</summary>
        internal static void Cloud(in Pen p, Color c)
        {
            p.Blob(c, 6.6f, 19.6f, 3.4f, 16.4f, 6.0f, 12.6f, 9.8f, 12.4f, 11.2f, 8.4f, 15.2f, 6.8f, 19.4f, 8.4f, 20.6f, 12.2f, 24.4f, 12.6f, 26.6f, 16.4f, 23.6f, 19.6f, 15, 19.9f, 6.6f, 19.6f);
            p.Dot(Ink.A(Palette.Ground, c.a), 15, 13.8f, 1.7f);
        }

        // ─── 장면 ─────────────────────────────────────────────────────

        public static void Draw(in Pen p, Scene scene, int tone, float t)
        {
            float u;
            switch (scene)
            {
                // 한 송이가 우는 크기가 두 배로 커진다
                case Scene.Clear:
                {
                    u = R(t, 3.4f);
                    Color c = tone == 0 ? High : p.Hue(tone);
                    p.Ring(Ink.A(c, 0.7f), 66, 48, K(u, .05f, .36f), 30);
                    for (int i = 0; i < 3; i++) p.Ring(c, 66, 48, K(u, .48f + i * .05f, .84f + i * .05f), 56, 2.3f);
                    p.Flower(tone, 66, 48, 37, Max(.55f * Hit(u, .05f), Hit(u, .48f, .2f)));
                    p.Motes(66, 21, 1, K(u, .07f, .42f), c);
                    p.Motes(66, 19, 2, K(u, .50f, .97f), c);
                    break;
                }

                // 저절로 울 때보다 손으로 두드릴 때 크게 운다
                case Scene.Strike:
                    u = R(t, 3.8f);
                    p.Ring(Low, 62, 47, K(u, .04f, .30f), 20);
                    p.Ring(High, 62, 47, K(u, .55f, .86f), 44, 2.4f);
                    p.Ring(High, 62, 47, K(u, .60f, .91f), 44, 1.6f);
                    p.Flower(0, 62, 47, 26, Max(.45f * Hit(u, .04f), Hit(u, .55f, .2f)));
                    p.Motes(62, 27, 1, K(u, .06f, .36f), High);
                    p.Motes(62, 24, 4, K(u, .57f, .97f), High);
                    p.Spark(Low, 62, 42, 15, K(u, .55f, .72f));
                    Tap(p, 64, 45, u, .55f, .48f);
                    break;

                // 닿지 않던 연꽃까지 물결이 닿는다
                case Scene.Wide:
                {
                    u = R(t, 4.2f);
                    Color c = p.Hue(tone);
                    float reach = Mathf.Lerp(25, 43, E(K(u, .40f, .52f)) * E(Back(u)));
                    p.Dashes(Ink.A(Low, .5f), 1.3f, 28, 47, reach, reach * Pen.Flat, 18);
                    float grow = Span(u, .38f, .56f, .05f);
                    if (grow > 0)
                    {
                        p.Tip(Ink.A(High, grow), 28 + reach + 5, 47, 3.4f, 0);
                        p.Tip(Ink.A(High, grow), 28, 47 - reach * Pen.Flat - 4, 3.0f, -90);
                    }
                    p.Ring(c, 28, 47, K(u, .06f, .34f), 25, 2);
                    p.Ring(c, 28, 47, K(u, .58f, .82f), 43, 2);
                    p.Ring(c, 68, 47, K(u, .69f, .93f), 43, 2);
                    p.Flower(tone, 28, 47, 29, Max(Hit(u, .06f), Hit(u, .58f)));
                    p.Flower(tone, 68, 47, 29, Hit(u, .69f));
                    p.Flower(tone, 108, 47, 29, Hit(u, .80f));
                    break;
                }

                // 쉬는 때가 점점 짧아진다
                case Scene.Breath:
                {
                    u = R(t, 5f);
                    float[] at = { 0, .38f, .58f, .73f, .86f };
                    float lit = 0, rest = 0;
                    for (int i = 0; i < at.Length; i++)
                    {
                        if (u < at[i]) continue;
                        lit = Hit(u, at[i], .06f);
                        rest = K(u, at[i], i + 1 < at.Length ? at[i + 1] : 1);
                        p.Ring(High, 66, 49, K(u, at[i], at[i] + .14f), 48, 1.9f);
                    }
                    Rest(p, 66, 34, 30, rest, High);
                    p.Flower(0, 66, 49, 34, lit);
                    break;
                }

                // 두 물결이 한꺼번에 닿으면 훨씬 크게 울고 맥이 찬다
                case Scene.Overlap:
                {
                    u = R(t, 4.4f);
                    p.Ring(Low, 22, 48, K(u, .03f, .30f), 48, 1.8f);
                    p.Ring(Low, 22, 48, K(u, .46f, .73f), 48, 2);
                    p.Ring(Low, 110, 48, K(u, .46f, .73f), 48, 2);
                    p.Dot(Ink.A(Low, .8f * Hit(u, .03f) + .8f * Hit(u, .46f)), 22, 48, 2);
                    p.Dot(Ink.A(Low, .8f * Hit(u, .46f)), 110, 48, 2);
                    p.Ring(High, 66, 48, K(u, .62f, .92f), 34, 2.2f);
                    p.Flower(0, 66, 49, 32, Max(.4f * Hit(u, .19f), Hit(u, .62f, .16f)));
                    p.Motes(66, 27, 1, K(u, .20f, .42f), High);
                    p.Motes(66, 25, 4, K(u, .63f, .96f), High);
                    float full = .30f + (.06f * E(K(u, .20f, .30f)) + .38f * E(K(u, .62f, .78f))) * E(Back(u));
                    p.Beat(Ink.A(Low, .28f), 1.2f, 36, 8.5f, 60, 6, 1, t);
                    p.Beat(High, 1.9f, 36, 8.5f, 60, 6, full, t);
                    break;
                }

                // 함께 우는 꽃이 많을수록 점점 커진다
                case Scene.Ensemble:
                    u = R(t, 4f);
                    for (int i = 0; i < 7; i++)
                    {
                        float at = .04f + i * .085f, x = 12 + i * 18, s = 14 + i * 2.1f, y = 50 - Mathf.Sin(i / 6f * Mathf.PI) * 5;
                        p.Ring(High, x, y, K(u, at, at + .22f), 13 + i * 3, 1.5f);
                        p.Flower(0, x, y, s, Hit(u, at, .15f + i * .015f));
                        p.Motes(x, y - s * .7f, 1 + i / 2, K(u, at + .01f, at + .33f), High);
                    }
                    break;

                // 낳는 차례로 이어질수록 커진다
                case Scene.Harmony:
                    u = R(t, 4.2f);
                    for (int i = 0; i < 5; i++)
                    {
                        float at = .06f + i * .13f, x = 14 + i * 26;
                        p.Ring(p.Hue(i), x, 49, K(u, at, at + .24f), 16 + i * 4, 1.7f);
                        if (i < 4) p.Arrow(Ink.A(Low, .25f + .75f * Hit(u, at + .06f, .3f)), 1.3f, x + 9.5f, 57.5f, x + 15.5f, 57.5f, 2.8f);
                        p.Flower(i, x, 49, 19, Hit(u, at, .17f));
                        p.Motes(x, 34, i + 1, K(u, at + .01f, at + .36f), p.Hue(i));
                    }
                    break;

                // 낳는 차례로 이어질수록 단이 쌓인다. 천장이 한 칸 높아지면 그만큼 더 쌓인다
                case Scene.Loop:
                {
                    u = R(t, 5.8f);
                    bool more = u >= .5f;
                    float v = R(u, .5f), on = 1 - K(v, .93f, 1), lift = E(K(u, .47f, .55f)) * (1 - K(u, .98f, 1));
                    float roof = Mathf.Lerp(16.6f, 9.0f, lift), bump = more ? 0 : Hit(v, .72f, .10f);
                    for (int i = 0; i < 5; i++)
                    {
                        float at = .12f + i * .14f, x = 14 + i * 26;
                        p.Flower(i, x, 57, 16, Hit(v, at, .22f));
                        if (i < 4) p.Tip(Ink.A(Low, .25f + .75f * Hit(v, at + .06f, .2f)), x + 13, 51, 3, 0);
                        for (int j = 0; j <= i && j < (more ? 5 : 4); j++)
                        {
                            float k = Pop(K(v, at + j * .012f, at + .10f + j * .012f)) * on;
                            if (k > .02f) p.Dot(j == 4 ? High : Ink.A(p.Hue(i), .9f), x, 40.4f - j * 6.5f, (j == 4 ? 3.2f : 2.5f) * k);
                        }
                    }
                    p.Curve(Ink.A(Low, .34f), 1.3f, 118, 60, 108, 65.6f, 66, 67.4f, 24, 65.6f, 14, 60);
                    p.Tip(Ink.A(Low, .5f), 14.6f, 60.4f, 2.8f, -120);
                    var c = lift > .02f ? Color.Lerp(Low, High, lift) : Low;
                    for (int i = 0; i < 16; i++) p.Line(Ink.A(c, .85f), 1.6f, 4 + i * 8, roof, 8.4f + i * 8, roof);
                    float push = Span(u, .45f, .60f, .04f);
                    if (push > 0) for (int i = 0; i < 2; i++) p.Tip(Ink.A(High, push), 40 + i * 52, roof + 7, 3.6f, -90);
                    if (more) p.Spark(High, 118, 14.4f, 10, K(v, .74f, .90f));
                    else if (v > .72f)
                    {
                        // 다섯째 단은 천장에 막힌다
                        float stuck = Span(v, .72f, .95f, .05f);
                        p.Dot(Ink.A(High, .35f * stuck), 118, 9.8f, 4);
                        p.Cross(Ink.A(High, stuck), 118, 9.8f, 2.8f, 2);
                    }
                    break;
                }

                // 바람이 가장 오래 쉰 꽃을 찾아가 울린다
                case Scene.WindBell:
                {
                    u = R(t, 5.4f);
                    float[] x = { 58, 86, 114 }, y = { 50, 42, 52 }, at = { .12f, .44f, .76f };
                    p.Curve(Ink.A(Low, .5f), 2, 2, 8, 14, 8.4f, 26, 6.8f, 38, 3);
                    float swing = Mathf.Sin(t * 5.2f) * 9;
                    var bell = p.At(20, 8, 1, 1, swing);
                    bell.Line(Low, 1, 0, 0, 0, 3);
                    bell.Bell(Low, 1.6f, 0, 4, .86f);
                    bell.Line(Low, 1, 0, 16, 0, 21);
                    bell.Blob(High, -6, 24, 0, 21, 5, 24, 0, 27, -6, 24);
                    bell.Area(High, 4, 24, 8.4f, 21.4f, 8.4f, 26.6f);
                    for (int i = 0; i < 3; i++)
                    {
                        float k = K(u, at[i] - .11f, at[i]), a = Span(u, at[i] - .12f, at[i] + .05f, .05f);
                        if (a > 0)
                        {
                            float hx = Mathf.Lerp(30, x[i] - 4, E(k)), hy = Mathf.Lerp(20, y[i] - 8, E(k));
                            p.Curve(Ink.A(High, .9f * a), 1.7f, hx - 18, hy - 5, hx - 11, hy - 1, hx - 5, hy - 4, hx, hy);
                            p.Curve(Ink.A(High, .55f * a), 1.3f, hx - 15, hy + 1, hx - 9, hy + 4, hx - 4, hy + 1);
                        }
                        p.Ring(Low, x[i], y[i], K(u, at[i], at[i] + .24f), 26, 1.7f);
                        // 다음 차례가 올 때까지 천천히 어두워진다
                        p.Flower(0, x[i], y[i], 20, Mathf.Exp(-Mathf.Repeat(u - at[i], 1) * 2.6f));
                    }
                    break;
                }

                // 운판이 부른 빗방울이 연꽃을 하나하나 두드린다
                case Scene.Rain:
                {
                    u = R(t, 4.2f);
                    int[] turn = { 2, 0, 3, 1, 4 };
                    p.Line(Ink.A(Low, .6f), 1.3f, 58, 0, 58, 6);
                    p.Line(Ink.A(Low, .6f), 1.3f, 74, 0, 74, 6);
                    Cloud(p.At(66 - 26, -7, 1.74f), Low);
                    for (int i = 0; i < 5; i++)
                    {
                        float at = .02f + turn[i] * .16f, hit = at + .13f, x = 16 + i * 25, y = i % 2 == 0 ? 51 : 57, k = K(u, at, hit), from = 66 + (i - 2) * 8;
                        if (k > 0 && k < 1)
                        {
                            float px = Mathf.Lerp(from, x, k), py = Mathf.Lerp(28, y - 8, k);
                            p.Line(Ink.A(High, .5f), 1.8f, Mathf.Lerp(px, from, .22f), Mathf.Lerp(py, 28, .22f) - 3, px, py - 3);
                            Drop(p, High, px, py, 2.1f);
                        }
                        p.Ring(High, x, y, K(u, hit, hit + .20f), 20, 2);
                        p.Flower(i % 3, x, y, 18, Hit(u, hit, .13f));
                        p.Motes(x, y - 16, 1, K(u, hit + .01f, hit + .20f), High);
                    }
                    break;
                }

                // 잉어가 지나간 자리마다 물결이 남는다
                case Scene.Koi:
                {
                    u = R(t, 4.6f);
                    float[] x = { 18, 50, 82, 114 }, y = { 34, 52, 34, 52 };
                    float hx = Mathf.Lerp(-14, 148, u), hy = 43 + Mathf.Sin(u * 11) * 6;
                    for (int i = 0; i < 4; i++)
                    {
                        float at = (x[i] + 14) / 162f;
                        p.Ring(p.Hue(4), x[i], 43 + Mathf.Sin(at * 11) * 6, K(u, at, Mathf.Min(1, at + .30f)), 24, 1.6f);
                        p.Flower(i % 3, x[i], y[i], 18, Hit(u, at + .03f, .16f));
                    }
                    p.Carp(hx, hy, 1.35f, Mathf.Cos(u * 11) * 22, t);
                    break;
                }

                // 북소리 하나가 온 호수를 차례로 지난다
                case Scene.Drum:
                    u = R(t, 3.2f);
                    for (int i = 0; i < 3; i++) p.Ring(High, 22, 48, K(u, .06f + i * .05f, .74f + i * .05f), 128, 2.4f - i * .5f);
                    SignAt(p, Sign.Drum, 20, 27, 34 + 5 * Hit(u, .06f, .05f), Low);
                    for (int i = 0; i < 4; i++) p.Flower(i % 4, 52 + i * 22, i % 2 == 0 ? 52 : 44, 19, Hit(u, .13f + i * .055f, .16f));
                    break;

                // ─── 돌 ───
                case Scene.StoneAny:
                {
                    u = R(t, 3f);
                    int n = Mathf.FloorToInt(t / 3f) % 3;
                    float hit = Hit(u, .36f, .12f), crack = (n + (u > .36f ? 1 : 0)) / 3f;
                    p.Ring(High, 34, 50, K(u, .16f, .56f), 66, 2);
                    p.Flower(0, 34, 50, 24, Hit(u, .16f, .18f));
                    p.At(0, 0, 1, Span(R(t, 9), 0, 1, .02f)).Stone(98, 55, 29, crack, hit);
                    p.Spark(High, 98, 38, 20, K(u, .36f, .56f));
                    Tap(p, 36, 48, u, .14f, .46f);
                    break;
                }

                // 달그림자가 돌에 닿아 있을 때만 금이 간다
                case Scene.StoneMoon:
                {
                    u = R(t, 5.6f);
                    float slide = E(K(u, .42f, .58f)), mx = Mathf.Lerp(22, 94, slide);
                    var moon = High;
                    var q = p.At(0, 0, 1, Span(u, 0, 1));
                    // 물에 비친 달빛은 가로로 끊긴 획이다
                    for (int i = 0; i < 6; i++) q.Line(Ink.A(moon, .85f - Mathf.Abs(i - 2.5f) * .12f), 1.5f, mx - 17 + Mathf.Abs(i - 2.5f) * 4.5f + i % 2 * 3, 45 + i * 3.4f, mx + 17 - Mathf.Abs(i - 2.5f) * 4.5f - (i + 1) % 2 * 3, 45 + i * 3.4f);
                    q.Dot(moon, mx, 8, 6);
                    p.Ring(Low, 56, 52, K(u, .06f, .30f), 50, 1.8f);
                    p.Ring(High, 56, 52, K(u, .62f, .86f), 50, 2);
                    p.Flower(1, 56, 52, 20, Max(Hit(u, .06f), Hit(u, .62f)));
                    float good = Hit(u, .71f, .14f);
                    q.Stone(96, 56, 26, u > .71f ? 1 : 0, good);
                    p.Spark(High, 96, 40, 18, K(u, .71f, .86f));
                    Mark(p, 122, 12, Span(u, .71f, .97f), Span(u, .15f, .38f));
                    break;
                }

                // 물결 여럿이 한꺼번에 닿아야 금이 간다
                case Scene.StoneOverlap:
                {
                    u = R(t, 5f);
                    float[] x = { 18, 114, 36, 96 }, y = { 54, 54, 28, 28 };
                    p.Ring(Low, x[0], y[0], K(u, .06f, .32f), 54, 1.8f);
                    for (int i = 0; i < 4; i++) p.Ring(High, x[i], y[i], K(u, .54f, .80f), i < 2 ? 54 : 42, 2);
                    for (int i = 2; i < 4; i++) p.Flower(i - 1, x[i], y[i], 16, Hit(u, .54f));
                    p.At(0, 0, 1, Span(u, 0, 1)).Stone(66, 57, 27, u > .66f ? 1 : 0, Hit(u, .66f, .14f));
                    for (int i = 0; i < 2; i++) p.Flower(i * 3, x[i], y[i], 19, Max(i == 0 ? Hit(u, .06f) : 0, Hit(u, .54f)));
                    p.Spark(High, 66, 40, 20, K(u, .66f, .82f));
                    Mark(p, 66, 9, Span(u, .67f, .97f), Span(u, .19f, .44f));
                    break;
                }

                // 두 단 넘게 이어진 물결에만 금이 간다
                case Scene.StoneStreak:
                {
                    u = R(t, 5.6f);
                    float[] at = { .50f, .57f, .64f };
                    p.Ring(p.Hue(2), 62, 50, K(u, .06f, .30f), 48, 1.8f);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = 14 + i * 24;
                        p.Ring(p.Hue(i), x, 50, K(u, at[i], at[i] + .24f), i == 2 ? 48 : 28, 2);
                        if (i < 2) p.Arrow(Ink.A(High, .22f + .78f * Hit(u, at[i] + .04f, .35f)), 1.6f, x + 8.5f, 59.5f, x + 15, 59.5f, 3.2f);
                    }
                    for (int i = 0; i < 3; i++) p.Flower(i, 14 + i * 24, 50, 19, Max(i == 2 ? Hit(u, .06f) : 0, Hit(u, at[i], .16f)));
                    p.At(0, 0, 1, Span(u, 0, 1)).Stone(102, 56, 26, u > .73f ? 1 : 0, Hit(u, .73f, .14f));
                    p.Spark(High, 102, 40, 18, K(u, .73f, .88f));
                    Mark(p, 122, 12, Span(u, .73f, .98f), Span(u, .15f, .40f));
                    break;
                }

                // 맥놀이가 일어난 동안에만 깊게 금이 간다
                case Scene.StoneFever:
                {
                    u = R(t, 5.4f);
                    float hot = Span(u, .46f, .97f, .06f);
                    p.Beat(Ink.A(Low, .30f), 1.2f, 22, 9, 74, 2 + 6 * hot, 1, t);
                    if (hot > 0) p.Beat(Ink.A(High, hot), 2.3f, 22, 9, 74, 7, 1, t * 2);
                    p.Ring(Low, 38, 50, K(u, .08f, .32f), 60, 1.8f);
                    for (int i = 0; i < 2; i++) p.Ring(High, 38, 50, K(u, .60f + i * .04f, .84f + i * .04f), 60, 2.2f);
                    p.Flower(4, 38, 50, 23, Max(.6f * Hit(u, .08f), Hit(u, .60f, .2f)));
                    p.At(0, 0, 1, Span(u, 0, 1)).Stone(98, 56, 28, u > .70f ? 1 : u > .18f ? .2f : 0, Hit(u, .70f, .14f));
                    p.Spark(High, 98, 39, 20, K(u, .70f, .86f));
                    Mark(p, 122, 12, Span(u, .70f, .97f), Span(u, .18f, .42f));
                    break;
                }

                // ─── 음의 결 ───
                // 궁이 한 송이 필 때마다 다른 모든 음의 값이 조금씩 오른다
                case Scene.Root:
                {
                    u = R(t, 5f);
                    float off = 1 - K(u, .94f, 1), up = 0, flash = 0;
                    float[] gx = { 66, 53, 79 }, gy = { 50, 58, 58 };
                    for (int n = 0; n < 3; n++)
                    {
                        float at = .05f + n * .27f;
                        up += E(K(u, at + .10f, at + .18f)) * off;
                        flash = Max(flash, Span(u, at + .05f, at + .19f, .04f));
                    }
                    for (int i = 1; i < 5; i++)
                    {
                        float x = i == 1 ? 13 : i == 2 ? 33 : i == 3 ? 99 : 119, y = i == 1 || i == 4 ? 47 : 58;
                        if (flash > 0) p.Curve(Ink.A(High, .75f * flash), 1.5f, 66, 40, (66 + x) * .5f, 24, x, y - 27);
                        p.Flower(i, x, y, 16, .30f + .20f * up);
                        SignAt(p, Sign.Echo, x, y - 21, 6.5f + 3.4f * up, High);
                        if (flash > 0) p.Tip(Ink.A(High, flash), x + 9 + up, y - 21, 3, -90);
                    }
                    for (int n = 0; n < 3; n++)
                    {
                        float at = .05f + n * .27f, k = Pop(K(u, at, at + .12f)) * off;
                        if (k > .02f) p.Flower(0, gx[n], gy[n], 20 * k, .25f + .75f * Hit(u, at, .16f));
                    }
                    break;
                }

                // 상의 물결은 남보다 멀리 간다
                case Scene.Far:
                    u = R(t, 3.6f);
                    p.Line(Ink.A(Low, .12f), 1, 8, 34, 124, 34);
                    for (int i = 0; i < 2; i++)
                    {
                        float y = i == 0 ? 25 : 57, reach = i == 0 ? 34 : 60;
                        Color c = p.Hue(i);
                        p.Dashes(Ink.A(c, .45f), 1.2f, 28, y, reach, reach * .26f, 18);
                        float k = K(u, .08f, .46f);
                        if (k > 0 && k < 1)
                        {
                            float r = reach * (1 - (1 - k) * (1 - k));
                            p.Oval(Ink.A(c, Mathf.Min(1, (1 - k) * 1.8f)), 2, 28, y, r, r * .26f);
                        }
                        p.Flower(i, 28, y, 19, Hit(u, .08f, .2f));
                        p.Flower(i, 84, y, 19, i == 1 ? Hit(u, .30f, .22f) : 0);
                    }
                    break;

                // 우는 한 번 울린 뒤 저 혼자 한 번 더 울린다
                case Scene.Twice:
                {
                    u = R(t, 4.4f);
                    for (int i = 0; i < 2; i++)
                    {
                        float at = .04f + i * .38f, k = Pop(K(u, at, at + .10f)) * (1 - K(u, .93f, 1));
                        p.Ring(p.Hue(2), 36, 50, K(u, at, at + .30f), 62, 2.4f);
                        p.Motes(96, 32, 1, K(u, at + .17f, at + .40f), High);
                        p.Oval(Ink.A(p.Hue(2), .55f), 1.4f, 29 + i * 14, 14, 3.6f, 3.6f);
                        if (k > .02f) p.Dot(p.Hue(2), 29 + i * 14, 14, 3.8f * k);
                    }
                    p.Flower(2, 36, 50, 26, Max(Hit(u, .04f, .13f), Hit(u, .42f, .13f)));
                    p.Flower(0, 96, 50, 22, Max(Hit(u, .20f), Hit(u, .58f)));
                    break;
                }

                // 각은 울릴 때마다 자란다
                case Scene.Grow:
                {
                    u = R(t, 4.8f);
                    float s = 13, lit = 0;
                    for (int i = 0; i < 4; i++)
                    {
                        float at = .05f + i * .20f;
                        s += 6.5f * Pop(K(u, at, at + .16f));
                        lit = Max(lit, Hit(u, at, .07f));
                        p.Ring(p.Hue(3), 66, 53, K(u, at, at + .18f), 20 + i * 11, 1.8f);
                        p.Motes(66 + (i % 2 == 0 ? 25 : -25), 40, i + 1, K(u, at + .01f, at + .24f), p.Hue(3));
                    }
                    p.Flower(3, 66, 53, Mathf.Lerp(13, s, E(Back(u))), Max(.15f, lit));
                    break;
                }

                // 치의 물결이 닿으면 쉬던 이웃이 남은 때를 건너뛰고 깬다
                case Scene.Wake:
                {
                    u = R(t, 4f);
                    float rest = u < .40f ? .06f + .22f * K(u, 0, .40f) : Mathf.Lerp(.28f, 1, E(K(u, .40f, .53f)));
                    float awake = E(K(u, .52f, .60f)) * (1 - K(u, .95f, 1)), fast = Span(u, .38f, .62f, .04f);
                    for (int i = 0; i < 2; i++) p.Ring(p.Hue(4), 30, 49, K(u, .13f + i * .05f, .51f + i * .05f), 66, 2.4f - i * .9f);
                    p.Flower(4, 30, 49, 26, Max(.2f, Hit(u, .13f, .22f)));
                    if (u < .60f) Rest(p.At(0, 0, 1, K(u, 0, .05f) * (1 - awake)), 90, 35, 21, rest, u > .40f ? p.Hue(4) : Ink.A(Low, .8f));
                    p.Flower(0, 90, 49, 17 + 8 * awake, .85f * awake);
                    p.Spark(High, 90, 38, 25, K(u, .53f, .72f), 10);
                    // 빨리 감기
                    for (int i = 0; i < 2; i++) if (fast > 0) p.Tip(Ink.A(p.Hue(4), fast), 118 + i * 7, 35, 4.4f, 0);
                    break;
                }

                // ─── 별 ───
                // 고요가 지나간 빈 호수에 달이 뜨면 이미 연꽃이 피어 있다
                case Scene.Dawn:
                {
                    u = R(t, 4.6f);
                    var q = p.At(0, 0, 1, Span(u, 0, 1, .07f));
                    q.Crescent(High, 66, Mathf.Lerp(26, 11, E(K(u, .02f, .26f))), 8);
                    q.Line(Ink.A(Low, .30f), 1.2f, 14, 33, 118, 33);
                    q.Flower(5, 66, 53, 20, .55f);
                    for (int i = 0; i < 6; i++)
                    {
                        float x = i < 3 ? 12 + i * 17 : 86 + (i - 3) * 17, y = i % 2 == 0 ? 51 : 59, k = Pop(K(u, .30f + i * .025f, .46f + i * .025f));
                        int tn = tone < 0 ? i % 5 : tone;
                        if (k > .02f) q.Flower(tn, x, y, 18 * k, .25f + .75f * Hit(u, .32f + i * .025f, .30f));
                        q.Spark(p.Hue(tn), x, y - 7, 13, K(u, .32f + i * .025f, .48f + i * .025f), 6);
                    }
                    break;
                }

                // 울림이 모이는 대로 저절로 심긴다
                case Scene.AutoPlant:
                {
                    u = R(t, 5.4f);
                    float off = 1 - K(u, .94f, 1), beat = 0;
                    for (int i = 0; i < 4; i++)
                    {
                        float at = .03f + i * .21f, x = 40 + i * 26, y = i % 2 == 0 ? 51 : 57, k = Pop(K(u, at + .13f, at + .25f)) * off;
                        for (int j = 0; j < 3; j++)
                        {
                            float d = K(u, at + j * .02f, at + .11f + j * .02f);
                            if (d > 0 && d < 1) p.Dot(Ink.A(High, Mathf.Min(1, d * 6)), x + (1 - d) * (j - 1) * 11, Mathf.Lerp(5, y - 5, d * d), 2.5f);
                        }
                        if (k < .5f) p.Dashes(Ink.A(Low, .4f), 1, x, y, 11, 4.6f, 12);
                        if (k > .02f) p.Flower(0, x, y, 21 * k, .12f + Hit(u, at + .14f, .12f));
                        beat = Max(beat, Hit(u, at + .12f, .06f));
                    }
                    SignAt(p, Sign.Auto, 14, 20, 23 + 5 * beat, High, t * 90);
                    break;
                }

                // 같은 물결에도 돌이 더 깊이 갈라진다
                case Scene.Deep:
                {
                    u = R(t, 4f);
                    p.Ring(Low, 26, 52, K(u, .02f, .26f), 60, 1.8f);
                    p.Ring(High, 26, 52, K(u, .46f, .70f), 60, 2.4f);
                    p.Flower(0, 26, 52, 21, Max(.6f * Hit(u, .02f), Hit(u, .46f)));
                    p.At(0, 0, 1, Span(u, 0, 1)).Stone(84, 58, 34, u > .57f ? 1 : u > .13f ? .30f : 0, Max(.25f * Hit(u, .13f), Hit(u, .57f, .16f)));
                    p.Spark(Low, 84, 38, 13, K(u, .13f, .26f), 6);
                    p.Spark(High, 84, 38, 27, K(u, .57f, .80f), 12);
                    break;
                }

                // 밤이 남기는 여운이 많아진다
                case Scene.Harvest:
                {
                    u = R(t, 4.4f);
                    var glow = p.Hue(5);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = i == 0 ? 16 : i == 1 ? 38 : i == 2 ? 94 : 116, y = i % 3 == 0 ? 50 : 56, k = K(u, .06f + i * .02f, .40f), gone = k * Back(u);
                        p.Flower(i, x, y, 17 * (1 - .55f * E(gone)), .6f * (1 - gone));
                        if (k > 0 && k < 1) p.Dot(Ink.A(glow, Mathf.Min(1, (1 - k) * 4)), Mathf.Lerp(x, 66, E(k)), Mathf.Lerp(y - 8, 34, E(k)), 2.4f);
                    }
                    p.Flower(5, 66, 54, 25, .35f + .65f * Hit(u, .40f, .4f));
                    for (int i = 0; i < 3; i++)
                    {
                        float k = Pop(K(u, .42f + i * .10f, .60f + i * .10f)) * (1 - K(u, .94f, 1));
                        if (k > .02f) SignAt(p, Sign.Glow, 66 + (i == 0 ? 0 : i == 1 ? -21 : 21), i == 0 ? 16 : 20, 17 * k, i == 0 ? glow : High);
                    }
                    break;
                }

                // 울림이 모이는 대로 기예와 악기의 단이 저절로 오른다
                case Scene.AutoLearn:
                {
                    u = R(t, 5.4f);
                    float beat = 0;
                    Sign[] s = { Sign.Wide, Sign.Breath, Sign.Drum };
                    for (int i = 0; i < 3; i++)
                    {
                        float at = .03f + i * .28f, x = 50 + i * 33, lit = Hit(u, at + .13f, .16f), up = Pop(K(u, at + .13f, at + .24f)) * (1 - K(u, .94f, 1));
                        p.Area(Color.Lerp(Palette.Ground, High, lit), x - 13, 18, x + 13, 18, x + 13, 45, x - 13, 45);
                        p.Poly(Low, 1.2f, x - 13, 18, x + 13, 18, x + 13, 45, x - 13, 45, x - 13, 18);
                        SignAt(p, s[i], x, 31.5f, 20 + 3 * lit, Color.Lerp(High, Palette.Ground, lit));
                        for (int j = 0; j < 3; j++)
                        {
                            float d = K(u, at + j * .02f, at + .11f + j * .02f);
                            if (d > 0 && d < 1) p.Dot(Ink.A(High, Mathf.Min(1, d * 6)), x + (1 - d) * (j - 1) * 11, Mathf.Lerp(4, 28, d * d), 2.5f);
                        }
                        Pips(p, x, 53, 1, 3, High, 7.5f);
                        if (up > .02f) p.Dot(High, x, 53, 2.9f * up);
                        beat = Max(beat, Hit(u, at + .12f, .06f));
                    }
                    SignAt(p, Sign.Auto, 17, 32, 24 + 5 * beat, High, t * 90);
                    break;
                }

                // 모아 치는 숨을 더 품는다
                case Scene.Hold:
                {
                    u = R(t, 5f);
                    int pips = u < .30f ? 2 : u < .66f ? 1 : 0;
                    Pips(p, 66, 9, pips, 2, High, 11);
                    if (u > .94f) Pips(p, 66, 9, 2, 2, Ink.A(High, K(u, .94f, 1)), 11);
                    for (int i = 0; i < 2; i++)
                    {
                        float at = .30f + i * .36f, k = K(u, at - .20f, at - .02f);
                        if (k > 0 && u < at) p.Oval(Ink.A(High, .9f), 1.6f + 1.4f * k, 58, 46, Mathf.Lerp(24, 7, k), Mathf.Lerp(24, 7, k) * Pen.Flat);
                        for (int j = 0; j < 2; j++) p.Ring(High, 58, 46, K(u, at + j * .03f, at + .26f + j * .03f), 78, 2.4f);
                    }
                    for (int j = 0; j < 4; j++) p.Flower(0, j < 2 ? 14 + j * 20 : 60 + j * 18, j % 2 == 0 ? 52 : 40, 16, Max(Hit(u, .35f), Hit(u, .71f)));
                    p.At(0, 0, 1, Span(u, .02f, .74f, .05f)).Hand(60, 45, .46f, u < .10f ? K(u, .04f, .10f) : u < .30f ? 1 : u < .46f ? 1 - Span(u, .30f, .46f, .06f) : u < .66f ? 1 : 0);
                    break;
                }

                // 길을 한 번 두드리면 물결이 두 줄로 흐른다. 앞은 이제까지, 뒤는 별을 켠 뒤다
                case Scene.Twin:
                {
                    u = R(t, 6f);
                    bool two = u >= .44f;
                    p.Curve(Ink.A(High, .42f), 3, 8, Way(8), 34, Way(34), 60, Way(60), 86, Way(86), 124, Way(124));
                    p.Ring(Low, 16, Way(16), K(u, .08f, .22f), 20, 2);
                    p.Ring(High, 16, Way(16), K(u, .51f, .65f), 20, 2);
                    for (int i = 0; i < 6; i++)
                    {
                        float x = 16 + i * 21, d = .27f * (i * 21 - 4) / 126f;
                        p.Flower(i % 2, x, Way(x), 17, Max(Hit(u, .09f + d, .05f), Max(Hit(u, .52f + d, .05f), Hit(u, .63f + d, .05f))));
                    }
                    Flow(p, Low, K(u, .09f, .36f));
                    Flow(p, High, K(u, .52f, .79f));
                    Flow(p, High, K(u, .63f, .90f));
                    float show = two ? Span(u, .44f, 1, .03f) : Span(u, 0, .44f, .03f);
                    for (int i = 0; i < (two ? 2 : 1); i++) p.Arc(Ink.A(two ? High : Low, show), 2.8f, 104 + i * 11, 13, 7, 8.5f, -56, 56);
                    Tap(p, 18, Way(16) - 2, u, .08f, .44f);
                    Tap(p, 18, Way(16) - 2, u, .51f, .44f);
                    break;
                }

                // 붓으로 그으면 연꽃이 길을 따라 서고, 두드린 물결이 그 길로 흐른다
                case Scene.Path:
                {
                    u = R(t, 6.4f);
                    float drawn = E(K(u, .06f, .38f)), head = Mathf.Lerp(10, 126, drawn), off = 1 - K(u, .95f, 1);
                    float[] sx = { 26, 20, 66, 72, 112, 104 }, sy = { 20, 62, 19, 63, 24, 62 };
                    if (drawn > 0)
                    {
                        var q = new float[34];
                        for (int i = 0; i < 17; i++)
                        {
                            q[i * 2] = Mathf.Lerp(8, head, i / 16f);
                            q[i * 2 + 1] = Way(q[i * 2]);
                        }
                        p.Poly(Ink.A(High, (drawn < 1 ? .85f : .34f) * off), 3, q);
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        float x = 16 + i * 21, k = E(K(head, x - 12, x + 4)) * E(off) * K(u, .02f, .08f);
                        p.Flower(i % 2, Mathf.Lerp(sx[i], x, k), Mathf.Lerp(sy[i], Way(x), k), 17, Hit(u, .53f + .36f * (i * 21 - 4) / 126f, .07f));
                    }
                    Flow(p, Low, K(u, .53f, .89f));
                    float hold = Span(u, .02f, .43f, .04f);
                    if (hold > 0) p.At(0, 0, 1, hold).Hand(head, Way(head) - 1, .44f, u < .06f ? K(u, .03f, .06f) : drawn < 1 ? 1 : 0);
                    Tap(p, 18, Way(16) - 2, u, .52f, .44f);
                    break;
                }

                // 한 송이에 겹칠 수 있는 물결이 늘어난다
                case Scene.Layers:
                {
                    u = R(t, 4.4f);
                    bool more = u > .5f;
                    float v = R(u, .5f);
                    int n = more ? 4 : 3;
                    for (int i = 0; i < n; i++)
                    {
                        float a = (i * 360f / n - 90) * Mathf.Deg2Rad, x = 66 + Mathf.Cos(a) * 46, y = 44 + Mathf.Sin(a) * 17;
                        p.Ring(i == 3 ? High : Low, x, y, K(v, .06f, .66f), 48, 1.9f);
                        p.Dot(Ink.A(i == 3 ? High : Low, (.25f + Hit(v, .06f, .2f) * .7f) * Span(v, 0, 1)), x, y, 2.4f);
                    }
                    p.Flower(2, 66, 50, 24, Hit(v, .46f, .22f));
                    p.Motes(66, 31, n, K(v, .48f, .98f), more ? High : Low);
                    break;
                }

                // 자리를 비워도 호수는 운다
                case Scene.Away:
                {
                    u = R(t, 5f);
                    float a = Mathf.Lerp(200, 340, u) * Mathf.Deg2Rad;
                    p.Crescent(Ink.A(High, Span(u, 0, 1, .10f)), 66 + Mathf.Cos(a) * 52, 40 + Mathf.Sin(a) * 34, 7);
                    p.Arc(Ink.A(Low, .18f), 1.1f, 66, 40, 52, 34, 200, 340);
                    SignAt(p, Sign.Time, 66, 23, 19, Low, Mathf.Floor(u * 2) * 180 + 180 * E(K(R(u, .5f), .83f, 1)));
                    for (int i = 0; i < 4; i++) p.Flower(i, 20 + i * 30.7f, i % 2 == 0 ? 48 : 55, 16, .75f * Hit(R(u + i * .07f, .25f), .05f, .3f));
                    int got = Mathf.FloorToInt(u * 11);
                    for (int i = 0; i < got; i++) p.Dot(Ink.A(High, Back(u)), 34 + i * 6.4f, 61, 2.1f);
                    break;
                }

                // 두 물결이 겹칠 때마다 맥이 더 많이 찬다. 앞은 이제까지, 뒤는 별을 켠 뒤다
                case Scene.Fill:
                {
                    u = R(t, 5f);
                    float full = .10f, lit = 0;
                    for (int i = 0; i < 2; i++)
                    {
                        float at = .03f + i * .44f;
                        var c = i == 0 ? Low : High;
                        p.Ring(c, 20, 52, K(u, at, at + .22f), 50, 1.9f);
                        p.Ring(c, 112, 52, K(u, at, at + .22f), 50, 1.9f);
                        lit = Max(lit, Hit(u, at + .16f, .12f));
                        int n = i == 0 ? 1 : 4;
                        for (int j = 0; j < n; j++)
                        {
                            float d = K(u, at + .17f + j * .025f, at + .28f + j * .025f), to = 16 + 100 * (i == 0 ? .16f : .32f + j * .16f);
                            if (d > 0 && d < 1) p.Dot(c, Mathf.Lerp(66, to, E(d)), Mathf.Lerp(40, 13, d), 2.6f);
                        }
                        full += (i == 0 ? .14f : .62f) * E(K(u, at + .26f, at + .36f));
                    }
                    p.Dot(Ink.A(Low, .8f * lit), 20, 52, 2);
                    p.Dot(Ink.A(Low, .8f * lit), 112, 52, 2);
                    p.Flower(0, 66, 54, 22, lit);
                    p.Beat(Ink.A(Low, .26f), 1.4f, 16, 12, 100, 8, 1, t);
                    p.Beat(u > .74f ? High : Ink.A(Low, .85f), 2.5f, 16, 12, 100, 8, full * K(u, 0, .04f) * (1 - K(u, .96f, 1)), t);
                    p.Spark(High, 102, 12, 13, K(u, .82f, .95f));
                    break;
                }

                // 연꽃 값이 싸진다
                case Scene.Cheap:
                {
                    u = R(t, 4.4f);
                    for (int i = 0; i < 2; i++)
                    {
                        float x = i == 0 ? 36 : 98, at = i == 0 ? .08f : .50f;
                        int n = i == 0 ? 5 : 1;
                        for (int j = 0; j < n; j++)
                        {
                            float d = K(u, at + j * .03f, at + .20f + j * .03f);
                            p.Dot(Ink.A(High, (1 - .999f * K(d, .85f, 1)) * K(u, 0, .05f)), x + (j - (n - 1) * .5f) * 7 * (1 - d), Mathf.Lerp(11, 44, d * d), 2.7f);
                        }
                        float k = Pop(K(u, at + .20f, at + .42f)) * (1 - K(u, .95f, 1));
                        if (k < .5f) p.Dashes(Ink.A(Low, .4f), 1, x, 51, 13, 5.4f, 12);
                        if (k > .02f) p.Flower(0, x, 51, 25 * k, Hit(u, at + .24f, .3f));
                    }
                    p.Arrow(Ink.A(Low, .6f), 1.8f, 60, 40, 72, 40, 4);
                    break;
                }

                // 같은 꽃을 심을 때마다 고리가 한 눈씩 차고, 다 차면 그 음이 크게 오른다
                case Scene.Milestone:
                {
                    u = R(t, 5f);
                    float n = 10 * K(u, .03f, .58f), off = 1 - K(u, .94f, 1), up = Pop(K(u, .60f, .76f)) * off;
                    p.Oval(Ink.A(Low, .22f), 2.6f, 66, 24, 19, 19);
                    if (n >= 1) p.Arc(Ink.A(High, off), 3, 66, 24, 19, 19, -90, -90 + 36 * Mathf.Min(9.99f, Mathf.Floor(n)));
                    for (int i = 0; i < 10; i++)
                    {
                        float a = (i * 36 - 90) * Mathf.Deg2Rad, k = Pop(Mathf.Clamp01(n - i)) * off;
                        p.Line(Palette.Ground, 1.4f, 66 + Mathf.Cos(a) * 17, 24 + Mathf.Sin(a) * 17, 66 + Mathf.Cos(a) * 21, 24 + Mathf.Sin(a) * 21);
                        if (k > .02f) p.Flower(0, 12 + i * 12, i % 2 == 0 ? 58 : 63, 11.5f * k, .15f + .85f * Max(Mathf.Exp((i - n) * 2), Hit(u, .60f, .25f)));
                    }
                    p.Flower(0, 66, 33, 19 + 9 * up, .15f + .85f * up);
                    p.Spark(High, 66, 24, 32, K(u, .58f, .78f), 12);
                    p.Motes(66, 12, 4, K(u, .62f, .94f), High);
                    break;
                }

                // 손님이 더 자주 온다
                case Scene.Guest:
                {
                    u = R(t, 4.6f);
                    for (int i = 0; i < 2; i++)
                    {
                        float at = .10f + i * .34f, k = K(u, at - .10f, at + .46f), x = Mathf.Lerp(-12, 146, k), y = 26 - Mathf.Sin(k * Mathf.PI) * 9 + i * 7;
                        bool met = x > 66;
                        if (k > 0 && k < 1) p.Wings(met ? High : Low, x, y, met ? 1.15f : 1, t + i);
                        float hit = at - .10f + .56f * 78 / 158f;
                        p.Ring(High, 66, 50, K(u, hit - .12f, hit + .14f), 38, 2);
                        p.Spark(High, 66, 20 + i * 7, 15, K(u, hit, hit + .16f));
                        p.Motes(66 + (i == 0 ? -16 : 16), 40, 3, K(u, hit + .02f, hit + .30f), High);
                    }
                    p.Flower(0, 66, 53, 20, Max(Hit(u, .15f), Hit(u, .49f)));
                    break;
                }

                // 맥놀이가 더 커진다 / 더 오래간다. 앞은 이제까지, 뒤는 별을 켠 뒤다
                case Scene.FeverUp:
                case Scene.FeverLong:
                {
                    bool tall = scene == Scene.FeverUp;
                    u = R(t, 5.4f);
                    float cut = tall ? .45f : .30f;
                    bool more = u >= cut;
                    float v = more ? (u - cut) / (1 - cut) : u / cut, edge = .10f / (more ? 1 - cut : cut) * .5f;
                    float hot = Span(v, .06f, .90f, edge), big = more && tall ? 1 : 0;
                    p.Beat(Ink.A(Low, .24f), 1.3f, 22, 12, 88, 7, 1, t);
                    if (hot > 0) p.Beat(Ink.A(High, hot), 2.4f, 22, 12, 88, 6 + 5 * big, 1 - K(v, .06f, .90f), t * 2);
                    for (int i = 0; i < 5; i++)
                    {
                        float x = 18 + i * 24, y = i % 2 == 0 ? 51 : 58, beat = .55f + .45f * Mathf.Sin(t * 9 - i * 1.2f);
                        if (hot > 0) p.Ring(more ? High : Low, x, y, R(t + i * .13f, .7f), 13 + 9 * big, 1.5f + big * .6f);
                        p.Flower(i, x, y, 15 + (2 + 7 * big) * hot, hot * beat);
                    }
                    break;
                }

                // 악기의 단이 오를 때마다 온 호수가 더 크게 운다
                case Scene.Band:
                {
                    u = R(t, 4.6f);
                    float sum = 0, off = 1 - K(u, .94f, 1);
                    for (int i = 0; i < 4; i++)
                    {
                        float at = .05f + i * .17f, x = 21 + i * 30, lit = Hit(u, at, .14f), up = Pop(K(u, at, at + .10f)) * off;
                        sum += E(K(u, at + .06f, at + .14f)) * off;
                        SignAt(p, Sign.WindBell + i, x, 13, 21 + 3 * lit, Color.Lerp(Ink.A(Low, .65f), High, lit));
                        p.Dot(High, x - 4, 29, 2.2f);
                        p.Oval(Ink.A(High, .5f), 1.1f, x + 4, 29, 2.2f, 2.2f);
                        if (up > .02f) p.Dot(High, x + 4, 29, 2.8f * up);
                        p.Ring(High, 66, 54, K(u, at + .05f, at + .24f), 58, 1.8f);
                    }
                    for (int i = 0; i < 3; i++) p.Flower(i == 1 ? 0 : i == 0 ? 1 : 2, 32 + i * 34, i == 1 ? 58 : 55, 13 + sum * 2.4f, .15f + sum * .2f);
                    break;
                }

                // ─── 손 ───
                case Scene.Heavy:
                {
                    u = R(t, 3.8f);
                    float k = K(u, .14f, .46f);
                    if (k > 0 && u < .48f) p.Oval(Ink.A(High, .95f), 1.6f + 1.8f * k, 58, 46, Mathf.Lerp(28, 7, k), Mathf.Lerp(28, 7, k) * Pen.Flat);
                    for (int j = 0; j < 3; j++) p.Ring(High, 58, 46, K(u, .48f + j * .04f, .82f + j * .04f), 82, 2.6f - j * .5f);
                    for (int j = 0; j < 4; j++) p.Flower(j % 2, j < 2 ? 14 + j * 20 : 60 + j * 18, j % 2 == 0 ? 52 : 40, 17, Hit(u, .53f + (j == 1 ? 0 : .05f), .16f));
                    p.At(0, 0, 1, Span(u, .02f, .62f, .06f)).Hand(60, 45, .48f, u < .14f ? K(u, .08f, .14f) : u < .48f ? 1 : 1 - K(u, .48f, .52f));
                    break;
                }

                // 겹친 물결이 맥을 채우고, 찬 맥을 터뜨리면 온 호수가 함께 커진다
                case Scene.Fever:
                {
                    u = R(t, 6.6f);
                    float hot = Span(u, .55f, .97f, .04f), full = 0, meet = 0;
                    for (int i = 0; i < 3; i++)
                    {
                        float at = .01f + i * .14f, d = K(u, at + .13f, at + .20f);
                        p.Ring(Low, 18, 51, K(u, at, at + .18f), 54, 1.7f);
                        p.Ring(Low, 114, 51, K(u, at, at + .18f), 54, 1.7f);
                        meet = Max(meet, Hit(u, at + .13f, .06f));
                        if (d > 0 && d < 1) p.Dot(High, Mathf.Lerp(66, 40 + i * 26, E(d)), Mathf.Lerp(40, 11, d), 2.8f);
                        full += E(K(u, at + .18f, at + .23f)) / 3;
                    }
                    if (u >= .55f) full = 1 - K(u, .58f, .97f);
                    for (int i = 1; i < 3; i++) p.Line(Ink.A(full * 3 > i - .1f ? High : Low, .6f), 1.2f, 26 + i * 80 / 3f, 3, 26 + i * 80 / 3f, 19);
                    p.Beat(Ink.A(Low, .28f), 1.3f, 26, 11, 80, 7, 1, t);
                    p.Beat(High, 2.4f, 26, 11, 80, 7 + 3 * hot, full, t * (1 + hot));
                    for (int i = 0; i < 5; i++)
                    {
                        float x = 18 + i * 24, y = i % 2 == 0 ? 51 : 58, beat = .55f + .45f * Mathf.Sin(t * 9 - i * 1.2f);
                        if (hot > 0) p.Ring(High, x, y, R(t + i * .13f, .7f), 18, 1.6f);
                        p.Flower(i, x, y, 16 + 6 * hot, Mathf.Lerp(i == 2 ? meet : i % 4 == 0 ? .5f * Hit(R(u, .14f), .07f, .3f) * Span(u, 0, .46f) : 0, beat, hot));
                    }
                    p.Spark(High, 66, 11, 30, K(u, .53f, .66f), 12);
                    Tap(p, 88, 13, u, .53f, .38f);
                    break;
                }

                // 연꽃이 물에 풀리고 여운꽃 하나가 남는다
                case Scene.Kindle: // 여운을 부어 별을 켜면 그 별이 호수를 키운다
                {
                    float v = R(t, 4.6f), off = 1 - K(v, .94f, 1), fly = K(v, .08f, .36f), lit = Pop(K(v, .36f, .46f)) * off, grow = Pop(K(v, .62f, .76f)) * off;
                    float[] q = { 20, 15, 40, 9, 60, 18, 84, 12, 108, 20 };
                    p.Poly(Ink.A(Low, .60f), 1.5f, q[0], q[1], q[2], q[3], q[4], q[5]);
                    p.Poly(Ink.A(Low, .20f + .40f * lit), 1.5f, q[4], q[5], q[6], q[7]);
                    p.Poly(Ink.A(Low, .20f), 1.5f, q[6], q[7], q[8], q[9]);
                    for (int i = 0; i < 5; i++)
                    {
                        float on = i < 3 ? 1 : i == 3 ? lit : 0;
                        if (on < .5f) p.Oval(Ink.A(Low, .6f), 1.3f, q[i * 2], q[i * 2 + 1], 2.6f, 2.6f);
                        else p.Dot(High, q[i * 2], q[i * 2 + 1], 3.4f * on);
                    }
                    p.Spark(High, q[6], q[7], 13, K(v, .36f, .52f));
                    if (fly < 1 && off > 0) SignAt(p, Sign.Glow, Mathf.Lerp(34, q[6], E(fly)), Mathf.Lerp(47, q[7], E(fly)), Mathf.Lerp(19, 11, fly) * K(v, 0, .06f), p.Hue(5));
                    float beam = Span(v, .48f, .70f, .05f), to = Mathf.Lerp(18, 40, K(v, .48f, .60f));
                    if (beam > 0) p.Line(Ink.A(High, .8f * beam), 1.8f, 84, 18, 84, to);
                    p.Ring(High, 84, 55, K(v, .62f, .86f), 34, 2);
                    p.Flower(0, 84, 55, 17 + 9 * grow, .15f + .75f * grow);
                    p.Motes(84, 34, 3, K(v, .64f, .92f), High);
                    break;
                }
                // 정간을 위에서 아래로 짚어 가면 그 줄의 꽃이 운다. 빈 칸에서는 쉰다
                case Scene.Song:
                {
                    u = R(t, 4.8f);
                    const float Top = 4, High_ = 14.5f;
                    int row = Mathf.Min(3, (int)(u * 4));
                    p.Area(High, 12, Top + row * High_, 38, Top + row * High_, 38, Top + (row + 1) * High_, 12, Top + (row + 1) * High_);
                    for (int i = 0; i < 4; i++)
                    {
                        float y = Top + (i + .5f) * High_, at = i / 4f + .015f;
                        if (i > 0) p.Line(Ink.A(Low, .7f), 1, 12, Top + i * High_, 38, Top + i * High_);
                        if (i == 2) continue;
                        p.Dot(i == row ? Palette.Ground : High, 25, y, 3.6f);
                        float x = i == 0 ? 60 : i == 1 ? 88 : 116, z = i == 1 ? 40 : 52;
                        p.Ring(High, x, z, K(u, at, Mathf.Min(1, at + .24f)), 26, 1.9f);
                        p.Flower(i == 3 ? 2 : i, x, z, 23, Hit(u, at, .11f));
                        p.Motes(x, z - 18, 2, K(u, at + .01f, Mathf.Min(1, at + .26f)), High);
                    }
                    p.Poly(High, 2, 12, Top, 38, Top, 38, Top + 4 * High_, 12, Top + 4 * High_, 12, Top);
                    break;
                }

                case Scene.Rest:
                {
                    u = R(t, 5.4f);
                    var glow = p.Hue(5);
                    float calm = E(K(u, .10f, .46f)) * (1 - K(u, .95f, 1));
                    p.Crescent(Ink.A(High, calm), 66, Mathf.Lerp(24, 11, calm), 7);
                    for (int i = 0; i < 6; i++)
                    {
                        float x = 10 + i * 22.4f, y = i % 2 == 0 ? 50 : 57, k = K(u, .08f + i * .02f, .42f + i * .02f);
                        if (k < 1) p.At(0, 0, 1, (1 - k) * K(u, 0, .05f)).Flower(i % 5, x, y, 18, .7f * (1 - k));
                        if (k > 0 && k < 1) p.Dot(Ink.A(glow, Mathf.Min(1, (1 - k) * 4)), Mathf.Lerp(x, 66, E(k)), y - 8 - 12 * Mathf.Sin(k * Mathf.PI), 2.4f);
                    }
                    float born = Pop(K(u, .46f, .66f)) * (1 - K(u, .95f, 1));
                    if (born > .02f) p.Flower(5, 66, 53, 26 * born, .5f + .5f * Hit(u, .50f, .3f));
                    p.Ring(glow, 66, 53, K(u, .50f, .84f), 56, 1.8f);
                    break;
                }
            }
        }
    }
}
