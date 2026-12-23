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
                case Feel.Price: return Words.Lotus + " 값";
                case Feel.Tap: return "두드리기";
                case Feel.Overlap: return Name(ArtId.Overlap);
                case Feel.Streak: return Name(ArtId.Harmony);
                case Feel.Fever: return Fever;
                case Feel.Band: return Words.Instrument;
                default: return Words.Echo;
            }
        }

        /// <summary>별이 하는 일의 이름. 기예나 화두가 하는 일과 같으면 그 이름을 쓴다.</summary>
        public static string Name(StarDef d)
        {
            switch (d.Boon)
            {
                case Boon.Start: return "새 밤 " + Content.Tones[0].Name + " " + Words.Lotus;
                case Boon.StartAll: return "새 밤 " + Words.Lotus;
                case Boon.AutoPlant: return Words.AutoPlant;
                case Boon.AutoLearn: return Words.AutoLearn;
                case Boon.Stone: return "돌 깨는 힘";
                case Boon.Glow: return Words.Afterglow;
                case Boon.GhostReach: return Words.GhostFlower + " 물결";
                case Boon.GhostUp: return Words.GhostFlower + " " + Words.Echo;
                case Boon.Hold: return Words.Breath;
                case Boon.Reach: return Name(ArtId.Wide);
                case Boon.Rest: return Name(ArtId.Breath);
                case Boon.Ensemble: return Name(ArtId.Ensemble);
                case Boon.ToneUp: return Content.Tones[d.Tone].Name + " " + Words.Echo;
                case Boon.Twin: return "붓길 되울림";
                case Boon.Tap: return Name(Feel.Tap);
                case Boon.Layers: return "겹치는 수";
                case Boon.Overlap: return Name(ArtId.Overlap);
                case Boon.Away: return "모이는 시간";
                case Boon.Pulse: return "빠른 " + Words.Pulse;
                case Boon.Grow: return Content.Tones[(int)Tone.Gak].Name + " 자람";
                case Boon.Cheap: return Name(Feel.Price);
                case Boon.Milestone: return "송이가 찰 때";
                case Boon.Guest: return "잦은 손님";
                case Boon.FeverUp: return Fever;
                case Boon.FeverLong: return "긴 " + Fever;
                case Boon.Streak: return Words.Streak;
                case Boon.StreakCap: return Name(ArtId.Loop);
                case Boon.Band: return Words.Instrument;
                default: return Words.AllEcho;
            }
        }

        /// <summary>업적의 갈래를 부르는 말.</summary>
        public static string Name(FeatKind k)
        {
            switch (k)
            {
                case FeatKind.First: return "첫걸음";
                case FeatKind.Ring: return "울린 횟수";
                case FeatKind.Chain: return Name(ArtId.Ensemble);
                case FeatKind.Streak: return Words.Streak;
                case FeatKind.Lotus: return Words.Lotus;
                case FeatKind.Fever: return Fever;
                case FeatKind.Guest: return "손님";
                case FeatKind.Alone: return "손 놓기";
                case FeatKind.Season: return "계절";
                case FeatKind.Ghost: return Words.GhostFlower;
                case FeatKind.Star: return Sky;
                case FeatKind.Koan: return Awake;
                default: return "모은 울림";
            }
        }

        /// <summary>업적 하나를 부르는 말.</summary>
        public static string Name(int feat)
        {
            var d = Content.Achievements[feat];
            switch (d.Kind)
            {
                case FeatKind.First: return feat == 2 ? Brush : feat == 6 ? Name(ArtId.Overlap) : string.Concat(System.Array.ConvertAll(Content.Tones, t => t.Name));
                case FeatKind.Season: return feat == 3 ? Words.Stone : Content.Acts[feat == 39 ? Content.FinaleAct : (int)d.Goal].Season;
                default: return feat == 11 ? "함께 울린 연꽃" : feat == 7 ? Still : feat == 28 ? "북두칠성" : Name(d.Kind);
            }
        }

        /// <summary>업적 칸에 적는 말. 목표가 수이면 수를, 처음 해 보는 일이나 계절이면 그 이름을 적는다.</summary>
        public static string Cell(int feat)
        {
            var kind = Content.Achievements[feat].Kind;
            if (feat == 39) return Goal(feat) + Words.NthBell;
            return kind == FeatKind.First || kind == FeatKind.Season || feat == 7 || feat == 28 ? Name(feat) : Goal(feat);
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

        static string Say(int i, double v) => i == 4 ? Num.Time(v) : i == 11 ? Num.Percent(v) : i == 17 ? Num.Mult(v) : Num.Format(v);

        /// <summary>업적까지 온 만큼.</summary>
        public static string Came(int i, Game g) => Say(i, System.Math.Min(Content.Achievements[i].Goal, Content.Achievements[i].Now(g)));

        /// <summary>온 만큼과 목표.</summary>
        public static string Way(int i, Game g) => Came(i, g) + " / " + Say(i, Content.Achievements[i].Goal);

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
