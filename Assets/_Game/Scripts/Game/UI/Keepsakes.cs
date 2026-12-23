using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>제야의 종이 부르는 서른세 사람. 저마다 남긴 것 하나를 그림으로 갖는다.</summary>
    public sealed class KeepsakeIcon : VisualElement
    {
        int _who;
        Color _c = Palette.Gold;

        public KeepsakeIcon(float size)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("keepsake");
            style.width = style.height = size;
            generateVisualContent += ctx =>
            {
                float s = Mathf.Min(contentRect.width, contentRect.height);
                if (s < 4) return;
                var p = new Pen(ctx, new Vector2((contentRect.width - s) * 0.5f, (contentRect.height - s) * 0.5f), s / 30f);
                p.Glow(Ink.A(_c, 0.35f), 15, 15, 24, 24);
                Keepsakes.Draw(p, _who, _c);
            };
        }

        public void Set(int who)
        {
            if (_who == who) return;
            _who = who;
            MarkDirtyRepaint();
        }
    }

    /// <summary>서른세 칸. 종이 울릴 때마다 한 사람의 그림에 불이 켜진다.</summary>
    public sealed class KeepsakeGrid : VisualElement
    {
        const int Cols = 11, Rows = 3;
        int _n = -1;

        public KeepsakeGrid()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("keepsakes");
            generateVisualContent += Draw;
        }

        public void Set(int n)
        {
            if (n == _n) return;
            _n = n;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width / Cols, h = contentRect.height / Rows, s = Mathf.Min(w, h) * 0.86f;
            if (s < 6) return;
            for (int i = 0; i < Cols * Rows; i++)
            {
                var p = new Pen(ctx, new Vector2((i % Cols + 0.5f) * w - s * 0.5f, (i / Cols + 0.5f) * h - s * 0.5f), s / 30f);
                if (i < _n) Keepsakes.Draw(p, i, Palette.Gold);
                else if (i == _n) Keepsakes.Draw(p, i, Ink.A(Palette.Paper, 0.75f));
                // 아직 부르지 않은 이름은 자리만 있다
                else p.Dot(Ink.A(Palette.Paper, 0.20f), 15, 15, 2.6f);
            }
        }
    }

    public static class Keepsakes
    {
        /// <summary>가로세로 30칸에 그린다. 순서는 Content.BellLines와 같다.</summary>
        public static void Draw(in Pen p, int who, Color c)
        {
            Color soft = Ink.A(c, c.a * 0.55f);
            const float W = 1.9f;
            switch (who)
            {
                case 0: // 먼저 잠든 이: 감은 눈
                    p.Curve(c, W, 4.5f, 13, 9.5f, 18, 15, 19.6f, 20.5f, 18, 25.5f, 13);
                    p.Line(c, 1.5f, 8.4f, 18.6f, 6.4f, 22);
                    p.Line(c, 1.5f, 15, 20.6f, 15, 24.8f);
                    p.Line(c, 1.5f, 21.6f, 18.6f, 23.6f, 22);
                    break;
                case 1: // 배 타고 나간 이: 돛배
                    p.Poly(c, W, 4, 19.6f, 26, 19.6f, 21.6f, 25.4f, 8.4f, 25.4f, 4, 19.6f);
                    p.Line(c, W, 14, 19, 14, 4);
                    p.Area(c, 15.6f, 5, 24, 16.4f, 15.6f, 16.4f);
                    p.Area(soft, 12.4f, 8, 12.4f, 16.4f, 6.8f, 16.4f);
                    break;
                case 2: // 이름 없던 아이: 바람개비
                    for (int i = 0; i < 4; i++) p.At(15, 12, 1, 1, i * 90).Area(i % 2 == 0 ? c : soft, 0, 0, 0, -9, 6.4f, -6.2f);
                    p.Line(c, W, 15, 14, 15, 27.5f);
                    p.Dot(c, 15, 12, 1.8f);
                    break;
                case 3: // 산벚을 심던 이: 벚꽃
                    for (int i = 0; i < 5; i++)
                    {
                        var q = p.At(15, 15, 1, 1, i * 72);
                        q.Curve(c, W, 0, -3, -4.6f, -7.6f, -2.8f, -12, 0, -10.4f, 2.8f, -12, 4.6f, -7.6f, 0, -3);
                    }
                    p.Dot(c, 15, 15, 1.9f);
                    break;
                case 4: // 편지를 못 부친 이: 봉투
                    p.Poly(c, W, 4, 8, 26, 8, 26, 23, 4, 23, 4, 8);
                    p.Poly(c, W, 4.6f, 8.8f, 15, 17, 25.4f, 8.8f);
                    break;
                case 5: // 우물을 지킨 이: 두레박
                    p.Line(soft, 1.5f, 15, 2.5f, 15, 9);
                    p.Curve(c, W, 7.6f, 14, 9.4f, 9.6f, 15, 8.6f, 20.6f, 9.6f, 22.4f, 14);
                    p.Poly(c, W, 6, 14, 24, 14, 21.4f, 26, 8.6f, 26, 6, 14);
                    p.Line(soft, 1.5f, 7.4f, 19, 22.6f, 19);
                    break;
                case 6: // 노래를 못 끝낸 이: 끊긴 가락
                    p.Disc(c, 8.4f, 22.6f, 4, 3.2f);
                    p.Line(c, W, 12, 22, 12, 6);
                    p.Line(c, 2.6f, 12, 6.4f, 18, 4.8f);
                    for (int i = 0; i < 3; i++) p.Dot(soft, 20.6f + i * 3.2f, 8 + i * 1.4f, 1.1f);
                    break;
                case 7: // 신을 벗어 준 이: 고무신 한 켤레
                    p.Curve(c, W, 3.6f, 13.6f, 4.6f, 19.6f, 14, 20.4f, 19, 17.4f, 15.4f, 15, 11.4f, 13.4f, 3.6f, 13.6f);
                    p.Curve(c, W, 10.4f, 20.8f, 11.4f, 26, 21, 26.8f, 26.4f, 23.6f, 22.6f, 21.4f, 18.4f, 20.4f, 10.4f, 20.8f);
                    p.Curve(soft, 1.4f, 6.4f, 12.6f, 8.8f, 9.6f, 11.6f, 12.4f);
                    break;
                case 8: // 늦게 울던 이: 눈물
                    p.Curve(c, W, 12, 4, 6.4f, 14, 8, 20, 12, 21.6f, 16, 20, 17.6f, 14, 12, 4);
                    p.Curve(c, 1.6f, 21.6f, 15.6f, 18.8f, 21, 20, 25.2f, 21.6f, 26, 23.2f, 25.2f, 24.4f, 21, 21.6f, 15.6f);
                    break;
                case 9: // 문을 열어 둔 이: 열린 문
                    p.Poly(c, W, 6, 26, 6, 4.6f, 24, 4.6f, 24, 26);
                    p.Area(soft, 6.8f, 5.6f, 15.4f, 8.6f, 15.4f, 28, 6.8f, 26);
                    p.Dot(c, 13, 17.6f, 1.3f);
                    p.Line(c, 1.5f, 3, 26.6f, 27, 26.6f);
                    break;
                case 10: // 물을 대어 준 이: 물길
                    for (int i = 0; i < 3; i++) p.Curve(i == 1 ? c : soft, W, 4, 8 + i * 7, 9.5f, 5.4f + i * 7, 15, 8 + i * 7, 20.5f, 10.6f + i * 7, 26, 8 + i * 7);
                    break;
                case 11: // 고개를 넘은 이: 산과 길
                    p.Poly(c, W, 2.6f, 23, 11, 7.4f, 16, 15.4f, 19.4f, 10.6f, 27.4f, 23);
                    p.Curve(soft, 1.6f, 9, 26.8f, 14.6f, 24, 11.4f, 20.6f, 15.4f, 17.6f);
                    break;
                case 12: // 손도장을 남긴 이
                    p.Blob(c, 9.6f, 17, 11.4f, 14.6f, 18.8f, 14.6f, 21, 18, 19.4f, 25, 15, 27, 10.6f, 25, 9.6f, 17);
                    p.Line(c, 3, 11.4f, 13.6f, 10.6f, 6.4f);
                    p.Line(c, 3, 14.6f, 13, 14.6f, 4.4f);
                    p.Line(c, 3, 17.8f, 13.4f, 18.6f, 5.8f);
                    p.Line(c, 2.7f, 20.6f, 15, 22.6f, 9);
                    p.Line(c, 3, 9.6f, 20, 5, 15.8f);
                    break;
                case 13: // 아픔을 숨긴 이: 꿰맨 마음
                    p.Curve(c, W, 15, 9.6f, 10, 4.8f, 4.6f, 8.4f, 6, 16, 15, 25.6f, 24, 16, 25.4f, 8.4f, 20, 4.8f, 15, 9.6f);
                    p.Line(soft, 1.5f, 11, 12, 18.6f, 19.6f);
                    for (int i = 0; i < 3; i++) p.Line(c, 1.4f, 13.4f + i * 2.6f, 11.8f + i * 2.6f, 10.8f + i * 2.6f, 14.4f + i * 2.6f);
                    break;
                case 14: // 쌍둥이의 하나
                    p.Oval(c, W, 10.4f, 15, 6.6f, 6.6f);
                    p.Dashes(soft, W, 20.4f, 15, 6.6f, 6.6f, 9);
                    break;
                case 15: // 피리를 깎던 이
                    p.Line(c, 4.2f, 5, 24, 25, 6);
                    for (int i = 0; i < 4; i++) p.Dot(Palette.Shade, 9.6f + i * 3.6f, 19.9f - i * 3.24f, 1.05f);
                    p.Curve(soft, 1.5f, 21, 17, 24.6f, 18.4f, 23.6f, 22);
                    break;
                case 16: // 열일곱에 멈춘 이: 댕기 드린 머리
                    for (int i = 0; i < 3; i++) p.Curve(c, W, 15, 3.6f + i * 5, 11.4f, 6.2f + i * 5, 15, 8.8f + i * 5, 18.6f, 6.2f + i * 5, 15, 3.6f + i * 5);
                    p.Area(c, 15, 18.6f, 9.4f, 27, 13.4f, 26, 15, 22.6f, 16.6f, 26, 20.6f, 27);
                    break;
                case 17: // 불로 되돌아간 이
                    p.Curve(c, W, 15, 3.4f, 20, 10, 23.4f, 15, 21.4f, 23, 15, 26.4f, 8.6f, 23, 6.8f, 16, 10.6f, 12.4f, 12.6f, 13.4f, 15, 3.4f);
                    p.Blob(soft, 15, 15, 18, 19.6f, 15, 24, 12, 19.6f, 15, 15);
                    break;
                case 18: // 밥을 지어 둔 이
                    p.Curve(c, W, 5, 15.4f, 7, 23.4f, 11, 26, 19, 26, 23, 23.4f, 25, 15.4f);
                    p.Line(c, W, 4, 15.2f, 26, 15.2f);
                    p.Curve(c, 1.7f, 7.4f, 14.6f, 11, 10.4f, 15, 9.4f, 19, 10.4f, 22.6f, 14.6f);
                    p.Curve(soft, 1.5f, 12, 7.4f, 13.4f, 5.4f, 12, 3);
                    p.Curve(soft, 1.5f, 18, 7.4f, 19.4f, 5.4f, 18, 3);
                    break;
                case 19: // 돌담을 쌓던 손
                    p.Oval(c, W, 8.6f, 22.4f, 5, 3.8f);
                    p.Oval(c, W, 20.4f, 22.4f, 6, 3.8f);
                    p.Oval(c, W, 14, 14.8f, 5.6f, 3.4f);
                    p.Oval(soft, W, 23.4f, 15.2f, 3.4f, 2.8f);
                    p.Oval(c, W, 11, 8, 3.8f, 2.8f);
                    break;
                case 20: // 길을 묻던 이: 이정표
                    p.Line(c, 2.2f, 15, 4, 15, 27);
                    p.Poly(c, W, 15, 7, 23, 7, 26.4f, 10, 23, 13, 15, 13);
                    p.Poly(c, W, 15, 14.6f, 8.6f, 14.6f, 5.2f, 17.4f, 8.6f, 20.2f, 15, 20.2f);
                    break;
                case 21: // 바다를 못 본 이: 소라
                    p.Curve(c, W, 4.6f, 21.6f, 5.4f, 11.4f, 14, 5.6f, 23, 9, 25.4f, 17, 20.4f, 23.4f, 13.6f, 22.4f, 11.4f, 17, 15, 13, 19, 14.6f, 18.4f, 18);
                    p.Line(c, W, 4.6f, 21.6f, 14, 25);
                    break;
                case 22: // 웃음이 크던 이: 탈
                    p.Curve(c, W, 6, 8, 5, 17, 9.6f, 24.6f, 15, 26.8f, 20.4f, 24.6f, 25, 17, 24, 8, 15, 4.6f, 6, 8);
                    p.Curve(c, 1.7f, 9, 12.4f, 11, 10.6f, 13, 12.4f);
                    p.Curve(c, 1.7f, 17, 12.4f, 19, 10.6f, 21, 12.4f);
                    p.Blob(c, 9.4f, 17, 15, 19, 20.6f, 17, 18, 22, 15, 23, 12, 22, 9.4f, 17);
                    break;
                case 23: // 빈집을 찾아온 이
                    p.Curve(c, 2.1f, 3, 13.4f, 8.6f, 9, 15, 6, 21.4f, 9, 27, 13.4f);
                    p.Poly(c, W, 7, 13.4f, 7, 25.6f, 23, 25.6f, 23, 13.4f);
                    p.Dashes(soft, 1.5f, 15, 20, 3.4f, 4.4f, 8);
                    break;
                case 24: // 약을 달이던 이: 약탕기
                    p.Curve(c, W, 6, 13, 5.4f, 21, 10, 25.6f, 18, 25.6f, 22.6f, 21, 22, 13);
                    p.Line(c, W, 5, 12.6f, 23, 12.6f);
                    p.Line(c, 2.4f, 22.6f, 17.6f, 27.4f, 14.4f);
                    p.Curve(soft, 1.5f, 11, 9.6f, 12.6f, 7, 11, 4);
                    p.Curve(soft, 1.5f, 17, 9.6f, 18.6f, 7, 17, 4);
                    break;
                case 25: // 어머니: 바늘과 실
                    p.Line(c, 2.2f, 7, 25, 21, 7.4f);
                    p.Oval(c, 1.5f, 22.2f, 6, 1.7f, 2.2f);
                    p.Curve(soft, 1.6f, 22.4f, 6, 27, 11, 20.6f, 15.4f, 24.4f, 20, 18.6f, 25);
                    break;
                case 26: // 아버지: 갓
                    p.Oval(c, W, 15, 19.6f, 12, 3.6f);
                    p.Curve(c, W, 9.6f, 18.4f, 10.6f, 8, 15, 6.6f, 19.4f, 8, 20.4f, 18.4f);
                    p.Curve(soft, 1.4f, 9, 22.6f, 13, 27.6f, 15, 27.8f);
                    p.Curve(soft, 1.4f, 21, 22.6f, 17, 27.6f, 15, 27.8f);
                    break;
                case 27: // 함께 늙은 개
                    p.Blob(c, 15, 14.6f, 20.6f, 19, 19, 25, 15, 23.8f, 11, 25, 9.4f, 19, 15, 14.6f);
                    p.Disc(c, 6.8f, 14.6f, 2.4f, 3);
                    p.Disc(c, 11.8f, 8.8f, 2.4f, 3.2f);
                    p.Disc(c, 18.2f, 8.8f, 2.4f, 3.2f);
                    p.Disc(c, 23.2f, 14.6f, 2.4f, 3);
                    break;
                case 28: // 이름 없는 무덤
                    p.Curve(c, W, 4, 24, 6.6f, 14, 15, 10, 23.4f, 14, 26, 24);
                    p.Line(c, W, 2.4f, 24.4f, 27.6f, 24.4f);
                    p.Line(soft, 1.5f, 13, 9, 11.6f, 4.6f);
                    p.Line(soft, 1.5f, 15.4f, 8.8f, 15.8f, 3.6f);
                    p.Line(soft, 1.5f, 17.8f, 9.4f, 20, 5.4f);
                    break;
                case 29: // 눈을 쓸던 벗: 비
                    p.Line(c, 2.2f, 22.6f, 4, 14.4f, 15.4f);
                    p.Area(c, 12, 14, 17, 17.6f, 13.6f, 26.6f, 5, 21.6f);
                    for (int i = 0; i < 3; i++) p.Dot(soft, 18.6f + i * 3.6f, 25.6f - (i % 2) * 2.4f, 1.3f);
                    break;
                case 30: // 언 손을 잡아 준 이: 마주 잡은 손
                    p.Curve(c, 2.1f, 3, 12, 8, 10, 13, 11.6f, 18.4f, 17, 16.4f, 20, 11.4f, 16.6f);
                    p.Curve(c, 2.1f, 27, 20.4f, 22, 22, 17, 21.6f, 11.4f, 16.6f);
                    p.Curve(c, 2.1f, 27, 12, 22, 10, 17.4f, 11.2f, 14.6f, 13);
                    p.Curve(c, 2.1f, 3, 20.4f, 8, 22, 13, 21.4f);
                    break;
                case 31: // 돌아온 너: 연꽃
                    p.Curve(c, W, 15, 5, 19.6f, 13, 18, 20, 15, 22.6f, 12, 20, 10.4f, 13, 15, 5);
                    p.Curve(c, W, 9.6f, 11, 4.6f, 13.4f, 6, 20.4f, 13.4f, 22.8f);
                    p.Curve(c, W, 20.4f, 11, 25.4f, 13.4f, 24, 20.4f, 16.6f, 22.8f);
                    p.Curve(soft, 1.6f, 4, 25.4f, 15, 27.6f, 26, 25.4f);
                    break;
                default: // 종지기: 종
                    p.Bell(c, W, 15, 6, 1.35f);
                    p.Dot(c, 15, 27.4f, 1.6f);
                    break;
            }
        }
    }
}
