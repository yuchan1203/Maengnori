using System;

namespace Maengnori.Core
{
    public static partial class Content
    {
        static AchievementDef A(FeatKind kind, double goal, Func<Game, double> now) => new AchievementDef { Kind = kind, Goal = goal, Now = now };

        /// <summary>하나마다 모든 울림이 5%씩 커진다. 순서는 저장 데이터의 번호이므로 뒤에만 덧붙인다.</summary>
        public static readonly AchievementDef[] Achievements =
        {
            A(FeatKind.Ring, 1, g => g.Stats.resonances),
            A(FeatKind.Chain, 5, g => g.Stats.bestChain),
            A(FeatKind.First, 1, g => g.Stats.strokesDrawn),
            A(FeatKind.Season, 1, g => g.Stage),
            A(FeatKind.Alone, 30, g => g.Stats.longestHandsOff),
            A(FeatKind.Streak, 1, g => g.Stats.bestStreak),
            A(FeatKind.First, 1000, g => g.Stats.overlaps),
            A(FeatKind.Ghost, 1, g => g.Perm.nights),
            A(FeatKind.Fever, 1, g => g.Stats.fevers),
            A(FeatKind.Guest, 1, g => g.Stats.visitors),
            A(FeatKind.Chain, 30, g => g.Stats.bestChain),
            A(FeatKind.Alone, 0.8, g => g.TotalLotus >= 20 ? g.Stats.bestSaturation : 0),
            A(FeatKind.Season, 1, g => g.Perm.act),
            A(FeatKind.Lotus, 100, g => g.TotalLotus),
            A(FeatKind.Chain, 100, g => g.Stats.bestChain),
            A(FeatKind.Star, 1, g => LitStars(g)),
            A(FeatKind.Streak, 2, g => g.Stats.bestStreak),
            A(FeatKind.Fever, 7, g => g.Stats.bestFever),
            A(FeatKind.Season, 2, g => g.Perm.act),
            A(FeatKind.Ghost, 5, g => g.Perm.ghosts.Count),
            A(FeatKind.Streak, 5, g => g.Stats.bestStreak),
            A(FeatKind.Guest, 10, g => g.Stats.visitors),
            A(FeatKind.Ring, 1e4, g => g.Stats.resonances),
            A(FeatKind.Season, 3, g => g.Perm.act),
            A(FeatKind.Koan, 1, Enlightened),
            A(FeatKind.Star, 10, g => LitStars(g)),
            A(FeatKind.Lotus, 300, g => g.TotalLotus),
            A(FeatKind.Chain, 300, g => g.Stats.bestChain),
            A(FeatKind.Star, 7, g => LitStars(g, 7)),
            A(FeatKind.First, 5, g => g.UnlockedTones),
            A(FeatKind.Streak, 10, g => g.Stats.bestStreak),
            A(FeatKind.Season, 4, g => g.Perm.act),
            A(FeatKind.Ring, 1e6, g => g.Stats.resonances),
            A(FeatKind.Star, 20, g => LitStars(g)),
            A(FeatKind.Chain, 1000, g => g.Stats.bestChain),
            A(FeatKind.Koan, 3, Enlightened),
            A(FeatKind.Streak, 20, g => g.Stats.bestStreak),
            A(FeatKind.Season, 5, g => g.Perm.act),
            A(FeatKind.Vast, 1e52, g => g.Stats.echoTotal),
            A(FeatKind.Season, 33, g => g.Perm.bell),
            A(FeatKind.Star, 35, g => LitStars(g)),
            A(FeatKind.Vast, 1e68, g => g.Stats.echoTotal)
        };

        /// <summary>켠 별자리의 수. first를 주면 앞의 그만큼만 센다. 앞의 일곱이 북두칠성이다.</summary>
        public static int LitStars(Game g, int first = int.MaxValue)
        {
            int n = 0;
            for (int i = 0; i < g.Perm.stars.Length && i < first; i++) if (g.Perm.stars[i] > 0) n++;
            return n;
        }

        static double Enlightened(Game g)
        {
            int n = 0;
            for (int i = 1; i < g.Perm.enlightened.Length; i++) if (g.Perm.enlightened[i]) n++;
            return n;
        }
    }
}
