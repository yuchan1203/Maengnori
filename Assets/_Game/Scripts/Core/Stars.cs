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

    public sealed class StarDef
    {
        public StarId Id;
        public Quarter Quarter;
        public string Name, Hanja, Desc;
        public int Max;
        public double Cost, Ratio;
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
        static StarDef Star(StarId id, Quarter q, string name, string hanja, int max, double cost, double ratio,
            string desc, Func<int, string> effect, float[] pts, int[] lines, int requires)
        {
            int n = pts.Length / 2;
            var def = new StarDef
            {
                Id = id, Quarter = q, Name = name, Hanja = hanja, Max = max, Cost = cost, Ratio = ratio,
                Desc = desc, Effect = effect, Px = new float[n], Py = new float[n], Lines = lines, Requires = requires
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

        public static readonly string[] QuarterNames = { "북두칠성", "서방 백호", "북방 현무", "동방 청룡", "남방 주작" };
        /// <summary>방위가 열리는 막.</summary>
        public static readonly int[] QuarterAct = { 0, 0, 1, 2, 3 };

        public static readonly StarDef[] Stars =
        {
            // ── 중앙 · 북두칠성. 국자 모양으로 놓인 별 하나하나가 따로 강화다 ──
            Star(StarId.Cheonchu, Quarter.Center, "천추", "天樞", 4, 1, 3, "밤을 시작할 때 궁 연꽃이 피어 있다.",
                l => "궁 +" + l * 10 + "송이", new[] { 0f, 0f }, new int[0], -1),
            Star(StarId.Cheonseon, Quarter.Center, "천선", "天璇", 5, 8, 4, "모든 울림이 커진다.",
                l => Pow(2, l), new[] { 0f, 0f }, new int[0], (int)StarId.Cheonchu),
            Star(StarId.Cheongi, Quarter.Center, "천기", "天璣", 1, 20, 1, "울림이 넉넉하면 연꽃을 저절로 심는다.",
                l => l > 0 ? "켜짐" : "꺼짐", new[] { 0f, 0f }, new int[0], (int)StarId.Cheonseon),
            Star(StarId.Cheongwon, Quarter.Center, "천권", "天權", 5, 12, 4, "침묵석에 더 깊은 금이 간다.",
                l => Pow(1.6, l), new[] { 0f, 0f }, new int[0], (int)StarId.Cheongi),
            Star(StarId.Okhyeong, Quarter.Center, "옥형", "玉衡", 4, 60, 5, "남는 여운이 많아진다.",
                l => "여운 +" + l * 25 + "%", new[] { 0f, 0f }, new int[0], (int)StarId.Cheongwon),
            Star(StarId.Gaeyang, Quarter.Center, "개양", "開陽", 1, 250, 1, "기예와 악기를 저절로 익힌다.",
                l => l > 0 ? "켜짐" : "꺼짐", new[] { 0f, 0f }, new int[0], (int)StarId.Okhyeong),
            Star(StarId.Yogwang, Quarter.Center, "요광", "搖光", 3, 500, 6, "여운꽃의 물결이 더 멀리 간다.",
                l => "여운꽃 반경 +" + l * 25 + "%", new[] { 0f, 0f }, new int[0], (int)StarId.Gaeyang),

            // ── 서방 백호 · 금 ──
            Star(StarId.Gyu, Quarter.Tiger, "규수", "奎宿", 5, 15, 4, "모든 울림이 커진다.",
                l => Pow(2, l),
                new[] { -.15f, .95f, -.45f, .78f, -.62f, .5f, -.5f, .2f, -.28f, 0f, -.4f, -.28f, -.32f, -.6f, -.05f, -.88f,
                        .28f, -.82f, .5f, -.55f, .48f, -.22f, .3f, .05f, .42f, .32f, .5f, .6f, .35f, .85f, .1f, .98f },
                Chain(16, true), -1),
            Star(StarId.Ru, Quarter.Tiger, "누수", "婁宿", 2, 30, 8, "모아 치는 숨을 더 품어 둔다.",
                l => "숨 +" + l + "번", new[] { -.7f, .45f, -.05f, .1f, .55f, -.5f }, Chain(3), (int)StarId.Gyu),
            Star(StarId.WiStomach, Quarter.Tiger, "위수", "胃宿", 4, 40, 5, "물결이 더 멀리 퍼진다.",
                l => "반경 +" + l * 5 + "%", new[] { -.45f, -.35f, .5f, -.4f, .05f, .5f }, Chain(3, true), (int)StarId.Ru),
            Star(StarId.Myo, Quarter.Tiger, "묘수", "昴宿", 5, 80, 4, "함께 우는 연꽃이 많을수록 더 커진다.",
                l => "연쇄 100송이에 " + Num.Mult(Math.Pow(101, l * 0.015)),
                new[] { -.75f, .1f, -.35f, .42f, -.3f, -.08f, .02f, .2f, .12f, -.32f, .45f, .05f, .8f, -.2f },
                new[] { 0, 1, 0, 2, 1, 3, 2, 3, 2, 4, 3, 5, 4, 5, 5, 6 }, (int)StarId.WiStomach),
            Star(StarId.Pil, Quarter.Tiger, "필수", "畢宿", 5, 150, 4, "상 연꽃이 더 크게 운다.",
                l => "상 " + Pow(3, l),
                new[] { -.85f, .75f, -.5f, .42f, -.18f, .1f, .05f, -.2f, .35f, .05f, .62f, .42f, .85f, .8f, .02f, -.75f },
                new[] { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 3, 7 }, (int)StarId.Myo),
            Star(StarId.Ja, Quarter.Tiger, "자수", "觜宿", 1, 600, 1, "길을 두드리면 물결이 두 줄로 흐른다.",
                l => l > 0 ? "켜짐" : "꺼짐", new[] { 0f, .5f, -.42f, -.28f, .42f, -.28f }, Chain(3, true), (int)StarId.Pil),
            Star(StarId.Sam, Quarter.Tiger, "삼수", "參宿", 5, 300, 4, "직접 두드린 울림이 커진다.",
                l => "타종 " + Pow(1.25, l),
                new[] { -.62f, .85f, .55f, .8f, -.26f, .05f, 0f, 0f, .26f, -.06f, -.5f, -.85f, .62f, -.8f, .02f, -.28f, .05f, -.44f, .08f, -.6f },
                new[] { 0, 2, 2, 3, 3, 4, 4, 1, 2, 5, 4, 6, 3, 7, 7, 8, 8, 9 }, (int)StarId.Ja),

            // ── 북방 현무 · 수 ──
            Star(StarId.Du, Quarter.Turtle, "두수", "斗宿", 5, 300, 4, "연꽃이 더 빨리 깨어난다.",
                l => "회복 시간 " + Num.Percent(Math.Pow(0.95, l)),
                new[] { -.9f, .5f, -.5f, .35f, -.1f, .15f, .1f, -.35f, .65f, -.45f, .75f, .1f },
                new[] { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 2 }, -1),
            Star(StarId.UOx, Quarter.Turtle, "우수", "牛宿", 2, 700, 10, "한 송이에 물결이 더 많이 겹친다.",
                l => "겹침 +" + l + "번",
                new[] { -.4f, .85f, .1f, .55f, -.05f, .1f, -.55f, -.35f, .05f, -.6f, .6f, -.4f },
                new[] { 0, 1, 1, 2, 2, 3, 2, 4, 2, 5 }, (int)StarId.Du),
            Star(StarId.Yeo, Quarter.Turtle, "여수", "女宿", 5, 500, 4, "겹물결이 더 크게 운다.",
                l => "겹물결 +" + l * 25 + "%", new[] { -.55f, .45f, .1f, .6f, .5f, -.1f, -.1f, -.55f }, Chain(4, true), (int)StarId.UOx),
            Star(StarId.Heo, Quarter.Turtle, "허수", "虛宿", 2, 800, 6, "자리를 비운 동안에도 호수가 더 오래 운다.",
                l => "최대 " + (30 + 30 * l) + "분", new[] { -.1f, .6f, .12f, -.6f }, Chain(2), (int)StarId.Yeo),
            Star(StarId.WiRoof, Quarter.Turtle, "위수", "危宿", 5, 800, 4, "여운꽃이 더 크게 운다.",
                l => "여운꽃 " + Pow(3, l), new[] { -.65f, -.4f, 0f, .55f, .6f, -.45f }, Chain(3), (int)StarId.Heo),
            Star(StarId.Sil, Quarter.Turtle, "실수", "室宿", 4, 1200, 4, "맥이 더 빨리 찬다.",
                l => "맥이 차는 빠르기 +" + l * 30 + "%", new[] { -.05f, .7f, .05f, -.7f }, Chain(2), (int)StarId.WiRoof),
            Star(StarId.Byeok, Quarter.Turtle, "벽수", "壁宿", 5, 900, 4, "모든 울림이 커진다.",
                l => Pow(4, l), new[] { .05f, .7f, -.05f, -.7f }, Chain(2), (int)StarId.Sil),

            // ── 동방 청룡 · 목 ──
            Star(StarId.GakHorn, Quarter.Dragon, "각수", "角宿", 3, 1500, 5, "밤을 시작할 때 열린 음마다 연꽃이 피어 있다.",
                l => "음마다 +" + l * 10 + "송이", new[] { -.1f, .65f, .1f, -.65f }, Chain(2), -1),
            Star(StarId.Hang, Quarter.Dragon, "항수", "亢宿", 5, 1800, 4, "나무의 음, 각이 더 빨리 자란다.",
                l => "자람 " + Pow(3, l), new[] { -.45f, .7f, .15f, .3f, .3f, -.25f, -.15f, -.7f }, Chain(4), (int)StarId.GakHorn),
            Star(StarId.Jeo, Quarter.Dragon, "저수", "氐宿", 4, 2200, 4, "연꽃 값이 싸진다.",
                l => "값 ÷" + Num.Format(Math.Pow(5, l)), new[] { -.6f, .35f, .45f, .6f, .6f, -.35f, -.4f, -.55f }, Chain(4, true), (int)StarId.Hang),
            Star(StarId.Bang, Quarter.Dragon, "방수", "房宿", 4, 2800, 5, "연꽃이 10, 25, 50송이에 이를 때마다 붙는 배율이 오른다.",
                l => "그때마다 ×" + (2 + 0.15 * l).ToString("0.00"), new[] { -.2f, .8f, .05f, .3f, .1f, -.25f, -.05f, -.8f }, Chain(4), (int)StarId.Jeo),
            Star(StarId.Sim, Quarter.Dragon, "심수", "心宿", 3, 3400, 4, "손님이 더 자주 온다.",
                l => "간격 " + Num.Percent(Math.Pow(0.82, l)), new[] { -.6f, .35f, 0f, -.05f, .55f, -.4f }, Chain(3), (int)StarId.Bang),
            Star(StarId.Mi, Quarter.Dragon, "미수", "尾宿", 6, 4000, 3.2, "모든 울림이 커진다.",
                l => Pow(4, l),
                new[] { -.5f, .9f, -.55f, .55f, -.5f, .2f, -.38f, -.15f, -.15f, -.5f, .2f, -.7f, .55f, -.6f, .72f, -.25f, .5f, -.05f },
                Chain(9), (int)StarId.Sim),
            Star(StarId.Gi, Quarter.Dragon, "기수", "箕宿", 3, 5000, 3, "남는 여운이 많아진다.",
                l => "여운 +" + l * 40 + "%", new[] { -.65f, .45f, .65f, .6f, .4f, -.5f, -.4f, -.5f }, Chain(4, true), (int)StarId.Mi),

            // ── 남방 주작 · 화 ──
            Star(StarId.Jeong, Quarter.Phoenix, "정수", "井宿", 4, 9000, 4, "맥놀이가 더 커진다.",
                l => "맥놀이 +" + l * 50 + "%",
                new[] { -.4f, .85f, -.42f, .3f, -.38f, -.25f, -.4f, -.8f, .4f, .8f, .38f, .28f, .42f, -.28f, .4f, -.85f },
                new[] { 0, 1, 1, 2, 2, 3, 4, 5, 5, 6, 6, 7, 1, 5, 2, 6 }, -1),
            Star(StarId.Gwi, Quarter.Phoenix, "귀수", "鬼宿", 3, 10000, 5, "맥놀이가 더 오래간다.",
                l => "맥놀이 +" + l * 3 + "초", new[] { -.45f, .4f, .4f, .5f, .5f, -.4f, -.4f, -.5f }, Chain(4, true), (int)StarId.Jeong),
            Star(StarId.Ryu, Quarter.Phoenix, "유수", "柳宿", 5, 12000, 4, "치 연꽃이 더 크게 운다.",
                l => "치 " + Pow(6, l),
                new[] { -.75f, -.2f, -.55f, .25f, -.2f, .5f, .15f, .4f, .4f, .1f, .55f, -.25f, .5f, -.6f, .3f, -.88f },
                Chain(8), (int)StarId.Gwi),
            Star(StarId.Seong, Quarter.Phoenix, "성수", "星宿", 5, 14000, 4, "상생 배율이 오른다.",
                l => "단마다 배율 +" + (l * 0.05).ToString("0.00"),
                new[] { -.6f, .75f, -.25f, .45f, .1f, .4f, .4f, .1f, .35f, -.3f, .1f, -.6f, -.25f, -.8f },
                Chain(7), (int)StarId.Ryu),
            Star(StarId.Jang, Quarter.Phoenix, "장수", "張宿", 4, 17000, 4, "상생이 쌓이는 한도가 늘어난다.",
                l => "한도 +" + l + "단", new[] { -.95f, 0f, -.35f, 0f, 0f, .45f, .35f, 0f, 0f, -.45f, .95f, 0f },
                new[] { 0, 1, 1, 2, 2, 3, 3, 4, 4, 1, 3, 5 }, (int)StarId.Seong),
            Star(StarId.Ik, Quarter.Phoenix, "익수", "翼宿", 6, 24000, 2.8, "모든 울림이 커진다.",
                l => Pow(4, l),
                new[] { 0f, .9f, -.2f, .62f, .2f, .62f, 0f, .35f, -.45f, .45f, -.75f, .62f, -.98f, .4f, .45f, .45f, .75f, .62f, .98f, .4f,
                        -.3f, .08f, .3f, .08f, 0f, -.12f, -.55f, -.05f, -.85f, -.22f, .55f, -.05f, .85f, -.22f, -.22f, -.42f, .22f, -.42f,
                        0f, -.65f, -.3f, -.88f, .3f, -.88f },
                new[] { 0, 1, 0, 2, 1, 3, 2, 3, 1, 4, 4, 5, 5, 6, 2, 7, 7, 8, 8, 9, 3, 10, 3, 11, 10, 12, 11, 12, 10, 13, 13, 14, 11, 15, 15, 16,
                        12, 17, 12, 18, 17, 19, 18, 19, 19, 20, 19, 21 }, (int)StarId.Jang),
            Star(StarId.Jin, Quarter.Phoenix, "진수", "軫宿", 4, 25000, 4, "악기를 한 단 익힐 때마다 붙는 울림이 커진다.",
                l => "한 단마다 " + Num.Mult(1.15 + 0.02 * l), new[] { -.5f, .55f, .5f, .4f, .4f, -.55f, -.45f, -.4f }, Chain(4, true), (int)StarId.Ik)
        };

        /// <summary>별자리의 중심 자리. 남쪽이 위인 전통 천문도의 방위를 쓴다.</summary>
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
            int k = i - 7;          // 서 7, 북 7, 동 7, 남 7
            int q = k / 7, n = k % 7;
            // 각도는 하늘의 차례(동→북→서→남)가 반시계로 이어지게 둔다
            float start = q == 0 ? -45f : q == 1 ? 225f : q == 2 ? 135f : 45f;
            float deg = start + (n + 0.5f) * (90f / 7f);
            float r = (n & 1) == 0 ? 0.82f : 0.60f;
            double a = deg * Math.PI / 180.0;
            return ((float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
        }
    }
}
