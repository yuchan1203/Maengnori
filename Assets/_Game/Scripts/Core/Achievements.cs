namespace Maengnori.Core
{
    public static partial class Content
    {
        static AchievementDef A(string name, string desc, System.Func<Game, bool> test, bool hidden = false) =>
            new AchievementDef { Name = name, Desc = desc, Test = test, Hidden = hidden };

        /// <summary>하나마다 모든 울림이 5%씩 커진다. 순서는 저장 데이터의 번호이므로 뒤에만 덧붙인다.</summary>
        public static readonly AchievementDef[] Achievements =
        {
            A("첫 울림", "연꽃을 처음 울린다", g => g.Stats.resonances >= 1),
            A("다섯 송이의 대화", "3초 안에 연꽃 5송이를 울린다", g => g.Stats.bestChain >= 5),
            A("첫 획", "호수에 길을 긋는다", g => g.Stats.strokesDrawn >= 1),
            A("금이 간 침묵", "침묵석을 하나 깬다", g => g.Stage >= 1),
            A("스스로 우는 호수", "30초 동안 손대지 않아도 울림이 이어진다", g => g.Stats.longestHandsOff >= 30),
            A("둘이 만나 하나", "상생을 1단 잇는다", g => g.Stats.bestStreak >= 1),
            A("겹치는 고리", "겹물결을 1,000번 일으킨다", g => g.Stats.overlaps >= 1000),
            A("첫 고요", "호수를 잠재운다", g => g.Perm.nights >= 1),
            A("맥이 뛴다", "맥놀이를 일으킨다", g => g.Stats.fevers >= 1),
            A("손님맞이", "손님을 물결로 맞이한다", g => g.Stats.visitors >= 1),
            A("서른의 합창", "3초 안에 연꽃 30송이를 울린다", g => g.Stats.bestChain >= 30),
            A("쉼 없는 물", "스무 송이 넘게 피운 연꽃의 80%가 함께 운다", g => g.Stats.bestSaturation >= 0.8f && g.TotalLotus >= 20),
            A("늦여름을 보내며", "늦여름을 보낸다", g => g.Perm.act >= 1),
            A("백 송이", "한 밤에 연꽃 100송이를 피운다", g => g.TotalLotus >= 100),
            A("백 번의 대답", "3초 안에 연꽃 100송이를 울린다", g => g.Stats.bestChain >= 100),
            A("별 하나", "별자리를 켠다", g => LitStars(g) >= 1),
            A("셋이 이어지다", "상생을 2단 잇는다", g => g.Stats.bestStreak >= 2),
            A("모아서 한 번", "맥을 넉넉히 모아 맥놀이를 ×7 넘게 일으킨다", g => g.Stats.bestFever >= 7),
            A("달을 부른 사람", "가을을 보낸다", g => g.Perm.act >= 2),
            A("여운의 정원", "여운꽃 다섯을 남긴다", g => g.Perm.ghosts.Count >= 5),
            A("닫힌 고리", "상생을 5단 잇는다", g => g.Stats.bestStreak >= 5),
            A("반가운 얼굴들", "손님 열을 맞이한다", g => g.Stats.visitors >= 10),
            A("만 번의 울림", "연꽃을 10,000번 울린다", g => g.Stats.resonances >= 1e4),
            A("얼음 아래", "겨울을 보낸다", g => g.Perm.act >= 3),
            A("첫 깨달음", "화두 하나에서 깨달음을 얻는다", g => Enlightened(g) >= 1),
            A("별자리 열", "별자리 열을 켠다", g => LitStars(g) >= 10),
            A("삼백 송이", "한 밤에 연꽃 300송이를 피운다", g => g.TotalLotus >= 300),
            A("삼백의 합창", "3초 안에 연꽃 300송이를 울린다", g => g.Stats.bestChain >= 300),
            A("북두칠성", "일곱 별을 모두 켠다", g => QuarterLit(g, 0, 7)),
            A("다섯 음", "궁상각치우를 모두 연다", g => g.UnlockedTones >= 5),
            A("두 바퀴", "상생을 10단 잇는다", g => g.Stats.bestStreak >= 10),
            A("고리가 닫히다", "봄을 보낸다", g => g.Perm.act >= 4),
            A("백만 번의 울림", "연꽃을 100만 번 울린다", g => g.Stats.resonances >= 1e6),
            A("별자리 스물", "별자리 스물을 켠다", g => LitStars(g) >= 20),
            A("천 번의 대답", "3초 안에 연꽃 1,000송이를 울린다", g => g.Stats.bestChain >= 1000),
            A("화두 셋", "화두 셋에서 깨달음을 얻는다", g => Enlightened(g) >= 3),
            A("네 바퀴", "상생을 20단 잇는다", g => g.Stats.bestStreak >= 20),
            A("종이 떠오르다", "여름을 보낸다", g => g.Perm.act >= 5),
            A("항하사", "모은 울림이 항하사에 이른다", g => g.Stats.echoTotal >= 1e52),
            A("서른세 번", "제야의 종을 모두 친다", g => g.Perm.bell >= 33),
            A("온 하늘", "북두칠성과 이십팔수를 모두 켠다", g => LitStars(g) >= 35),
            A("무량대수", "모은 울림이 무량대수에 이른다", g => g.Stats.echoTotal >= 1e68)
        };

        public static int LitStars(Game g)
        {
            int n = 0;
            foreach (int l in g.Perm.stars) if (l > 0) n++;
            return n;
        }

        static bool QuarterLit(Game g, int from, int count)
        {
            for (int i = from; i < from + count; i++) if (g.Perm.stars[i] == 0) return false;
            return true;
        }

        static int Enlightened(Game g)
        {
            int n = 0;
            for (int i = 1; i < g.Perm.enlightened.Length; i++) if (g.Perm.enlightened[i]) n++;
            return n;
        }
    }
}
