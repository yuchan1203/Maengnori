using System;

namespace Maengnori.Core
{
    public enum Quarter { Center, Tiger, Turtle, Dragon, Phoenix }

    /// <summary>북두칠성 일곱과 28수. 순서는 실제 하늘의 차례를 따른다.</summary>
    public enum StarId
    {
        // 중앙 · 북두칠성
        Cheonchu, Cheonseon, Cheongi, Cheongwon, Okhyeong, Gaeyang, Yogwang,
        // 서 · 백호
        Gyu, Ru, WiStomach, Myo, Pil, Ja, Sam,
        // 북 · 현무
        Du, UOx, Yeo, Heo, WiRoof, Sil, Byeok,
        // 동 · 청룡
        GakHorn, Hang, Jeo, Bang, Sim, Mi, Gi,
        // 남 · 주작
        Jeong, Gwi, Ryu, Seong, Jang, Ik, Jin
    }

    /// <summary>별이 키우는 것. 화면은 이것으로 그림을 고른다.</summary>
    public enum Boon
    {
        Echo, Start, StartAll, AutoPlant, AutoLearn, Stone, Glow, GhostReach, GhostUp, Hold, Reach, Rest, Ensemble, ToneUp, Twin, Tap,
        Layers, Overlap, Away, Pulse, Grow, Cheap, Milestone, Guest, FeverUp, FeverLong, Streak, StreakCap, Band
    }

    public sealed class StarDef
    {
        public StarId Id;
        public Quarter Quarter;
        public string Name;
        public Boon Boon;
        /// <summary>한 음만 키우는 별의 음.</summary>
        public int Tone;
        public int Max;
        public double Cost, Ratio;
        /// <summary>한 단마다 달라지는 값. 켜고 끄기만 하는 별은 비어 있다.</summary>
        public Func<int, string> Effect;
        /// <summary>별의 자리(-1~1). 개수와 모양은 실제 별자리를 따른다.</summary>
        public float[] Px, Py;
        /// <summary>이어지는 별의 짝.</summary>
        public int[] Lines;
        /// <summary>이 별자리를 열려면 먼저 한 단계 이상 켜야 하는 별자리. -1이면 없음.</summary>
        public int Requires;
    }

    public static partial class Content
    {
        static StarDef Star(StarId id, Quarter q, string name, int max, double cost, double ratio,
            Boon boon, Func<int, string> effect, float[] pts, int[] lines, int requires, int tone = 0)
        {
            int n = pts.Length / 2;
            var def = new StarDef
            {
                Id = id, Quarter = q, Name = name, Boon = boon, Tone = tone, Max = max, Cost = cost, Ratio = ratio,
                Effect = effect, Px = new float[n], Py = new float[n], Lines = lines, Requires = requires
            };
            for (int i = 0; i < n; i++)
            {
                def.Px[i] = pts[i * 2];
                def.Py[i] = pts[i * 2 + 1];
            }
            return def;
        }

        static int[] Chain(int n, bool closed = false)
        {
            var l = new int[(closed ? n : n - 1) * 2];
            for (int i = 0; i < l.Length / 2; i++)
            {
                l[i * 2] = i;
                l[i * 2 + 1] = (i + 1) % n;
            }
            return l;
        }

        static string Pow(double b, int l) => Num.Mult(Math.Pow(b, l));

        public static readonly string[] QuarterNames = { "", "백호", "현무", "청룡", "주작" };
        /// <summary>방위가 열리는 막.</summary>
        public static readonly int[] QuarterAct = { 0, 0, 1, 2, 3 };

