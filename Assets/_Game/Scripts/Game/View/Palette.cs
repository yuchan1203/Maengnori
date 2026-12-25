using UnityEngine;
using Maengnori.Core;

namespace Maengnori
{
    /// <summary>게임에 나오는 모든 색의 출처. 아트 바이블(Docs/DESIGN.md 7장)과 같은 값이다.</summary>
    public static class Palette
    {
        public static readonly Color Ink = Hex(0x0A0D14);       // 먹
        public static readonly Color Navy = Hex(0x131C2E);      // 남먹
        public static readonly Color Wash = Hex(0x34425A);      // 담묵
        public static readonly Color Paper = Hex(0xF1E8D6);     // 한지
        public static readonly Color Gold = Hex(0xF2B84B);      // 금
        public static readonly Color GoldDeep = Hex(0x7A5520);  // 어두운 금. 넓게 깔 때 쓴다
        public static readonly Color Vermilion = Hex(0xFF5A3C); // 주홍

        // 탁본. 놀이 화면의 글과 표는 이 여섯으로만 적는다
        public static readonly Color Mark = Hex(0xECEAE4);      // 먹이 닿지 않아 남은 흰 자국
        public static readonly Color MarkDim = Hex(0xB2B0AA);   // 곁들이는 글
        public static readonly Color MarkFaint = Hex(0x74736F); // 아직 할 수 없는 것
        public static readonly Color Ground = Hex(0x101114);    // 두드려 올린 먹
        public static readonly Color Torn = Hex(0xBFBBB0);      // 찢은 종이의 가장자리
        public static readonly Color Seal = Hex(0xE2452F);      // 인주. 지금 누를 수 있다
        public static readonly Color Leaf = Hex(0xECEAE4);      // 해가 뜬 뒤의 흰 종이. 글은 Ground로 적는다

        // 그늘과 빈자리
        public static readonly Color Shade = new Color(0.012f, 0.016f, 0.030f);    // 글 밑에 번지는 먹
        public static readonly Color Outline = new Color(0.03f, 0.04f, 0.07f);     // 꽃 그림의 테두리
        public static readonly Color Empty = new Color(0.24f, 0.28f, 0.36f);       // 아직 차지 않은 칸
        public static readonly Color Asleep = new Color(0.12f, 0.15f, 0.21f);      // 아직 깨지 않은 음

        public static readonly Color Frost = Hex(0x9CC8FF);    // 얼음꽃
        public static readonly Color Sprout = Hex(0x8FE69A);   // 새싹

        // 셰이더에 바로 넘기는 선형 색
        public static readonly Color StoneShade = new Color(0.035f, 0.045f, 0.07f); // 침묵석 둘레의 그늘
        public static readonly Color Hush = new Color(-0.55f, -0.62f, -0.75f);      // 빛을 거두어 가는 침묵의 물결
        public static readonly Color FeverWarm = new Color(1.0f, 0.55f, 0.22f);     // 맥놀이가 번지는 하늘
        public static readonly Color DawnMoon = new Color(1.6f, 0.95f, 0.6f);
        public static readonly Color DawnAmbientTop = new Color(0.75f, 0.5f, 0.42f);
        public static readonly Color DawnAmbientBottom = new Color(0.35f, 0.2f, 0.2f);
        public static readonly Color DawnMist = new Color(0.92f, 0.52f, 0.34f);
        public static readonly Color DawnTop = new Color(0.20f, 0.26f, 0.46f);
        public static readonly Color DawnLow = new Color(1.05f, 0.50f, 0.30f);
        // 해 질 녘. 아침보다 붉고 보랏빛이 깊다
        public static readonly Color DuskMoon = new Color(1.5f, 0.70f, 0.50f);
        public static readonly Color DuskAmbientTop = new Color(0.62f, 0.40f, 0.46f);
        public static readonly Color DuskAmbientBottom = new Color(0.30f, 0.16f, 0.22f);
        public static readonly Color DuskMist = new Color(0.74f, 0.31f, 0.29f);
        public static readonly Color DuskTop = new Color(0.15f, 0.13f, 0.34f);
        public static readonly Color DuskLow = new Color(0.92f, 0.32f, 0.24f);
        // 한낮. 산과 하늘은 흰 종이에 먹으로 그린 그림이 되고, 호수는 벼루에 고인 먹물이 된다. 꽃이 바래지 않게 빛은 낮춘다
        public static readonly Color NoonSun = new Color(1.25f, 1.20f, 1.10f);
        public static readonly Color NoonAmbientTop = new Color(0.60f, 0.63f, 0.66f);
        public static readonly Color NoonAmbientBottom = new Color(0.27f, 0.28f, 0.30f);
        public static readonly Color NoonMist = new Color(1.02f, 1.00f, 0.95f);
        public static readonly Color NoonTop = new Color(0.62f, 0.67f, 0.72f);
        public static readonly Color NoonLow = new Color(0.98f, 0.96f, 0.90f);

