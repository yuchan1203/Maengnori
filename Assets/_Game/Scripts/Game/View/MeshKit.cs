using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Maengnori.Core;

namespace Maengnori
{
    /// <summary>정점을 모아 메시를 만드는 작은 도구. 정점색 a는 스스로 내는 빛이다.</summary>
    public sealed class MeshBuilder
    {
        public readonly List<Vector3> P = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<Vector2> U = new List<Vector2>();
        public readonly List<int> T = new List<int>();
        public Matrix4x4 M = Matrix4x4.identity;
        public Color Tint = UnityEngine.Color.white;

        public MeshBuilder Paint(Color c, float emit = 0)
        {
            Tint = c.linear;
            Tint.a = emit;
            return this;
        }

        public int Add(Vector3 p, Vector3 n, Vector2 uv)
        {
            P.Add(M.MultiplyPoint3x4(p));
            n = M.MultiplyVector(n).normalized;
            // 한 점으로 모인 면은 결이 0이 된다. 그대로 두면 셰이더에서 NaN이 되어 빛이 번진다
            N.Add(n == Vector3.zero ? Vector3.up : n);
            C.Add(Tint);
            U.Add(uv);
            return P.Count - 1;
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 n = Vector3.Cross(b - a, d - a).normalized;
            int i = Add(a, n, new Vector2(0, 0));
            Add(b, n, new Vector2(1, 0));
            Add(c, n, new Vector2(1, 1));
            Add(d, n, new Vector2(0, 1));
            T.Add(i); T.Add(i + 1); T.Add(i + 2);
            T.Add(i); T.Add(i + 2); T.Add(i + 3);
        }

        public void Box(Vector3 center, Vector3 size, Quaternion? rot = null)
        {
            var keep = M;
            M = M * Matrix4x4.TRS(center, rot ?? Quaternion.identity, size * 0.5f);
            Quad(new Vector3(-1, -1, -1), new Vector3(-1, 1, -1), new Vector3(1, 1, -1), new Vector3(1, -1, -1));
            Quad(new Vector3(1, -1, 1), new Vector3(1, 1, 1), new Vector3(-1, 1, 1), new Vector3(-1, -1, 1));
            Quad(new Vector3(-1, -1, 1), new Vector3(-1, 1, 1), new Vector3(-1, 1, -1), new Vector3(-1, -1, -1));
            Quad(new Vector3(1, -1, -1), new Vector3(1, 1, -1), new Vector3(1, 1, 1), new Vector3(1, -1, 1));
            Quad(new Vector3(-1, 1, -1), new Vector3(-1, 1, 1), new Vector3(1, 1, 1), new Vector3(1, 1, -1));
            Quad(new Vector3(-1, -1, 1), new Vector3(-1, -1, -1), new Vector3(1, -1, -1), new Vector3(1, -1, 1));
            M = keep;
        }

        /// <summary>격자 곡면. f(u,v)는 0~1 두 값으로 자리를 준다.</summary>
        public void Surface(int nu, int nv, System.Func<float, float, Vector3> f, bool flip = false)
        {
            const float E = 0.004f;
            int start = P.Count;
            for (int v = 0; v <= nv; v++)
            for (int u = 0; u <= nu; u++)
            {
                float fu = u / (float)nu, fv = v / (float)nv;
                Vector3 p = f(fu, fv);
                Vector3 du = f(Mathf.Min(1, fu + E), fv) - f(Mathf.Max(0, fu - E), fv);
                Vector3 dv = f(fu, Mathf.Min(1, fv + E)) - f(fu, Mathf.Max(0, fv - E));
                // 작은 곡면의 외적은 Unity가 0으로 보는 크기라서 먼저 길이를 맞춘다
                Vector3 n = Vector3.Cross(dv.normalized, du.normalized);
                if (n.sqrMagnitude < 1e-8f) n = Vector3.up;
                Add(p, flip ? -n.normalized : n.normalized, new Vector2(fu, fv));
            }
            for (int v = 0; v < nv; v++)
            for (int u = 0; u < nu; u++)
            {
                int i = start + v * (nu + 1) + u;
                if (flip) { T.Add(i); T.Add(i + 1); T.Add(i + nu + 2); T.Add(i); T.Add(i + nu + 2); T.Add(i + nu + 1); }
                else { T.Add(i); T.Add(i + nu + 2); T.Add(i + 1); T.Add(i); T.Add(i + nu + 1); T.Add(i + nu + 2); }
            }
        }

