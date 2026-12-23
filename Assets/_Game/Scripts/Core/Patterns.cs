using System;
using System.Collections.Generic;

namespace Maengnori.Core
{
    public enum PatternId
    {
        Scatter = 0, // 흩뿌림
        BigRing = 1, // 큰 고리
        Embrace = 2, // 에움
        Rings = 3,   // 겹고리
        Petals = 4,  // 꽃잎
        Spiral = 5,  // 소용돌이
        Knot = 6,    // 매듭
        Beads = 7,   // 구슬
        Free = 100   // 직접 그린 길
    }

    /// <summary>직접 그리지 않아도 쓸 수 있는 도안. 지금 호수와 침묵석에 맞춰 모양을 잡는다.</summary>
    public static class Patterns
    {
        public struct Context
        {
            public float Lake;
            public float Inner;
            public int Lotus;
            /// <summary>물결이 꺼지지 않는 가장 짧은 고리의 둘레(속도 × 회복 시간).</summary>
            public float MinLoop;
            public bool HasStone;
            public float StoneX, StoneY, StoneRadius;
        }

        public static List<Stroke> Build(PatternId id, Context c)
        {
            var list = new List<Stroke>();
            float inv = 1f / c.Lake;
            // 꼬리를 물지 않을 만큼 여유를 둔 고리 반지름
            float loop = Math.Max(1.25f, c.MinLoop * 1.18f / (2f * (float)Math.PI));
            float center = c.Inner + 0.75f;

            switch (id)
            {
                case PatternId.BigRing:
                    list.Add(Stroke.Circle(0, 0, 0.62f));
                    break;

                case PatternId.Embrace:
                    if (c.HasStone)
                    {
                        float r = Math.Max(loop, c.StoneRadius + 0.75f);
                        float dist = (float)Math.Sqrt(c.StoneX * c.StoneX + c.StoneY * c.StoneY);
                        // 호수 밖으로 나가지 않게 안쪽으로 당긴다
                        float over = dist + r + 0.3f - c.Lake;
                        float k = over > 0 && dist > 0.01f ? (dist - over) / dist : 1f;
                        double phase = Math.Atan2(-c.StoneY, -c.StoneX);
                        list.Add(Stroke.Circle(c.StoneX * k * inv, c.StoneY * k * inv, r * inv, phase: (float)phase));
                        float inside = dist * k - r - 0.8f;
                        float ring = Math.Max(center, Math.Min(inside, c.Lake * 0.6f));
                        if (c.Lotus * LotusLayout.NominalSpacing > r * 6.3f * 1.1f)
                            list.Add(Stroke.Circle(0, 0, ring * inv, phase: (float)(phase + Math.PI)));
                    }
                    else list.Add(Stroke.Circle(0, 0, 0.62f));
                    break;

                case PatternId.Rings:
                {
                    int rings = c.Lake > 14 ? 4 : c.Lake > 10 ? 3 : 2;
                    float from = center * inv + 0.06f, to = 0.86f;
                    for (int i = 0; i < rings; i++)
                    {
                        float r = rings == 1 ? to : from + (to - from) * i / (rings - 1);
                        list.Add(Stroke.Circle(0, 0, r, (i & 1) == 1));
                    }
                    break;
                }

                case PatternId.Petals:
                {
                    int petals = c.Lake > 14 ? 7 : c.Lake > 10 ? 6 : 5;
                    float r = Math.Min(loop * inv, 0.3f);
                    float dist = Math.Max(center * inv + r, 0.6f);
                    for (int i = 0; i < petals; i++)
                    {
                        double a = Math.PI * 2 * i / petals + Math.PI / 2;
                        list.Add(Stroke.Circle((float)Math.Cos(a) * dist, (float)Math.Sin(a) * dist, r, phase: (float)(a + Math.PI)));
                    }
                    break;
                }

                case PatternId.Spiral:
                {
                    var s = new Stroke();
                    float r0 = center * inv, r1 = 0.92f;
                    float turns = c.Lake > 14 ? 3.5f : c.Lake > 10 ? 2.75f : 2f;
                    int points = (int)(turns * 40);
                    for (int i = 0; i <= points; i++)
                    {
                        float t = i / (float)points;
                        double a = turns * Math.PI * 2 * t;
                        float r = r0 + (r1 - r0) * t;
                        s.Add((float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
                    }
                    list.Add(s);
                    break;
                }

                case PatternId.Knot:
                {
                    var s = new Stroke { closed = true };
                    float mid = (center * inv + 0.06f + 0.88f) * 0.5f, amp = 0.88f - mid;
                    const int Points = 180;
                    for (int i = 0; i < Points; i++)
                    {
                        double t = Math.PI * 2 * i / Points;
                        double a = t * 3, r = mid + amp * Math.Cos(t * 5);
                        s.Add((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r));
                    }
                    list.Add(s);
                    break;
                }

                case PatternId.Beads:
                {
                    // 가장 작은 고리를 벌집처럼 채운다. 연꽃 수가 허락하는 만큼만 만든다
                    float r = loop;
                    float pitch = r * 2f + LotusLayout.NominalSpacing;
                    int want = Math.Max(1, (int)(c.Lotus * LotusLayout.NominalSpacing / (r * 6.283f)));
                    var spots = new List<(float x, float y, float key)>();
                    int reach = (int)Math.Ceiling(c.Lake / pitch) + 1;
                    for (int gy = -reach; gy <= reach; gy++)
                    for (int gx = -reach; gx <= reach; gx++)
                    {
                        float x = (gx + (gy & 1) * 0.5f) * pitch, y = gy * pitch * 0.866f;
                        float dist = (float)Math.Sqrt(x * x + y * y);
                        if (dist + r > c.Lake || dist - r < c.Inner) continue;
                        float key = dist;
                        if (c.HasStone)
                        {
                            float dx = x - c.StoneX, dy = y - c.StoneY;
                            key = (float)Math.Sqrt(dx * dx + dy * dy);
                        }
                        spots.Add((x, y, key));
                    }
                    spots.Sort((a, b) => a.key.CompareTo(b.key));
                    for (int i = 0; i < spots.Count && i < want && i < LotusLayout.MaxStrokes; i++)
                        list.Add(Stroke.Circle(spots[i].x * inv, spots[i].y * inv, r * inv, points: 28));
                    if (list.Count == 0) list.Add(Stroke.Circle(0, 0, 0.62f));
                    break;
                }
            }
            return list;
        }
    }
}
