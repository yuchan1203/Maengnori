using System;

namespace Maengnori.Core
{
    // ─── 막 ───────────────────────────────────────────────────────────

    public sealed class ActDef
    {
        public string Season;
        public float LakeRadius;
        public TargetRule StoneRule;
        /// <summary>돌 네 개의 단단함. 시뮬레이터의 calibrate 결과로 정한다.</summary>
        public double[] StoneHp;
        /// <summary>돌을 깰 때마다 모든 울림에 영구히 곱해지는 값.</summary>
        public double StoneMult = 1;
        /// <summary>돌의 위치(호수 반지름 기준 거리, 각도).</summary>
        public (float dist, float deg)[] Stones;
        /// <summary>돌이 깨질 때마다 그림 한 폭과 함께 떠오르는 말.</summary>
        public string[] Epitaph;
    }

    // ─── 음 ───────────────────────────────────────────────────────────

    public sealed class ToneDef
    {
        public string Name;
        public double Cost, Value;
        public float RadiusMult, RechargeMult;
        public int Stage;
    }

    // ─── 기예 ─────────────────────────────────────────────────────────

    /// <summary>순서는 Content.Arts 배열과 저장 데이터의 번호다.</summary>
    public enum ArtId { Clear, Strike, Wide, Breath, Overlap, Ensemble, Harmony, Loop }

    public sealed class ArtDef
    {
        public ArtId Id;
        public string Name;
        public int Max;
        public double Cost, Ratio;
        public int Stage;
        /// <summary>한 단마다 달라지는 값. 무엇의 값인지는 그림이 말한다.</summary>
        public Func<int, string> Effect;
    }

    // ─── 악기 ─────────────────────────────────────────────────────────

    public enum InstrumentId { WindBell, CloudGong, WoodenFish, Drum }

    public sealed class InstrumentDef
    {
        public InstrumentId Id;
        public string Name;
        public double Cost, Ratio;
        public int Stage;
        public double PulseCost;
    }

    // ─── 화두 ─────────────────────────────────────────────────────────

    public enum KoanId { None, Wide, Haste, Alone, NonAction, Dissonance, OneBreath }

    /// <summary>화두가 키우거나 거두는 것. 화면은 이것으로 그림을 고른다.</summary>
    public enum Feel { None, Reach, Rest, Price, Echo, Tap, Overlap, Streak, Fever, Band }

    public sealed class KoanDef
    {
        public KoanId Id;
        public string Name;
        public Feel Gain, Loss;
        /// <summary>달라지는 만큼. 비어 있으면 아예 할 수 없다는 뜻이다.</summary>
        public string GainBy = "", LossBy = "";
        public int Stage;
    }

    // ─── 업적 ─────────────────────────────────────────────────────────

    /// <summary>구슬 한 줄에 꿰이는 업적의 갈래.</summary>
    public enum FeatKind { Chain, Streak, Ring, Lotus, Star, Guest, Ghost, Koan, Fever, Season, Alone, First, Vast }

    public sealed class AchievementDef
    {
        public FeatKind Kind;
        public double Goal;
        public Func<Game, double> Now;
        public bool Test(Game g) => Now(g) >= Goal;
    }

    public static partial class Content
    {
        public const int StonesPerAct = 4;
        public const int SeasonActs = 5;
        public const int FinaleAct = 5;
        public const int BellCount = 33;

        public static readonly ActDef[] Acts =
        {
            new ActDef
            {
                Season = "늦여름",
                LakeRadius = 8.5f, StoneRule = TargetRule.Any, StoneMult = 1.5,
                StoneHp = new double[] { 2.2e4, 2.2e6, 4e10, 2e12 },
                Stones = new[] { (0.50f, 35f), (0.60f, 205f), (0.62f, 120f), (0.60f, 300f) },
                Epitaph = new[] { "해마다 종이\n서른세 번\n울렸다.", "그치면\n새해가 떴다.", "종지기는\n손으로 들었다.", "그해 겨울은\n길었다." }
            },
            new ActDef
            {
                Season = "가을",
                LakeRadius = 10.5f, StoneRule = TargetRule.Moonlit, StoneMult = 2,
                StoneHp = new double[] { 1e15, 1.6e17, 3.2e19, 1.3e20 },
                Stones = new[] { (0.62f, 60f), (0.64f, 180f), (0.60f, 285f), (0.66f, 0f) },
                Epitaph = new[] { "그믐밤,\n홀로 올랐다.", "치고,\n이름을 불렀다.", "떠난 이가\n서른셋.", "한 번에\n한 사람씩." }
            },
            new ActDef
            {
                Season = "겨울",
                LakeRadius = 12.5f, StoneRule = TargetRule.Overlap, StoneMult = 3,
                StoneHp = new double[] { 7.9e21, 4e23, 3.2e29, 1e33 },
                Stones = new[] { (0.58f, 90f), (0.66f, 220f), (0.62f, 330f), (0.62f, 160f) },
                Epitaph = new[] { "서른 번째,\n눈이 왔다.", "서른한 번째,\n손이 얼었다.", "서른두 번째가\n호수를 건넜다.", "마지막은\n제 이름이었다." }
            },
            new ActDef
            {
                Season = "봄",
                LakeRadius = 15f, StoneRule = TargetRule.Streak, StoneMult = 3,
                StoneHp = new double[] { 1e35, 1.6e36, 1.6e47, 2.5e51 },
                Stones = new[] { (0.60f, 140f), (0.66f, 30f), (0.62f, 255f), (0.66f, 200f) },
                Epitaph = new[] { "울지 못한 종이\n밤을 붙들었다.", "해는\n오지 않았다.", "종각이\n가라앉았다.", "소리는\n멀어질 뿐이다." }
            },
            new ActDef
            {
                Season = "여름",
                LakeRadius = 17.5f, StoneRule = TargetRule.Fever, StoneMult = 3,
                StoneHp = new double[] { 5e53, 1e57, 1e60, 3.2e61 },
                Stones = new[] { (0.62f, 75f), (0.66f, 195f), (0.64f, 315f), (0.55f, 270f) },
                Epitaph = new[] { "소리 하나가\n천 년을\n떠돌았다.", "꽃 한 송이\n흔들 만큼\n작아졌다.", "그 소리가\n물을 두드렸다.", "그게 너다." }
            },
            new ActDef
            {
                Season = "제야",
                LakeRadius = 19f, StoneRule = TargetRule.Any,
                StoneHp = new double[0], Stones = new (float, float)[0], Epitaph = new string[0]
            }
        };