        /// <summary>단면(반지름, 높이)을 돌려 깎은 모양.</summary>
        public void Lathe(IReadOnlyList<Vector2> profile, int sides, float wobble = 0)
        {
            int m = profile.Count;
            int start = P.Count;
            for (int k = 0; k < m; k++)
            {
                Vector2 a = profile[Mathf.Max(0, k - 1)], b = profile[Mathf.Min(m - 1, k + 1)];
                Vector2 d = (b - a).normalized;
                for (int s = 0; s <= sides; s++)
                {
                    float t = s / (float)sides, ang = t * Mathf.PI * 2;
                    float r = profile[k].x * (1 + wobble * Mathf.Sin(ang * 5 + k));
                    var radial = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                    Add(radial * r + Vector3.up * profile[k].y, radial * d.y - Vector3.up * d.x, new Vector2(t, k / (float)(m - 1)));
                }
            }
            for (int k = 0; k < m - 1; k++)
            for (int s = 0; s < sides; s++)
            {
                int i = start + k * (sides + 1) + s;
                T.Add(i); T.Add(i + sides + 1); T.Add(i + sides + 2);
                T.Add(i); T.Add(i + sides + 2); T.Add(i + 1);
            }
        }

        public void Cylinder(Vector3 from, Vector3 to, float r0, float r1, int sides = 10, bool caps = true)
        {
            var keep = M;
            Vector3 d = to - from;
            M = M * Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, d.normalized), Vector3.one);
            float h = d.magnitude;
            var profile = caps
                ? new[] { new Vector2(0, 0), new Vector2(r0, 0), new Vector2(r0, 0.0001f), new Vector2(r1, h - 0.0001f), new Vector2(r1, h), new Vector2(0, h) }
                : new[] { new Vector2(r0, 0), new Vector2(r1, h) };
            Lathe(profile, sides);
            M = keep;
        }

        public void Tube(IReadOnlyList<Vector3> path, System.Func<float, float> radius, int sides = 7)
        {
            int m = path.Count, start = P.Count;
            Vector3 side = Vector3.zero;
            for (int k = 0; k < m; k++)
            {
                Vector3 d = (path[Mathf.Min(m - 1, k + 1)] - path[Mathf.Max(0, k - 1)]).normalized;
                if (k == 0) side = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                else side = Vector3.ProjectOnPlane(side, d).normalized;
                Vector3 up = Vector3.Cross(d, side);
                float r = radius(k / (float)(m - 1));
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2;
                    Vector3 n = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    Add(path[k] + n * r, n, new Vector2(s / (float)sides, k / (float)(m - 1)));
                }
            }
            for (int k = 0; k < m - 1; k++)
            for (int s = 0; s < sides; s++)
            {
                int i = start + k * (sides + 1) + s;
                T.Add(i); T.Add(i + sides + 1); T.Add(i + sides + 2);
                T.Add(i); T.Add(i + sides + 2); T.Add(i + 1);
            }
        }

        public void Ball(Vector3 c, Vector3 r, int seg = 10)
        {
            var keep = M;
            M = M * Matrix4x4.TRS(c, Quaternion.identity, r);
            var prof = new Vector2[seg + 1];
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.PI * i / seg - Mathf.PI / 2;
                prof[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            }
            Lathe(prof, seg + 4);
            M = keep;
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name, indexFormat = P.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(P);
            m.SetNormals(N);
            m.SetColors(C);
            m.SetUVs(0, U);
            m.SetTriangles(T, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>연꽃과 물결, 하늘과 산처럼 늘 쓰는 메시.</summary>
    public static class MeshKit
    {
        static readonly Bounds Huge = new Bounds(Vector3.zero, Vector3.one * 2000);

        /// <summary>꽃잎의 굽은 모양은 셰이더가 만든다. 메시는 꽃잎마다 방위와 층, 길이만 담는다.</summary>
        public static Mesh Lotus(int[] layers, int segU, int segV)
        {
            var p = new List<Vector3>();
            var petal = new List<Vector4>();
            var extra = new List<Vector4>();
            var t = new List<int>();
            var rng = new Rng(77);
            for (int l = 0; l < layers.Length; l++)
            {
                float lt = layers.Length == 1 ? 0 : l / (float)(layers.Length - 1);
                float len = Mathf.Lerp(0.50f, 0.34f, lt), wid = Mathf.Lerp(0.155f, 0.105f, lt);
                for (int k = 0; k < layers[l]; k++)
                {
                    float az = (k + (l & 1) * 0.5f) / layers[l] * Mathf.PI * 2 + rng.Range(-0.06f, 0.06f);
                    var a = new Vector4(az, lt, len * rng.Range(0.94f, 1.06f), wid);
                    var e = new Vector4(rng.NextFloat(), rng.NextFloat(), 0, 0);
                    int start = p.Count;
                    for (int v = 0; v <= segV; v++)
                    for (int u = 0; u <= segU; u++)
                    {
                        p.Add(new Vector3(u / (float)segU * 2 - 1, v / (float)segV, 0));
                        petal.Add(a);
                        extra.Add(e);
                    }
                    for (int v = 0; v < segV; v++)
                    for (int u = 0; u < segU; u++)
                    {
                        int i = start + v * (segU + 1) + u;
                        t.Add(i); t.Add(i + segU + 1); t.Add(i + 1);
                        t.Add(i + 1); t.Add(i + segU + 1); t.Add(i + segU + 2);
                    }
                }
            }
            // 꽃술: 납작한 연밥
            const int Sides = 9;
            var prof = new[] { new Vector2(0.035f, 0.01f), new Vector2(0.075f, 0.085f), new Vector2(0.060f, 0.115f), new Vector2(0, 0.120f) };
            int s0 = p.Count;
            for (int k = 0; k < prof.Length; k++)
            for (int s = 0; s <= Sides; s++)
            {
                float a = s / (float)Sides * Mathf.PI * 2;
                p.Add(new Vector3(Mathf.Cos(a) * prof[k].x, prof[k].y, Mathf.Sin(a) * prof[k].x));
                petal.Add(new Vector4(0, 1, 0, 0));
                extra.Add(new Vector4(0, 0, 1, 0));
            }
            for (int k = 0; k < prof.Length - 1; k++)
            for (int s = 0; s < Sides; s++)
            {
                int i = s0 + k * (Sides + 1) + s;
                t.Add(i); t.Add(i + Sides + 1); t.Add(i + 1);
                t.Add(i + 1); t.Add(i + Sides + 1); t.Add(i + Sides + 2);
            }
            var m = new Mesh { name = "Lotus" };
            m.SetVertices(p);
            m.SetUVs(0, petal);
            m.SetUVs(1, extra);
            m.SetTriangles(t, 0);
            m.bounds = Huge;
            return m;
        }

        public static Mesh Pad(int sides = 26)
        {
            var p = new List<Vector3> { Vector3.zero };
            var t = new List<int>();
            float[] rs = { 0.35f, 0.72f, 1f };
            float[] ys = { 0.05f, 0.12f, 0.9f };
            for (int k = 0; k < rs.Length; k++)
            for (int s = 0; s <= sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2;
                float wave = k == 2 ? 1 + 0.03f * Mathf.Sin(a * 7) : 1;
                p.Add(new Vector3(Mathf.Cos(a) * rs[k] * wave, ys[k], Mathf.Sin(a) * rs[k] * wave));
            }
            for (int s = 0; s < sides; s++)
            {
                t.Add(0); t.Add(2 + s); t.Add(1 + s);
                for (int k = 0; k < 2; k++)
                {
                    int i = 1 + k * (sides + 1) + s, j = i + sides + 1;
                    t.Add(i); t.Add(i + 1); t.Add(j);
                    t.Add(i + 1); t.Add(j + 1); t.Add(j);
                }
            }
            var m = new Mesh { name = "Pad" };
            m.SetVertices(p);
            m.SetTriangles(t, 0);
            m.bounds = Huge;
            return m;
        }

        /// <summary>고리 띠. x는 둘레(0~1), y는 안(-1)과 바깥(1).</summary>
        public static Mesh Ring(int sides = 72)
        {
            var p = new List<Vector3>();
            var t = new List<int>();
            for (int s = 0; s <= sides; s++)
            {
                p.Add(new Vector3(s / (float)sides, -1, 0));
                p.Add(new Vector3(s / (float)sides, 1, 0));
                if (s == sides) break;
                int i = s * 2;
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
                t.Add(i + 2); t.Add(i + 1); t.Add(i + 3);
            }
            var m = new Mesh { name = "Ring" };
            m.SetVertices(p);
            m.SetTriangles(t, 0);
            m.bounds = Huge;
            return m;
        }

        /// <summary>가로로 잘게 나눈 띠. 빛줄이 휘어 보이려면 마디가 있어야 한다.</summary>
        public static Mesh Strip(int parts)
        {
            var p = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i <= parts; i++)
            {
                float x = i / (float)parts * 2 - 1;
                p.Add(new Vector3(x, -1, 0));
                p.Add(new Vector3(x, 1, 0));
                if (i == parts) break;
                int k = i * 2;
                t.Add(k); t.Add(k + 1); t.Add(k + 2);
                t.Add(k + 2); t.Add(k + 1); t.Add(k + 3);
            }
            var m = new Mesh { name = "Strip" };
            m.SetVertices(p);
            m.SetTriangles(t, 0);
            m.bounds = Huge;
            return m;
        }

        public static Mesh Quad()
        {
            var m = new Mesh { name = "Quad" };
            m.SetVertices(new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) });
            m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            m.bounds = Huge;
            return m;
        }

        public static Mesh WaterPlane(float half)
        {
            var m = new Mesh { name = "Water" };
            m.SetVertices(new[] { new Vector3(-half, 0, -half), new Vector3(half, 0, -half), new Vector3(half, 0, half), new Vector3(-half, 0, half) });
            m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            m.RecalculateBounds();
            return m;
        }

        public static Mesh Dome()
        {
            var b = new MeshBuilder();
            b.Ball(Vector3.zero, Vector3.one, 24);
            var m = b.Build("Dome");
            m.bounds = Huge;
            return m;
        }

        /// <summary>둘레를 도는 산줄기 한 겹. uv = (둘레 거리, 0 바닥~1 능선, 능선 높이).</summary>
        public static Mesh Mountains(float radius, float low, float high, int seed, float sharp)
        {
            const int Columns = 900;
            var p = new List<Vector3>();
            var uv = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i <= Columns; i++)
            {
                float a = i / (float)Columns * Mathf.PI * 2;
                float h = Ridge(a, seed, sharp);
                h = Mathf.Lerp(low, high, h);
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * radius;
                float s = a * radius;
                p.Add(dir + Vector3.down * 1.5f);
                uv.Add(new Vector3(s, 0, h + 1.5f));
                p.Add(dir + Vector3.up * h);
                uv.Add(new Vector3(s, 1, h + 1.5f));
                if (i == Columns) break;
                int k = i * 2;
                t.Add(k); t.Add(k + 1); t.Add(k + 2);
                t.Add(k + 2); t.Add(k + 1); t.Add(k + 3);
            }
            var m = new Mesh { name = "Mountains" };
            m.SetVertices(p);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.bounds = Huge;
            return m;
        }

        // 둘레를 따라 이어지는 봉우리. 화강암 산처럼 뾰족한 봉과 완만한 어깨를 섞는다
        static float Ridge(float a, int seed, float sharp)
        {
            float v = 0, amp = 0.55f;
            int freq = 5;
            for (int o = 0; o < 6; o++)
            {
                float n = Noise(a / (Mathf.PI * 2) * freq, freq, seed + o * 17);
                float r = 1 - Mathf.Abs(n * 2 - 1);
                r = Mathf.Lerp(n, Mathf.Pow(r, 1.6f), sharp);
                v += r * amp;
                amp *= 0.46f;
                freq *= 2;
            }
            return Mathf.Clamp01(v);
        }

        static float Noise(float x, int period, int seed)
        {
            int i = Mathf.FloorToInt(x);
            float f = x - i;
            f = f * f * (3 - 2 * f);
            return Mathf.Lerp(H(i % period, seed), H((i + 1) % period, seed), f);
        }

        static float H(int i, int seed)
        {
            var r = new Rng((ulong)(i * 7919 + seed * 104729 + 13));
            return r.NextFloat();
        }

        /// <summary>평면 여럿으로 잘라 낸 검은 돌.</summary>
        public static Mesh Rock(int seed, Vector3 scale, int cuts, float depth, bool faceted = true, int detail = 3, float rugged = 0)
        {
            var rng = new Rng((ulong)seed);
            var verts = new List<Vector3>();
            var tris = new List<int>();
            Icosphere(detail, verts, tris);
            var planes = new List<Vector4>();
            for (int i = 0; i < cuts; i++)
            {
                float z = rng.Range(-0.55f, 0.82f), a = rng.NextFloat() * Mathf.PI * 2, r = Mathf.Sqrt(1 - z * z);
                planes.Add(new Vector4(Mathf.Cos(a) * r, z, Mathf.Sin(a) * r, rng.Range(1 - depth, 1 - depth * 0.35f)));
            }
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 v = verts[i];
                foreach (var pl in planes)
                {
                    var n = new Vector3(pl.x, pl.y, pl.z);
                    float over = Vector3.Dot(v, n) - pl.w;
                    if (over > 0) v -= n * over;
                }
                v += verts[i] * (rng.NextFloat() - 0.5f) * 0.018f;
                v = Vector3.Scale(v, scale);
                if (rugged > 0)
                {
                    // 늘린 뒤에 굴곡을 주어야 결이 나무껍질처럼 길어지지 않는다
                    var q = v * 1.15f + Vector3.one * (seed * 3.7f);
                    float n = Mathf.PerlinNoise(q.x + q.y * 0.7f, q.z - q.y * 0.7f) * 0.6f + Mathf.PerlinNoise(q.y * 2.0f + 9, (q.x - q.z) * 2.0f) * 0.4f;
                    float shelf = Mathf.Abs(Mathf.Repeat(v.y * 1.35f + n * 0.9f, 1) - 0.5f) * 2;
                    float push = (1 - Mathf.Abs(n * 2 - 1) - 0.5f) * rugged + (shelf - 0.5f) * rugged * 0.28f;
                    v += new Vector3(v.x, v.y * 0.25f, v.z).normalized * push * 0.42f;
                    // 꼭대기는 부러진 듯 여러 봉우리로 솟는다
                    if (v.y > 0)
                    {
                        float crag = Mathf.PerlinNoise(v.x * 2.3f + seed, v.z * 2.3f - seed);
                        v.y *= 0.72f + Mathf.Pow(1 - Mathf.Abs(crag * 2 - 1), 2) * 0.62f;
                    }
                }
                verts[i] = v;
            }
            var m = new Mesh { name = "Rock" };
            if (faceted)
            {
                var fv = new List<Vector3>();
                var ft = new List<int>();
                foreach (int i in tris)
                {
                    ft.Add(fv.Count);
                    fv.Add(verts[i]);
                }
                m.indexFormat = fv.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                m.SetVertices(fv);
                m.SetTriangles(ft, 0);
            }
            else
            {
                m.SetVertices(verts);
                m.SetTriangles(tris, 0);
            }
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static void Icosphere(int depth, List<Vector3> v, List<int> t)
        {
            float g = (1 + Mathf.Sqrt(5)) / 2;
            var baseV = new[]
            {
                new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0),
                new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g),
                new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1)
            };
            foreach (var b in baseV) v.Add(b.normalized);
            int[] f =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            t.AddRange(f);
            for (int d = 0; d < depth; d++)
            {
                var mid = new Dictionary<long, int>();
                var next = new List<int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mid.TryGetValue(key, out int i)) return i;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized);
                    return mid[key] = v.Count - 1;
                }
                for (int i = 0; i < t.Count; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                t.Clear();
                t.AddRange(next);
            }
        }

        /// <summary>붓길의 띠. uv = (따라간 거리, -1~1), uv2 = (전체 길이, 닫힘).</summary>
        public static void Path(Mesh mesh, Stroke stroke, float scale, float halfWidth)
        {
            var p = new List<Vector3>();
            var uv = new List<Vector2>();
            var uv2 = new List<Vector2>();
            var t = new List<int>();
            int n = stroke.Count;
            float total = stroke.Length(scale), s = 0;
            int count = n + (stroke.closed && n > 2 ? 1 : 0);
            for (int i = 0; i < count; i++)
            {
                Vector3 At(int k)
                {
                    if (stroke.closed) k = (k % n + n) % n;
                    else k = Mathf.Clamp(k, 0, n - 1);
                    return new Vector3(stroke.x[k] * scale, 0, stroke.y[k] * scale);
                }
                Vector3 c = At(i), d = At(i + 1) - At(i - 1);
                if (d.sqrMagnitude < 1e-8f) d = Vector3.right;
                Vector3 side = new Vector3(-d.z, 0, d.x).normalized * halfWidth;
                if (i > 0) s += Vector3.Distance(c, At(i - 1));
                p.Add(c - side);
                p.Add(c + side);
                uv.Add(new Vector2(s, -1));
                uv.Add(new Vector2(s, 1));
                var e = new Vector2(total, stroke.closed ? 1 : 0);
                uv2.Add(e);
                uv2.Add(e);
                if (i == count - 1) break;
                int k0 = i * 2;
                t.Add(k0); t.Add(k0 + 1); t.Add(k0 + 2);
                t.Add(k0 + 2); t.Add(k0 + 1); t.Add(k0 + 3);
            }
            mesh.Clear();
            mesh.SetVertices(p);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, uv2);
            mesh.SetTriangles(t, 0);
            mesh.bounds = Huge;
        }
    }
}

