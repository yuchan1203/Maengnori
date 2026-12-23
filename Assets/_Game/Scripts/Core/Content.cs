using System;

namespace Maengnori.Core
{
    // ─── 막 ───────────────────────────────────────────────────────────

    public sealed class ActDef
    {
        public string Season, Title, Element, Intro;
        public float LakeRadius;
        public TargetRule StoneRule;
        public string StoneHint;
        /// <summary>돌 네 개의 단단함. 시뮬레이터의 calibrate 결과로 정한다.</summary>
        public double[] StoneHp;
        /// <summary>돌을 깰 때마다 모든 울림에 영구히 곱해지는 값.</summary>
        public double StoneMult = 1;
        /// <summary>돌의 위치(호수 반지름 기준 거리, 각도).</summary>
        public (float dist, float deg)[] Stones;
        /// <summary>돌이 깨질 때마다 떠오르는 비문.</summary>
        public string[] Epitaph;
        public string Reward;
    }

    // ─── 음 ───────────────────────────────────────────────────────────

    public sealed class ToneDef
    {
        public string Name, Hanja, Element, Desc;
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
        public string Name, Desc;
        public int Max;
        public double Cost, Ratio;
        public int Stage;
        public Func<int, string> Effect;
    }

    // ─── 악기 ─────────────────────────────────────────────────────────

    public enum InstrumentId { WindBell, CloudGong, WoodenFish, Drum }

    public sealed class InstrumentDef
    {
        public InstrumentId Id;
        public string Name, Hanja, Passive, Active;
        public double Cost, Ratio;
        public int Stage;
        public double PulseCost;
    }

    // ─── 화두 ─────────────────────────────────────────────────────────

    public enum KoanId { None, Wide, Haste, Alone, NonAction, Dissonance, OneBreath }

    public sealed class KoanDef
    {
        public KoanId Id;
        public string Name, Line, Gain, Price;
        public int Stage;
    }

    // ─── 업적 ─────────────────────────────────────────────────────────

