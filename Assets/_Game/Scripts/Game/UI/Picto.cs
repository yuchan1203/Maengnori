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
        Heavy, Path, Fever, Rest, Kindle
    }

    /// <summary>그림 풀이를 돌리는 요소. 보이는 동안만 다시 그린다.</summary>
    public sealed class Picto : VisualElement
    {
        /// <summary>한 장면의 눈금.</summary>
        /// <summary>그림 칸. 아래의 Foot는 누르는 손의 소매가 잘리지 않게 두는 자리다.</summary>
        public const float W = 132, H = 64, Foot = 6;

        Scene _scene;
        int _tone;
        float _t;

        public Picto(Scene scene = Scene.Clear, int tone = 0)
        {
            _scene = scene;
            _tone = tone;
            pickingMode = PickingMode.Ignore;
            AddToClassList("picto");
            generateVisualContent += Draw;
            schedule.Execute(s =>
            {
                if (contentRect.width < 4) return;
                _t += Mathf.Min(0.1f, s.deltaTime * 0.001f);
                MarkDirtyRepaint();
            }).Every(33);
        }

        /// <summary>장면을 바꾸면 처음부터 다시 돈다.</summary>
        public void Set(Scene scene, int tone = 0)
        {
            if (_scene == scene && _tone == tone) return;
            _scene = scene;
            _tone = tone;
            _t = 0;
            MarkDirtyRepaint();
        }

        /// <summary>시험용. 한 순간을 붙들어 그린다.</summary>
        public void Freeze(float t) => _t = t;

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height, s = Mathf.Min(w / W, h / (H + Foot));
            if (s < 0.05f) return;
            Scenes.Draw(new Pen(ctx, new Vector2((w - W * s) * 0.5f, (h - (H + Foot) * s) * 0.5f), s), _scene, _tone, _t);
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

        static readonly Color Gold = Palette.Gold, Paper = Palette.Paper, Red = Palette.Vermilion;

        // ─── 때 ───────────────────────────────────────────────────────

        static float R(float t, float period) => Mathf.Repeat(t / period, 1);
        static float K(float u, float a, float b) => Mathf.Clamp01((u - a) / (b - a));
        static float E(float k) => k * k * (3 - 2 * k);
        /// <summary>울린 순간 켜졌다가 사위는 빛.</summary>
        static float Hit(float u, float at, float fall = 0.12f) => u < at ? 0 : Mathf.Exp(-(u - at) / fall);
        static float Span(float u, float a, float b, float edge = 0.05f) => Mathf.Clamp01((u - a) / edge) * Mathf.Clamp01((b - u) / edge);
        /// <summary>튀어 오르며 돋는 크기.</summary>
        static float Pop(float k) => k <= 0 ? 0 : 1 - Mathf.Exp(-k * 6) * Mathf.Cos(k * 9);
        static float Max(float a, float b) => a > b ? a : b;

        // ─── 자주 쓰는 움직임 ─────────────────────────────────────────

        static void Tap(in Pen p, float x, float y, float u, float at, float s = 0.44f)
        {
            float near = Span(u, at - 0.12f, at + 0.17f, 0.07f);
            if (near <= 0) return;
            float press = u < at ? E(K(u, at - 0.06f, at)) : 1 - E(K(u, at + 0.04f, at + 0.12f));
            p.At(0, 0, 1, near).Hand(x, y, s, press);
        }

        static void Water(in Pen p)
        {
            var c = Ink.A(Palette.Frost, 0.13f);
            p.Line(c, 1, 6, 40, 20, 40);
            p.Line(c, 1, 110, 37, 126, 37);
            p.Line(c, 1, 50, 59, 66, 59);
            p.Line(c, 1, 92, 60, 100, 60);
        }

        /// <summary>쉬는 연꽃이 깨어나기까지 남은 때.</summary>
        static void Rest(in Pen p, float x, float y, float r, float k, Color c)
        {
            p.Oval(Ink.A(Paper, 0.20f), 2.2f, x, y, r, r);
            if (k > 0.01f) p.Arc(c, 2.4f, x, y, r, r, -90, -90 + 360 * Mathf.Min(0.999f, k));
        }

        // 맞는 길과 빗나간 길. 누구나 아는 동그라미와 가위표로 나눈다
        static void Mark(in Pen p, float x, float y, float good, float bad)
        {
            if (good > 0.02f)
            {
                p.Glow(Ink.A(Gold, 0.6f * good), x, y, 13, 13);
                p.Oval(Ink.A(Gold, good), 2.6f, x, y, 5.6f, 5.6f);
            }
            if (bad > 0.02f) p.Cross(Ink.A(Red, bad), x, y, 4.4f, 2.4f);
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

        // ─── 장면 ─────────────────────────────────────────────────────

        public static void Draw(in Pen p, Scene scene, int tone, float t)
        {
            float u;
            Water(p);
            switch (scene)
            {
                // 한 송이가 우는 크기가 두 배로 커진다
                case Scene.Clear:
                {
                    u = R(t, 3.4f);
                    Color c = tone == 0 ? Gold : Palette.Tones[tone];
                    p.Ring(Ink.A(c, 0.7f), 66, 47, K(u, .05f, .36f), 22);
                    for (int i = 0; i < 3; i++) p.Ring(c, 66, 47, K(u, .48f + i * .05f, .84f + i * .05f), 52, 2.1f);
                    p.Flower(tone, 66, 47, 27, Max(.55f * Hit(u, .05f), Hit(u, .48f, .2f)));
                    p.Motes(66, 27, 1, K(u, .07f, .42f), c);
                    p.Motes(66, 25, 2, K(u, .50f, .97f), c);
                    break;
                }

                // 저절로 울 때보다 손으로 두드릴 때 크게 운다
                case Scene.Strike:
                    u = R(t, 3.8f);
                    p.Ring(Paper, 62, 47, K(u, .04f, .30f), 20);
                    p.Ring(Gold, 62, 47, K(u, .55f, .86f), 44, 2.4f);
                    p.Ring(Gold, 62, 47, K(u, .60f, .91f), 44, 1.6f);
                    p.Flower(0, 62, 47, 26, Max(.45f * Hit(u, .04f), Hit(u, .55f, .2f)));
                    p.Motes(62, 27, 1, K(u, .06f, .36f), Gold);
                    p.Motes(62, 24, 4, K(u, .57f, .97f), Gold);
                    p.Spark(Paper, 62, 42, 15, K(u, .55f, .72f));
                    Tap(p, 64, 45, u, .55f, .48f);
                    break;

                // 닿지 않던 연꽃까지 물결이 닿는다
                case Scene.Wide:
                {
                    u = R(t, 4.2f);
                    Color c = Palette.Tones[tone];
                    float reach = Mathf.Lerp(25, 43, E(K(u, .40f, .52f)));
                    p.Dashes(Ink.A(Paper, .5f), 1.3f, 28, 47, reach, reach * Pen.Flat, 18);
                    float grow = Span(u, .38f, .56f, .05f);
                    if (grow > 0)
                    {
                        p.Tip(Ink.A(Gold, grow), 28 + reach + 5, 47, 3.4f, 0);
                        p.Tip(Ink.A(Gold, grow), 28, 47 - reach * Pen.Flat - 4, 3.0f, -90);
                    }
                    p.Ring(c, 28, 47, K(u, .06f, .34f), 25, 2);
                    p.Ring(c, 28, 47, K(u, .58f, .82f), 43, 2);
                    p.Ring(c, 68, 47, K(u, .69f, .93f), 43, 2);
                    p.Flower(tone, 28, 47, 22, Max(Hit(u, .06f), Hit(u, .58f)));
                    p.Flower(tone, 68, 47, 22, Hit(u, .69f));
                    p.Flower(tone, 108, 47, 22, Hit(u, .80f));
                    break;
                }

                // 쉬는 때가 점점 짧아진다
                case Scene.Breath:
                {
                    u = R(t, 5f);
                    float[] at = { .02f, .40f, .60f, .75f, .88f };
                    float lit = 0, rest = 0;
                    for (int i = 0; i < at.Length; i++)
                    {
                        if (u < at[i]) continue;
                        lit = Hit(u, at[i], .06f);
                        rest = K(u, at[i], i + 1 < at.Length ? at[i + 1] : 1.02f);
                        p.Ring(Gold, 66, 46, K(u, at[i], at[i] + .16f), 40, 1.8f);
                    }
                    Rest(p, 66, 35, 23, rest, Gold);
                    p.Flower(0, 66, 47, 26, lit);
                    break;
                }

                // 두 물결이 한꺼번에 닿으면 훨씬 크게 울고 맥이 찬다
                case Scene.Overlap:
                {
                    u = R(t, 4.4f);
                    p.Ring(Paper, 22, 48, K(u, .03f, .30f), 48, 1.8f);
                    p.Ring(Paper, 22, 48, K(u, .46f, .73f), 48, 2);
                    p.Ring(Paper, 110, 48, K(u, .46f, .73f), 48, 2);
                    p.Dot(Ink.A(Paper, .8f * Hit(u, .03f) + .8f * Hit(u, .46f)), 22, 48, 2);
                    p.Dot(Ink.A(Paper, .8f * Hit(u, .46f)), 110, 48, 2);
                    p.Ring(Gold, 66, 48, K(u, .62f, .92f), 34, 2.2f);
                    p.Flower(0, 66, 48, 24, Max(.4f * Hit(u, .19f), Hit(u, .62f, .16f)));
                    p.Motes(66, 31, 1, K(u, .20f, .42f), Gold);
                    p.Motes(66, 29, 4, K(u, .63f, .96f), Gold);
                    float full = .30f + .06f * E(K(u, .20f, .30f)) + .38f * E(K(u, .62f, .78f));
                    p.Beat(Ink.A(Paper, .28f), 1.2f, 36, 8.5f, 60, 6, 1, t);
                    p.Beat(Gold, 1.9f, 36, 8.5f, 60, 6, full, t);
                    break;
                }

                // 함께 우는 꽃이 많을수록 점점 커진다
                case Scene.Ensemble:
                    u = R(t, 4f);
                    for (int i = 0; i < 7; i++)
                    {
                        float at = .04f + i * .085f, x = 12 + i * 18, s = 14 + i * 2.1f, y = 50 - Mathf.Sin(i / 6f * Mathf.PI) * 5;
                        p.Ring(Gold, x, y, K(u, at, at + .22f), 13 + i * 3, 1.5f);
                        p.Flower(0, x, y, s, Hit(u, at, .15f + i * .015f));
                        p.Motes(x, y - s * .7f, 1 + i / 2, K(u, at + .01f, at + .33f), Gold);
                    }
                    break;

                // 낳는 차례로 이어질수록 커진다
                case Scene.Harmony:
                    u = R(t, 4.2f);
                    for (int i = 0; i < 5; i++)
                    {
                        float at = .06f + i * .13f, x = 14 + i * 26;
                        p.Ring(Palette.Tones[i], x, 49, K(u, at, at + .24f), 16 + i * 4, 1.7f);
                        if (i < 4) p.Arrow(Ink.A(Paper, .25f + .75f * Hit(u, at + .06f, .3f)), 1.3f, x + 9.5f, 57.5f, x + 15.5f, 57.5f, 2.8f);
                        p.Flower(i, x, 49, 19, Hit(u, at, .17f));
                        p.Motes(x, 34, i + 1, K(u, at + .01f, at + .36f), Palette.Tones[i]);
                    }
                    break;

                // 고리를 돌 때마다 쌓이는 층이 하나 더 허락된다
                case Scene.Loop:
                {
                    u = R(t, 5f);
                    p.Oval(Ink.A(Paper, .22f), 1.4f, 66, 38, 46, 19);
                    float turn = u * 3 * 360 - 90;
                    p.Arc(Gold, 2.6f, 66, 38, 46, 19, turn - 50, turn);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = -90 + i * 72, d = Mathf.Repeat(turn - a, 360) / 360f;
                        p.Flower(i, 66 + Mathf.Cos(a * Mathf.Deg2Rad) * 46, 41 + Mathf.Sin(a * Mathf.Deg2Rad) * 19, 17, Mathf.Exp(-d * 7));
                    }
                    int full = Mathf.Min(4, 1 + Mathf.FloorToInt(u * 4.2f));
                    bool more = u > .80f;
                    Pips(p, 66 - (more ? 4 : 0), 38, full, 4, Paper, 8);
                    if (more)
                    {
                        p.Dot(Gold, 82, 38, 3.2f * Pop(K(u, .80f, .92f)));
                        p.Spark(Gold, 82, 38, 9, K(u, .80f, .95f), 6);
                    }
                    break;
                }

                // 바람이 가장 오래 쉰 꽃을 찾아가 울린다
                case Scene.WindBell:
                {
                    u = R(t, 5.4f);
                    float[] x = { 58, 86, 114 }, y = { 50, 42, 52 }, at = { .12f, .44f, .76f };
                    p.Curve(Ink.A(Paper, .5f), 2, 2, 8, 14, 8.4f, 26, 6.8f, 38, 3);
                    float swing = Mathf.Sin(t * 5.2f) * 9;
                    var bell = p.At(20, 8, 1, 1, swing);
                    bell.Line(Paper, 1, 0, 0, 0, 3);
                    bell.Bell(Paper, 1.6f, 0, 4, .86f);
                    bell.Line(Paper, 1, 0, 16, 0, 21);
                    bell.Blob(Gold, -6, 24, 0, 21, 5, 24, 0, 27, -6, 24);
                    bell.Area(Gold, 4, 24, 8.4f, 21.4f, 8.4f, 26.6f);
                    for (int i = 0; i < 3; i++)
                    {
                        float k = K(u, at[i] - .11f, at[i]), a = Span(u, at[i] - .12f, at[i] + .05f, .05f);
                        if (a > 0)
                        {
                            float hx = Mathf.Lerp(30, x[i] - 4, E(k)), hy = Mathf.Lerp(20, y[i] - 8, E(k));
                            p.Curve(Ink.A(Palette.Frost, .9f * a), 1.7f, hx - 18, hy - 5, hx - 11, hy - 1, hx - 5, hy - 4, hx, hy);
                            p.Curve(Ink.A(Palette.Frost, .55f * a), 1.3f, hx - 15, hy + 1, hx - 9, hy + 4, hx - 4, hy + 1);
                        }
                        p.Ring(Paper, x[i], y[i], K(u, at[i], at[i] + .24f), 26, 1.7f);
                        // 다음 차례가 올 때까지 천천히 어두워진다
                        p.Flower(0, x[i], y[i], 20, Mathf.Exp(-Mathf.Repeat(u - at[i], 1) * 2.6f));
                    }
                    break;
                }

                case Scene.Rain:
                {
                    SignAt(p, Sign.CloudGong, 66, 11, 26, Paper);
                    float[] x = { 22, 44, 66, 88, 110 }, y = { 50, 56, 47, 56, 50 };
                    for (int i = 0; i < 5; i++)
                    {
                        u = R(t + i * .53f, 1.55f);
                        float k = K(u, 0, .42f), fall = Mathf.Lerp(18, y[i] - 6, k * k), lean = (1 - k) * 5;
                        if (k < 1) p.Line(Palette.Tones[2], 1.8f, x[i] + lean + 1, fall - 6, x[i] + lean, fall);
                        p.Ring(Palette.Tones[2], x[i], y[i], K(u, .42f, .95f), 15, 1.6f);
                        p.Flower(i == 2 ? 0 : i % 3, x[i], y[i], 17, Hit(u, .42f, .24f));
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
                        p.Ring(Palette.Tones[4], x[i], 43 + Mathf.Sin(at * 11) * 6, K(u, at, at + .30f), 24, 1.6f);
                        p.Flower(i % 3, x[i], y[i], 18, Hit(u, at + .03f, .16f));
                    }
                    p.Carp(hx, hy, 1.35f, Mathf.Cos(u * 11) * 22, t);
                    break;
                }

                // 북소리 하나가 온 호수를 차례로 지난다
                case Scene.Drum:
                    u = R(t, 3.2f);
                    for (int i = 0; i < 3; i++) p.Ring(Gold, 22, 48, K(u, .06f + i * .05f, .74f + i * .05f), 128, 2.4f - i * .5f);
                    SignAt(p, Sign.Drum, 20, 27, 34 + 5 * Hit(u, .06f, .05f), Paper);
                    for (int i = 0; i < 4; i++) p.Flower(i % 4, 52 + i * 22, i % 2 == 0 ? 52 : 44, 19, Hit(u, .13f + i * .055f, .16f));
                    break;

                // ─── 돌 ───
                case Scene.StoneAny:
                {
                    u = R(t, 3f);
                    int n = Mathf.FloorToInt(t / 3f) % 3;
                    float hit = Hit(u, .36f, .12f), crack = (n + (u > .36f ? 1 : 0)) / 3f;
                    p.Ring(Gold, 34, 50, K(u, .16f, .56f), 66, 2);
                    p.Flower(0, 34, 50, 24, Hit(u, .16f, .18f));
                    p.Stone(98, 55, 29, crack, hit);
                    p.Spark(Gold, 98, 38, 20, K(u, .36f, .56f));
                    Tap(p, 36, 48, u, .14f, .46f);
                    break;
                }

                // 달그림자가 돌에 닿아 있을 때만 금이 간다
                case Scene.StoneMoon:
                {
                    u = R(t, 5.6f);
                    float slide = E(K(u, .42f, .58f)), mx = Mathf.Lerp(22, 94, slide);
                    var moon = new Color(1, .94f, .78f);
                    p.Area(Ink.A(moon, .07f), mx - 5, 10, mx + 5, 10, mx + 25, 54, mx - 25, 54);
                    p.Glow(Ink.A(moon, .85f), mx, 54, 32, 12);
                    p.Glow(Ink.A(moon, .6f), mx, 8, 14, 14);
                    p.Dot(moon, mx, 8, 6);
                    p.Ring(Paper, 56, 52, K(u, .06f, .30f), 50, 1.8f);
                    p.Ring(Gold, 56, 52, K(u, .62f, .86f), 50, 2);
                    p.Flower(1, 56, 52, 20, Max(Hit(u, .06f), Hit(u, .62f)));
                    float good = Hit(u, .71f, .14f);
                    p.Stone(96, 56, 26, u > .71f ? 1 : 0, good);
                    p.Spark(Gold, 96, 40, 18, K(u, .71f, .86f));
                    Mark(p, 122, 12, Span(u, .71f, .97f), Span(u, .15f, .38f));
                    break;
                }

                // 물결 여럿이 한꺼번에 닿아야 금이 간다
                case Scene.StoneOverlap:
                {
                    u = R(t, 5f);
                    float[] x = { 18, 114, 36, 96 }, y = { 54, 54, 28, 28 };
                    p.Ring(Paper, x[0], y[0], K(u, .06f, .32f), 54, 1.8f);
                    for (int i = 0; i < 4; i++) p.Ring(Gold, x[i], y[i], K(u, .54f, .80f), i < 2 ? 54 : 42, 2);
                    for (int i = 2; i < 4; i++) p.Flower(i - 1, x[i], y[i], 16, Hit(u, .54f));
                    p.Stone(66, 57, 27, u > .66f ? 1 : 0, Hit(u, .66f, .14f));
                    for (int i = 0; i < 2; i++) p.Flower(i * 3, x[i], y[i], 19, Max(i == 0 ? Hit(u, .06f) : 0, Hit(u, .54f)));
                    p.Spark(Gold, 66, 40, 20, K(u, .66f, .82f));
                    Mark(p, 66, 9, Span(u, .67f, .97f), Span(u, .19f, .44f));
                    break;
                }

                // 두 단 넘게 이어진 물결에만 금이 간다
                case Scene.StoneStreak:
                {
                    u = R(t, 5.6f);
                    float[] at = { .50f, .57f, .64f };
                    p.Ring(Palette.Tones[2], 62, 50, K(u, .06f, .30f), 48, 1.8f);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = 14 + i * 24;
                        p.Ring(Palette.Tones[i], x, 50, K(u, at[i], at[i] + .24f), i == 2 ? 48 : 28, 2);
                        if (i < 2) p.Arrow(Ink.A(Gold, .22f + .78f * Hit(u, at[i] + .04f, .35f)), 1.6f, x + 8.5f, 59.5f, x + 15, 59.5f, 3.2f);
                    }
                    for (int i = 0; i < 3; i++) p.Flower(i, 14 + i * 24, 50, 19, Max(i == 2 ? Hit(u, .06f) : 0, Hit(u, at[i], .16f)));
                    p.Stone(102, 56, 26, u > .73f ? 1 : 0, Hit(u, .73f, .14f));
                    p.Spark(Gold, 102, 40, 18, K(u, .73f, .88f));
                    Mark(p, 122, 12, Span(u, .73f, .98f), Span(u, .15f, .40f));
                    break;
                }

                // 맥놀이가 일어난 동안에만 깊게 금이 간다
                case Scene.StoneFever:
                {
                    u = R(t, 5.4f);
                    float hot = Span(u, .46f, .97f, .06f);
                    if (hot > 0)
                    {
                        p.Glow(Ink.A(Red, .42f * hot), 66, 36, 78, 40);
                    }
                    p.Beat(Ink.A(Paper, .30f), 1.2f, 22, 9, 74, 2 + 6 * hot, 1, t);
                    if (hot > 0) p.Beat(Ink.A(Red, hot), 2.3f, 22, 9, 74, 7, 1, t * 2);
                    p.Ring(Paper, 38, 50, K(u, .08f, .32f), 60, 1.8f);
                    for (int i = 0; i < 2; i++) p.Ring(Gold, 38, 50, K(u, .60f + i * .04f, .84f + i * .04f), 60, 2.2f);
                    p.Flower(4, 38, 50, 23, Max(.6f * Hit(u, .08f), Hit(u, .60f, .2f)));
                    p.Stone(98, 56, 28, u > .70f ? 1 : u > .18f ? .2f : 0, Hit(u, .70f, .14f));
                    p.Spark(Gold, 98, 39, 20, K(u, .70f, .86f));
                    Mark(p, 122, 12, Span(u, .70f, .97f), Span(u, .18f, .42f));
                    break;
                }

                // ─── 음의 결 ───
                // 궁 한 송이마다 다른 모든 음이 조금씩 커진다
                case Scene.Root:
                {
                    u = R(t, 3.6f);
                    float up = E(K(u, .16f, .34f)) * (1 - K(u, .92f, 1));
                    for (int i = 1; i < 5; i++)
                    {
                        float x = i == 1 ? 16 : i == 2 ? 40 : i == 3 ? 92 : 116, y = i == 1 || i == 4 ? 44 : 53;
                        p.Curve(Ink.A(Gold, .7f * Span(u, .08f, .60f, .08f)), 1.5f, 66, 44, (66 + x) * .5f, Mathf.Min(44, y) - 12, x, y - 9);
                        p.Flower(i, x, y, 15 + 7 * up, .30f + .6f * up);
                        if (up > .05f) p.Tip(Ink.A(Gold, up), x, y - 21, 3, -90);
                    }
                    p.Ring(Gold, 66, 50, K(u, .06f, .40f), 34, 2);
                    p.Flower(0, 66, 50, 27, Max(.25f, Hit(u, .06f, .3f)));
                    break;
                }

                // 상의 물결은 남보다 멀리 간다
                case Scene.Far:
                    u = R(t, 3.6f);
                    p.Line(Ink.A(Paper, .12f), 1, 8, 34, 124, 34);
                    for (int i = 0; i < 2; i++)
                    {
                        float y = i == 0 ? 25 : 57, reach = i == 0 ? 34 : 60;
                        Color c = Palette.Tones[i];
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

                // 우는 잠시 뒤 물결을 한 번 더 낸다
                case Scene.Twice:
                    u = R(t, 3.6f);
                    p.Ring(Palette.Tones[2], 38, 49, K(u, .06f, .40f), 58, 2.1f);
                    p.Ring(Palette.Tones[2], 38, 49, K(u, .36f, .70f), 58, 2.1f);
                    p.Dashes(Ink.A(Palette.Tones[2], .7f * Span(u, .16f, .38f, .05f)), 1.4f, 38, 38, 17, 17, 12);
                    p.Flower(2, 38, 49, 25, Max(Hit(u, .06f), Hit(u, .36f)));
                    p.Flower(0, 92, 49, 22, Max(Hit(u, .24f), Hit(u, .54f)));
                    p.Motes(92, 31, 1, K(u, .25f, .52f), Gold);
                    p.Motes(92, 31, 1, K(u, .55f, .82f), Gold);
                    break;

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
                        p.Ring(Palette.Tones[3], 66, 53, K(u, at, at + .18f), 20 + i * 11, 1.8f);
                        p.Motes(66 + (i % 2 == 0 ? 25 : -25), 40, i + 1, K(u, at + .01f, at + .24f), Palette.Tones[3]);
                    }
                    p.Flower(3, 66, 53, s * (1 - .55f * E(K(u, .94f, 1))), Max(.15f, lit));
                    break;
                }

                // 치의 불기운이 곁의 꽃을 일찍 깨운다
                case Scene.Wake:
                {
                    u = R(t, 3.6f);
                    float rest = u < .34f ? .10f + u * .5f : Mathf.Lerp(.27f, 1, E(K(u, .34f, .46f)));
                    if (u > .50f) rest = 0;
                    p.Ring(Palette.Tones[4], 34, 49, K(u, .10f, .52f), 66, 2.3f);
                    p.Ring(Palette.Tones[4], 34, 49, K(u, .15f, .57f), 66, 1.4f);
                    p.Flower(4, 34, 49, 26, Hit(u, .10f, .22f));
                    Rest(p, 94, 38, 20, rest, u > .34f ? Palette.Tones[4] : Ink.A(Paper, .8f));
                    p.Flower(0, 94, 49, 23, Hit(u, .50f, .2f));
                    p.Motes(94, 30, 2, K(u, .51f, .86f), Gold);
                    break;
                }

                // ─── 별 ───
                // 밤이 열리면 이미 연꽃이 피어 있다
                case Scene.Dawn:
                {
                    u = R(t, 4.2f);
                    p.Crescent(new Color(1, .94f, .78f), 66, Mathf.Lerp(30, 11, E(K(u, 0, .22f))), 8);
                    p.Line(Ink.A(Paper, .35f), 1.2f, 18, 32, 114, 32);
                    for (int i = 0; i < 5; i++)
                    {
                        float k = Pop(K(u, .24f + i * .05f, .44f + i * .05f)) * (1 - K(u, .95f, 1));
                        int tn = tone < 0 ? i : tone;
                        if (k > .02f) p.Flower(tn, 18 + i * 24, i % 2 == 0 ? 50 : 57, 20 * k, .75f);
                        p.Spark(Palette.Tones[tn], 18 + i * 24, (i % 2 == 0 ? 50 : 57) - 7, 13, K(u, .27f + i * .05f, .44f + i * .05f), 6);
                    }
                    break;
                }

                // 울림이 모이면 저절로 심긴다
                case Scene.AutoPlant:
                    SignAt(p, Sign.Auto, 18, 16, 24, Gold, t * 90);
                    for (int i = 0; i < 3; i++)
                    {
                        u = R(t - i * .9f, 2.7f);
                        float x = 44 + i * 32, y = i == 1 ? 55 : 49, k = Pop(K(u, .34f, .60f)) * (1 - K(u, .94f, 1));
                        for (int j = 0; j < 3; j++)
                        {
                            float d = K(u, .02f + j * .06f, .30f + j * .04f);
                            if (d > 0 && d < 1) p.Dot(Ink.A(Gold, Mathf.Min(1, d * 5)), x + (1 - d) * (j - 1) * 13, Mathf.Lerp(6, y - 5, d * d), 2.1f);
                        }
                        if (k < .5f) p.Dashes(Ink.A(Paper, .4f), 1, x, y, 11, 4.6f, 12);
                        if (k > .02f) p.Flower(0, x, y, 21 * k, Hit(u, .40f, .4f));
                    }
                    break;

                // 같은 물결에도 돌이 더 깊이 갈라진다
                case Scene.Deep:
                {
                    u = R(t, 4f);
                    p.Ring(Paper, 26, 52, K(u, .02f, .26f), 60, 1.8f);
                    p.Ring(Gold, 26, 52, K(u, .46f, .70f), 60, 2.4f);
                    p.Flower(0, 26, 52, 21, Max(.6f * Hit(u, .02f), Hit(u, .46f)));
                    p.Stone(84, 58, 34, u > .57f ? 1 : u > .13f ? .30f : 0, Max(.25f * Hit(u, .13f), Hit(u, .57f, .16f)));
                    p.Spark(Paper, 84, 38, 13, K(u, .13f, .26f), 6);
                    p.Spark(Gold, 84, 38, 27, K(u, .57f, .80f), 12);
                    break;
                }

                // 밤이 남기는 여운이 많아진다
                case Scene.Harvest:
                {
                    u = R(t, 4.4f);
                    var glow = Palette.Tones[5];
                    for (int i = 0; i < 4; i++)
                    {
                        float x = i == 0 ? 16 : i == 1 ? 38 : i == 2 ? 94 : 116, y = i % 3 == 0 ? 50 : 56, k = K(u, .06f + i * .02f, .40f);
                        p.Flower(i, x, y, 17 * (1 - .55f * E(k)), .6f * (1 - k));
                        if (k > 0 && k < 1) p.Dot(Ink.A(glow, Mathf.Min(1, (1 - k) * 4)), Mathf.Lerp(x, 66, E(k)), Mathf.Lerp(y - 8, 34, E(k)), 2.4f);
                    }
                    p.Flower(5, 66, 54, 25, .35f + .65f * Hit(u, .40f, .4f));
                    for (int i = 0; i < 3; i++)
                    {
                        float k = Pop(K(u, .42f + i * .10f, .60f + i * .10f)) * (1 - K(u, .94f, 1));
                        if (k > .02f) SignAt(p, Sign.Glow, 66 + (i == 0 ? 0 : i == 1 ? -21 : 21), i == 0 ? 16 : 20, 17 * k, i == 0 ? glow : Gold);
                    }
                    break;
                }

                // 기예와 악기를 저절로 익힌다
                case Scene.AutoLearn:
                {
                    SignAt(p, Sign.Auto, 18, 32, 26, Gold, t * 90);
                    Sign[] s = { Sign.Clear, Sign.Wide, Sign.Drum };
                    for (int i = 0; i < 3; i++)
                    {
                        float x = 38 + i * 32, lit = Hit(R(t - i * .8f, 2.4f), .10f, .30f);
                        p.Area(Ink.A(Palette.GoldDeep, .20f + .60f * lit), x, 18, x + 26, 18, x + 26, 46, x, 46);
                        p.Poly(Ink.A(Gold, .35f + .65f * lit), 1.4f, x, 18, x + 26, 18, x + 26, 46, x, 46, x, 18);
                        SignAt(p, s[i], x + 13, 32, 20 + 3 * lit, Color.Lerp(Ink.A(Paper, .7f), Gold, lit));
                        p.Tip(Ink.A(Gold, lit), x + 13, 11 - 3 * lit, 3.4f, -90);
                    }
                    break;
                }

                // 모아 치는 숨을 더 품는다
                case Scene.Hold:
                {
                    u = R(t, 5f);
                    int pips = u < .30f ? 2 : u < .66f ? 1 : 0;
                    Pips(p, 66, 9, pips, 2, Gold, 11);
                    for (int i = 0; i < 2; i++)
                    {
                        float at = .30f + i * .36f, k = K(u, at - .20f, at - .02f);
                        if (k > 0 && u < at) p.Oval(Ink.A(Gold, .9f), 1.6f + 1.4f * k, 58, 46, Mathf.Lerp(24, 7, k), Mathf.Lerp(24, 7, k) * Pen.Flat);
                        for (int j = 0; j < 2; j++) p.Ring(Gold, 58, 46, K(u, at + j * .03f, at + .26f + j * .03f), 78, 2.4f);
                        for (int j = 0; j < 4; j++) if (i == 1 || u < .60f) p.Flower(0, j < 2 ? 14 + j * 20 : 60 + j * 18, j % 2 == 0 ? 52 : 40, 16, Hit(u, at + .05f, .12f));
                    }
                    p.At(0, 0, 1, Span(u, .02f, .74f, .05f)).Hand(60, 45, .46f, u < .10f ? K(u, .04f, .10f) : u < .30f ? 1 : u < .46f ? 1 - Span(u, .30f, .46f, .06f) : u < .66f ? 1 : 0);
                    break;
                }

                // 길을 두드리면 물결이 두 줄로 흐른다
                case Scene.Twin:
                case Scene.Path:
                {
                    u = R(t, 3.8f);
                    float Y(float x) => 44 + Mathf.Sin(x * .052f) * 9;
                    p.Curve(Ink.A(Gold, .30f), 2.4f, 8, Y(8), 34, Y(34), 60, Y(60), 86, Y(86), 124, Y(124));
                    int waves = scene == Scene.Twin ? 2 : 1;
                    for (int i = 0; i < 6; i++)
                    {
                        float lit = 0;
                        for (int w = 0; w < waves; w++) lit = Max(lit, Hit(u, .14f + w * .22f + .52f * (i * 21 - 4) / 126f, .10f));
                        p.Flower(i % 2 == 0 ? 0 : 1, 16 + i * 21, Y(16 + i * 21), 17, lit);
                    }
                    // 물결은 꽃 위로 지나가야 몇 줄인지 보인다
                    for (int w = 0; w < waves; w++)
                    {
                        float head = Mathf.Lerp(20, 146, K(u, .14f + w * .22f, .66f + w * .22f));
                        if (u <= .14f + w * .22f || head > 134) continue;
                        p.Glow(Ink.A(Gold, .8f), head, Y(head) + 1, 11, 7);
                        for (int j = 0; j < 9; j++)
                        {
                            float x = head - j * 2.4f;
                            if (x > 14) p.Dot(Ink.A(Paper, 1 - j / 9f), x, Y(x) + 1, 3.0f - j * .26f);
                        }
                    }
                    Tap(p, 18, Y(16) - 2, u, .13f, .44f);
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
                        p.Ring(i == 3 ? Gold : Paper, x, y, K(v, .06f, .66f), 48, 1.9f);
                        p.Dot(Ink.A(i == 3 ? Gold : Paper, .25f + Hit(v, .06f, .2f) * .7f), x, y, 2.4f);
                    }
                    p.Flower(2, 66, 50, 24, Hit(v, .46f, .22f));
                    p.Motes(66, 31, n, K(v, .48f, .98f), more ? Gold : Paper);
                    break;
                }

                // 자리를 비워도 호수는 운다
                case Scene.Away:
                {
                    u = R(t, 5f);
                    float a = Mathf.Lerp(200, 340, u) * Mathf.Deg2Rad;
                    p.Crescent(Ink.A(new Color(1, .94f, .78f), Span(u, 0, 1, .10f)), 66 + Mathf.Cos(a) * 52, 40 + Mathf.Sin(a) * 34, 7);
                    p.Arc(Ink.A(Paper, .18f), 1.1f, 66, 40, 52, 34, 200, 340);
                    SignAt(p, Sign.Time, 66, 23, 19, Paper, Mathf.Floor(u * 3) * 180 + 180 * E(K(R(u, 1 / 3f), .75f, 1)));
                    for (int i = 0; i < 4; i++) p.Flower(i, 20 + i * 30.7f, i % 2 == 0 ? 48 : 55, 16, .75f * Hit(R(u + i * .07f, .28f), .05f, .3f));
                    int got = Mathf.FloorToInt(u * 11);
                    for (int i = 0; i < got; i++) p.Dot(Gold, 34 + i * 6.4f, 61, 2.1f);
                    break;
                }

                // 맥이 더 빨리 찬다
                case Scene.Fill:
                    u = R(t, 4.4f);
                    for (int i = 0; i < 2; i++)
                    {
                        float y = i == 0 ? 17 : 45;
                        float k = i == 0 ? K(u, .04f, .92f) * .5f : K(u, .04f, .60f);
                        p.Beat(Ink.A(Paper, .24f), 1.4f, 16, y, 100, 8, 1, t);
                        p.Beat(i == 0 ? Ink.A(Paper, .8f) : Gold, 2.4f, 16, y, 100, 8, k, t);
                    }
                    p.Spark(Gold, 116, 45, 14, K(u, .60f, .78f));
                    break;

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
                            p.Dot(Ink.A(Gold, 1 - .999f * K(d, .85f, 1)), x + (j - (n - 1) * .5f) * 7 * (1 - d), Mathf.Lerp(11, 44, d * d), 2.7f);
                        }
                        float k = Pop(K(u, at + .20f, at + .42f)) * (1 - K(u, .95f, 1));
                        if (k < .5f) p.Dashes(Ink.A(Paper, .4f), 1, x, 51, 13, 5.4f, 12);
                        if (k > .02f) p.Flower(0, x, 51, 25 * k, Hit(u, at + .24f, .3f));
                    }
                    p.Arrow(Ink.A(Paper, .6f), 1.8f, 60, 40, 72, 40, 4);
                    break;
                }

                // 같은 꽃이 모여 고리를 채울 때마다 크게 오른다
                case Scene.Milestone:
                {
                    u = R(t, 4f);
                    float k = K(u, .04f, .56f), up = Pop(K(u, .56f, .74f)) * (1 - K(u, .94f, 1));
                    Rest(p, 66, 34, 25, Mathf.Floor(k * 10) / 10f, Gold);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = (i * 36 - 90) * Mathf.Deg2Rad;
                        p.Dot(Ink.A(Paper, .5f), 66 + Mathf.Cos(a) * 25, 34 + Mathf.Sin(a) * 25, 1.1f);
                    }
                    p.Flower(0, 66, 46, 20 + 9 * up, .2f + .8f * up);
                    p.Spark(Gold, 66, 34, 32, K(u, .56f, .78f), 12);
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
                        if (k > 0 && k < 1) p.Wings(met ? Gold : Paper, x, y, met ? 1.15f : 1, t + i);
                        float hit = at - .10f + .56f * 78 / 158f;
                        p.Ring(Gold, 66, 50, K(u, hit - .12f, hit + .14f), 38, 2);
                        p.Spark(Gold, 66, 20 + i * 7, 15, K(u, hit, hit + .16f));
                        p.Motes(66 + (i == 0 ? -16 : 16), 40, 3, K(u, hit + .02f, hit + .30f), Gold);
                    }
                    p.Flower(0, 66, 53, 20, Max(Hit(u, .15f), Hit(u, .49f)));
                    break;
                }

                // 맥놀이가 더 커진다 / 더 오래간다
                case Scene.FeverUp:
                case Scene.FeverLong:
                {
                    u = R(t, 4.4f);
                    float k = E(K(u, .34f, .52f)) * (1 - K(u, .95f, 1));
                    bool tall = scene == Scene.FeverUp;
                    float high = tall ? Mathf.Lerp(7, 23, k) : 14, wide = tall ? 96 : Mathf.Lerp(48, 116, k);
                    p.Glow(Ink.A(Red, .16f + .30f * k), 66, 32, wide * .72f, high * 2.1f);
                    p.Beat(Color.Lerp(Gold, Red, k), 2.6f, 66 - wide * .5f, 32, wide, high, 1, t * 1.6f);
                    if (tall)
                    {
                        p.Tip(Ink.A(Paper, .4f + .6f * k), 66, 32 - high - 5, 3.6f, -90);
                        p.Tip(Ink.A(Paper, .4f + .6f * k), 66, 32 + high + 5, 3.6f, 90);
                    }
                    else
                    {
                        p.Tip(Ink.A(Paper, .4f + .6f * k), 66 + wide * .5f + 5, 32, 3.6f, 0);
                        p.Tip(Ink.A(Paper, .4f + .6f * k), 66 - wide * .5f - 5, 32, 3.6f, 180);
                    }
                    break;
                }

                // 악기를 익힐 때마다 온 호수가 더 크게 운다
                case Scene.Band:
                {
                    u = R(t, 4f);
                    float sum = 0;
                    for (int i = 0; i < 4; i++)
                    {
                        float at = .06f + i * .13f, lit = Hit(u, at, .22f);
                        sum += E(K(u, at, at + .10f));
                        SignAt(p, Sign.WindBell + i, 21 + i * 30, 15, 22 + 4 * lit, Color.Lerp(Ink.A(Paper, .55f), Gold, lit));
                        if (lit > .02f) p.Line(Ink.A(Gold, .6f * lit), 1.4f, 21 + i * 30, 28, 66 + (i - 1.5f) * 5, 40);
                    }
                    sum *= 1 - K(u, .94f, 1);
                    p.Ring(Gold, 66, 53, K(u, .50f, .88f), 54, 2.2f);
                    p.Flower(0, 66, 53, 16 + sum * 2.8f, .2f + sum * .2f);
                    break;
                }

                // ─── 손 ───
                case Scene.Heavy:
                {
                    u = R(t, 3.8f);
                    float k = K(u, .14f, .46f);
                    if (k > 0 && u < .48f) p.Oval(Ink.A(Gold, .95f), 1.6f + 1.8f * k, 58, 46, Mathf.Lerp(28, 7, k), Mathf.Lerp(28, 7, k) * Pen.Flat);
                    for (int j = 0; j < 3; j++) p.Ring(Gold, 58, 46, K(u, .48f + j * .04f, .82f + j * .04f), 82, 2.6f - j * .5f);
                    for (int j = 0; j < 4; j++) p.Flower(j % 2, j < 2 ? 14 + j * 20 : 60 + j * 18, j % 2 == 0 ? 52 : 40, 17, Hit(u, .53f + (j == 1 ? 0 : .05f), .16f));
                    p.At(0, 0, 1, Span(u, .02f, .62f, .06f)).Hand(60, 45, .48f, u < .14f ? K(u, .08f, .14f) : u < .48f ? 1 : 1 - K(u, .48f, .52f));
                    break;
                }

                // 모은 맥을 터뜨리면 온 호수가 함께 커진다
                case Scene.Fever:
                {
                    u = R(t, 4.4f);
                    float full = K(u, .02f, .36f), hot = Span(u, .40f, .96f, .05f);
                    if (hot > 0) p.Glow(Ink.A(Red, .42f * hot), 66, 38, 80, 40);
                    p.Beat(Ink.A(Paper, .28f), 1.3f, 26, 11, 80, 7, 1, t);
                    p.Beat(hot > 0 ? Color.Lerp(Gold, Red, hot) : Gold, 2.4f, 26, 11, 80, 7 + 2 * hot, hot > 0 ? 1 : full, t * (1 + hot));
                    for (int i = 0; i < 5; i++)
                    {
                        float beat = hot > 0 ? .55f + .45f * Mathf.Sin(t * 9 - i * 1.2f) : .10f;
                        if (hot > 0) p.Ring(Gold, 18 + i * 24, i % 2 == 0 ? 50 : 57, R(t + i * .13f, .7f), 16, 1.5f);
                        p.Flower(i, 18 + i * 24, i % 2 == 0 ? 50 : 57, 17 + 5 * hot, Mathf.Lerp(.10f, beat, hot));
                    }
                    break;
                }

                // 연꽃이 물에 풀리고 여운꽃 하나가 남는다
                case Scene.Kindle: // 여운이 하늘로 올라 별을 켜고, 켜진 별이 호수를 밝힌다
                {
                    float v = R(t, 3.6f), lit = K(v, .40f, .48f) * (1 - K(v, .95f, 1)), down = Hit(v, .62f, .16f);
                    float[] q = { 42, 14, 56, 9, 70, 17, 84, 12, 96, 22 };
                    p.Poly(Ink.A(Paper, .22f + .45f * lit), 1.3f, q);
                    for (int i = 0; i < 5; i++)
                    {
                        float on = lit * K(v, .40f + i * .04f, .46f + i * .04f);
                        if (on > .02f) p.Glow(Ink.A(Palette.Tones[5], .9f * on), q[i * 2], q[i * 2 + 1], 9, 9);
                        p.Dot(Color.Lerp(Ink.A(Paper, .45f), Color.white, on), q[i * 2], q[i * 2 + 1], 1.7f + 1.3f * on);
                    }
                    Water(p);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = 36 + i * 30;
                        p.Flower(i, x, 52, 20, down);
                        float k = K(v, .06f + i * .05f, .40f + i * .03f);
                        if (k <= 0 || k >= 1) continue;
                        p.Glow(Ink.A(Palette.Tones[5], .8f), Mathf.Lerp(x, q[i * 4], E(k)), Mathf.Lerp(46, q[i * 4 + 1], E(k)), 6, 6);
                        p.Dot(Palette.Tones[5], Mathf.Lerp(x, q[i * 4], E(k)), Mathf.Lerp(46, q[i * 4 + 1], E(k)), 2.2f);
                    }
                    if (v > .50f && v < .66f)
                        for (int i = 0; i < 3; i++) p.Line(Ink.A(Gold, .8f * Span(v, .50f, .66f, .05f)), 1.4f, q[i * 4], q[i * 4 + 1] + 4, 36 + i * 30, 42);
                    p.Motes(66, 34, 4, K(v, .64f, .95f), Gold);
                    break;
                }
                case Scene.Rest:
                {
                    u = R(t, 5.4f);
                    var glow = Palette.Tones[5];
                    float calm = E(K(u, .10f, .46f)) * (1 - K(u, .95f, 1));
                    p.Crescent(Ink.A(new Color(1, .94f, .78f), calm), 66, Mathf.Lerp(24, 11, calm), 7);
                    for (int i = 0; i < 6; i++)
                    {
                        float x = 10 + i * 22.4f, y = i % 2 == 0 ? 50 : 57, k = K(u, .08f + i * .02f, .42f + i * .02f);
                        if (k < 1) p.At(0, 0, 1, 1 - k).Flower(i % 5, x, y, 18, .7f * (1 - k));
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