namespace Maengnori
{
    /// <summary>호수 건너편의 작은 섬과 소나무. 먹으로 찍은 실루엣이라 두께가 없다.</summary>
    public static class IsletKit
    {
        sealed class Sheet
        {
            public readonly List<Vector3> P = new List<Vector3>();
            public readonly List<Vector3> U = new List<Vector3>();
            public readonly List<int> T = new List<int>();

            public int Add(Vector3 p, Vector3 u)
            {
                P.Add(p);
                U.Add(u);
                return P.Count - 1;
            }
        }

        public static Mesh Build(int seed, float near, float far, float spread, int count)
        {
            var rng = new Rng((ulong)seed);
            var s = new Sheet();
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count * 2 - 1;
                float a = (t * spread + rng.Range(-5f, 5f)) * Mathf.Deg2Rad;
                // 가장자리로 갈수록 가깝고 크다. 가운데는 비워 물길을 연다
                float edge = Mathf.Abs(t);
                float r = Mathf.Lerp(far, near, edge) * rng.Range(0.94f, 1.08f);
                float w = Mathf.Lerp(1.8f, 4.6f, edge) * rng.Range(0.7f, 1.35f);
                float h = Mathf.Lerp(0.45f, 1.7f, edge) * rng.Range(0.7f, 1.4f);
                Islet(s, ref rng, new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r), a, w, h, i);
            }
            var m = new Mesh { name = "Islets", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(s.P);
            m.SetUVs(0, s.U);
            m.SetTriangles(s.T, 0);
            m.RecalculateBounds();
            return m;
        }

