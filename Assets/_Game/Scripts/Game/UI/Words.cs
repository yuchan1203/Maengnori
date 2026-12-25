using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>놀이 화면에 적는 말. 한곳에 모아 두고 길이와 말투를 함께 살핀다.</summary>
    public static class Words
    {
        static readonly string[] Few = { "", "하나", "둘", "셋", "넷" };

        static string Count(int n) => n < Few.Length ? Few[n] : n.ToString();

        // ─── 때 ───────────────────────────────────────────────────────

        static (int act, int stones) Wait(Game g, int stage)
        {
            int act = stage / Content.StonesPerAct;
            return act > g.Perm.act ? (act, stage % Content.StonesPerAct) : (-1, stage - g.Stage);
        }

        /// <summary>아직 잠긴 줄에 두 줄로 내려 적는 말. 오른쪽 줄부터 읽는다.</summary>
        public static (string, string) When(Game g, int stage)
        {
            var (act, stones) = Wait(g, stage);
            if (act < 0) return ("돌 " + Count(stones), "깨면");
            string season = Content.Acts[act].Season;
            return stones > 0 ? (season, "돌 " + Count(stones)) : (Sub(season).TrimEnd(), "오면");
        }

        /// <summary>그 계절이 와야 열리는 것에 적는다.</summary>
        public static string Comes(int act) => Sub(Content.Acts[act].Season) + "오면";

        /// <summary>같은 말을 한 줄로.</summary>
        public static string Whenever(Game g, int stage)
        {
            var (act, stones) = Wait(g, stage);
            string many = Obj(Stone + " " + Count(stones));
            if (act < 0) return many + "더 깨면";
            string season = Content.Acts[act].Season;
            return stones > 0 ? season + "에 " + many + "깨면" : Comes(act);
        }

        // ─── 돌 ───────────────────────────────────────────────────────

        /// <summary>이 계절의 돌에 통하는 물결.</summary>
        public static string Rule(TargetRule rule)
        {
            switch (rule)
            {
                case TargetRule.Moonlit: return "달빛 속에서";
                case TargetRule.Overlap: return "겹친 물결이";
                case TargetRule.Streak: return "상생 두 단부터";
                case TargetRule.Fever: return "맥놀이 동안";
                default: return "모든 물결이";
            }
        }

        public const string Works = "돌에 통한다";

        // ─── 이름 ─────────────────────────────────────────────────────

        public const string Echo = "울림", Streak = "상생", Pulse = "맥", Wind = "순풍", Breath = "숨", Afterglow = "여운", GhostFlower = "여운꽃", On = "켬", Off = "끔",
            AllEcho = "모든 울림", Now = "지금", NthBell = "번째 종",
            Lotus = "연꽃", Instrument = "악기", Stone = "침묵석", Without = "없이", None = "없음", Then = "다음", AutoPlant = "저절로 심기", AutoLearn = "저절로 익히기", AwakeMult = "×1.6",
            Title = "맥놀이", Subtitle = "가라앉은 종",
            Tune = "악보", MyTune = "내 가락", OldTune = "옛 노래", Found = "되찾은 마디", Print = "탁본", Keep = "간직하기", EnterKey = "엔터";

        // ─── 알림 ─────────────────────────────────────────────────────

        public const string NewPath = "붓에 새 길이 생겼다", NewKoan = "고요에 들 때 화두를 고를 수 있다", Alone = "손을 놓아도 호수가 울린다",
            NewTune = "가락을 적는 악보가 생겼다", Silence = "침묵석이 둘레의 연꽃을 잠재운다", NoTap = "무위의 밤에는 두드리지 못한다",
            PrintKept = "사진 폴더에 간직했다", PrintLost = "간직하지 못했다";

        /// <summary>받침에 맞춰 을과 를을 붙인다.</summary>
        static bool Closed(string noun) => (noun[noun.Length - 1] - '가') % 28 > 0;
        static string Obj(string noun) => noun + (Closed(noun) ? "을 " : "를 ");
        static string Sub(string noun) => noun + (Closed(noun) ? "이 " : "가 ");

        public static string Tone(int i) => Content.Tones[i].Name + " 연꽃을 심을 수 있다";
        public static string Band(int i) => Obj(Content.Instruments[i].Name) + "익힐 수 있다";
        public static string Awake(int i) => "화두「" + Content.Koans[i].Name + "」" + (Closed(Content.Koans[i].Name) ? "을" : "를") + " 깨쳤다. " + AllEcho + " " + AwakeMult;
        /// <summary>몇 번째 밤인지. 새 밤의 이름으로도 쓴다.</summary>
        public static string Night(int n) => n + "번째 밤";
        /// <summary>지금의 계절. 끝을 본 첫날만은 새해다.</summary>
        public static string Season(Game g) => g.Perm.finished && g.Perm.days == 0 ? "새해" : Content.Acts[g.SeasonNow].Season;
        /// <summary>남을 도와 얻는 몫. 끝을 본 뒤에는 셈이 멈춰 있어 적지 않는다.</summary>
        static string Gift(Game g) => g.Perm.finished ? "" : ". " + AllEcho + " +5%";
        public static string Phrase(Game g) => "잊힌 한 마디를 되찾았다" + Gift(g);

        /// <summary>제야의 종이 부르는 말에서 「에게.」를 뗀 이름.</summary>
        static string Name(Game g, int line) => g.BellLine(line).Substring(0, g.BellLine(line).Length - 3);
        public static string Came(Game g, int line) => Sub(Name(g, line)) + "찾아왔다";
        /// <summary>도움을 받아 종이 부르는 이름이 달라졌다.</summary>
        public static string Became(Game g, int line, bool gift) => Sub(Name(g, line)) + "되었다" + (gift ? Gift(g) : "");
        public static string Feat(int i) => "업적「" + Boons.Title(i) + "」" + AllEcho + " +5%";
        public static string Milestone(Game g, int tone, int n) => Content.Tones[tone].Name + " " + Lotus + " " + n + "송이, " + Echo + " " + Num.Mult(2 + 0.15 * g.StarLevel(StarId.Bang));
        public static string Target(int kind) => kind == 0 ? "얼음꽃이 맺혔다. 겹친 물결에 핀다" : "새싹이 돋았다. 상생에 핀다";

        // ─── 붓 ───────────────────────────────────────────────────────

        public const string SmallLoop = "고리가 짧다. 더 크게 긋거나 빠른 숨결을 익힌다";
        public static string Short(int n) => "연꽃 " + n + "송이가 더 있어야 길이 이어진다";

        // ─── 하는 일 ──────────────────────────────────────────────────

        static readonly string[] Traits =
        {
            "심을수록 모든 음의 값이 오른다",
            "물결이 멀리 간다",
            "잠시 뒤 물결을 한 번 더 낸다",
            "울릴수록 자라 값이 오른다",
            "이웃한 연꽃을 일찍 깨운다"
        };

        public static string Trait(int tone) => Traits[tone];

        public const string Together = "함께 울린 연꽃이 많을수록 커진다";

        public static string Of(ArtId art)
        {
            switch (art)
            {
                case ArtId.Clear: return "모든 울림이 커진다";
                case ArtId.Strike: return "손으로 두드린 울림이 커진다";
                case ArtId.Wide: return "물결이 더 넓게 번진다";
                case ArtId.Breath: return "쉬는 연꽃이 더 빨리 깨어난다";
                case ArtId.Overlap: return "물결이 겹쳐 닿으면 더 크게 울린다";
                case ArtId.Ensemble: return Together + ". 연쇄 " + Content.ChainShown + "일 때의 값이다";
                case ArtId.Harmony: return "상생이 한 단 오를 때마다 곱해진다";
                default: return "상생이 쌓이는 끝이 높아진다";
            }
        }

        public static string Of(InstrumentId i)
        {
            switch (i)
            {
                case InstrumentId.WindBell: return "바람이 가장 오래 쉰 자리를 두드린다";
                case InstrumentId.CloudGong: return "이따금 비가 내려 연꽃을 울린다";
                case InstrumentId.WoodenFish: return "잉어가 물결을 남기며 헤엄친다";
                default: return "북소리가 모든 연꽃을 차례로 울린다";
            }
        }

        /// <summary>맥을 써서 연주하면 일어나는 일.</summary>
        public static string Play(InstrumentId i)
        {
            switch (i)
            {
                case InstrumentId.WindBell: return "길마다 물결을 더 띄운다";
                case InstrumentId.CloudGong: return "소나기를 부른다";
                case InstrumentId.WoodenFish: return "잉어 떼를 부른다";
                default: return "곧바로 북을 울린다";
            }
        }
    }
}