        /// <summary>오방색 다섯과 여운꽃. 순서는 Tone과 같다.</summary>
        public static readonly Color[] Tones =
        {
            Hex(0xF2B84B), Hex(0xE6EEF5), Hex(0x5B8CFF), Hex(0x45C79A), Hex(0xFF5A3C), Hex(0xBFD4FF)
        };

        /// <summary>음마다 다른 꽃의 생김새. x 길이, y 폭, z 벌어짐, w 뾰족함. 색을 가리기 어려운 사람도 모양으로 안다.</summary>
        public static readonly Vector4[] ToneShapes =
        {
            new Vector4(0.94f, 1.24f, 1.00f, 0.00f), // 궁: 넓고 둥근 사발
            new Vector4(1.26f, 0.54f, 0.98f, 1.00f), // 상: 가늘고 긴 별
            new Vector4(0.98f, 1.12f, 0.52f, 0.20f), // 우: 오므린 잔
            new Vector4(1.10f, 0.86f, 1.32f, 0.45f), // 각: 물 위에 납작하게 편 잎
            new Vector4(1.34f, 0.58f, 0.66f, 1.00f), // 치: 위로 타오르는 불꽃
            new Vector4(1.18f, 1.02f, 1.05f, 0.45f)
        };

        public static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        /// <summary>셰이더에 넘길 선형 색.</summary>
        public static Color Lin(Color c) => c.linear;
        public static Color Lin(int rgb) => Hex(rgb).linear;

        // 물결은 한 프레임에 천 개까지 그린다. 색을 그때마다 셈하지 않는다
        static readonly Color[] KindLin = System.Array.ConvertAll((RippleKind[])System.Enum.GetValues(typeof(RippleKind)), Fixed);
        static readonly Color[] ToneLin = System.Array.ConvertAll(Tones, c => c.linear);
        static readonly Color PaperLin = Lin(Paper);

        public static Color RippleColor(in Ripple r)
        {
            if (r.Kind != RippleKind.Lotus && r.Kind != RippleKind.Echo && r.Kind != RippleKind.Song) return KindLin[(int)r.Kind];
            return r.Tone < ToneLin.Length ? ToneLin[r.Tone] : PaperLin;
        }

        static Color Fixed(RippleKind kind)
        {
            switch (kind)
            {
                case RippleKind.Tap: return Lin(0xFFF1D2);
                case RippleKind.Heavy: return Lin(0xFFD98A);
                case RippleKind.Wind: return Lin(0xCFE6E0);
                case RippleKind.Rain: return Lin(0x9DB7E8);
                case RippleKind.Koi: return Lin(0xFFB08A);
                case RippleKind.Drum: return Lin(0xFF9A5A);
                case RippleKind.Lightning: return Lin(0xD9E6FF);
                case RippleKind.Bell: return Lin(0xFFD27A);
                case RippleKind.Silence: return Color.black;
                default: return Color.clear;
            }
        }
    }

    public enum AirKind { Firefly, Maple, Snow, Blossom, Rain, Ember }

    /// <summary>한 계절의 하늘과 물, 공기.</summary>
    public struct SeasonLook
    {
        public Color Zenith, Horizon, Cloud, Mist, Moon, AmbientTop, AmbientBottom, WaterDeep, WaterShallow, Ink;
        public float MistAmount, Stars, Clouds, Milky, Aurora;
        public AirKind Air;
        public int AirCount;
        public float AirPower, Wind, AirSize;
        public Color AirA, AirB;
        public float Warmth; // 화면 색온도

        static Color L(int hex, float gain = 1) => Palette.Lin(hex) * gain;

