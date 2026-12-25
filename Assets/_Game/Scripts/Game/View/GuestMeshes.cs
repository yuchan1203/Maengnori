using System.Collections.Generic;
using UnityEngine;
using Maengnori.Core;

namespace Maengnori
{
    /// <summary>
    /// 찾아오는 이들과 그들이 남기는 것의 모양. 사람 키가 1.2쯤이고 앞은 +z다.
    /// 옷은 흰 무명과 옅은 물을 들인 천이라 달빛에서도 제 모습이 선다.
    /// </summary>
    public static class GuestMeshes
    {
        static readonly Color Cotton = Palette.Hex(0xE9E4D8), CottonShade = Palette.Hex(0xB4B0A8), Vest = Palette.Hex(0x39425A), Indigo = Palette.Hex(0x3C5580), Mauve = Palette.Hex(0x7E6A7C), Jade = Palette.Hex(0xBFCDBE);
        static readonly Color Straw = Palette.Hex(0xC9AE78), StrawDark = Palette.Hex(0x7C6238), Skin = Palette.Hex(0xC79A78), Black = Palette.Hex(0x15171C), Fur = Palette.Hex(0xA8977C), Twig = Palette.Hex(0x6B5236);
        static readonly Color Plank = Palette.Hex(0x4A3626), PlankPale = Palette.Hex(0x7A5C40), Snow = Palette.Hex(0xEEF4FB), Paper = Palette.Hex(0xF4EEDF), Coat = Palette.Hex(0xE4D3B0), CoatPale = Palette.Hex(0xF2EADA);

        static void Tri(MeshBuilder b, Vector3 a, Vector3 c, Vector3 d) => b.Quad(a, c, d, d);

        static Vector2[] Line(params float[] v)
        {
            var p = new Vector2[v.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(v[i * 2], v[i * 2 + 1]);
            return p;
        }

        static void Squash(MeshBuilder b, float x, float z, System.Action draw)
        {
            var keep = b.M;
            b.M = b.M * Matrix4x4.Scale(new Vector3(x, 1, z));
            draw();
            b.M = keep;
        }

        static Vector2 Along(Vector2[] p, float t)
        {
            t = Mathf.Clamp01(t) * (p.Length - 1);
            int i = Mathf.Min((int)t, p.Length - 2);
            return Vector2.Lerp(p[i], p[i + 1], t - i);
        }

        /// <summary>주름이 잡힌 치마폭. 주름은 밑단에서 깊고 허리로 갈수록 풀린다.</summary>
        static void Skirt(MeshBuilder b, int folds, float deep, params float[] profile)
        {
            var p = Line(profile);
            b.Surface(folds * 4, 9, (u, v) =>
            {
                float a = u * Mathf.PI * 2, loose = Mathf.Pow(1 - v, 0.7f);
                var at = Along(p, v);
                float r = at.x * (1 + deep * loose * (Mathf.Cos(a * folds) * 0.7f + Mathf.Sin(a * 3 + 1) * 0.5f));
                return new Vector3(Mathf.Cos(a) * r, at.y, Mathf.Sin(a) * r);
            }, true);
        }

        // ─── 눈을 쓸던 벗 ─────────────────────────────────────────────

        /// <summary>솜두루마기에 배자를 덧입고 남바위를 썼다.</summary>
        public static Mesh Sweeper()
        {
            var b = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2)
            {
                b.Paint(CottonShade, 0.05f);
                b.Cylinder(new Vector3(s * 0.085f, 0.03f, 0), new Vector3(s * 0.09f, 0.34f, 0), 0.052f, 0.078f, 8);
                b.Paint(Straw, 0.04f);
                b.Ball(new Vector3(s * 0.085f, 0.03f, 0.03f), new Vector3(0.056f, 0.034f, 0.098f), 6);
            }
            Squash(b, 1, 0.84f, () =>
            {
                b.Paint(Cotton, 0.10f);
                Skirt(b, 9, 0.050f, 0.300f, 0.20f, 0.268f, 0.32f, 0.230f, 0.44f, 0.202f, 0.56f);
                b.Lathe(Line(0.205f, 0.55f, 0.190f, 0.68f, 0.198f, 0.79f, 0.160f, 0.89f, 0.075f, 0.95f), 16);
                b.Paint(Vest, 0.05f);
                b.Lathe(Line(0.222f, 0.53f, 0.206f, 0.66f, 0.214f, 0.79f, 0.176f, 0.895f, 0.10f, 0.945f), 16);
                b.Paint(Fur, 0.05f);
                b.Lathe(Line(0.226f, 0.515f, 0.238f, 0.535f, 0.224f, 0.560f), 16);
                b.Lathe(Line(0.095f, 0.930f, 0.142f, 0.955f, 0.095f, 0.995f), 14);
            });
            b.Paint(Skin, 0.06f);
            b.Ball(new Vector3(0, 1.065f, 0.018f), new Vector3(0.088f, 0.102f, 0.090f), 9);
            // 남바위. 이마와 귀, 뒷목까지 덮고 가장자리에 털을 둘렀다
            b.Paint(Black, 0.02f);
            b.Lathe(Line(0.108f, 1.085f, 0.117f, 1.120f, 0.102f, 1.175f, 0.058f, 1.215f, 0, 1.225f), 14);
            b.Ball(new Vector3(0, 1.045f, -0.052f), new Vector3(0.108f, 0.100f, 0.060f), 8);
            b.Paint(Fur, 0.08f);
            b.Lathe(Line(0.108f, 1.072f, 0.128f, 1.090f, 0.112f, 1.112f), 14);
            b.Paint(Palette.Hex(0xA8473A), 0.08f);
            b.Ball(new Vector3(0, 1.232f, 0), Vector3.one * 0.022f, 6);
            return b.Build("Sweeper");
        }

        // 싸리비. 손잡이의 위 끝에서 비 끝까지
        static void Broom(MeshBuilder b, Vector3 top, Vector3 foot)
        {
            Vector3 d = (foot - top).normalized, neck = Vector3.Lerp(top, foot, 0.70f);
            b.Paint(Palette.Hex(0xA98A48), 0.10f);
            b.Cylinder(top, neck, 0.015f, 0.017f, 6);
            var side = Vector3.Cross(d, Vector3.up).normalized;
            var up = Vector3.Cross(side, d);
            var rng = new Rng(9);
            b.Paint(Twig, 0.06f);
            b.Cylinder(neck - d * 0.05f, neck + d * 0.06f, 0.030f, 0.040f, 8);
            for (int i = 0; i < 15; i++)
            {
                float a = i * 2.4f, r = 0.030f + 0.075f * Mathf.Sqrt(i / 15f);
                Vector3 off = side * (Mathf.Cos(a) * r * 1.5f) + up * (Mathf.Sin(a) * r * 0.7f);
                b.Paint(i % 3 == 0 ? Straw : Twig, 0.07f);
                b.Cylinder(neck + off * 0.25f, foot + off + d * rng.Range(-0.05f, 0.03f), 0.010f, 0.004f, 4, false);
            }
        }