    public sealed class AchievementDef
    {
        public string Name, Desc;
        public Func<Game, bool> Test;
        public bool Hidden;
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
                Season = "늦여름", Title = "첫 울림", Element = "토",
                Intro = "천 년 만에, 수면이 떨린다.",
                LakeRadius = 8.5f, StoneRule = TargetRule.Any, StoneMult = 1.5,
                StoneHint = "연꽃을 곁에 두고 울리면 금이 간다.",
                StoneHp = new double[] { 2.2e4, 2.2e6, 4e10, 2e12 },
                Stones = new[] { (0.50f, 35f), (0.60f, 205f), (0.62f, 120f), (0.60f, 300f) },
                Epitaph = new[]
                {
                    "이 절의 종은 해마다 섣달그믐에 서른세 번 울렸다.",
                    "종소리가 그치면 새해의 해가 떴다. 그것이 약속이었다.",
                    "종지기는 귀가 어두웠으나, 손바닥으로 소리를 들었다.",
                    "그해 겨울은 유난히 길었다고, 처마의 풍경이 말한다."
                },
                Reward = "처마의 풍경"
            },
            new ActDef
            {
                Season = "가을", Title = "달을 부르다", Element = "금",
                Intro = "잎이 지는 소리가 물에 닿는다.",
                LakeRadius = 10.5f, StoneRule = TargetRule.Moonlit, StoneMult = 2,
                StoneHint = "달그림자가 돌에 닿아 있을 때만 깊게 금이 간다. 길게 눌러 모아 치면 달그림자가 그리로 온다.",
                StoneHp = new double[] { 1e15, 1.6e17, 3.2e19, 1.3e20 },
                Stones = new[] { (0.62f, 60f), (0.64f, 180f), (0.60f, 285f), (0.66f, 0f) },
                Epitaph = new[]
                {
                    "섣달그믐 밤, 종지기는 홀로 누각에 올랐다.",
                    "하나를 치고 숨을 고르고, 둘을 치고 이름을 불렀다.",
                    "서른세 번은 떠난 이들의 수였다. 한 번에 한 사람씩.",
                    "구름 모양 운판이 그 이름들을 하늘로 날랐다."
                },
                Reward = "구름 운판"
            },
            new ActDef
            {
                Season = "겨울", Title = "얼음 아래", Element = "수",
                Intro = "호수가 숨을 멈춘 자리마다 얼음이 핀다.",
                LakeRadius = 12.5f, StoneRule = TargetRule.Overlap, StoneMult = 3,
                StoneHint = "여러 물결이 한꺼번에 닿아야 금이 간다. 돌을 둥글게 에워싸면 사방에서 닿는다.",
                StoneHp = new double[] { 7.9e21, 4e23, 3.2e29, 1e33 },
                Stones = new[] { (0.58f, 90f), (0.66f, 220f), (0.62f, 330f), (0.62f, 160f) },
                Epitaph = new[]
                {
                    "서른 번째에 눈이 내렸다. 서른한 번째에 손이 얼었다.",
                    "서른두 번째 소리가 호수를 건너갔다.",
                    "종지기는 마지막 이름을 부르지 못했다. 자기 이름이었다.",
                    "목어는 물속에서 그 소리를 끝까지 따라갔다."
                },
                Reward = "나무 물고기, 목어"
            },
            new ActDef
            {
                Season = "봄", Title = "고리가 닫히다", Element = "목",
                Intro = "얼음이 풀린 자리에서 먼저 싹이 운다.",
                LakeRadius = 15f, StoneRule = TargetRule.Streak, StoneMult = 3,
                StoneHint = "상생이 두 단 이상 이어진 물결에만 금이 간다.",
                StoneHp = new double[] { 1e35, 1.6e36, 1.6e47, 2.5e51 },
                Stones = new[] { (0.60f, 140f), (0.66f, 30f), (0.62f, 255f), (0.66f, 200f) },
                Epitaph = new[]
                {
                    "울리지 않은 서른세 번째가 밤을 붙들었다.",
                    "해는 오지 않았고, 누각은 제 무게로 가라앉았다.",
                    "그러나 소리는 사라지지 않는다. 멀어질 뿐이다.",
                    "법고가 묻는다. 그 소리는 지금 어디쯤 있는가."
                },
                Reward = "큰북, 법고"
            },
            new ActDef
            {
                Season = "여름", Title = "종이 떠오르다", Element = "화",
                Intro = "먼 천둥이 물 밑의 쇠를 깨운다.",
                LakeRadius = 17.5f, StoneRule = TargetRule.Fever, StoneMult = 3,
                StoneHint = "맥놀이가 일어난 동안에만 깊게 금이 간다.",
                StoneHp = new double[] { 5e53, 1e57, 1e60, 3.2e61 },
                Stones = new[] { (0.62f, 75f), (0.66f, 195f), (0.64f, 315f), (0.55f, 270f) },
                Epitaph = new[]
                {
                    "천 년 동안 호수를 떠돌며 작아진 소리가 하나 있다.",
                    "연꽃 한 송이를 간신히 흔들 만큼 작아진 소리.",
                    "그 소리가 수면을 두드렸다. 그날이 첫날이었다.",
                    "너는 서른두 번째 종소리의 여운이다."
                },
                Reward = "범종"
            },
            new ActDef
            {
                Season = "제야", Title = "서른세 번", Element = "오행",
                Intro = "한 번에 한 사람씩. 마지막은 종지기의 이름으로.",
                LakeRadius = 19f, StoneRule = TargetRule.Any,
                StoneHint = "", StoneHp = new double[0], Stones = new (float, float)[0], Epitaph = new string[0],
                Reward = "해돋이"
            }
        };

        public static readonly ToneDef[] Tones =
        {
            new ToneDef { Name = "궁", Hanja = "宮", Element = "토", Desc = "바탕음. 한 송이마다 모든 음이 0.5%씩 커진다.",
                Cost = 12, Value = 1, RadiusMult = 1f, RechargeMult = 1f, Stage = 0 },
            new ToneDef { Name = "상", Hanja = "商", Element = "금", Desc = "쇳소리. 물결이 30% 더 멀리 간다.",
                Cost = 1.5e3, Value = 14, RadiusMult = 1.3f, RechargeMult = 1f, Stage = 2 },
            new ToneDef { Name = "우", Hanja = "羽", Element = "수", Desc = "물소리. 잠시 뒤 물결을 한 번 더 낸다.",
                Cost = 1e12, Value = 3e3, RadiusMult = 1f, RechargeMult = 1f, Stage = 6 },
            new ToneDef { Name = "각", Hanja = "角", Element = "목", Desc = "나무 소리. 울릴 때마다 자라서 오늘 밤 내내 더 커진다.",
                Cost = 1e19, Value = 6e5, RadiusMult = 1f, RechargeMult = 1f, Stage = 10 },
            new ToneDef { Name = "치", Hanja = "徵", Element = "화", Desc = "불 소리. 곁의 연꽃을 더 빨리 깨운다.",
                Cost = 1e26, Value = 1.2e8, RadiusMult = 1f, RechargeMult = 1f, Stage = 14 }
        };

        public static readonly ArtDef[] Arts =
        {
            new ArtDef { Id = ArtId.Clear, Name = "맑은 소리", Desc = "모든 울림이 두 배가 된다.",
                Max = 999, Cost = 60, Ratio = 24, Stage = 0, Effect = l => Num.Mult(Math.Pow(2, l)) },
            new ArtDef { Id = ArtId.Strike, Name = "깊은 타종", Desc = "직접 두드려 울린 연꽃이 더 크게 운다. 침묵석에도 깊이 박힌다.",
                Max = 40, Cost = 60, Ratio = 7, Stage = 0, Effect = l => "타종 " + Num.Mult(1 + 0.15 * l) },
            new ArtDef { Id = ArtId.Wide, Name = "넓은 물결", Desc = "물결이 더 멀리 퍼진다. 듬성한 길도 이어진다.",
                Max = 10, Cost = 200, Ratio = 40, Stage = 0, Effect = l => "반경 +" + l * 6 + "%" },
            new ArtDef { Id = ArtId.Breath, Name = "빠른 숨결", Desc = "연꽃이 더 빨리 깨어난다. 더 작은 고리도 돈다.",
                Max = 14, Cost = 800, Ratio = 40, Stage = 1, Effect = l => "회복 시간 " + Num.Percent(Math.Pow(0.93, l)) },
            new ArtDef { Id = ArtId.Overlap, Name = "겹물결", Desc = "겹쳐 닿은 물결이 더 크게 운다. 맥이 차기 시작한다.",
                Max = 60, Cost = 4000, Ratio = 40, Stage = 1, Effect = l => "겹물결 +" + (20 + l * 15) + "%" },
            new ArtDef { Id = ArtId.Ensemble, Name = "합주", Desc = "함께 우는 연꽃이 많을수록 더 커진다.",
                Max = 20, Cost = 5e4, Ratio = 150, Stage = 2, Effect = l => "연쇄 100송이에 " + Num.Mult(Math.Pow(101, 0.10 + 0.015 * l)) },
            new ArtDef { Id = ArtId.Harmony, Name = "상생", Desc = "낳는 음을 이어 울릴 때의 배율이 오른다.",
                Max = 20, Cost = 1e5, Ratio = 150, Stage = 2, Effect = l => "단마다 ×" + (1.40 + 0.03 * l).ToString("0.00") },
            new ArtDef { Id = ArtId.Loop, Name = "고리", Desc = "상생이 쌓이는 한도가 한 단 늘어난다.",
                Max = 10, Cost = 1e28, Ratio = 200, Stage = 14, Effect = l => "한도 +" + l + "단" }
        };

        public static readonly InstrumentDef[] Instruments =
        {
            new InstrumentDef { Id = InstrumentId.WindBell, Name = "풍경", Hanja = "風磬",
                Passive = "바람이 가장 오래 쉰 자리를 두드린다.", Active = "모든 길에 물결을 더 띄운다.",
                Cost = 2e6, Ratio = 80, Stage = 4, PulseCost = 0.25 },
            new InstrumentDef { Id = InstrumentId.CloudGong, Name = "운판", Hanja = "雲版",
                Passive = "이따금 비가 내려 연꽃을 울린다.", Active = "소나기를 부른다.",
                Cost = 5e13, Ratio = 120, Stage = 8, PulseCost = 0.35 },
            new InstrumentDef { Id = InstrumentId.WoodenFish, Name = "목어", Hanja = "木魚",
                Passive = "잉어가 헤엄치며 물결을 남긴다.", Active = "잉어 떼를 부른다.",
                Cost = 1e24, Ratio = 200, Stage = 12, PulseCost = 0.35 },
            new InstrumentDef { Id = InstrumentId.Drum, Name = "법고", Hanja = "法鼓",
                Passive = "북소리가 모든 연꽃을 차례로 울린다.", Active = "곧바로 크게 한 번 더 친다.",
                Cost = 1e36, Ratio = 400, Stage = 16, PulseCost = 0.5 }
        };

        public static readonly KoanDef[] Koans =
        {
            new KoanDef { Id = KoanId.None, Name = "화두 없이", Line = "오늘은 그저 듣는다.", Gain = "", Price = "", Stage = 7 },
            new KoanDef { Id = KoanId.Wide, Name = "넓게", Line = "멀리 가는 소리는 서두르지 않는다.",
                Gain = "물결 반경 +45%", Price = "회복 시간 +35%", Stage = 7 },
            new KoanDef { Id = KoanId.Haste, Name = "서둘러", Line = "숨이 차기 전에 다음 숨이 온다.",
                Gain = "회복 시간 -40%", Price = "물결 반경 -25%", Stage = 7 },
            new KoanDef { Id = KoanId.Alone, Name = "홀로", Line = "적은 것이 오래 운다.",
                Gain = "한 송이의 울림 ×6", Price = "연꽃 값 ×40", Stage = 9 },
            new KoanDef { Id = KoanId.NonAction, Name = "무위", Line = "두드리지 않아도 물은 운다.",
                Gain = "모든 울림 ×2.5", Price = "직접 두드릴 수 없다", Stage = 11 },
            new KoanDef { Id = KoanId.Dissonance, Name = "파음", Line = "어긋난 소리도 소리다.",
                Gain = "겹물결의 울림 ×5", Price = "상생이 이어지지 않는다", Stage = 13 },
            new KoanDef { Id = KoanId.OneBreath, Name = "한 호흡", Line = "다 비우고 한 번에 친다.",
                Gain = "맥놀이 배율 ×3", Price = "악기가 울리지 않는다", Stage = 15 }
        };

        /// <summary>제야의 종 서른세 번. 한 번에 한 사람씩 부른다.</summary>
        public static readonly string[] BellLines =
        {
            "하나. 등불을 끄고 먼저 잠든 이에게.",
            "둘. 배를 타고 나가 소식이 없는 이에게.",
            "셋. 이름을 얻기도 전에 떠난 아이에게.",
            "넷. 봄마다 산벚을 심던 이에게.",
            "다섯. 편지를 부치지 못한 이에게.",
            "여섯. 마지막까지 우물을 지킨 이에게.",
            "일곱. 노래를 끝내지 못한 이에게.",
            "여덟. 눈길에 신을 벗어 준 이에게.",
            "아홉. 먼저 화를 내고 늦게 울던 이에게.",
            "열. 문을 열어 둔 채 기다리던 이에게.",
            "열하나. 남의 논에 물을 대어 준 이에게.",
            "열둘. 돌아오마 하고 고개를 넘은 이에게.",
            "열셋. 글을 몰라 손도장을 남긴 이에게.",
            "열넷. 아픈 줄 아무도 몰랐던 이에게.",
            "열다섯. 쌍둥이 가운데 먼저 간 이에게.",
            "열여섯. 피리를 깎다 만 이에게.",
            "열일곱. 그 나이에 멈춘 이에게.",
            "열여덟. 불 속으로 다시 들어간 이에게.",
            "열아홉. 밥을 지어 놓고 나간 이에게.",
            "스물. 돌담을 쌓던 두 손에게.",
            "스물하나. 길을 묻던 나그네에게.",
            "스물둘. 바다를 한 번도 보지 못한 이에게.",
            "스물셋. 웃음소리가 크던 이에게.",
            "스물넷. 빚을 갚으러 왔다가 빈집을 본 이에게.",
            "스물다섯. 약을 달이다 잠든 이에게.",
            "스물여섯. 누군가의 어머니에게.",
            "스물일곱. 누군가의 아버지에게.",
            "스물여덟. 절 마당에서 함께 늙은 개에게.",
            "스물아홉. 무덤에 이름이 없는 이에게.",
            "서른. 함께 눈을 쓸던 벗에게.",
            "서른하나. 언 손을 끝까지 놓지 않던 이에게.",
            "서른둘. 천 년을 떠돌다 돌아온 너에게.",
            "서른셋. 귀가 어두웠던 종지기에게."
        };

        /// <summary>도안이 열리는 단계.</summary>
        public static readonly (PatternId id, string name, string desc, int stage)[] PatternList =
        {
            (PatternId.Scatter, "흩뿌림", "길 없이 고르게", 1),
            (PatternId.BigRing, "큰 고리", "물결이 여럿 돈다", 1),
            (PatternId.Embrace, "에움", "침묵석을 에워싼다", 1),
            (PatternId.Rings, "겹고리", "여러 겹의 동심원", 5),
            (PatternId.Petals, "꽃잎", "작은 고리 여럿", 8),
            (PatternId.Spiral, "소용돌이", "끝까지 이어지는 상생", 9),
            (PatternId.Knot, "매듭", "스스로 엇갈리는 한 획", 11),
            (PatternId.Beads, "구슬", "가장 작은 고리들", 13)
        };

        /// <summary>같은 음의 연꽃이 이 수에 이를 때마다 그 음의 울림이 커진다.</summary>
        public static readonly int[] Milestones = { 10, 25, 50, 100, 150, 200, 250, 300, 350, 400, 450, 500 };

        public static int StageOf(int act, int stones) => act * StonesPerAct + stones;
    }
}