        public static readonly StarDef[] Stars =
        {
            // ── 중앙 · 북두칠성. 국자 모양으로 놓인 별 하나하나가 따로 강화다 ──
            Star(StarId.Cheonchu, Quarter.Center, "천추", 4, 1, 3, Boon.Start, l => "+" + l * 10, new[] { 0f, 0f }, new int[0], -1),
            Star(StarId.Cheonseon, Quarter.Center, "천선", 5, 8, 4, Boon.Echo, l => Pow(2, l), new[] { 0f, 0f }, new int[0], (int)StarId.Cheonchu),
            Star(StarId.Cheongi, Quarter.Center, "천기", 1, 20, 1, Boon.AutoPlant, l => "", new[] { 0f, 0f }, new int[0], (int)StarId.Cheonseon),
            Star(StarId.Cheongwon, Quarter.Center, "천권", 5, 12, 4, Boon.Stone, l => Pow(1.6, l), new[] { 0f, 0f }, new int[0], (int)StarId.Cheongi),
            Star(StarId.Okhyeong, Quarter.Center, "옥형", 4, 60, 5, Boon.Glow, l => "+" + l * 25 + "%", new[] { 0f, 0f }, new int[0], (int)StarId.Cheongwon),
            Star(StarId.Gaeyang, Quarter.Center, "개양", 1, 250, 1, Boon.AutoLearn, l => "", new[] { 0f, 0f }, new int[0], (int)StarId.Okhyeong),
            Star(StarId.Yogwang, Quarter.Center, "요광", 3, 500, 6, Boon.GhostReach, l => "+" + l * 25 + "%", new[] { 0f, 0f }, new int[0], (int)StarId.Gaeyang),

            // ── 서방 백호 · 금 ──
            Star(StarId.Gyu, Quarter.Tiger, "규", 5, 15, 4, Boon.Echo, l => Pow(2, l),
                new[] { -.15f, .95f, -.45f, .78f, -.62f, .5f, -.5f, .2f, -.28f, 0f, -.4f, -.28f, -.32f, -.6f, -.05f, -.88f,
                        .28f, -.82f, .5f, -.55f, .48f, -.22f, .3f, .05f, .42f, .32f, .5f, .6f, .35f, .85f, .1f, .98f },
                Chain(16, true), -1),
            Star(StarId.Ru, Quarter.Tiger, "루", 2, 30, 8, Boon.Hold, l => "+" + l, new[] { -.7f, .45f, -.05f, .1f, .55f, -.5f }, Chain(3), (int)StarId.Gyu),
            Star(StarId.WiStomach, Quarter.Tiger, "위", 4, 40, 5, Boon.Reach, l => "+" + l * 5 + "%", new[] { -.45f, -.35f, .5f, -.4f, .05f, .5f }, Chain(3, true), (int)StarId.Ru),
            Star(StarId.Myo, Quarter.Tiger, "묘", 5, 80, 4, Boon.Ensemble, l => Num.Mult(Math.Pow(1 + ChainShown, l * 0.015)),
                new[] { -.75f, .1f, -.35f, .42f, -.3f, -.08f, .02f, .2f, .12f, -.32f, .45f, .05f, .8f, -.2f },
                new[] { 0, 1, 0, 2, 1, 3, 2, 3, 2, 4, 3, 5, 4, 5, 5, 6 }, (int)StarId.WiStomach),
            Star(StarId.Pil, Quarter.Tiger, "필", 5, 150, 4, Boon.ToneUp, l => Pow(3, l),
                new[] { -.85f, .75f, -.5f, .42f, -.18f, .1f, .05f, -.2f, .35f, .05f, .62f, .42f, .85f, .8f, .02f, -.75f },
                new[] { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 3, 7 }, (int)StarId.Myo, 1),
            Star(StarId.Ja, Quarter.Tiger, "자", 1, 600, 1, Boon.Twin, l => "", new[] { 0f, .5f, -.42f, -.28f, .42f, -.28f }, Chain(3, true), (int)StarId.Pil),
            Star(StarId.Sam, Quarter.Tiger, "삼", 5, 300, 4, Boon.Tap, l => Pow(1.25, l),
                new[] { -.62f, .85f, .55f, .8f, -.26f, .05f, 0f, 0f, .26f, -.06f, -.5f, -.85f, .62f, -.8f, .02f, -.28f, .05f, -.44f, .08f, -.6f },
                new[] { 0, 2, 2, 3, 3, 4, 4, 1, 2, 5, 4, 6, 3, 7, 7, 8, 8, 9 }, (int)StarId.Ja),

            // ── 북방 현무 · 수 ──
            Star(StarId.Du, Quarter.Turtle, "두", 5, 300, 4, Boon.Rest, l => Num.Faster(Math.Pow(0.95, l)),
                new[] { -.9f, .5f, -.5f, .35f, -.1f, .15f, .1f, -.35f, .65f, -.45f, .75f, .1f },
                new[] { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 2 }, -1),
            Star(StarId.UOx, Quarter.Turtle, "우", 2, 700, 10, Boon.Layers, l => "+" + l,
                new[] { -.4f, .85f, .1f, .55f, -.05f, .1f, -.55f, -.35f, .05f, -.6f, .6f, -.4f },
                new[] { 0, 1, 1, 2, 2, 3, 2, 4, 2, 5 }, (int)StarId.Du),
            Star(StarId.Yeo, Quarter.Turtle, "여", 5, 500, 4, Boon.Overlap, l => "+" + l * 25 + "%", new[] { -.55f, .45f, .1f, .6f, .5f, -.1f, -.1f, -.55f }, Chain(4, true), (int)StarId.UOx),
            Star(StarId.Heo, Quarter.Turtle, "허", 2, 800, 6, Boon.Away, l => Num.Time((30 + 30 * l) * 60), new[] { -.1f, .6f, .12f, -.6f }, Chain(2), (int)StarId.Yeo),
            Star(StarId.WiRoof, Quarter.Turtle, "위", 5, 800, 4, Boon.GhostUp, l => Pow(3, l), new[] { -.65f, -.4f, 0f, .55f, .6f, -.45f }, Chain(3), (int)StarId.Heo),
            Star(StarId.Sil, Quarter.Turtle, "실", 4, 1200, 4, Boon.Pulse, l => "+" + l * 30 + "%", new[] { -.05f, .7f, .05f, -.7f }, Chain(2), (int)StarId.WiRoof),
            Star(StarId.Byeok, Quarter.Turtle, "벽", 5, 900, 4, Boon.Echo, l => Pow(4, l), new[] { .05f, .7f, -.05f, -.7f }, Chain(2), (int)StarId.Sil),

            // ── 동방 청룡 · 목 ──
            Star(StarId.GakHorn, Quarter.Dragon, "각", 3, 1500, 5, Boon.StartAll, l => "+" + l * 10, new[] { -.1f, .65f, .1f, -.65f }, Chain(2), -1),
            Star(StarId.Hang, Quarter.Dragon, "항", 5, 1800, 4, Boon.Grow, l => Pow(3, l), new[] { -.45f, .7f, .15f, .3f, .3f, -.25f, -.15f, -.7f }, Chain(4), (int)StarId.GakHorn),
            Star(StarId.Jeo, Quarter.Dragon, "저", 4, 2200, 4, Boon.Cheap, l => "÷" + Num.Format(Math.Pow(5, l)), new[] { -.6f, .35f, .45f, .6f, .6f, -.35f, -.4f, -.55f }, Chain(4, true), (int)StarId.Hang),
            Star(StarId.Bang, Quarter.Dragon, "방", 4, 2800, 5, Boon.Milestone, l => Num.Mult(2 + 0.15 * l), new[] { -.2f, .8f, .05f, .3f, .1f, -.25f, -.05f, -.8f }, Chain(4), (int)StarId.Jeo),
            Star(StarId.Sim, Quarter.Dragon, "심", 3, 3400, 4, Boon.Guest, l => Num.Faster(Math.Pow(0.82, l)), new[] { -.6f, .35f, 0f, -.05f, .55f, -.4f }, Chain(3), (int)StarId.Bang),
            Star(StarId.Mi, Quarter.Dragon, "미", 6, 4000, 3.2, Boon.Echo, l => Pow(4, l),
                new[] { -.5f, .9f, -.55f, .55f, -.5f, .2f, -.38f, -.15f, -.15f, -.5f, .2f, -.7f, .55f, -.6f, .72f, -.25f, .5f, -.05f },
                Chain(9), (int)StarId.Sim),
            Star(StarId.Gi, Quarter.Dragon, "기", 3, 5000, 3, Boon.Glow, l => "+" + l * 40 + "%", new[] { -.65f, .45f, .65f, .6f, .4f, -.5f, -.4f, -.5f }, Chain(4, true), (int)StarId.Mi),

            // ── 남방 주작 · 화 ──
            Star(StarId.Jeong, Quarter.Phoenix, "정", 4, 9000, 4, Boon.FeverUp, l => "+" + l * 50 + "%",
                new[] { -.4f, .85f, -.42f, .3f, -.38f, -.25f, -.4f, -.8f, .4f, .8f, .38f, .28f, .42f, -.28f, .4f, -.85f },
                new[] { 0, 1, 1, 2, 2, 3, 4, 5, 5, 6, 6, 7, 1, 5, 2, 6 }, -1),
            Star(StarId.Gwi, Quarter.Phoenix, "귀", 3, 10000, 5, Boon.FeverLong, l => "+" + Num.Time(l * 3), new[] { -.45f, .4f, .4f, .5f, .5f, -.4f, -.4f, -.5f }, Chain(4, true), (int)StarId.Jeong),
            Star(StarId.Ryu, Quarter.Phoenix, "유", 5, 12000, 4, Boon.ToneUp, l => Pow(6, l),
                new[] { -.75f, -.2f, -.55f, .25f, -.2f, .5f, .15f, .4f, .4f, .1f, .55f, -.25f, .5f, -.6f, .3f, -.88f },
                Chain(8), (int)StarId.Gwi, 4),
            Star(StarId.Seong, Quarter.Phoenix, "성", 5, 14000, 4, Boon.Streak, l => "+" + (l * 0.05).ToString("0.00"),
                new[] { -.6f, .75f, -.25f, .45f, .1f, .4f, .4f, .1f, .35f, -.3f, .1f, -.6f, -.25f, -.8f },
                Chain(7), (int)StarId.Ryu),
            Star(StarId.Jang, Quarter.Phoenix, "장", 4, 17000, 4, Boon.StreakCap, l => "+" + l, new[] { -.95f, 0f, -.35f, 0f, 0f, .45f, .35f, 0f, 0f, -.45f, .95f, 0f },
                new[] { 0, 1, 1, 2, 2, 3, 3, 4, 4, 1, 3, 5 }, (int)StarId.Seong),
            Star(StarId.Ik, Quarter.Phoenix, "익", 6, 24000, 2.8, Boon.Echo, l => Pow(4, l),
                new[] { 0f, .9f, -.2f, .62f, .2f, .62f, 0f, .35f, -.45f, .45f, -.75f, .62f, -.98f, .4f, .45f, .45f, .75f, .62f, .98f, .4f,
                        -.3f, .08f, .3f, .08f, 0f, -.12f, -.55f, -.05f, -.85f, -.22f, .55f, -.05f, .85f, -.22f, -.22f, -.42f, .22f, -.42f,
                        0f, -.65f, -.3f, -.88f, .3f, -.88f },
                new[] { 0, 1, 0, 2, 1, 3, 2, 3, 1, 4, 4, 5, 5, 6, 2, 7, 7, 8, 8, 9, 3, 10, 3, 11, 10, 12, 11, 12, 10, 13, 13, 14, 11, 15, 15, 16,
                        12, 17, 12, 18, 17, 19, 18, 19, 19, 20, 19, 21 }, (int)StarId.Jang),
            Star(StarId.Jin, Quarter.Phoenix, "진", 4, 25000, 4, Boon.Band, l => Num.Mult(1.15 + 0.02 * l), new[] { -.5f, .55f, .5f, .4f, .4f, -.55f, -.45f, -.4f }, Chain(4, true), (int)StarId.Ik)
        };