        public static readonly ToneDef[] Tones =
        {
            new ToneDef { Name = "궁", Cost = 12, Value = 1, RadiusMult = 1f, RechargeMult = 1f, Stage = 0 },
            new ToneDef { Name = "상", Cost = 1.5e3, Value = 14, RadiusMult = 1.3f, RechargeMult = 1f, Stage = 2 },
            new ToneDef { Name = "우", Cost = 1e12, Value = 3e3, RadiusMult = 1f, RechargeMult = 1f, Stage = 6 },
            new ToneDef { Name = "각", Cost = 1e19, Value = 6e5, RadiusMult = 1f, RechargeMult = 1f, Stage = 10 },
            new ToneDef { Name = "치", Cost = 1e26, Value = 1.2e8, RadiusMult = 1f, RechargeMult = 1f, Stage = 14 }
        };

        /// <summary>합주의 배율은 연쇄에 따라 달라진다. 값을 적을 때는 연쇄가 이만큼일 때를 보인다.</summary>
        public const int ChainShown = 100;

        public static readonly ArtDef[] Arts =
        {
            new ArtDef { Id = ArtId.Clear, Name = "맑은 소리",
                Max = 999, Cost = 60, Ratio = 24, Stage = 0, Effect = l => Num.Mult(Math.Pow(2, l)) },
            new ArtDef { Id = ArtId.Strike, Name = "깊은 타종",
                Max = 40, Cost = 60, Ratio = 7, Stage = 0, Effect = l => Num.Mult(1 + 0.15 * l) },
            new ArtDef { Id = ArtId.Wide, Name = "넓은 물결",
                Max = 10, Cost = 200, Ratio = 40, Stage = 0, Effect = l => "+" + l * 6 + "%" },
            new ArtDef { Id = ArtId.Breath, Name = "빠른 숨결",
                Max = 14, Cost = 800, Ratio = 40, Stage = 1, Effect = l => Num.Faster(Math.Pow(0.93, l)) },
            new ArtDef { Id = ArtId.Overlap, Name = "겹물결",
                Max = 60, Cost = 4000, Ratio = 40, Stage = 1, Effect = l => "+" + (20 + l * 15) + "%" },
            new ArtDef { Id = ArtId.Ensemble, Name = "합주",
                Max = 20, Cost = 5e4, Ratio = 150, Stage = 2, Effect = l => Num.Mult(Math.Pow(1 + ChainShown, 0.10 + 0.015 * l)) },
            new ArtDef { Id = ArtId.Harmony, Name = "상생",
                Max = 20, Cost = 1e5, Ratio = 150, Stage = 2, Effect = l => Num.Mult(1.40 + 0.03 * l) },
            new ArtDef { Id = ArtId.Loop, Name = "고리",
                Max = 10, Cost = 1e28, Ratio = 200, Stage = 14, Effect = l => "+" + l }
        };

        public static readonly InstrumentDef[] Instruments =
        {
            new InstrumentDef { Id = InstrumentId.WindBell, Name = "풍경", Cost = 2e6, Ratio = 80, Stage = 4, PulseCost = 0.25 },
            new InstrumentDef { Id = InstrumentId.CloudGong, Name = "운판", Cost = 5e13, Ratio = 120, Stage = 8, PulseCost = 0.35 },
            new InstrumentDef { Id = InstrumentId.WoodenFish, Name = "목어", Cost = 1e24, Ratio = 200, Stage = 12, PulseCost = 0.35 },
            new InstrumentDef { Id = InstrumentId.Drum, Name = "법고", Cost = 1e36, Ratio = 400, Stage = 16, PulseCost = 0.5 }
        };