        static void Sleeve(MeshBuilder b, Color c, Vector3 from, Vector3 elbow, Vector3 to, float wide = 0.075f)
        {
            b.Paint(c, 0.10f);
            b.Tube(new List<Vector3> { from, Vector3.Lerp(from, elbow, 0.6f), elbow, Vector3.Lerp(elbow, to, 0.55f), to }, t => Mathf.Lerp(wide * 0.82f, wide * 1.10f, Mathf.Sin(t * 2.5f)), 9);
            b.Paint(Skin, 0.06f);
            b.Ball(to + (to - elbow).normalized * 0.025f, new Vector3(0.036f, 0.032f, 0.036f), 6);
        }

        /// <summary>비질하는 두 팔. 축은 가슴이고 비 끝이 앞 0.72에 닿는다.</summary>
        public static Mesh SweepArms()
        {
            var b = new MeshBuilder();
            Vector3 top = new Vector3(-0.10f, 0.20f, 0.06f), foot = new Vector3(0.02f, -0.70f, 0.72f);
            Broom(b, top, foot);
            Sleeve(b, Cotton, new Vector3(-0.17f, 0.10f, -0.01f), new Vector3(-0.25f, -0.03f, 0.10f), Vector3.Lerp(top, foot, 0.14f), 0.058f);
            Sleeve(b, Cotton, new Vector3(0.17f, 0.10f, -0.01f), new Vector3(0.24f, -0.10f, 0.13f), Vector3.Lerp(top, foot, 0.44f), 0.058f);
            return b.Build("SweepArms");
        }

        /// <summary>비를 세워 짚고 기댄 두 팔.</summary>
        public static Mesh LeanArms()
        {
            var b = new MeshBuilder();
            Vector3 top = new Vector3(0.03f, 0.26f, 0.27f), foot = new Vector3(0.03f, -0.70f, 0.29f);
            Broom(b, top, foot);
            Sleeve(b, Cotton, new Vector3(-0.17f, 0.10f, -0.01f), new Vector3(-0.19f, -0.02f, 0.17f), top + new Vector3(-0.03f, -0.05f, 0), 0.058f);
            Sleeve(b, Cotton, new Vector3(0.17f, 0.10f, -0.01f), new Vector3(0.21f, -0.02f, 0.17f), top + new Vector3(0.02f, -0.02f, 0), 0.058f);
            return b.Build("LeanArms");
        }

        /// <summary>얼음길의 끝. 셀 수 있는 눈은 3.4까지이고 얼음은 조금 더 나간다.</summary>
        public const float PathEnd = 3.66f;

        /// <summary>얼음길의 가장자리. 마른 붓이 지나간 획처럼 폭이 고르지 않고 끝이 갈라진다. u는 -1에서 1이다.</summary>
        public static float Edge(float u, bool far)
        {
            float k = far ? 31 : 7, wave = Mathf.PerlinNoise(u * 2.3f + k, 3.3f) - 0.45f, chip = Mathf.PerlinNoise(u * 13 + k, 8.1f) - 0.5f;
            float end = Mathf.Clamp01((1 - Mathf.Abs(u)) / (0.10f + 0.05f * Mathf.PerlinNoise(k, u > 0 ? 2.5f : 9.5f)));
            return Mathf.Max(0.02f, (1.02f + wave * 0.42f + chip * 0.24f) * Mathf.Sqrt(end));
        }

        static void Floe(MeshBuilder b, ref Rng rng, Vector3 at, float size)
        {
            int n = 5 + rng.Range(3);
            float turn = rng.Range(0, 6.28f);
            var p = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = turn + i * 6.283f / n, r = size * rng.Range(0.68f, 1.12f);
                p[i] = at + new Vector3(Mathf.Cos(a) * r * 1.25f, 0, Mathf.Sin(a) * r);
            }
            b.Paint(Color.Lerp(Palette.Hex(0x4A6880), Palette.Hex(0xA8C0D4), rng.NextFloat()), 0.03f);
            for (int i = 0; i < n; i++) Tri(b, at, p[(i + 1) % n], p[i]);
            b.Paint(Palette.Hex(0xA9C6DC), 0.05f);
            for (int i = 0; i < n; i++) b.Quad(p[i], p[(i + 1) % n], p[(i + 1) % n] + Vector3.down * 0.09f, p[i] + Vector3.down * 0.09f);
        }