        public static readonly SeasonLook[] All =
        {
            // 늦여름: 남빛 밤, 풀벌레와 반딧불
            new SeasonLook
            {
                Zenith = L(0x0B1226), Horizon = L(0x2C3E63), Cloud = L(0x3C4C70), Mist = L(0x2A3A58), Moon = L(0xFFEBC4, 1.15f),
                AmbientTop = L(0x3A4C74), AmbientBottom = L(0x1C2438), WaterDeep = L(0x0C121F), WaterShallow = L(0x1A2740), Ink = L(0x0B1020),
                MistAmount = 1, Stars = 1, Clouds = .55f, Milky = .9f,
                Air = AirKind.Firefly, AirCount = 150, AirPower = .9f, Wind = .1f, AirSize = .17f, AirA = L(0xD8F07A, 1.3f), AirB = L(0xFFE28A, 1.3f), Warmth = 4
            },
            // 가을: 잿빛 보라, 단풍
            new SeasonLook
            {
                Zenith = L(0x0E0F22), Horizon = L(0x4A3A55), Cloud = L(0x5C4A5E), Mist = L(0x3C3550), Moon = L(0xFFDFA8, 1.35f),
                AmbientTop = L(0x4C4468), AmbientBottom = L(0x261E30), WaterDeep = L(0x0F0E1B), WaterShallow = L(0x251E36), Ink = L(0x100C1C),
                MistAmount = 1, Stars = .9f, Clouds = .75f, Milky = .5f,
                Air = AirKind.Maple, AirCount = 130, AirPower = 1, Wind = .8f, AirSize = .17f, AirA = L(0xE0482A), AirB = L(0xF0A338), Warmth = 12
            },
            // 겨울: 푸른 새벽빛, 눈
            new SeasonLook
            {
                Zenith = L(0x081020), Horizon = L(0x35566E), Cloud = L(0x4C6A80), Mist = L(0x48637A), Moon = L(0xE4F0FF, 1.3f),
                AmbientTop = L(0x4E6C8C), AmbientBottom = L(0x23303F), WaterDeep = L(0x0A1420), WaterShallow = L(0x1D3345), Ink = L(0x0C1622),
                MistAmount = 1, Stars = 1.2f, Clouds = .4f, Milky = .7f, Aurora = .55f,
                Air = AirKind.Snow, AirCount = 620, AirPower = .85f, Wind = .35f, AirSize = .085f, AirA = L(0xE8F2FF), AirB = L(0xBFD6F0), Warmth = -14
            },
            // 봄: 연보라, 벚꽃
            new SeasonLook
            {
                Zenith = L(0x101230), Horizon = L(0x5A4A78), Cloud = L(0x7A6088), Mist = L(0x4E4668), Moon = L(0xFFEFE6, 1.3f),
                AmbientTop = L(0x5C5684), AmbientBottom = L(0x2A2438), WaterDeep = L(0x100F20), WaterShallow = L(0x2A2546), Ink = L(0x120F22),
                MistAmount = 1, Stars = .8f, Clouds = .8f, Milky = .5f,
                Air = AirKind.Blossom, AirCount = 260, AirPower = 1, Wind = .6f, AirSize = .115f, AirA = L(0xFFC4D2), AirB = L(0xFFE8EC), Warmth = 3
            },
            // 여름: 먹구름과 비
            new SeasonLook
            {
                Zenith = L(0x070B14), Horizon = L(0x24384A), Cloud = L(0x33485C), Mist = L(0x283A4A), Moon = L(0xDDE8F0, .95f),
                AmbientTop = L(0x344A60), AmbientBottom = L(0x182430), WaterDeep = L(0x080E17), WaterShallow = L(0x162838), Ink = L(0x080E16),
                MistAmount = 1.1f, Stars = .35f, Clouds = 1.35f, Milky = .1f,
                Air = AirKind.Rain, AirCount = 520, AirPower = .55f, Wind = 1.2f, AirSize = .12f, AirA = L(0x9FC0E6), AirB = L(0xC8DCF4), Warmth = -6
            },
            // 제야: 맑게 갠 섣달그믐
            new SeasonLook
            {
                Zenith = L(0x0A0C1C), Horizon = L(0x3C3456), Cloud = L(0x584A66), Mist = L(0x3A3650), Moon = L(0xFFF2D8, 1.4f),
                AmbientTop = L(0x4A4870), AmbientBottom = L(0x241E30), WaterDeep = L(0x0C0D1A), WaterShallow = L(0x221F38), Ink = L(0x0E0C1A),
                MistAmount = 1, Stars = 1.5f, Clouds = .35f, Milky = 1.3f,
                Air = AirKind.Ember, AirCount = 160, AirPower = .9f, Wind = .4f, AirSize = .11f, AirA = L(0xFFC46A, 1.4f), AirB = L(0xFF8A4A, 1.3f), Warmth = 8
            }
        };

        public static SeasonLook Lerp(in SeasonLook a, in SeasonLook b, float t)
        {
            var r = t < .5f ? a : b;
            r.Zenith = Color.Lerp(a.Zenith, b.Zenith, t);
            r.Horizon = Color.Lerp(a.Horizon, b.Horizon, t);
            r.Cloud = Color.Lerp(a.Cloud, b.Cloud, t);
            r.Mist = Color.Lerp(a.Mist, b.Mist, t);
            r.Moon = Color.Lerp(a.Moon, b.Moon, t);
            r.AmbientTop = Color.Lerp(a.AmbientTop, b.AmbientTop, t);
            r.AmbientBottom = Color.Lerp(a.AmbientBottom, b.AmbientBottom, t);
            r.WaterDeep = Color.Lerp(a.WaterDeep, b.WaterDeep, t);
            r.WaterShallow = Color.Lerp(a.WaterShallow, b.WaterShallow, t);
            r.Ink = Color.Lerp(a.Ink, b.Ink, t);
            r.MistAmount = Mathf.Lerp(a.MistAmount, b.MistAmount, t);
            r.Stars = Mathf.Lerp(a.Stars, b.Stars, t);
            r.Clouds = Mathf.Lerp(a.Clouds, b.Clouds, t);
            r.Milky = Mathf.Lerp(a.Milky, b.Milky, t);
            r.Aurora = Mathf.Lerp(a.Aurora, b.Aurora, t);
            r.Warmth = Mathf.Lerp(a.Warmth, b.Warmth, t);
            // 공기는 한쪽이 잦아든 뒤 다른 쪽이 인다
            r.AirPower *= Mathf.Abs(t * 2 - 1);
            return r;
        }
    }
}
