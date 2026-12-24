using System;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>
    /// 돌에 새긴 천상열차분야지도를 뜬 것. 별자리의 별 수와 모양, 놓인 자리는 실제와 같다. 둘레에는 28수의 이름이 칸마다 돌아가며 적혀 있다.
    /// 켜지 않은 별은 테두리만 새겨져 있고, 켜면 그 방위의 음빛으로 차며 둘레의 칸이 희게 뒤집힌다. 지금 켤 수 있는 별자리에는 인주로 동그라미를 두른다.
    /// </summary>
    public sealed class StarMap : VisualElement
    {
        const int Count = 35, Plough = 7;
        const float Inner = 0.29f, Equator = 0.675f, Band = 0.888f, Notch = 0.980f, Size = 0.068f, Bright = 0.35f;

        // 새긴 깊이에 따라 달리 남는 자국
        static readonly Color Deep = Palette.Mark, Mid = Palette.Hex(0x9A9892), Low = Palette.Hex(0x5C5B58), Shut = Palette.Hex(0x6A6965);
        // 선은 두 가지다. 깊이는 색으로만 가른다
        const float Thick = 3.2f, Thin = 1.4f;

        readonly GameHost _host;
        readonly VisualElement _carved, _stars;
        readonly Label[] _names = new Label[Count], _quarters = new Label[5], _whens = new Label[5];
        readonly float[] _flash = new float[Count];
        int _hover = -1, _chosen = -1, _seen;
        Vector2 _c;
        float _r;

        public Action<int> Hovered, Clicked;

        Game G => _host.Game;

        public StarMap(GameHost host)
        {
            _host = host;
            AddToClassList("sky__map");
            Add(_carved = Ui.Box("fill").Rubbed(Rub.Line, 81));
            _carved.generateVisualContent += Carve;
            Add(_stars = Ui.Box("fill").Rubbed(Rub.Small, 82));
            _stars.generateVisualContent += Draw;
            // 동쪽과 서쪽의 칸은 위아래로 길다
            for (int i = 0; i < Count; i++) _stars.Add(_names[i] = Ui.Text(Boons.Called(Content.Stars[i], Content.Stars[i].Quarter == Quarter.Tiger), "sky__name"));
            for (int q = 1; q < 5; q++)
            {
                _stars.Add(_quarters[q] = Ui.Text(Content.QuarterNames[q], "sky__quarter"));
                _stars.Add(_whens[q] = Ui.Text(Words.Comes(Content.QuarterAct[q]), "sky__when"));
            }
            RegisterCallback<GeometryChangedEvent>(_ => Place());
            RegisterCallback<PointerMoveEvent>(e => Point(Pick(e.localPosition)));
            RegisterCallback<PointerLeaveEvent>(e => Point(-1));
            RegisterCallback<PointerDownEvent>(e =>
            {
                int i = Pick(e.localPosition);
                Point(i);
                if (i >= 0 && e.button == 0) Clicked?.Invoke(i);
                e.StopPropagation();
            });
        }

        void Point(int i)
        {
            if (i == _hover) return;
            _hover = i;
            if (i >= 0) UiSound.Hover();
            Hovered?.Invoke(i);
        }

        /// <summary>풀이에 적고 있는 별. 하늘에서도 도드라지게 한다.</summary>
        public void Choose(int i) => _chosen = i;

        /// <summary>막 켠 별은 칸째 잠깐 뒤집힌다.</summary>
        public void Flash(int i) => _flash[i] = Bright;

        public Vector2 Center(int i)
        {
            var (x, y) = Content.StarCenter((StarId)i);
            return _c + new Vector2(x, -y) * _r;
        }

        /// <summary>별자리를 두르는 동그라미의 크기. 가장 먼 별에도 닿지 않게 넉넉히 두른다.</summary>
        static float Around(int i)
        {
            if (i < Plough) return 0.042f;
            var d = Content.Stars[i];
            float far = 0;
            for (int k = 0; k < d.Px.Length; k++) far = Mathf.Max(far, new Vector2(d.Px[k], d.Py[k]).magnitude);
            return Mathf.Max(0.088f, far * Size * Narrow(i) * 1.12f + 0.022f);
        }

        /// <summary>좁은 칸의 별자리는 조금 작게 새긴다.</summary>
        static float Narrow(int i)
        {
            var (from, to) = Content.Mansion(i - Plough);
            return Mathf.Min(1, 0.45f + (to - from) / 21f);
        }

        /// <summary>북두칠성의 이름은 이웃한 별에 닿지 않게 위와 아래로 갈라 놓는다. 맨 끝의 요광은 청룡의 이름을 비켜 안쪽으로 당긴다.</summary>
        static Vector2 Beside(int i) => new Vector2(i == (int)StarId.Yogwang ? 0.034f : 0, i == (int)StarId.Cheonchu || i == (int)StarId.Cheongwon || i == (int)StarId.Gaeyang ? -0.072f : 0.072f);

        /// <summary>사방의 이름이 놓이는 자리.</summary>
        Vector2 Side(int q)
        {
            float a = (q == 1 ? 0 : q == 2 ? 270 : q == 3 ? 180 : 90) * Mathf.Deg2Rad;
            return _c + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * (_r * 0.392f);
        }

        /// <summary>28수는 제 칸 어디를 짚어도 되고, 북두칠성은 가까운 별을 고른다.</summary>
        int Pick(Vector2 at)
        {
            var d = at - _c;
            float r = d.magnitude / Mathf.Max(1, _r);
            if (r > 1) return -1;
            if (r > Inner)
            {
                float a = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg;
                for (int k = 0; k < Count - Plough; k++)
                {
                    var (from, to) = Content.Mansion(k);
                    if (Mathf.Repeat(a - from, 360) < to - from) return r > 0.47f ? k + Plough : -1;
                }
                return -1;
            }
            int best = -1;
            float near = _r * 0.085f;
            for (int i = 0; i < Plough; i++)
            {
                float k = Vector2.Distance(Center(i), at);
                if (k < near) { near = k; best = i; }
            }
            return best;
        }

        /// <summary>자리가 정해지면 이름을 놓는다. 글자를 키워 하늘이 작아지면 이름도 함께 줄인다.</summary>
        void Place()
        {
            _r = Mathf.Min(contentRect.width, contentRect.height) * 0.492f;
            _c = contentRect.size * 0.5f;
            if (!(_r > 20)) return;
            float fit = Mathf.Clamp(_r / 478, 0.70f, 1.2f);
            void At(Label l, Vector2 p, float size)
            {
                l.style.left = p.x;
                l.style.top = p.y;
                l.style.fontSize = size * fit;
            }
            for (int i = 0; i < Count; i++)
            {
                if (i < Plough) { At(_names[i], Center(i) + Beside(i) * _r, Mathf.Max(16, 15 / fit)); continue; }
                var (from, to) = Content.Mansion(i - Plough);
                At(_names[i], _c + Way((from + to) * 0.5f) * _r * (Band + Notch) * 0.5f, 27);
            }
            for (int q = 1; q < 5; q++)
            {
                At(_quarters[q], Side(q), 60);
                At(_whens[q], Side(q) + new Vector2(0, _r * 0.066f), Mathf.Max(17, 15 / fit));
            }
            _carved.MarkDirtyRepaint();
            _stars.MarkDirtyRepaint();
        }

        bool Can(int i) => G.StarUnlocked(i) && !G.StarMaxed(i) && G.StarCost(i) <= G.Perm.afterglow;

        public void Tick(float dt)
        {
            bool moving = false;
            int seen = _chosen + 40;
            for (int i = 0; i < Count; i++)
            {
                if (_flash[i] > 0) { _flash[i] = Mathf.Max(0, _flash[i] - dt); moving = true; }
                seen = seen * 31 + G.Perm.stars[i] * 4 + (G.StarUnlocked(i) ? 2 : 0) + (Can(i) ? 1 : 0);
            }
            if (seen == _seen && !moving) return;
            if (seen != _seen) Name();
            _seen = seen;
            _stars.MarkDirtyRepaint();
        }

        void Name()
        {
            for (int i = 0; i < Count; i++)
            {
                if (i >= Plough) _names[i].EnableInClassList("sky__name--in", G.Perm.stars[i] > 0);
                _names[i].EnableInClassList("sky__name--shut", !G.StarUnlocked(i));
            }
            for (int q = 1; q < 5; q++)
            {
                bool open = G.QuarterUnlocked((Quarter)q);
                _quarters[q].EnableInClassList("sky__quarter--shut", !open);
                _whens[q].Show(!open);
            }
        }

        // ─── 새긴 하늘 ────────────────────────────────────────────────

        static Vector2 Way(float degree) => new Vector2(Mathf.Cos(degree * Mathf.Deg2Rad), -Mathf.Sin(degree * Mathf.Deg2Rad));

        static void Ring(Painter2D p, Vector2 c, float r, float w, Color col)
        {
            p.lineWidth = w;
            p.strokeColor = col;
            p.BeginPath();
            p.Arc(c, r, 0, 360);
            p.Stroke();
        }

        void Carve(MeshGenerationContext ctx)
        {
            if (!(_r > 20)) return;
            var p = ctx.painter2D;
            River(ctx);
            Ring(p, _c, _r * Equator, Thin, Mid);
            // 황도는 중심이 어긋난 원이다. 해가 북극에서 가장 먼 동지 자리, 곧 기와 두 사이로 치우친다
            Ring(p, _c + Way(225) * _r * 0.10f, _r * Equator, Thin, Low);
            Nameless(p);
            // 28수를 가르는 선. 사방이 갈리는 넷은 더 깊다
            for (int k = 0; k < Count - Plough; k++)
            {
                var d = Way(Content.Mansion(k).from);
                bool side = k % 7 == 0;
                Link(p, _c + d * _r * Inner, _c + d * _r * Band, side ? Mid : Low, Thin);
                Link(p, _c + d * _r * Band, _c + d * _r * Notch, Deep, side ? Thick : Thin);
            }
            Ring(p, _c, _r * Inner, Thin, Deep);
            Ring(p, _c, _r * Band, Thin, Deep);
            Ring(p, _c, _r * Notch, Thin, Deep);
            // 하늘을 한 바퀴 도는 365도
            p.lineWidth = Thin;
            p.strokeColor = Mid;
            p.BeginPath();
            for (int i = 0; i < 365; i++)
            {
                var d = Way(i * 360f / 365);
                p.MoveTo(_c + d * _r * Notch);
                p.LineTo(_c + d * _r);
            }
            p.Stroke();
            Ring(p, _c, _r - 1.6f, Thick, Deep);
        }

        /// <summary>은하수. 북쪽과 서쪽을 지나 하늘을 가로지른다. 점이 많아 붓으로 그리지 않고 마름모를 바로 놓는다.</summary>
        void River(MeshGenerationContext ctx)
        {
            const int Dots = 2600;
            Vector2 Mid_(float t)
            {
                // 왼쪽 아래에서 오른쪽 위로 가며 가운데를 비켜 휜다
                Vector2 a = Way(226) * 1.02f, b = Way(305) * 0.78f, c = Way(44) * 1.02f;
                return (1 - t) * (1 - t) * a + 2 * t * (1 - t) * b + t * t * c;
            }
            float Wide(float t, int side) => 0.055f + 0.030f * Mathf.Sin(t * 9 + side * 2.1f) + 0.014f * Mathf.Sin(t * 23 + side * 4.3f) + 0.030f * Mathf.Sin(t * Mathf.PI);
            Vector2 Bank(float t, int side)
            {
                Vector2 d = (Mid_(t + 0.01f) - Mid_(t - 0.01f)).normalized, at = Mid_(t) + new Vector2(-d.y, d.x) * side * Wide(t, side);
                return _c + Vector2.ClampMagnitude(at, Band - 0.004f) * _r;
            }
            // 정으로 쪼아 놓은 점들이다. 가운데가 배고 둔덕으로 갈수록 성기다
            var rng = new Rng(97);
            var mesh = ctx.Allocate(Dots * 4, Dots * 6);
            for (int i = 0; i < Dots; i++)
            {
                float t = rng.NextFloat(), side = (rng.NextFloat() + rng.NextFloat() + rng.NextFloat()) * 2 / 3 - 1, s = rng.Range(0.7f, 1.5f);
                var at = Vector2.Lerp(Bank(t, -1), Bank(t, 1), side * 0.5f + 0.5f);
                void Corner(float x, float y) => mesh.SetNextVertex(new Vertex { position = new Vector3(at.x + x, at.y + y, Vertex.nearZ), tint = Low });
                Corner(-s, 0);
                Corner(0, -s);
                Corner(s, 0);
                Corner(0, s);
                int v = i * 4;
                mesh.SetNextIndex((ushort)v);
                mesh.SetNextIndex((ushort)(v + 1));
                mesh.SetNextIndex((ushort)(v + 2));
                mesh.SetNextIndex((ushort)v);
                mesh.SetNextIndex((ushort)(v + 2));
                mesh.SetNextIndex((ushort)(v + 3));
            }
        }

        /// <summary>이름을 적지 않은 별들. 몇씩 이어 새겨 빈 하늘을 메운다.</summary>
        void Nameless(Painter2D p)
        {
            var rng = new Rng(41);
            for (int i = 0; i < 260; i++)
            {
                float a = rng.Range(0, 360f), r = Mathf.Sqrt(rng.Range(0.02f, 0.72f));
                int n = 1 + (int)(rng.NextFloat() * rng.NextFloat() * 5.5f);
                float turn = rng.Range(0, 360f), bend = rng.Range(-38f, 38f), step = rng.Range(0.020f, 0.034f), size = rng.Range(1.3f, 2.3f);
                var at = Way(a) * r;
                bool clear = true;
                for (int k = 0; k < n && clear; k++) clear = Clear(at + Way(turn) * step * k);
                if (!clear) continue;
                Vector2 last = default;
                for (int k = 0; k < n; k++)
                {
                    var c = _c + at * _r;
                    if (k > 0) Link(p, last, c, Low, Thin);
                    last = c;
                    turn += bend;
                    at += Way(turn) * step;
                }
                // 이은 선 위에 별을 찍는다
                at = Way(a) * r;
                turn -= bend * n;
                for (int k = 0; k < n; k++)
                {
                    p.fillColor = k == 0 ? Deep : Mid;
                    p.BeginPath();
                    p.Arc(_c + at * _r, size * (k == 0 ? 1.15f : 0.95f), 0, 360);
                    p.Fill();
                    turn += bend;
                    at += Way(turn) * step;
                }
            }
        }

        /// <summary>별자리와 이름이 놓인 자리는 비워 둔다.</summary>
        static bool Clear(Vector2 at)
        {
            if (at.magnitude > 0.855f) return false;
            for (int i = 0; i < Count; i++)
            {
                var (x, y) = Content.StarCenter((StarId)i);
                var c = new Vector2(x, -y);
                if (Vector2.Distance(at, c) < (i < Plough ? 0.052f : 0.094f)) return false;
                if (i < Plough && Vector2.Distance(at, c + Beside(i)) < 0.045f) return false;
            }
            for (int q = 0; q < 4; q++) if (Vector2.Distance(at, Way(q * 90) * 0.392f) < 0.110f) return false;
            return true;
        }

        // ─── 켜고 끄는 별 ─────────────────────────────────────────────

        void Draw(MeshGenerationContext ctx)
        {
            if (!(_r > 20)) return;
            var p = ctx.painter2D;
            p.lineCap = LineCap.Round;
            float fit = Mathf.Clamp(_r / 478, 0.70f, 1.2f);
            for (int i = Plough; i < Count; i++)
            {
                var (from, to) = Content.Mansion(i - Plough);
                bool lit = G.Perm.stars[i] > 0;
                if (i == _chosen) Wedge(p, from, to, Inner + 0.004f, lit ? Band : Notch, 0, Touch);
                if (_flash[i] > 0) Wedge(p, from, to, 0.47f, Band, 5, Deep);
                if (lit) Wedge(p, from, to, Band, Notch, 5, Deep);
            }
            // 북두칠성의 국자와 자루
            for (int i = 0; i < Plough - 1; i++) Join(p, i, i + 1);
            Join(p, 3, 0);
            for (int i = 0; i < Count; i++)
            {
                var def = Content.Stars[i];
                int level = G.Perm.stars[i], n = def.Px.Length;
                bool open = G.StarUnlocked(i);
                Color tone = Palette.Tones[(int)def.Quarter], bare = open ? Deep : Shut;
                var c = Center(i);
                // 별 하나로 된 북두칠성은 단이 오를수록 별이 커진다
                float full = level / (float)def.Max, grow = i == _chosen ? 1.12f : 1, dot = (i < Plough ? level > 0 ? 6.5f + 4 * full : 6 : 4.6f) * fit * grow;
                int lit = Mathf.CeilToInt(n * full);
                float size = i < Plough ? 0 : _r * Size * grow * Narrow(i);
                if (_flash[i] > 0) { tone = Palette.Ground; bare = Palette.Ground; }
                Vector2 P(int k) => c + new Vector2(def.Px[k], -def.Py[k]) * size;
                for (int k = 0; k < def.Lines.Length / 2; k++)
                {
                    int a = def.Lines[k * 2], b = def.Lines[k * 2 + 1];
                    bool on = a < lit && b < lit;
                    Link(p, P(a), P(b), on ? tone : open ? Mid : Low, on ? Thick * fit : Thin);
                }
                for (int k = 0; k < n; k++)
                {
                    p.fillColor = k < lit ? tone : Palette.Ground;
                    p.BeginPath();
                    p.Arc(P(k), dot, 0, 360);
                    p.Fill();
                    if (k < lit) continue;
                    p.lineWidth = Thin;
                    p.strokeColor = bare;
                    p.Stroke();
                }
                if (Can(i)) Seal.Loop(p, c, _r * Around(i), (i == _chosen ? 4.4f : 3.2f) * fit, i);
                else if (i == _chosen) Ring(p, c, _r * Around(i), Thin, Deep);
            }
            if (_chosen >= 0 && !G.StarUnlocked(_chosen)) Lead(p, _chosen);
        }

        static readonly Color Touch = Palette.Hex(0x2E2F32);

        /// <summary>둘레를 따라 휜 칸 하나를 채운다.</summary>
        void Wedge(Painter2D p, float from, float to, float r0, float r1, float inset, Color c)
        {
            const int N = 7;
            Vector2 At(float k, float r)
            {
                // 안쪽으로 물린 만큼 각도도 좁힌다
                float cut = inset / Mathf.Max(1, r) * Mathf.Rad2Deg;
                return _c + Way(Mathf.Lerp(from + cut, to - cut, k)) * r;
            }
            float a = r0 * _r + inset, b = r1 * _r - inset;
            p.fillColor = c;
            p.BeginPath();
            for (int i = 0; i <= N; i++) { if (i == 0) p.MoveTo(At(0, a)); else p.LineTo(At(i / (float)N, a)); }
            for (int i = N; i >= 0; i--) p.LineTo(At(i / (float)N, b));
            p.ClosePath();
            p.Fill();
        }

        void Join(Painter2D p, int a, int b)
        {
            bool on = G.Perm.stars[a] > 0 && G.Perm.stars[b] > 0;
            Link(p, Center(a), Center(b), on ? Palette.Tones[0] : Mid, on ? Thick : Thin);
        }

        /// <summary>아직 켤 수 없는 별을 보고 있으면, 먼저 켜야 할 별들을 거슬러 점선으로 잇는다.</summary>
        void Lead(Painter2D p, int i)
        {
            for (int guard = 0; guard < 7 && i >= 0; guard++)
            {
                int need = Content.Stars[i].Requires;
                if (need < 0 || G.Perm.stars[need] > 0 || !G.QuarterUnlocked(Content.Stars[need].Quarter)) return;
                Vector2 a = Center(need), b = Center(i), d = (b - a).normalized;
                float from = Around(need) * _r, to = Vector2.Distance(a, b) - Around(i) * _r;
                for (float s = from; s < to; s += 10) Link(p, a + d * s, a + d * Mathf.Min(to, s + 4), Deep, Thin);
                Ring(p, a, from, Thin, Deep);
                i = need;
            }
        }

        static void Link(Painter2D p, Vector2 a, Vector2 b, Color c, float w)
        {
            p.strokeColor = c;
            p.lineWidth = w;
            p.BeginPath();
            p.MoveTo(a);
            p.LineTo(b);
            p.Stroke();
        }
    }
}