        /// <summary>28수가 하늘에서 차지하는 옛 도수. 모두 더하면 365다.</summary>
        static readonly int[] Degrees =
        {
            16, 12, 14, 11, 16, 2, 9,
            26, 8, 12, 10, 17, 16, 9,
            12, 9, 15, 5, 5, 18, 11,
            33, 4, 15, 7, 18, 18, 17
        };

        /// <summary>28수 하나가 차지하는 칸의 두 끝(도). 남쪽이 위인 전통 천문도의 방위를 쓴다. 사방은 90도씩이고, 그 안에서는 옛 도수가 클수록 조금 넓다.</summary>
        public static (float from, float to) Mansion(int k)
        {
            // 하늘의 차례(동→북→서→남)가 반시계로 이어지게 둔다
            int q = k / 7;
            float at = q == 0 ? -45f : q == 1 ? 225f : q == 2 ? 135f : 45f, sum = 0;
            for (int i = 0; i < 7; i++) sum += Degrees[q * 7 + i];
            float Wide(int i) => 90 * (0.1f + 0.3f * Degrees[i] / sum);
            for (int i = q * 7; i < k; i++) at += Wide(i);
            return (at, at + Wide(k));
        }

        /// <summary>별자리의 중심 자리. 28수는 제 칸 안에서 안팎으로 번갈아 놓는다.</summary>
        public static (float x, float y) StarCenter(StarId id)
        {
            int i = (int)id;
            if (i < 7)
            {
                // 북두칠성: 국자 네 별과 자루 세 별
                float[] dx = { .155f, .165f, .03f, .005f, -.085f, -.165f, -.255f };
                float[] dy = { .075f, -.055f, -.085f, .02f, .055f, .085f, .035f };
                return (dx[i], dy[i]);
            }
            var (from, to) = Mansion(i - 7);
            float r = (i - 7) % 7 % 2 == 0 ? 0.785f : 0.565f;
            double a = (from + to) * 0.5 * Math.PI / 180.0;
            return ((float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
        }
    }
}
