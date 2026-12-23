using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>별과 화두와 업적이 하는 일에 그림을 짝지은 표. 같은 일은 어디서나 같은 그림이다.</summary>
    public static class Boons
    {
        /// <summary>단추와 쪽지가 함께 쓰는 이름.</summary>
        public const string Brush = "붓", Still = "고요", Sky = "천문도", Fever = "맥놀이", Awake = "깨달음";

        static string Name(ArtId id) => Content.Arts[(int)id].Name;

        /// <summary>화두가 건드리는 것의 이름. 기예로도 키우는 것은 그 기예의 이름을 쓴다.</summary>
        public static string Name(Feel f)
        {
            switch (f)
            {
                case Feel.Reach: return Name(ArtId.Wide);
                case Feel.Rest: return Name(ArtId.Breath);
                case Feel.Price: return "연꽃 값";
                case Feel.Tap: return "두드리기";
                case Feel.Overlap: return Name(ArtId.Overlap);
                case Feel.Streak: return Name(ArtId.Harmony);
                case Feel.Fever: return Fever;
                case Feel.Band: return "악기";
                default: return "울림";
            }
        }

        /// <summary>업적 하나를 부르는 말.</summary>
        public static string Name(int feat)
        {
            var d = Content.Achievements[feat];
            switch (d.Kind)
            {
                case FeatKind.First: return feat == 2 ? Brush : feat == 6 ? Name(ArtId.Overlap) : string.Concat(System.Array.ConvertAll(Content.Tones, t => t.Name));
                case FeatKind.Ring: return "울린 횟수";
                case FeatKind.Chain: return Name(ArtId.Ensemble);
                case FeatKind.Streak: return Name(ArtId.Harmony);
                case FeatKind.Lotus: return "연꽃";
                case FeatKind.Fever: return Fever;
                case FeatKind.Guest: return "손님";
                case FeatKind.Alone: return feat == 4 ? "손 놓기" : "함께 울린 연꽃";
                case FeatKind.Season: return feat == 3 ? "침묵석" : Content.Acts[feat == 39 ? Content.FinaleAct : (int)d.Goal].Season;
                case FeatKind.Ghost: return feat == 7 ? Still : "여운꽃";
                case FeatKind.Star: return feat == 28 ? "북두칠성" : Sky;
                case FeatKind.Koan: return Awake;
                default: return "모은 울림";
            }
        }

        public static Sign Of(Feel f)
        {
            switch (f)
            {
                case Feel.Reach: return Sign.Wide;
                case Feel.Rest: return Sign.Breath;
                case Feel.Price: return Sign.Price;
                case Feel.Tap: return Sign.Hand;
                case Feel.Overlap: return Sign.Overlap;
                case Feel.Streak: return Sign.Harmony;
                case Feel.Fever: return Sign.Pulse;
                case Feel.Band: return Sign.Drum;
                default: return Sign.Echo;
            }
        }

        /// <summary>화두가 북돋는 것을 보여 주는 장면.</summary>
        public static Scene Play(Feel f)
        {
            switch (f)
            {
                case Feel.Reach: return Scene.Wide;
                case Feel.Rest: return Scene.Breath;
                case Feel.Tap: return Scene.Strike;
                case Feel.Overlap: return Scene.Overlap;
                case Feel.Streak: return Scene.Harmony;
                case Feel.Fever: return Scene.Fever;
                case Feel.Band: return Scene.Drum;
                default: return Scene.Clear;
            }
        }

        /// <summary>별 하나의 그림. 한 음만 키우는 별에는 그 음의 꽃을 쓴다.</summary>
        public static Sign Of(StarDef d) => d.Boon == Boon.ToneUp ? Signs.Lotus(d.Tone) : d.Boon == Boon.Grow ? Signs.Lotus((int)Tone.Gak) : Of(d.Boon);

        static Sign Of(Boon b)
        {
            switch (b)
            {
                case Boon.Start: case Boon.StartAll: return Sign.Flower;
                case Boon.AutoPlant: case Boon.AutoLearn: return Sign.Auto;
                case Boon.Stone: return Sign.Stone;
                case Boon.Glow: return Sign.Glow;
                case Boon.GhostReach: case Boon.GhostUp: return Sign.Ghost;
                case Boon.Hold: return Sign.Hold;
                case Boon.Reach: return Sign.Wide;
                case Boon.Rest: return Sign.Breath;
                case Boon.Ensemble: return Sign.Ensemble;
                case Boon.ToneUp: case Boon.Milestone: return Sign.Flower;
                case Boon.Twin: return Sign.Brush;
                case Boon.Tap: return Sign.Hand;
                case Boon.Layers: case Boon.Overlap: return Sign.Overlap;
                case Boon.Away: return Sign.Time;
                case Boon.Cheap: return Sign.Price;
                case Boon.Guest: return Sign.Guest;
                case Boon.Pulse: case Boon.FeverUp: case Boon.FeverLong: return Sign.Pulse;
                case Boon.Streak: return Sign.Harmony;
                case Boon.StreakCap: return Sign.Loop;
                case Boon.Band: return Sign.Drum;
                default: return Sign.Echo;
            }
        }

        /// <summary>별이 하는 일을 보여 주는 장면과 그 장면에 피는 꽃의 음.</summary>
        public static (Scene scene, int tone) Play(StarDef d)
        {
            switch (d.Boon)
            {
                case Boon.Start: return (Scene.Dawn, 0);
                case Boon.StartAll: return (Scene.Dawn, -1);
                case Boon.AutoPlant: return (Scene.AutoPlant, 0);
                case Boon.AutoLearn: return (Scene.AutoLearn, 0);
                case Boon.Stone: return (Scene.Deep, 0);
                case Boon.Glow: return (Scene.Harvest, 0);
                case Boon.GhostReach: return (Scene.Wide, 5);
                case Boon.GhostUp: return (Scene.Clear, 5);
                case Boon.Hold: return (Scene.Hold, 0);
                case Boon.Reach: return (Scene.Wide, 0);
                case Boon.Rest: return (Scene.Breath, 0);
                case Boon.Ensemble: return (Scene.Ensemble, 0);
                case Boon.ToneUp: return (Scene.Clear, d.Tone);
                case Boon.Twin: return (Scene.Twin, 0);
                case Boon.Tap: return (Scene.Strike, 0);
                case Boon.Layers: return (Scene.Layers, 0);
                case Boon.Overlap: return (Scene.Overlap, 0);
                case Boon.Away: return (Scene.Away, 0);
                case Boon.Pulse: return (Scene.Fill, 0);
                case Boon.Grow: return (Scene.Grow, 0);
                case Boon.Cheap: return (Scene.Cheap, 0);
                case Boon.Milestone: return (Scene.Milestone, 0);
                case Boon.Guest: return (Scene.Guest, 0);
                case Boon.FeverUp: return (Scene.FeverUp, 0);
                case Boon.FeverLong: return (Scene.FeverLong, 0);
                case Boon.Streak: return (Scene.Harmony, 0);
                case Boon.StreakCap: return (Scene.Loop, 0);
                case Boon.Band: return (Scene.Band, 0);
                default: return (Scene.Clear, 0);
            }
        }

        public static Sign Of(FeatKind k)
        {
            switch (k)
            {
                case FeatKind.Chain: return Sign.Ensemble;
                case FeatKind.Streak: return Sign.Harmony;
                case FeatKind.Ring: return Sign.Echo;
                case FeatKind.Lotus: return Sign.Flower;
                case FeatKind.Star: return Sign.Star;
                case FeatKind.Guest: return Sign.Guest;
                case FeatKind.Ghost: return Sign.Ghost;
                case FeatKind.Koan: return Sign.Awake;
                case FeatKind.Fever: return Sign.Pulse;
                case FeatKind.Season: return Sign.LateSummer;
                case FeatKind.Alone: return Sign.Auto;
                case FeatKind.Vast: return Sign.Sunrise;
                default: return Sign.Hand;
            }
        }

        /// <summary>업적 하나의 그림. 계절과 첫걸음은 저마다 다른 그림을 쓴다.</summary>
        public static Sign Feat(int i)
        {
            switch (i)
            {
                case 2: return Sign.Brush;
                case 3: return Sign.Stone;
                case 6: return Sign.Overlap;
                case 11: return Sign.Wide;
                case 12: return Sign.Autumn;
                case 18: return Sign.Winter;
                case 23: return Sign.Spring;
                case 28: return Sign.Sky;
                case 29: return Sign.Harmony;
                case 31: return Sign.Summer;
                case 37: case 39: return Sign.NewYear;
                default: return Of(Content.Achievements[i].Kind);
            }
        }

        /// <summary>업적을 이루는 길을 보여 주는 장면. 보여 줄 것이 마땅치 않으면 없다.</summary>
        public static Scene? PlayFeat(int i)
        {
            var d = Content.Achievements[i];
            switch (d.Kind)
            {
                case FeatKind.First: return i == 2 ? Scene.Path : i == 6 ? Scene.Overlap : Scene.Harmony;
                case FeatKind.Ring: return Scene.Strike;
                case FeatKind.Chain: return Scene.Ensemble;
                case FeatKind.Streak: return Scene.Harmony;
                case FeatKind.Lotus: return Scene.Milestone;
                case FeatKind.Fever: return Scene.Fever;
                case FeatKind.Guest: return Scene.Guest;
                case FeatKind.Ghost: return Scene.Rest;
                case FeatKind.Star: return Scene.Kindle;
                // 막을 넘기려면 그 막의 돌을 깨야 한다
                case FeatKind.Season: if (i == 3) return Scene.StoneAny; if (i == 39) return null; return Scenes.Rule(Content.Acts[(int)d.Goal - 1].StoneRule);
                case FeatKind.Alone: if (i == 11) return Scene.Wide; return null;
                default: return null;
            }
        }

        /// <summary>업적까지 온 길.</summary>
        public static string Way(int i, Game g)
        {
            var d = Content.Achievements[i];
            double now = System.Math.Min(d.Goal, d.Now(g));
            string Say(double v) => i == 4 ? Num.Time(v) : i == 11 ? Num.Percent(v) : i == 17 ? Num.Mult(v) : Num.Format(v);
            return Say(now) + " / " + Say(d.Goal);
        }

        /// <summary>업적의 목표를 적는 말. 그림만으로 되는 것은 비운다.</summary>
        public static string Goal(int i)
        {
            var d = Content.Achievements[i];
            switch (i)
            {
                case 2: case 3: case 12: case 18: case 23: case 31: case 37: return "";
                case 4: return Num.Time(d.Goal);
                case 11: return Num.Percent(d.Goal);
                case 17: return Num.Mult(d.Goal);
                default: return Num.Format(d.Goal);
            }
        }
    }
}