        public static readonly KoanDef[] Koans =
        {
            new KoanDef { Id = KoanId.None, Name = "", Stage = 7 },
            new KoanDef { Id = KoanId.Wide, Name = "넓게", Gain = Feel.Reach, GainBy = "+45%", Loss = Feel.Rest, LossBy = "-26%", Stage = 7 },
            new KoanDef { Id = KoanId.Haste, Name = "서둘러", Gain = Feel.Rest, GainBy = "+67%", Loss = Feel.Reach, LossBy = "-25%", Stage = 7 },
            new KoanDef { Id = KoanId.Alone, Name = "홀로", Gain = Feel.Echo, GainBy = "×6", Loss = Feel.Price, LossBy = "×40", Stage = 9 },
            new KoanDef { Id = KoanId.NonAction, Name = "무위", Gain = Feel.Echo, GainBy = "×2.5", Loss = Feel.Tap, Stage = 11 },
            new KoanDef { Id = KoanId.Dissonance, Name = "파음", Gain = Feel.Overlap, GainBy = "×5", Loss = Feel.Streak, Stage = 13 },
            new KoanDef { Id = KoanId.OneBreath, Name = "한 호흡", Gain = Feel.Fever, GainBy = "×3", Loss = Feel.Band, Stage = 15 }
        };

        /// <summary>노래를 못 끝낸 이의 자리와, 그 노래를 이어 주었을 때 부르는 이름.</summary>
        public const int Singer = 6;
        public const string SingerDone = "노래를 끝마친 이에게.";

        /// <summary>저마다의 놀이를 들고 찾아오는 이. 차례는 GuestId와 같다.</summary>
        public static readonly GuestDef[] Guests =
        {
            new GuestDef { Line = 29, Stage = 9, Act = 2, Helped = "눈길에서 만난 벗에게.", Comes = 3.5f, Thanks = 6.5f, Leaves = 4.5f },
            new GuestDef { Line = 3, Stage = 13, Act = 3, Helped = "산벚을 피운 이에게.", Comes = 4f, Thanks = 4.5f, Leaves = 7f },
            new GuestDef { Line = 4, Stage = 17, Act = 4, Helped = "편지를 부친 이에게.", Comes = 4.5f, Thanks = 6f, Leaves = 4.5f },
            new GuestDef { Line = 27, Stage = 19, Act = 4, Helped = "종각을 지키는 개에게.", Comes = 5f, Thanks = 4f, Leaves = 3f }
        };

        /// <summary>제야의 종 서른세 번. 한 번에 한 사람씩 부른다.</summary>
        public static readonly string[] BellLines =
        {
            "먼저 잠든 이에게.",
            "배 타고 나간 이에게.",
            "이름 없던 아이에게.",
            "산벚을 심던 이에게.",
            "편지를 못 부친 이에게.",
            "우물을 지킨 이에게.",
            "노래를 못 끝낸 이에게.",
            "신을 벗어 준 이에게.",
            "늦게 울던 이에게.",
            "문을 열어 둔 이에게.",
            "물을 대어 준 이에게.",
            "고개를 넘은 이에게.",
            "손도장을 남긴 이에게.",
            "아픔을 숨긴 이에게.",
            "쌍둥이의 하나에게.",
            "피리를 깎던 이에게.",
            "열일곱에 멈춘 이에게.",
            "불로 되돌아간 이에게.",
            "밥을 지어 둔 이에게.",
            "돌담을 쌓던 손에게.",
            "길을 묻던 이에게.",
            "바다를 못 본 이에게.",
            "웃음이 크던 이에게.",
            "빈집을 찾아온 이에게.",
            "약을 달이던 이에게.",
            "누군가의 어머니에게.",
            "누군가의 아버지에게.",
            "함께 늙은 개에게.",
            "이름 없는 무덤에.",
            "눈을 쓸던 벗에게.",
            "언 손을 잡아 준 이에게.",
            "돌아온 너에게.",
            "종지기에게."
        };

        /// <summary>도안이 열리는 단계. 이름 대신 길의 모양 그대로 보여 준다.</summary>
        public static readonly (PatternId id, int stage)[] PatternList =
        {
            (PatternId.Scatter, 1), (PatternId.BigRing, 1), (PatternId.Embrace, 1), (PatternId.Rings, 5),
            (PatternId.Petals, 8), (PatternId.Spiral, 9), (PatternId.Knot, 11), (PatternId.Beads, 13)
        };

        /// <summary>같은 음의 연꽃이 이 수에 이를 때마다 그 음의 울림이 커진다.</summary>
        public static readonly int[] Milestones = { 10, 25, 50, 100, 150, 200, 250, 300, 350, 400, 450, 500 };

        public static int StageOf(int act, int stones) => act * StonesPerAct + stones;
    }
}