        static void Islet(Sheet s, ref Rng rng, Vector3 at, float azimuth, float w, float h, int seed)
        {
            var right = new Vector3(Mathf.Cos(azimuth), 0, -Mathf.Sin(azimuth));
            const int N = 44;
            float p1 = rng.Range(0f, 10f), p2 = rng.Range(0f, 10f), lean = rng.Range(-0.35f, 0.35f);
            float Height(float x)
            {
                float u = Mathf.Clamp(x - lean * (1 - x * x), -1, 1);
                float dome = Mathf.Pow(Mathf.Max(0, 1 - u * u), 0.7f);
                // 바위가 층지듯 모난 윤곽
                float step = Mathf.Abs(Mathf.Repeat(x * 3.1f + p1, 1f) - 0.5f) * 0.34f + Mathf.Abs(Mathf.Repeat(x * 7.7f + p2, 1f) - 0.5f) * 0.20f;
                return h * dome * (0.70f + step) + 0.03f;
            }
            for (int i = 0; i <= N; i++)
            {
                float x = i / (float)N * 2 - 1, y = Height(x);
                var c = at + right * (x * w);
                s.Add(c + Vector3.down * 0.4f, new Vector3(x * w + seed * 13, 0, y + 0.4f));
                s.Add(c + Vector3.up * y, new Vector3(x * w + seed * 13, 1.0f - 0.16f / (y + 0.4f), y + 0.4f));
                if (i == N) break;
                int k = s.P.Count - 2;
                s.T.Add(k); s.T.Add(k + 1); s.T.Add(k + 2);
                s.T.Add(k + 2); s.T.Add(k + 1); s.T.Add(k + 3);
            }
            int pines = 1 + rng.Range(Mathf.CeilToInt(w * 0.9f));
            for (int i = 0; i < pines; i++)
            {
                float x = rng.Range(-0.72f, 0.72f);
                Pine(s, ref rng, at + right * (x * w) + Vector3.up * (Height(x) - 0.06f), right, rng.Range(0.75f, 1.9f) * Mathf.Lerp(0.8f, 1.25f, h / 1.7f));
            }
        }

