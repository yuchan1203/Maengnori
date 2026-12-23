using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>글자를 대신하는 그림 낱말. 하나의 뜻에는 어디서나 하나의 그림만 쓴다.</summary>
    public enum Sign
    {
        // 창
        Brush, Sky, Still, Feat, Gear,
        // 기예. 순서는 ArtId와 같다
        Clear, Strike, Wide, Breath, Overlap, Ensemble, Harmony, Loop,
        // 악기. 순서는 InstrumentId와 같다
        WindBell, CloudGong, WoodenFish, Drum,
        // 계절. 순서는 막과 같다
        LateSummer, Autumn, Winter, Spring, Summer, NewYear,
        // 셈에 쓰는 것
        Echo, Glow, Time, Gauge, Stone, Flower, Seed, Star,
        // 일어나는 일
        Auto, Hold, Pulse, Wind, Guest, Night, Sunrise, Awake, Hand,
        // 단추
        Close, Undo, Keep, Speaker, Note, Drop, Gust, Shine, Frame, Sync, Motion, Door, Again, Next, Lens, Vast,
        // 음마다의 꽃과 여운꽃. 순서는 Tone과 같다
        Lotus0, Lotus1, Lotus2, Lotus3, Lotus4, Ghost,
        // 세 칸으로 나눈 맥에서 찬 만큼
        Third1, Third2, Third3
    }

    /// <summary>그림 낱말 하나를 그리는 요소.</summary>
    public sealed class SignIcon : VisualElement
    {
        Sign _sign;
        Color _tint = Palette.Paper;
        bool _barred;

        public SignIcon(Sign sign, float size = 0)
        {
            _sign = sign;
            pickingMode = PickingMode.Ignore;
            if (size > 0)
            {
                style.width = style.height = size;
                style.flexShrink = 0;
            }
            else AddToClassList("fill");
            generateVisualContent += Draw;
        }

        public SignIcon Of(Color c)
        {
            Tint = c;
            return this;
        }

        public Sign Sign
        {
            get => _sign;
            set { if (_sign != value) { _sign = value; MarkDirtyRepaint(); } }
        }

        public Color Tint
        {
            get => _tint;
            set { if (_tint != value) { _tint = value; MarkDirtyRepaint(); } }
        }

        /// <summary>할 수 없는 일에는 주홍 빗금을 긋는다.</summary>
        public bool Barred
        {
            get => _barred;
            set { if (_barred != value) { _barred = value; MarkDirtyRepaint(); } }
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height, s = Mathf.Min(w, h);
            if (s < 4) return;
            var p = new Pen(ctx, new Vector2((w - s) * 0.5f, (h - s) * 0.5f), s / 30f);
            Signs.Draw(p, _sign, _tint);
            if (!_barred) return;
            p.Line(Ink.A(Palette.Shade, 0.9f), 5.4f, 5, 25, 25, 5);
            p.Line(Palette.Vermilion, 2.6f, 5, 25, 25, 5);
        }
    }

    /// <summary>그림 낱말의 모양. 가로세로 30칸에 그린다.</summary>
    public static class Signs
    {
        public static Sign Of(ArtId art) => Sign.Clear + (int)art;
        public static Sign Of(InstrumentId i) => Sign.WindBell + (int)i;
        public static Sign Lotus(int tone) => Sign.Lotus0 + tone;
        public static Sign Season(int act) => Sign.LateSummer + Mathf.Clamp(act, 0, 5);

        static readonly float[] Maple =
        {
            15, 2.6f, 17.2f, 8.2f, 21.6f, 6.0f, 21.0f, 11.2f, 27.2f, 12.6f, 22.8f, 16.4f, 24.0f, 21.4f, 17.6f, 20.0f, 15, 22.6f,
            12.4f, 20.0f, 6.0f, 21.4f, 7.2f, 16.4f, 2.8f, 12.6f, 9.0f, 11.2f, 8.4f, 6.0f, 12.8f, 8.2f
        };

        public static void Draw(in Pen p, Sign sign, Color c)
        {
            Color soft = Ink.A(c, c.a * 0.55f), faint = Ink.A(c, c.a * 0.32f);
            switch (sign)
            {
                // ─── 창 ───
                case Sign.Brush:
                    p.Line(c, 2.0f, 24, 5, 15.5f, 14.5f);
                    p.Blob(c, 16.8f, 12.2f, 16.4f, 17.2f, 8, 22, 11.2f, 14.4f, 16.8f, 12.2f);
                    p.Curve(c, 1.8f, 5, 26, 11, 24.6f, 18, 26.6f, 25, 24.5f);
                    break;
                case Sign.Sky:
                {
                    float[] q = { 4, 9, 9.5f, 7.5f, 14, 10.5f, 17, 14.5f, 16, 21, 23.5f, 23, 25.5f, 16 };
                    p.Poly(soft, 1.0f, 4, 9, 9.5f, 7.5f, 14, 10.5f, 17, 14.5f, 16, 21, 23.5f, 23, 25.5f, 16, 17, 14.5f);
                    for (int i = 0; i < 7; i++) p.Dot(c, q[i * 2], q[i * 2 + 1], 1.9f);
                    break;
                }
                case Sign.Still: // 잔잔한 물 위에 뜬 달
                    p.Crescent(c, 15, 11.2f, 7.4f);
                    p.Line(c, 1.7f, 5, 22.4f, 25, 22.4f);
                    p.Line(soft, 1.5f, 9.5f, 26.4f, 20.5f, 26.4f);
                    break;
                case Sign.Feat: // 실에 꿴 구슬
                    p.Line(soft, 1.3f, 15, 2.5f, 15, 27.5f);
                    p.Dot(c, 15, 7.4f, 3.6f);
                    p.Dot(c, 15, 15.6f, 3.6f);
                    p.Oval(c, 1.7f, 15, 23.6f, 3.2f, 3.2f);
                    break;
                case Sign.Gear:
                    for (int i = 0; i < 3; i++)
                    {
                        float y = 8 + i * 7;
                        p.Line(soft, 1.8f, 5, y, 25, y);
                        p.Dot(c, i == 1 ? 19 : 11, y, 3f);
                    }
                    break;

                // ─── 기예 ───
                case Sign.Clear: // 맑게 번지는 종소리
                    p.Bell(c, 1.7f, 15, 6.6f, 1.12f);
                    p.Dot(c, 15, 25.4f, 1.6f);
                    p.Arc(soft, 1.5f, 15, 15, 12, 11, -34, 24);
                    p.Arc(soft, 1.5f, 15, 15, 12, 11, 156, 214);
                    break;
                case Sign.Strike: // 당목이 종의 허리를 친다
                    p.Line(soft, 1.2f, 4.6f, 5, 4.6f, 14);
                    p.Line(soft, 1.2f, 10.4f, 5, 10.4f, 14);
                    p.Line(c, 4.2f, 4, 15.6f, 11, 15.6f);
                    p.Bell(c, 1.7f, 21.4f, 7, 1.10f);
                    p.Line(soft, 1.3f, 14.2f, 11.2f, 12.8f, 9.0f);
                    p.Line(soft, 1.3f, 13.8f, 19.8f, 12.4f, 21.8f);
                    break;
                case Sign.Wide: // 멀리 퍼지는 물결
                    p.Dot(c, 15, 15, 2.0f);
                    p.Oval(c, 1.7f, 15, 15, 5.6f, 3.0f);
                    p.Oval(Ink.A(c, c.a * 0.75f), 1.4f, 15, 15, 9.6f, 5.6f);
                    p.Oval(soft, 1.2f, 15, 15, 13.4f, 8.4f);
                    break;
                case Sign.Breath: // 빨리 되감기는 쉼
                    p.Arc(c, 1.9f, 15, 15, 10, 10, -60, 200);
                    p.Tip(c, 5.0f, 11.0f, 3.6f, -72);
                    p.Poly(c, 1.7f, 12.0f, 10.4f, 16.6f, 15, 12.0f, 19.6f);
                    p.Poly(soft, 1.7f, 16.4f, 10.4f, 21.0f, 15, 16.4f, 19.6f);
                    break;
                case Sign.Overlap: // 겹친 두 물결. 겹친 자리가 밝다
                    p.P.fillColor = Ink.A(c, c.a * 0.85f);
                    p.P.BeginPath();
                    p.P.Arc(p.V(10.8f, 15), 7.4f * p.S, -55.4f, 55.4f, ArcDirection.Clockwise);
                    p.P.Arc(p.V(19.2f, 15), 7.4f * p.S, 124.6f, 235.4f, ArcDirection.Clockwise);
                    p.P.ClosePath();
                    p.P.Fill();
                    p.Oval(c, 1.6f, 10.8f, 15, 7.4f, 7.4f);
                    p.Oval(c, 1.6f, 19.2f, 15, 7.4f, 7.4f);
                    break;
                case Sign.Ensemble: // 이어질수록 커지는 울림
                    p.Curve(soft, 1.2f, 4.5f, 23, 10.6f, 20.9f, 16.8f, 16.6f, 23.5f, 9);
                    p.Dot(c, 4.8f, 22.9f, 1.5f);
                    p.Dot(c, 10.4f, 20.9f, 2.1f);
                    p.Dot(c, 16.6f, 16.6f, 3.0f);
                    p.Dot(c, 23.2f, 9.2f, 4.3f);
                    break;
                case Sign.Harmony: // 낳고 낳는 다섯 음
                    p.Oval(soft, 1.2f, 15, 15.4f, 10, 10);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (i * 72 - 90) * Mathf.Deg2Rad;
                        p.Dot(c, 15 + Mathf.Cos(a) * 10, 15.4f + Mathf.Sin(a) * 10, i == 0 ? 3.5f : 2.5f);
                    }
                    break;
                case Sign.Loop: // 꼬리를 무는 고리
                    p.Arc(c, 1.9f, 15, 15.6f, 9.6f, 9.6f, -58, 238);
                    p.Tip(c, 9.0f, 7.4f, 3.8f, -30);
                    p.Dot(c, 15, 15.6f, 2.4f);
                    break;

                // ─── 악기 ───
                case Sign.WindBell: // 추녀 끝의 풍경과 물고기
                    p.Curve(soft, 1.6f, 4, 5.4f, 12, 5.8f, 19, 4.6f, 26, 1.8f);
                    p.Line(c, 1.2f, 15, 5.4f, 15, 8.4f);
                    p.Blob(c, 10.2f, 16.4f, 11.6f, 9.6f, 15, 8.2f, 18.4f, 9.6f, 19.8f, 16.4f, 15, 17.2f, 10.2f, 16.4f);
                    p.Line(c, 1.2f, 15, 17, 15, 20.6f);
                    p.Blob(c, 9.4f, 24.0f, 14, 21.0f, 18.4f, 24.0f, 14, 26.8f, 9.4f, 24.0f);
                    p.Area(c, 17.4f, 24.0f, 21.6f, 21.2f, 21.6f, 26.8f);
                    break;
                case Sign.CloudGong: // 비를 부르는 구름 모양 쇠판
                    p.Line(soft, 1.4f, 11.4f, 1.6f, 11.4f, 8);
                    p.Line(soft, 1.4f, 18.6f, 1.6f, 18.6f, 8);
                    Scenes.Cloud(p, c);
                    for (int i = 0; i < 3; i++) Scenes.Drop(p, c, 8.6f + i * 6.4f, i == 1 ? 26.6f : 24.6f, 1);
                    break;
                case Sign.WoodenFish: // 속을 비운 나무 물고기
                    p.Line(soft, 1.2f, 10, 3.4f, 10, 10.4f);
                    p.Line(soft, 1.2f, 19, 3.4f, 19, 11.4f);
                    p.Curve(c, 1.8f, 3.4f, 15.2f, 7.0f, 11.2f, 13.6f, 10.2f, 20.0f, 13.4f, 26.6f, 9.4f, 24.6f, 16.0f, 26.6f, 22.6f, 20.0f, 18.6f, 13.6f, 21.6f, 7.0f, 19.8f, 3.4f, 15.2f);
                    p.Line(c, 2.2f, 10.4f, 17.0f, 17.4f, 17.0f);
                    p.Dot(c, 7.6f, 14.4f, 1.3f);
                    break;
                case Sign.Drum: // 북채가 얹힌 큰북
                    p.Oval(c, 1.8f, 15, 13.6f, 10, 4);
                    p.Curve(c, 1.8f, 5, 13.8f, 5.4f, 19, 7.4f, 23.8f, 15, 26.6f, 22.6f, 23.8f, 24.6f, 19, 25, 13.8f);
                    p.Poly(soft, 1.3f, 5.8f, 17.4f, 9.4f, 25.0f, 12.2f, 18.4f, 15, 26.2f, 17.8f, 18.4f, 20.6f, 25.0f, 24.2f, 17.4f);
                    p.Line(c, 1.8f, 7.6f, 3.4f, 19.8f, 13.4f);
                    p.Line(c, 1.8f, 22.4f, 3.4f, 10.2f, 13.4f);
                    p.Dot(c, 7.2f, 3.0f, 2.3f);
                    p.Dot(c, 22.8f, 3.0f, 2.3f);
                    break;

                // ─── 계절 ───
                case Sign.LateSummer: // 풀잎과 반딧불
                    p.Curve(c, 1.8f, 7, 27, 8.4f, 19, 13.0f, 11.0f, 20.0f, 7.0f);
                    p.Curve(soft, 1.6f, 11.4f, 27, 13.0f, 21.6f, 17.4f, 17.6f, 23.0f, 16.8f);
                    p.Dot(c, 22.6f, 5.6f, 2.4f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60 * Mathf.Deg2Rad;
                        p.Line(soft, 1.1f, 22.6f + Mathf.Cos(a) * 3.8f, 5.6f + Mathf.Sin(a) * 3.8f, 22.6f + Mathf.Cos(a) * 5.4f, 5.6f + Mathf.Sin(a) * 5.4f);
                    }
                    break;
                case Sign.Autumn:
                    p.Area(c, Maple);
                    p.Line(c, 1.7f, 15, 21, 15, 27.6f);
                    break;
                case Sign.Winter:
                    for (int i = 0; i < 6; i++)
                    {
                        var q = p.At(15, 15, 1, 1, i * 60);
                        q.Line(c, 1.7f, 0, 0, 0, -11.6f);
                        q.Line(c, 1.4f, 0, -7.0f, -3.0f, -10.0f);
                        q.Line(c, 1.4f, 0, -7.0f, 3.0f, -10.0f);
                    }
                    break;
                case Sign.Spring:
                    for (int i = 0; i < 5; i++)
                        p.At(15, 15.6f, 1, 1, i * 72).Blob(c, 0, -2.4f, -3.9f, -6.6f, -3.0f, -11.4f, 0, -9.8f, 3.0f, -11.4f, 3.9f, -6.6f, 0, -2.4f);
                    p.Dot(c, 15, 15.6f, 1.5f);
                    break;
                case Sign.Summer: // 소나기구름과 번개
                    p.Curve(c, 1.8f, 8.0f, 16.2f, 3.6f, 13.4f, 5.6f, 9.0f, 9.8f, 8.8f, 13.0f, 4.2f, 18.6f, 5.0f, 20.6f, 9.0f, 25.6f, 9.6f, 26.4f, 14.0f, 22.0f, 16.2f, 8.0f, 16.2f);
                    p.Area(c, 16.6f, 17.6f, 11.8f, 23.2f, 14.8f, 23.2f, 13.0f, 28.4f, 19.0f, 21.4f, 15.8f, 21.4f, 18.2f, 17.6f);
                    p.Line(soft, 1.5f, 8.4f, 19.4f, 7.0f, 23.6f);
                    p.Line(soft, 1.5f, 23.2f, 19.4f, 21.8f, 23.6f);
                    break;
                case Sign.NewYear: // 범종
                    p.Bell(c, 1.8f, 15, 5.0f, 1.44f);
                    p.Dot(soft, 15, 15.4f, 2.0f);
                    break;

                // ─── 셈 ───
                case Sign.Echo: // 울림 알
                    p.Glow(Ink.A(c, c.a * 0.55f), 15, 15, 15, 15);
                    p.Oval(soft, 1.3f, 15, 15, 10.6f, 10.6f);
                    p.Dot(c, 15, 15, 5.8f);
                    break;
                case Sign.Glow: // 여운. 별을 켜는 빛
                    p.Glow(Ink.A(c, c.a * 0.60f), 15, 15, 13, 13);
                    for (int i = 0; i < 4; i++) p.At(15, 15, 1, 1, i * 90).Area(c, -2.6f, -2.6f, 0, -13.2f, 2.6f, -2.6f, 0, 0);
                    p.Dot(c, 15, 15, 3.4f);
                    break;
                case Sign.Time:
                    p.Line(c, 1.9f, 8, 4.6f, 22, 4.6f);
                    p.Line(c, 1.9f, 8, 25.4f, 22, 25.4f);
                    p.Curve(c, 1.6f, 9.8f, 5.0f, 10.4f, 10.4f, 14.2f, 15, 10.4f, 19.6f, 9.8f, 25);
                    p.Curve(c, 1.6f, 20.2f, 5.0f, 19.6f, 10.4f, 15.8f, 15, 19.6f, 19.6f, 20.2f, 25);
                    p.Area(c, 12.2f, 11.6f, 17.8f, 11.6f, 15, 14.8f);
                    p.Area(c, 11.0f, 24.4f, 19.0f, 24.4f, 15, 19.6f);
                    break;
                case Sign.Gauge: // 차오르는 고리
                    p.Oval(faint, 2.8f, 15, 15, 10.4f, 10.4f);
                    p.Arc(c, 2.8f, 15, 15, 10.4f, 10.4f, -90, 150);
                    p.Dot(c, 15, 15, 3.4f);
                    break;
                case Sign.Stone:
                    p.Poly(c, 1.8f, 7.4f, 26, 5.4f, 18.6f, 9.4f, 9.4f, 14.0f, 4.0f, 17.6f, 7.4f, 21.0f, 4.6f, 24.6f, 13.4f, 25.2f, 21.0f, 22.8f, 26, 7.4f, 26);
                    p.Poly(c, 1.4f, 16.8f, 8, 14.2f, 13.0f, 17.6f, 16.4f, 14.4f, 21.6f);
                    break;
                case Sign.Flower:
                    p.At(0, 0, 1, c.a).Lotus(0, 15, 25.4f, 30, 1);
                    break;
                case Sign.Lotus0: case Sign.Lotus1: case Sign.Lotus2: case Sign.Lotus3: case Sign.Lotus4: case Sign.Ghost:
                    p.At(0, 0, 1, c.a).Lotus(sign - Sign.Lotus0, 15, 25.4f, 30, 1);
                    break;
                case Sign.Third1: case Sign.Third2: case Sign.Third3:
                    for (int i = 0; i < 3; i++)
                    {
                        float x = 1.6f + i * 9.4f;
                        if (i <= sign - Sign.Third1) p.Area(c, x, 9, x + 8, 9, x + 8, 21, x, 21);
                        else p.Poly(soft, 1.4f, x + .7f, 9.7f, x + 7.3f, 9.7f, x + 7.3f, 20.3f, x + .7f, 20.3f, x + .7f, 9.7f);
                    }
                    break;
                case Sign.Seed: // 심기를 기다리는 봉오리
                    p.Line(c, 1.8f, 15, 27.6f, 15, 20);
                    p.Area(c, 15, 3.4f, 18.6f, 9.4f, 19.4f, 14.6f, 15, 21.6f, 10.6f, 14.6f, 11.4f, 9.4f);
                    p.Curve(soft, 1.8f, 13.4f, 22.4f, 7.6f, 18.4f, 7.2f, 11.6f);
                    p.Curve(soft, 1.8f, 16.6f, 22.4f, 22.4f, 18.4f, 22.8f, 11.6f);
                    break;
                case Sign.Star:
                    p.Glow(Ink.A(c, c.a * 0.7f), 15, 15, 14, 14);
                    p.Dot(c, 15, 15, 4.8f);
                    for (int i = 0; i < 4; i++) p.At(15, 15, 1, 1, i * 90).Line(soft, 1.3f, 0, -8.0f, 0, -12.4f);
                    break;

                // ─── 일어나는 일 ───
                case Sign.Auto: // 스스로 도는 연잎
                    p.Arc(c, 2.0f, 15, 15, 10.4f, 10.4f, 200, 338);
                    p.Tip(c, 25.2f, 12.4f, 3.8f, 72);
                    p.Arc(c, 2.0f, 15, 15, 10.4f, 10.4f, 20, 158);
                    p.Tip(c, 4.8f, 17.6f, 3.8f, 252);
                    p.Dot(c, 15, 15, 3.0f);
                    break;
                case Sign.Hold: // 모으는 숨
                    p.Oval(c, 1.8f, 15, 15, 11, 11);
                    p.Dot(c, 15, 15, 4.4f);
                    for (int i = 0; i < 4; i++) p.At(15, 15, 1, 1, 45 + i * 90).Tip(soft, 0, -7.6f, 2.4f, 90);
                    break;
                case Sign.Pulse: // 커졌다 작아지는 결
                    p.Curve(c, 1.9f, 2.6f, 15, 5.0f, 13.2f, 7.4f, 17.4f, 10.4f, 9.4f, 13.4f, 23.0f, 16.6f, 7.0f, 19.6f, 20.6f, 22.6f, 12.6f, 25.0f, 16.8f, 27.4f, 15);
                    break;
                case Sign.Wind: // 순풍
                    p.Curve(c, 1.8f, 3.6f, 11.6f, 13, 11.6f, 19.6f, 11.4f, 22.2f, 8.0f, 19.4f, 5.0f, 16.6f, 7.2f);
                    p.Curve(c, 1.8f, 5.6f, 16.6f, 16, 16.6f, 23.6f, 16.8f, 26.2f, 20.4f, 23.2f, 23.6f, 20.2f, 21.4f);
                    p.Curve(soft, 1.6f, 3.6f, 21.4f, 9.6f, 21.4f, 14.0f, 21.6f, 15.6f, 24.4f, 13.0f, 26.6f);
                    break;
                case Sign.Guest:
                    p.Wings(c, 15, 15, 1.28f, 0.45f);
                    break;
                case Sign.Night:
                    p.Crescent(c, 15, 15, 11);
                    break;
                case Sign.Sunrise:
                    p.P.fillColor = c;
                    p.P.BeginPath();
                    p.P.Arc(p.V(15, 20), 6.4f * p.S, 180, 360);
                    p.P.ClosePath();
                    p.P.Fill();
                    p.Line(c, 1.8f, 3.6f, 20.4f, 26.4f, 20.4f);
                    p.Line(soft, 1.5f, 8, 24.6f, 22, 24.6f);
                    for (int i = 0; i < 5; i++) p.At(15, 20, 1, 1, -72 + i * 36).Line(c, 1.6f, 0, -9.4f, 0, -13.2f);
                    break;
                case Sign.Awake: // 한 획으로 그은 원과 그 안의 빛
                    p.Arc(c, 2.6f, 15, 15, 10.8f, 10.8f, -40, 268);
                    p.Glow(Ink.A(c, c.a * 0.8f), 15, 15, 10, 10);
                    p.Dot(c, 15, 15, 3.0f);
                    break;
                case Sign.Hand:
                    p.Hand(9.6f, 2.8f, 0.46f, 0.6f);
                    break;

                // ─── 단추 ───
                case Sign.Close:
                    p.Cross(c, 15, 15, 7.6f, 2.0f);
                    break;
                case Sign.Undo:
                    p.Arc(c, 2.0f, 16, 17, 8.4f, 8.0f, -128, 118);
                    p.Tip(c, 9.0f, 11.6f, 4.4f, 142);
                    break;
                case Sign.Keep: // 갈무리하는 갈피
                    p.Poly(c, 1.9f, 8.6f, 4.4f, 21.4f, 4.4f, 21.4f, 25.6f, 15, 20.2f, 8.6f, 25.6f, 8.6f, 4.4f);
                    break;
                case Sign.Speaker:
                    p.Area(c, 4.6f, 11.6f, 9.4f, 11.6f, 15.4f, 6.0f, 15.4f, 24.0f, 9.4f, 18.4f, 4.6f, 18.4f);
                    p.Arc(c, 1.9f, 15.4f, 15, 5.4f, 5.4f, -46, 46);
                    p.Arc(soft, 1.7f, 15.4f, 15, 10.0f, 10.0f, -46, 46);
                    break;
                case Sign.Note:
                    p.Line(c, 1.9f, 11.4f, 22.6f, 11.4f, 6.4f);
                    p.Line(c, 1.9f, 22.4f, 20.0f, 22.4f, 4.0f);
                    p.Line(c, 3.4f, 11.4f, 7.2f, 22.4f, 4.8f);
                    p.Disc(c, 8.6f, 23.0f, 3.6f, 2.7f);
                    p.Disc(c, 19.6f, 20.4f, 3.6f, 2.7f);
                    break;
                case Sign.Drop:
                    p.Blob(c, 15, 3.4f, 10.6f, 10.6f, 11.0f, 15.0f, 15, 17.0f, 19.0f, 15.0f, 19.4f, 10.6f, 15, 3.4f);
                    p.Oval(c, 1.6f, 15, 22.8f, 5.4f, 2.0f);
                    p.Oval(soft, 1.4f, 15, 22.8f, 11.4f, 4.4f);
                    break;
                case Sign.Gust:
                    p.Curve(c, 1.8f, 3.6f, 9.6f, 9, 6.6f, 14, 9.6f, 19, 12.4f, 26.4f, 8.6f);
                    p.Curve(c, 1.8f, 3.6f, 16.6f, 9, 13.6f, 14, 16.6f, 19, 19.4f, 26.4f, 15.6f);
                    p.Curve(soft, 1.6f, 3.6f, 23.6f, 9, 20.6f, 14, 23.6f, 19, 26.4f, 26.4f, 22.6f);
                    break;
                case Sign.Shine:
                    for (int i = 0; i < 4; i++)
                    {
                        p.At(12, 16, 1, 1, i * 90).Area(c, -2.1f, -2.1f, 0, -10.4f, 2.1f, -2.1f, 0, 0);
                        p.At(23, 7.4f, 1, 1, i * 90).Area(c, -1.1f, -1.1f, 0, -5.2f, 1.1f, -1.1f, 0, 0);
                        p.At(23.4f, 23.4f, 1, 1, i * 90).Area(soft, -0.9f, -0.9f, 0, -4.2f, 0.9f, -0.9f, 0, 0);
                    }
                    break;
                case Sign.Frame:
                    p.Poly(c, 2.0f, 4.6f, 11, 4.6f, 6.4f, 10.4f, 6.4f);
                    p.Poly(c, 2.0f, 19.6f, 6.4f, 25.4f, 6.4f, 25.4f, 11);
                    p.Poly(c, 2.0f, 25.4f, 19, 25.4f, 23.6f, 19.6f, 23.6f);
                    p.Poly(c, 2.0f, 10.4f, 23.6f, 4.6f, 23.6f, 4.6f, 19);
                    break;
                case Sign.Sync: // 어긋난 화면의 위아래를 맞춘다
                    p.Poly(c, 1.8f, 4.4f, 13.6f, 4.4f, 6.4f, 21.4f, 6.4f, 21.4f, 13.6f);
                    p.Poly(c, 1.8f, 8.6f, 16.6f, 8.6f, 23.8f, 25.6f, 23.8f, 25.6f, 16.6f);
                    p.Line(soft, 1.5f, 3.4f, 15.1f, 26.6f, 15.1f);
                    break;
                case Sign.Motion:
                    p.Oval(c, 1.8f, 18.4f, 15, 6.8f, 6.8f);
                    p.Line(c, 1.7f, 3.4f, 9.6f, 10.6f, 9.6f);
                    p.Line(soft, 1.7f, 4.8f, 15, 9.0f, 15);
                    p.Line(c, 1.7f, 3.4f, 20.4f, 10.6f, 20.4f);
                    break;
                case Sign.Door:
                    p.Poly(c, 1.9f, 17.6f, 5, 7, 5, 7, 25, 17.6f, 25);
                    p.Arrow(c, 1.9f, 13, 15, 24, 15, 3.6f);
                    break;
                case Sign.Again:
                    p.Arc(c, 2.0f, 15, 15.6f, 9.4f, 9.4f, -40, 250);
                    p.Tip(c, 21.4f, 8.2f, 4.0f, 218);
                    break;
                case Sign.Lens:
                    p.Oval(c, 2.0f, 13, 12.8f, 7.6f, 7.6f);
                    p.Line(c, 2.6f, 18.8f, 18.6f, 25, 25);
                    p.Line(soft, 1.7f, 9.6f, 12.8f, 16.4f, 12.8f);
                    p.Line(soft, 1.7f, 13, 9.4f, 13, 16.2f);
                    break;
                case Sign.Vast: // 끝없는 수
                    p.Curve(c, 2.1f, 15, 15, 10.4f, 10.6f, 5.6f, 11.2f, 4, 15, 5.6f, 18.8f, 10.4f, 19.4f, 15, 15, 19.6f, 10.6f, 24.4f, 11.2f, 26, 15, 24.4f, 18.8f, 19.6f, 19.4f, 15, 15);
                    break;
                case Sign.Next:
                    p.Line(c, 2.0f, 5, 15, 21, 15);
                    p.Poly(c, 2.0f, 15.6f, 8.4f, 23.4f, 15, 15.6f, 21.6f);
                    break;
            }
        }
    }
}