        /// <summary>길게 얼어붙은 물. 가운데는 깊은 물이 비치는 검은 얼음이고 가장자리로 갈수록 희끗하다.</summary>
        public static Mesh IcePath()
        {
            var b = new MeshBuilder();
            const int N = 84, K = 10;
            Color deep = Palette.Hex(0x0F1A26), cloud = Palette.Hex(0x35506A), frost = Palette.Hex(0x9DB8CC);
            Vector3 At(float u, float v) => new Vector3(u * PathEnd, 0.045f, Game.PathBend(u * PathEnd / 3.4f) + v * Edge(u, v > 0));
            int start = b.P.Count;
            for (int k = 0; k <= K; k++)
            for (int i = 0; i <= N; i++)
            {
                float u = i / (float)N * 2 - 1, v = k / (float)K * 2 - 1;
                float haze = Mathf.PerlinNoise(u * 6 + 4, v * 1.6f + 9), rim = Mathf.Max(Mathf.Abs(v), Mathf.Abs(u) * 1.02f);
                b.Paint(Color.Lerp(Color.Lerp(deep, cloud, Mathf.SmoothStep(0, 1, haze * 1.7f - 0.45f)), frost, Mathf.SmoothStep(0, 1, (rim - 0.70f) * 3.1f) * (0.35f + 0.65f * haze)), 0.006f);
                b.Add(At(u, v), Vector3.up, new Vector2(u, v));
            }
            for (int k = 0; k < K; k++)
            for (int i = 0; i < N; i++)
            {
                int q = start + k * (N + 1) + i;
                b.T.Add(q); b.T.Add(q + N + 1); b.T.Add(q + N + 2);
                b.T.Add(q); b.T.Add(q + N + 2); b.T.Add(q + 1);
            }
            // 얼음의 두께
            b.Paint(Palette.Hex(0x8FB0C8), 0.05f);
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < N; i++)
            {
                Vector3 a = At(i / (float)N * 2 - 1, side), c = At((i + 1) / (float)N * 2 - 1, side);
                b.Quad(a, c, c + Vector3.down * 0.11f, a + Vector3.down * 0.11f);
            }
            // 금 간 자국
            b.Paint(Palette.Hex(0xB4CDE0), 0.05f);
            var rng = new Rng(31);
            for (int i = 0; i < 13; i++)
            {
                float u = rng.Range(-0.9f, 0.9f), v = rng.Range(-0.55f, 0.55f), dir = rng.Range(0, 6.28f);
                for (int k = 0; k < 4; k++)
                {
                    dir += rng.Range(-0.8f, 0.8f);
                    float u1 = u + Mathf.Cos(dir) * 0.055f, v1 = v + Mathf.Sin(dir) * 0.15f;
                    if (Mathf.Abs(v1) > 0.8f || Mathf.Abs(u1) > 0.95f) break;
                    Vector3 p = At(u, v) + Vector3.up * 0.003f, q = At(u1, v1) + Vector3.up * 0.003f, w = Vector3.Cross((q - p).normalized, Vector3.up) * (0.0095f - k * 0.002f);
                    b.Quad(p - w, p + w, q + w, q - w);
                    u = u1;
                    v = v1;
                }
            }
            // 둘레에 떨어져 나온 얼음 조각
            for (int i = 0; i < 15; i++)
            {
                float u = Mathf.Lerp(-1.02f, 1.02f, (i + rng.Range(-0.3f, 0.3f)) / 14f), size = rng.Range(0.07f, 0.19f);
                bool far = i % 2 == 0;
                float off = Edge(Mathf.Clamp(u, -0.97f, 0.97f), far) + size + rng.Range(0.05f, 0.20f);
                Floe(b, ref rng, new Vector3(u * PathEnd, 0.028f, Game.PathBend(u * PathEnd / 3.4f) + (far ? off : -off)), size);
            }
            return b.Build("IcePath");
        }

        /// <summary>벗이 두고 간 눈사람. 얼음 조각 위에서 싸리비를 안고 있다. 계절이 바뀌어도 녹지 않는다.</summary>
        public static Mesh Snowman()
        {
            var b = new MeshBuilder();
            b.Paint(Palette.Hex(0x9DB8CE), 0.05f);
            b.Lathe(Line(0.70f, -0.12f, 0.74f, 0.02f, 0.66f, 0.055f, 0, 0.065f), 11, 0.10f);
            b.Paint(Snow, 0.16f);
            b.Ball(new Vector3(0, 0.33f, 0), new Vector3(0.335f, 0.315f, 0.325f), 12);
            b.Ball(new Vector3(0, 0.80f, 0), new Vector3(0.245f, 0.235f, 0.240f), 12);
            b.Ball(new Vector3(0.36f, 0.09f, 0.10f), new Vector3(0.17f, 0.08f, 0.13f), 7);
            b.Ball(new Vector3(-0.38f, 0.08f, -0.05f), new Vector3(0.14f, 0.07f, 0.16f), 7);
            // 숯으로 박은 눈과 솔가지 눈썹
            b.Paint(Black);
            b.Ball(new Vector3(-0.085f, 0.84f, 0.222f), new Vector3(0.026f, 0.030f, 0.018f), 6);
            b.Ball(new Vector3(0.085f, 0.84f, 0.222f), new Vector3(0.026f, 0.030f, 0.018f), 6);
            b.Tube(new List<Vector3> { new Vector3(-0.07f, 0.735f, 0.226f), new Vector3(0, 0.712f, 0.236f), new Vector3(0.07f, 0.735f, 0.226f) }, t => 0.010f, 5);
            b.Ball(new Vector3(0, 0.47f, 0.305f), Vector3.one * 0.022f, 5);
            b.Ball(new Vector3(0, 0.34f, 0.325f), Vector3.one * 0.022f, 5);
            // 머리에 씌워 준 남바위
            b.Lathe(Line(0.215f, 0.925f, 0.218f, 0.975f, 0.165f, 1.040f, 0.075f, 1.080f, 0, 1.088f), 14);
            b.Paint(Fur, 0.08f);
            b.Lathe(Line(0.215f, 0.900f, 0.246f, 0.922f, 0.214f, 0.950f), 14);
            b.Paint(Palette.Hex(0xA8473A), 0.08f);
            b.Ball(new Vector3(0, 1.10f, 0), Vector3.one * 0.030f, 6);
            Broom(b, new Vector3(0.30f, 1.02f, 0.14f), new Vector3(0.44f, 0.07f, 0.20f));
            b.Paint(Twig, 0.05f);
            b.Tube(new List<Vector3> { new Vector3(0.24f, 0.50f, 0.10f), new Vector3(0.33f, 0.58f, 0.15f), new Vector3(0.40f, 0.56f, 0.20f) }, t => 0.014f, 5);
            b.Tube(new List<Vector3> { new Vector3(-0.26f, 0.48f, 0.06f), new Vector3(-0.42f, 0.62f, 0.10f), new Vector3(-0.50f, 0.76f, 0.09f) }, t => 0.016f - 0.006f * t, 5);
            return b.Build("Snowman");
        }

        // ─── 산벚을 심던 이 ───────────────────────────────────────────

        /// <summary>꿇어앉은 치마. 상체는 따로 두어 흙을 다독일 때 굽힌다.</summary>
        public static Mesh PlanterSkirt()
        {
            var b = new MeshBuilder();
            b.Paint(Mauve, 0.10f);
            Squash(b, 1, 1.16f, () => Skirt(b, 12, 0.055f, 0.385f, 0, 0.372f, 0.07f, 0.300f, 0.17f, 0.215f, 0.255f, 0.165f, 0.31f, 0.10f, 0.33f));
            b.Paint(Cotton, 0.10f);
            b.Lathe(Line(0.176f, 0.285f, 0.184f, 0.305f, 0.172f, 0.330f), 14);
            return b.Build("PlanterSkirt");
        }

        /// <summary>흰 저고리와 머릿수건. 축은 허리다.</summary>
        public static Mesh PlanterBody()
        {
            var b = new MeshBuilder();
            b.Paint(Cotton, 0.11f);
            Squash(b, 1, 0.86f, () => b.Lathe(Line(0.178f, 0, 0.184f, 0.09f, 0.172f, 0.17f, 0.130f, 0.235f, 0.055f, 0.275f), 14, 0.02f));
            b.Paint(Mauve, 0.08f);
            b.Box(new Vector3(0.05f, 0.10f, 0.162f), new Vector3(0.028f, 0.17f, 0.012f), Quaternion.Euler(-6, 0, 8));
            b.Paint(Skin, 0.06f);
            b.Ball(new Vector3(0, 0.352f, 0.030f), new Vector3(0.078f, 0.090f, 0.082f), 9);
            b.Paint(Palette.Hex(0x8C8C90), 0.05f);
            b.Ball(new Vector3(0, 0.345f, -0.062f), new Vector3(0.060f, 0.052f, 0.046f), 7);
            b.Paint(Cotton, 0.14f);
            b.Lathe(Line(0.088f, 0.365f, 0.098f, 0.395f, 0.085f, 0.440f, 0.045f, 0.468f, 0, 0.474f), 13, 0.02f);
            b.Ball(new Vector3(0, 0.392f, -0.100f), new Vector3(0.034f, 0.026f, 0.028f), 6);
            b.Box(new Vector3(-0.028f, 0.335f, -0.122f), new Vector3(0.036f, 0.105f, 0.010f), Quaternion.Euler(-10, 0, 14));
            b.Box(new Vector3(0.030f, 0.342f, -0.122f), new Vector3(0.036f, 0.090f, 0.010f), Quaternion.Euler(-10, 0, -16));
            return b.Build("PlanterBody");
        }

        /// <summary>모아 내민 두 팔. 축은 어깨이고, 내려다독이면 손이 앞 0.40의 흙에 닿는다.</summary>
        public static Mesh PlanterArms()
        {
            var b = new MeshBuilder();
            Sleeve(b, Cotton, new Vector3(-0.150f, 0, 0), new Vector3(-0.185f, -0.13f, 0.12f), new Vector3(-0.055f, -0.24f, 0.36f), 0.066f);
            Sleeve(b, Cotton, new Vector3(0.150f, 0, 0), new Vector3(0.185f, -0.13f, 0.12f), new Vector3(0.055f, -0.24f, 0.36f), 0.066f);
            return b.Build("PlanterArms");
        }

        // 끝이 뾰족한 풀잎 한 줄기
        static void Blade(MeshBuilder b, Vector3 from, Vector3 to, float width, float turn)
        {
            var side = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * width;
            var mid = Vector3.Lerp(from, to, 0.55f) + Vector3.up * (to - from).magnitude * 0.10f;
            b.Quad(from - side, mid - side * 0.7f, mid + side * 0.7f, from + side);
            Tri(b, mid - side * 0.7f, to, mid + side * 0.7f);
        }

        /// <summary>물에서 돋는 작은 섬. 반지름이 1쯤이고 물가는 들쭉날쭉하다.</summary>
        public static Mesh Islet(int seed = 3)
        {
            var b = new MeshBuilder();
            var rng = new Rng((ulong)seed);
            const int Sides = 34, Rings = 9;
            float Shore(float a) => 0.98f + 0.30f * (Mathf.PerlinNoise(Mathf.Cos(a) * 1.3f + seed * 3 + 5, Mathf.Sin(a) * 1.3f + 5) - 0.5f) + 0.14f * (Mathf.PerlinNoise(Mathf.Cos(a) * 4 + 20, Mathf.Sin(a) * 4 + seed + 20) - 0.5f);
            Vector3 At(float a, float t)
            {
                float x = Mathf.Cos(a) * Shore(a) * t, z = Mathf.Sin(a) * Shore(a) * t, bump = Mathf.PerlinNoise(x * 2.6f + seed + 8, z * 2.6f + 8) - 0.5f;
                return new Vector3(x, t > 1 ? 0.03f - (t - 1) * 1.4f : 0.03f + 0.20f * Mathf.Pow(1 - t * t, 0.75f) + bump * 0.075f * (1 - t * t), z);
            }
            Color mud = Palette.Hex(0x2B2622), moss = Palette.Hex(0x39462C), pale = Palette.Hex(0x68744A);
            int start = b.P.Count;
            for (int k = 0; k <= Rings; k++)
            for (int s = 0; s <= Sides; s++)
            {
                float a = s / (float)Sides * Mathf.PI * 2, t = k / (float)Rings * 1.32f;
                var p = At(a, t);
                Vector3 du = At(a + 0.05f, Mathf.Max(0.02f, t)) - At(a - 0.05f, Mathf.Max(0.02f, t)), dt = At(a, t + 0.03f) - At(a, Mathf.Max(0, t - 0.03f));
                float patch = Mathf.PerlinNoise(p.x * 3.1f + 40, p.z * 3.1f + seed);
                b.Paint(Color.Lerp(Color.Lerp(moss, pale, Mathf.SmoothStep(0, 1, patch * 1.6f - 0.4f)), mud, Mathf.SmoothStep(0, 1, (t - 0.74f) * 5)), 0.015f);
                b.Add(p, Vector3.Cross(du.normalized, dt.normalized), new Vector2(a, t));
            }
            for (int k = 0; k < Rings; k++)
            for (int s = 0; s < Sides; s++)
            {
                int q = start + k * (Sides + 1) + s;
                b.T.Add(q); b.T.Add(q + Sides + 1); b.T.Add(q + Sides + 2);
                b.T.Add(q); b.T.Add(q + Sides + 2); b.T.Add(q + 1);
            }
            // 물가의 돌은 몇 개씩 모여 있다
            for (int g = 0; g < 4; g++)
            {
                float a = g * 1.63f + rng.Range(-0.3f, 0.3f) + seed;
                for (int i = 0; i < 3; i++)
                {
                    float at = a + (i - 1) * 0.17f, z = (i == 1 ? 0.150f : 0.095f) * rng.Range(0.8f, 1.2f);
                    b.Paint(Color.Lerp(Palette.Hex(0x3E4046), Palette.Hex(0x74777E), rng.NextFloat()), 0.01f);
                    var keep = b.M;
                    b.M = Matrix4x4.TRS(new Vector3(Mathf.Cos(at), 0, Mathf.Sin(at)) * Shore(at) * 0.97f + Vector3.up * 0.03f, Quaternion.Euler(rng.Range(-14f, 14f), rng.Range(0, 360f), rng.Range(-14f, 14f)), new Vector3(z, z * 0.66f, z * 0.82f));
                    b.Lathe(Line(0.7f, -1, 1, -0.2f, 0.86f, 0.55f, 0.45f, 0.95f, 0, 1), 6, 0.10f);
                    b.M = keep;
                }
            }
            // 풀은 포기로 돋는다. 물가에는 키 큰 줄이 선다
            for (int i = 0; i < 26; i++)
            {
                bool reed = i < 6;
                float a = reed ? 2.2f + seed + (i % 3) * 0.16f + (i / 3) * 2.6f : rng.Range(0, 6.283f), t = reed ? 0.93f : Mathf.Sqrt(rng.NextFloat()) * 0.86f + 0.10f;
                var root = At(a, t);
                int n = reed ? 4 : 5 + rng.Range(3);
                for (int k = 0; k < n; k++)
                {
                    float h = reed ? rng.Range(0.26f, 0.46f) : rng.Range(0.07f, 0.17f), lean = rng.Range(0, 6.283f);
                    b.Paint(Color.Lerp(Palette.Hex(0x3B4A2C), Palette.Hex(0x9BA970), rng.NextFloat()), 0.04f);
                    var foot = root + new Vector3(rng.Range(-0.05f, 0.05f), -0.02f, rng.Range(-0.05f, 0.05f));
                    Blade(b, foot, foot + new Vector3(Mathf.Cos(lean) * h * 0.36f, h, Mathf.Sin(lean) * h * 0.36f), reed ? 0.012f : 0.010f, lean + 1.57f);
                }
            }
            return b.Build("Islet");
        }

        // 산벚나무의 줄기와 가지 끝. 씨앗마다 다르게 굽는다
        static List<Vector3> Branches(MeshBuilder b, int seed)
        {
            var tips = new List<Vector3>();
            var rng = new Rng((ulong)seed * 13 + 5);
            var bark = Palette.Hex(0x4B3B3A);
            var pale = Palette.Hex(0x7D6A66);
            void Grow(Vector3 from, Vector3 dir, float length, float radius, int depth)
            {
                var path = new List<Vector3> { from };
                var p = from;
                var d = dir;
                int n = depth == 0 ? 7 : 5;
                for (int i = 0; i < n; i++)
                {
                    d = (d + new Vector3(rng.Range(-0.24f, 0.24f), depth == 0 ? 0.10f : 0.06f, rng.Range(-0.24f, 0.24f))).normalized;
                    p += d * length / n;
                    path.Add(p);
                }
                float end = depth == 0 ? 0.55f : 0.42f;
                b.Paint(Color.Lerp(bark, pale, depth * 0.25f), 0.03f);
                b.Tube(path, t => radius * Mathf.Lerp(1, end, t), depth == 0 ? 9 : 6);
                if (depth >= 2) { tips.Add(p); tips.Add(path[path.Count - 3]); return; }
                int kids = depth == 0 ? 5 : 3;
                float spin = rng.Range(0, 6.28f);
                for (int k = 0; k < kids; k++)
                {
                    float a = spin + k * 6.283f / kids + rng.Range(-0.3f, 0.3f), lean = depth == 0 ? rng.Range(0.75f, 1.05f) : rng.Range(0.55f, 0.9f);
                    var outward = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    int at = k == 0 ? path.Count - 1 : Mathf.Clamp(path.Count - 1 - k % 3, 2, path.Count - 1);
                    Grow(path[at], (d * Mathf.Cos(lean) + outward * Mathf.Sin(lean)).normalized, length * (depth == 0 ? 0.66f : 0.60f), radius * end * 0.86f, depth + 1);
                }
            }
            Grow(new Vector3(0, -0.02f, 0), new Vector3(0.10f, 1, 0.04f).normalized, 0.92f, 0.085f, 0);
            return tips;
        }

        /// <summary>줄기와 가지. 높이는 1.9쯤이다.</summary>
        public static Mesh Tree(int seed)
        {
            var b = new MeshBuilder();
            Branches(b, seed);
            return b.Build("CherryTree");
        }

        // 붓끝으로 찍은 점 하나. 빛은 무리의 바깥을 향해 받아, 흩어진 점이 한 덩어리로 읽힌다
        static void Dab(MeshBuilder b, Vector3 at, Quaternion turn, float size, float slim, Vector3 shade)
        {
            const int N = 5;
            int c = b.Add(at + turn * Vector3.up * size * 0.25f, shade, Vector2.zero);
            for (int k = 0; k < N; k++)
            {
                float a = k * 6.2832f / N;
                b.Add(at + turn * new Vector3(Mathf.Cos(a) * size, 0, Mathf.Sin(a) * size * slim), shade, new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
            }
            for (int k = 0; k < N; k++) { b.T.Add(c); b.T.Add(c + 1 + (k + 1) % N); b.T.Add(c + 1 + k); }
        }

        /// <summary>가지 끝에 찍은 꽃이나 잎. accent는 그 사이에 섞이는 다른 빛깔이다.</summary>
        /// <param name="spread">가지 끝에서 흩어지는 너비.</param>
        /// <param name="flat">위를 보고 눕는 정도. 눈은 가지 위에 눕는다.</param>
        public static Mesh Crown(int seed, Color dark, Color light, Color accent, float mix, int each, float size, float spread, float flat, float glow)
        {
            var b = new MeshBuilder();
            var tips = Branches(new MeshBuilder(), seed);
            var rng = new Rng((ulong)seed * 7 + 1);
            var middle = Vector3.zero;
            foreach (var t in tips) middle += t / tips.Count;
            foreach (var t in tips)
                for (int k = 0; k < each; k++)
                {
                    // 가운데가 짙고 가장자리로 갈수록 성기다
                    var off = new Vector3(rng.Range(-1f, 1f) + rng.Range(-1f, 1f), (rng.Range(-1f, 1f) + rng.Range(-1f, 1f)) * 0.62f, rng.Range(-1f, 1f) + rng.Range(-1f, 1f)) * spread * 0.62f;
                    var at = t + off;
                    var shade = ((at - middle).normalized * 0.9f + Vector3.up * 0.55f + new Vector3(rng.Range(-1f, 1f), rng.Range(-1f, 1f), rng.Range(-1f, 1f)) * 0.42f).normalized;
                    float lit = Mathf.Clamp01(0.42f + (at.y - middle.y) * 0.62f + rng.Range(-0.34f, 0.34f));
                    b.Paint(rng.NextFloat() < mix ? accent : Color.Lerp(dark, light, lit), glow);
                    var turn = Quaternion.Slerp(Quaternion.Euler(rng.Range(-85f, 85f), rng.Range(0, 360f), rng.Range(-85f, 85f)), Quaternion.identity, flat);
                    Dab(b, at, turn, size * rng.Range(0.65f, 1.3f), rng.Range(0.55f, 0.95f), shade);
                }
            return b.Build("Crown");
        }

        // ─── 편지를 못 부친 이 ────────────────────────────────────────

        /// <summary>통나무를 엮은 뗏목. 앞에는 서안이 놓였다.</summary>
        public static Mesh Raft()
        {
            var b = new MeshBuilder();
            var rng = new Rng(17);
            for (int i = 0; i < 7; i++)
            {
                float z = (i - 3) * 0.185f, l = 0.86f + rng.Range(-0.07f, 0.07f), r = rng.Range(0.082f, 0.098f);
                b.Paint(Color.Lerp(Plank, PlankPale, rng.NextFloat() * 0.8f), 0.02f);
                b.Cylinder(new Vector3(-l, 0.02f, z), new Vector3(l, 0.02f + rng.Range(-0.01f, 0.01f), z), r, r * 0.95f, 9);
            }
            b.Paint(StrawDark, 0.03f);
            foreach (float x in new[] { -0.62f, 0.62f }) b.Box(new Vector3(x, 0.115f, 0), new Vector3(0.05f, 0.035f, 1.30f));
            // 서안과 그 위의 종이, 벼루, 등잔
            b.Paint(Palette.Hex(0x5A3A28), 0.04f);
            b.Box(new Vector3(0, 0.335f, 0.36f), new Vector3(0.66f, 0.028f, 0.27f));
            foreach (float x in new[] { -0.28f, 0.28f }) b.Box(new Vector3(x, 0.225f, 0.36f), new Vector3(0.030f, 0.20f, 0.22f));
            b.Paint(Paper, 0.30f);
            b.Box(new Vector3(-0.05f, 0.353f, 0.35f), new Vector3(0.27f, 0.006f, 0.19f), Quaternion.Euler(0, 6, 0));
            b.Paint(Black);
            b.Box(new Vector3(0.20f, 0.362f, 0.32f), new Vector3(0.085f, 0.022f, 0.12f));
            for (int i = 0; i < 4; i++) b.Box(new Vector3(-0.13f + i * 0.045f, 0.358f, 0.355f), new Vector3(0.008f, 0.002f, 0.13f - i * 0.018f), Quaternion.Euler(0, 6, 0));
            b.Paint(Palette.Hex(0x9A968C), 0.05f);
            b.Cylinder(new Vector3(0.27f, 0.35f, 0.44f), new Vector3(0.27f, 0.47f, 0.44f), 0.026f, 0.014f, 7);
            b.Paint(Palette.Hex(0xFFD08A), 2.2f);
            b.Ball(new Vector3(0.27f, 0.515f, 0.44f), new Vector3(0.020f, 0.042f, 0.020f), 6);
            return b.Build("Raft");
        }

        /// <summary>쪽 찐 머리에 치마폭을 넓게 펴고 앉은 사람.</summary>
        public static Mesh Writer()
        {
            var b = new MeshBuilder();
            b.Paint(Indigo, 0.13f);
            Skirt(b, 14, 0.060f, 0.470f, 0, 0.440f, 0.055f, 0.340f, 0.17f, 0.235f, 0.265f, 0.170f, 0.325f, 0.10f, 0.345f);
            Squash(b, 1, 0.86f, () =>
            {
                b.Paint(Cotton, 0.10f);
                b.Lathe(Line(0.168f, 0.305f, 0.178f, 0.325f, 0.168f, 0.350f), 14);
                b.Paint(Jade, 0.11f);
                b.Lathe(Line(0.166f, 0.335f, 0.172f, 0.42f, 0.160f, 0.50f, 0.118f, 0.565f, 0.052f, 0.60f), 14, 0.02f);
            });
            b.Paint(Cotton, 0.12f);
            b.Lathe(Line(0.066f, 0.578f, 0.074f, 0.600f, 0.056f, 0.622f), 12);
            b.Paint(Skin, 0.06f);
            b.Cylinder(new Vector3(0, 0.58f, 0.005f), new Vector3(0, 0.645f, 0.012f), 0.040f, 0.038f, 8);
            b.Ball(new Vector3(0, 0.690f, 0.022f), new Vector3(0.072f, 0.086f, 0.076f), 9);
            b.Paint(Black, 0.015f);
            b.Ball(new Vector3(0, 0.708f, -0.010f), new Vector3(0.081f, 0.084f, 0.080f), 9);
            b.Ball(new Vector3(0, 0.638f, -0.084f), new Vector3(0.058f, 0.050f, 0.046f), 8);
            b.Paint(Palette.Hex(0xA9D6BE), 0.35f);
            b.Cylinder(new Vector3(-0.100f, 0.640f, -0.092f), new Vector3(0.092f, 0.646f, -0.092f), 0.0085f, 0.007f, 6);
            b.Ball(new Vector3(0.100f, 0.647f, -0.092f), Vector3.one * 0.014f, 5);
            return b.Build("Writer");
        }

        /// <summary>서안 위에 모은 두 팔. 축은 어깨다.</summary>
        public static Mesh WriterArms()
        {
            var b = new MeshBuilder();
            Sleeve(b, Jade, new Vector3(-0.140f, 0, 0), new Vector3(-0.190f, -0.12f, 0.10f), new Vector3(-0.045f, -0.145f, 0.24f), 0.062f);
            Sleeve(b, Jade, new Vector3(0.140f, 0, 0), new Vector3(0.190f, -0.12f, 0.10f), new Vector3(0.045f, -0.145f, 0.24f), 0.062f);
            return b.Build("WriterArms");
        }

        /// <summary>편지로 접은 종이배. 돛에 먹글씨 몇 줄이 비친다.</summary>
        public static Mesh PaperBoat()
        {
            var b = new MeshBuilder();
            Vector3 bow = new Vector3(0, 0.215f, 0.46f), stern = new Vector3(0, 0.215f, -0.46f), low0 = new Vector3(0, -0.03f, 0.20f), low1 = new Vector3(0, -0.03f, -0.20f);
            for (int s = -1; s <= 1; s += 2)
            {
                var side = new Vector3(s * 0.175f, 0.13f, 0);
                b.Paint(Paper, 0.42f);
                Tri(b, bow, side, low0);
                Tri(b, low0, side, low1);
                Tri(b, low1, side, stern);
                b.Paint(Paper, 0.30f);
                Tri(b, bow, side * 0.62f + Vector3.up * 0.05f, stern);
                // 가운데 솟은 돛
                b.Paint(Paper, 0.55f);
                var belly = new Vector3(s * 0.062f, 0.10f, 0);
                Vector3 top = new Vector3(0, 0.42f, 0), f = new Vector3(0, 0.12f, 0.265f), k = new Vector3(0, 0.12f, -0.265f);
                Tri(b, top, belly, f);
                Tri(b, top, k, belly);
                b.Paint(Black);
                for (int i = 0; i < 3; i++)
                {
                    float z = (i - 1) * 0.075f, h = 0.30f - Mathf.Abs(i - 1) * 0.07f;
                    Vector3 a = new Vector3(s * 0.052f, 0.15f, z), c = new Vector3(s * 0.020f, h + 0.02f, z);
                    b.Quad(a + new Vector3(s * 0.006f, 0, -0.008f), a + new Vector3(s * 0.006f, 0, 0.008f), c + new Vector3(s * 0.006f, 0, 0.008f), c + new Vector3(s * 0.006f, 0, -0.008f));
                }
            }
            return b.Build("PaperBoat");
        }

        /// <summary>물에 띄운 네모난 등. 편지를 받아 하늘로 올라간다.</summary>
        public static Mesh Beacon()
        {
            var b = new MeshBuilder();
            b.Paint(PlankPale, 0.03f);
            b.Box(new Vector3(0, 0.03f, 0), new Vector3(0.62f, 0.05f, 0.62f), Quaternion.Euler(0, 45, 0));
            b.Paint(Palette.Hex(0xF0CF95), 1.15f);
            b.Box(new Vector3(0, 0.27f, 0), new Vector3(0.33f, 0.40f, 0.33f));
            b.Paint(Palette.Hex(0xFFE9BE), 2.0f);
            b.Box(new Vector3(0, 0.485f, 0), new Vector3(0.22f, 0.02f, 0.22f));
            b.Paint(Plank);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2) b.Box(new Vector3(x * 0.170f, 0.28f, z * 0.170f), new Vector3(0.030f, 0.47f, 0.030f));
            foreach (float y in new[] { 0.075f, 0.475f })
            for (int k = 0; k < 4; k++) b.Box(Quaternion.Euler(0, k * 90, 0) * new Vector3(0, 0, 0.170f) + Vector3.up * y, new Vector3(0.36f, 0.030f, 0.030f), Quaternion.Euler(0, k * 90, 0));
            return b.Build("Beacon");
        }

        // ─── 함께 늙은 개 ─────────────────────────────────────────────

        /// <summary>앉은 몸. 머리와 꼬리는 따로 둔다.</summary>
        public static Mesh DogSit()
        {
            var b = new MeshBuilder();
            b.Paint(Coat, 0.12f);
            b.Tube(new List<Vector3> { new Vector3(0, 0.10f, -0.22f), new Vector3(0, 0.17f, -0.17f), new Vector3(0, 0.27f, -0.07f), new Vector3(0, 0.37f, 0.02f), new Vector3(0, 0.45f, 0.07f), new Vector3(0, 0.53f, 0.10f) }, t => t < 0.02f ? 0.07f : Mathf.Lerp(0.145f, 0.078f, t), 11);
            b.Paint(CoatPale, 0.13f);
            b.Ball(new Vector3(0, 0.36f, 0.085f), new Vector3(0.082f, 0.125f, 0.070f), 8);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Paint(Coat, 0.12f);
                b.Ball(new Vector3(s * 0.100f, 0.125f, -0.115f), new Vector3(0.074f, 0.112f, 0.125f), 9);
                b.Cylinder(new Vector3(s * 0.058f, 0.02f, 0.135f), new Vector3(s * 0.066f, 0.34f, 0.075f), 0.030f, 0.046f, 8);
                b.Paint(CoatPale, 0.13f);
                b.Ball(new Vector3(s * 0.058f, 0.022f, 0.160f), new Vector3(0.038f, 0.024f, 0.056f), 7);
                b.Ball(new Vector3(s * 0.120f, 0.024f, 0.015f), new Vector3(0.038f, 0.026f, 0.076f), 7);
            }
            Collar(b, new Vector3(0, 0.49f, 0.088f), 0.088f);
            return b.Build("DogSit");
        }

        static void Collar(MeshBuilder b, Vector3 at, float r)
        {
            var keep = b.M;
            b.M = Matrix4x4.TRS(at, Quaternion.Euler(24, 0, 0), Vector3.one);
            b.Paint(Palette.Hex(0x8A3A2E), 0.08f);
            b.Lathe(Line(r * 0.96f, -0.014f, r * 1.06f, 0, r * 0.96f, 0.014f), 14);
            b.Paint(Palette.Hex(0xC9A24E), 0.30f);
            b.Ball(new Vector3(0, -0.026f, r * 1.02f), Vector3.one * 0.024f, 7);
            b.M = keep;
        }

        /// <summary>머리. 축은 목덜미다. 주둥이가 세어 희다.</summary>
        public static Mesh DogHead()
        {
            var b = new MeshBuilder();
            b.Paint(Coat, 0.12f);
            b.Ball(new Vector3(0, 0.065f, 0.030f), new Vector3(0.096f, 0.086f, 0.098f), 10);
            b.Paint(CoatPale, 0.15f);
            b.Ball(new Vector3(0, 0.036f, 0.115f), new Vector3(0.052f, 0.043f, 0.076f), 9);
            b.Ball(new Vector3(-0.050f, 0.034f, 0.060f), new Vector3(0.048f, 0.044f, 0.055f), 7);
            b.Ball(new Vector3(0.050f, 0.034f, 0.060f), new Vector3(0.048f, 0.044f, 0.055f), 7);
            b.Paint(Black);
            b.Ball(new Vector3(0, 0.056f, 0.188f), new Vector3(0.020f, 0.015f, 0.014f), 6);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Paint(Black);
                b.Ball(new Vector3(s * 0.041f, 0.090f, 0.108f), new Vector3(0.0125f, 0.0135f, 0.010f), 6);
                // 쫑긋한 귀
                b.Paint(Coat, 0.12f);
                b.Cylinder(new Vector3(s * 0.055f, 0.115f, 0.015f), new Vector3(s * 0.072f, 0.215f, 0.020f), 0.040f, 0.003f, 7, false);
                b.Paint(Palette.Hex(0xA9826A), 0.06f);
                b.Cylinder(new Vector3(s * 0.056f, 0.120f, 0.032f), new Vector3(s * 0.071f, 0.196f, 0.030f), 0.024f, 0.002f, 6, false);
            }
            return b.Build("DogHead");
        }

        /// <summary>말려 올라간 꼬리. 축은 엉덩이다.</summary>
        public static Mesh DogTail()
        {
            var b = new MeshBuilder();
            b.Paint(CoatPale, 0.14f);
            b.Tube(new List<Vector3> { new Vector3(0, -0.02f, 0.03f), new Vector3(0, 0.06f, -0.055f), new Vector3(0, 0.16f, -0.080f), new Vector3(0, 0.245f, -0.035f), new Vector3(0, 0.262f, 0.040f), new Vector3(0, 0.205f, 0.085f) }, t => Mathf.Lerp(0.034f, 0.058f, Mathf.Sin(Mathf.Clamp01(t * 1.05f) * 2.7f)), 8);
            return b.Build("DogTail");
        }

        /// <summary>헤엄칠 때 물 위로 보이는 등.</summary>
        public static Mesh DogSwim()
        {
            var b = new MeshBuilder();
            b.Paint(Coat, 0.12f);
            b.Tube(new List<Vector3> { new Vector3(0, -0.05f, -0.30f), new Vector3(0, 0.00f, -0.20f), new Vector3(0, 0.02f, -0.04f), new Vector3(0, 0.03f, 0.10f), new Vector3(0, 0.09f, 0.20f) }, t => t < 0.01f ? 0.012f : 0.055f + 0.060f * Mathf.Sin(Mathf.Clamp01(t * 0.9f + 0.05f) * Mathf.PI), 12);
            b.Ball(new Vector3(0, -0.015f, -0.235f), new Vector3(0.088f, 0.070f, 0.085f), 8);
            Collar(b, new Vector3(0, 0.085f, 0.185f), 0.086f);
            return b.Build("DogSwim");
        }

        /// <summary>몸을 말고 잠든 모습.</summary>
        public static Mesh DogSleep()
        {
            var b = new MeshBuilder();
            var curl = new List<Vector3>();
            for (int i = 0; i <= 14; i++)
            {
                float a = Mathf.Lerp(-0.5f, 4.6f, i / 14f);
                curl.Add(new Vector3(Mathf.Cos(a) * 0.185f, 0.085f + 0.02f * Mathf.Sin(i / 14f * Mathf.PI), Mathf.Sin(a) * 0.165f));
            }
            b.Paint(Coat, 0.12f);
            b.Tube(curl, t => 0.072f + 0.058f * Mathf.Sin(Mathf.Clamp01(t * 0.92f + 0.06f) * Mathf.PI), 10);
            b.Ball(new Vector3(-0.02f, 0.06f, 0), new Vector3(0.14f, 0.06f, 0.12f), 7);
            // 앞발 위에 괸 머리
            var keep = b.M;
            b.M = Matrix4x4.TRS(new Vector3(0.150f, 0.085f, -0.125f), Quaternion.Euler(12, 205, 0), Vector3.one);
            b.Paint(Coat, 0.12f);
            b.Ball(new Vector3(0, 0.055f, 0.03f), new Vector3(0.090f, 0.074f, 0.094f), 9);
            b.Paint(CoatPale, 0.15f);
            b.Ball(new Vector3(0, 0.026f, 0.112f), new Vector3(0.050f, 0.038f, 0.072f), 8);
            b.Paint(Black);
            b.Ball(new Vector3(0, 0.044f, 0.180f), new Vector3(0.019f, 0.014f, 0.013f), 6);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Paint(Black);
                b.Box(new Vector3(s * 0.042f, 0.070f, 0.108f), new Vector3(0.030f, 0.006f, 0.008f));
                b.Paint(Coat, 0.12f);
                b.Cylinder(new Vector3(s * 0.052f, 0.098f, 0.005f), new Vector3(s * 0.078f, 0.172f, -0.028f), 0.036f, 0.003f, 7, false);
            }
            b.M = keep;
            b.Paint(CoatPale, 0.14f);
            b.Tube(new List<Vector3> { new Vector3(-0.04f, 0.10f, -0.20f), new Vector3(0.02f, 0.13f, -0.245f), new Vector3(0.10f, 0.12f, -0.250f), new Vector3(0.17f, 0.09f, -0.225f) }, t => Mathf.Lerp(0.048f, 0.030f, t), 8);
            return b.Build("DogSleep");
        }

        public static Mesh Stick()
        {
            var b = new MeshBuilder();
            b.Paint(Twig, 0.10f);
            b.Tube(new List<Vector3> { new Vector3(-0.24f, 0, 0), new Vector3(-0.06f, 0.015f, 0.01f), new Vector3(0.10f, 0.005f, -0.01f), new Vector3(0.25f, 0.02f, 0) }, t => 0.026f - 0.006f * t, 7);
            b.Tube(new List<Vector3> { new Vector3(0.06f, 0.01f, 0), new Vector3(0.11f, 0.06f, 0.03f), new Vector3(0.13f, 0.10f, 0.035f) }, t => 0.014f - 0.006f * t, 5);
            return b.Build("Stick");
        }

        /// <summary>물에 잠긴 채 떠 있는 잃어버린 것. 무엇인지는 건져 보아야 안다. 보자기에 싼 꾸러미다.</summary>
        public static Mesh Bundle()
        {
            var b = new MeshBuilder();
            b.Paint(Palette.Hex(0xB9A9A0), 0.22f);
            b.Lathe(Line(0.02f, 0, 0.15f, 0.02f, 0.185f, 0.09f, 0.14f, 0.165f, 0.045f, 0.195f), 12, 0.06f);
            b.Paint(Palette.Hex(0xD6C8BC), 0.28f);
            for (int s = -1; s <= 1; s += 2)
                b.Tube(new List<Vector3> { new Vector3(0, 0.185f, 0), new Vector3(s * 0.06f, 0.255f, 0.01f), new Vector3(s * 0.125f, 0.235f, 0.02f), new Vector3(s * 0.14f, 0.19f, 0.02f) }, t => Mathf.Lerp(0.024f, 0.038f, Mathf.Sin(t * 2.6f)), 6);
            return b.Build("Bundle");
        }
    }
}