        // 노송: 굽은 줄기 끝에 납작한 솔잎 구름이 층층이 얹힌다
        static void Pine(Sheet s, ref Rng rng, Vector3 root, Vector3 right, float h)
        {
            float bend = rng.Range(-0.45f, 0.45f), sway = rng.Range(-0.2f, 0.2f);
            Vector3 Trunk(float t) => root + right * (h * (bend * t * t + sway * Mathf.Sin(t * 3.1f))) + Vector3.up * (h * t);
            var ink = new Vector3(root.x + root.z, -0.6f, 1);
            const int N = 8;
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N, w = Mathf.Lerp(0.055f, 0.018f, t) * h;
                s.Add(Trunk(t) - right * w, ink);
                s.Add(Trunk(t) + right * w, ink);
                if (i == N) break;
                int k = s.P.Count - 2;
                s.T.Add(k); s.T.Add(k + 1); s.T.Add(k + 2);
                s.T.Add(k + 2); s.T.Add(k + 1); s.T.Add(k + 3);
            }
            int layers = 3 + rng.Range(3);
            for (int i = 0; i < layers; i++)
            {
                float t = Mathf.Lerp(0.48f, 1.02f, i / (float)(layers - 1));
                float side = (i & 1) == 0 ? 1 : -1;
                float w = h * Mathf.Lerp(0.42f, 0.20f, i / (float)(layers - 1)) * rng.Range(0.8f, 1.25f);
                var c = Trunk(Mathf.Min(1, t)) + right * (side * w * rng.Range(0.1f, 0.65f));
                Cloud(s, ref rng, c, right, w, h * rng.Range(0.075f, 0.115f), ink);
            }
        }

        static void Cloud(Sheet s, ref Rng rng, Vector3 c, Vector3 right, float w, float h, Vector3 ink)
        {
            const int N = 22;
            int center = s.Add(c, ink);
            float phase = rng.Range(0f, 6f);
            for (int i = 0; i <= N; i++)
            {
                float a = i / (float)N * Mathf.PI * 2;
                float bump = 1 + 0.16f * Mathf.Abs(Mathf.Sin(a * 4.5f + phase)) + 0.06f * Mathf.Sin(a * 13 + phase);
                float y = Mathf.Sin(a);
                s.Add(c + right * (Mathf.Cos(a) * w * bump) + Vector3.up * (y > 0 ? y * h * 1.35f * bump : y * h * 0.45f), ink);
                if (i == N) break;
                s.T.Add(center); s.T.Add(center + i + 1); s.T.Add(center + i + 2);
            }
        }
    }
}
