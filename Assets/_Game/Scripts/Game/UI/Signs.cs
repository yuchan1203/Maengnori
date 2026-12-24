using UnityEngine;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>쪽지의 움직이는 그림(<see cref="Picto"/>)에 놓는 작은 그림. 화면의 단추와 이름표에는 그림 대신 글자를 쓴다.</summary>
    public enum Sign
    {
        // 기예
        Wide, Breath,
        // 악기. 순서는 InstrumentId와 같다
        WindBell, CloudGong, WoodenFish, Drum,
        // 셈에 쓰는 것과 일어나는 일
        Echo, Glow, Time, Auto
    }

    /// <summary>작은 그림의 모양. 가로세로 30칸에 그린다.</summary>
    public static class Signs
    {
        public static void Draw(in Pen p, Sign sign, Color c)
        {
            Color soft = Ink.A(c, c.a * 0.55f);
            switch (sign)
            {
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
                case Sign.Echo: // 울림 알
                    p.Oval(soft, 1.3f, 15, 15, 10.6f, 10.6f);
                    p.Dot(c, 15, 15, 5.8f);
                    break;
                case Sign.Glow: // 여운. 별을 켜는 빛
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
                case Sign.Auto: // 스스로 도는 연잎
                    p.Arc(c, 2.0f, 15, 15, 10.4f, 10.4f, 200, 338);
                    p.Tip(c, 25.2f, 12.4f, 3.8f, 72);
                    p.Arc(c, 2.0f, 15, 15, 10.4f, 10.4f, 20, 158);
                    p.Tip(c, 4.8f, 17.6f, 3.8f, 252);
                    p.Dot(c, 15, 15, 3.0f);
                    break;
            }
        }
    }
}
