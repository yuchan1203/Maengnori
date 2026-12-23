using System;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>천상열차분야지도를 본뜬 영구 강화 화면. 별자리의 별 수와 모양은 실제와 같다.</summary>
    public sealed class StarMap : VisualElement
    {
        static readonly Color[] QuarterColor =
        {
            Palette.Paper, Palette.Hex(0xE6EEF5), Palette.Hex(0x7FA6FF), Palette.Hex(0x6FD9B2), Palette.Hex(0xFF8468)
        };

        GameHost _host;
        public int Hover = -1;
        /// <summary>쪽지가 풀어 보이고 있는 별.</summary>
        public int Chosen = -1;
        public Action<int> Hovered, Clicked;
        float _t;
        readonly float[] _flash = new float[35];
        // 별마다 하는 일을 그림 하나로 단다
        readonly SignIcon[] _signs = new SignIcon[35];
        // 지금 켤 수 있는 별에는 값을 함께 적는다
        readonly Label[] _costs = new Label[35];
        float _costT;
        readonly Label[] _quarters = new Label[5];
        readonly SignIcon[] _seasons = new SignIcon[5];
        Vector2 _c;
        float _r;

        public StarMap(GameHost host)
        {
            _host = host;
            AddToClassList("sky__map");
            generateVisualContent += Draw;
            for (int i = 0; i < 35; i++)
            {
                var def = Content.Stars[i];
                Add(_signs[i] = new SignIcon(Boons.Of(def), i < 7 ? 22 : 24));
                _signs[i].AddToClassList("sky__sign");
                Add(_costs[i] = Ui.Text("", "sky__cost"));
            }
            for (int i = 1; i < 5; i++)
            {
                _quarters[i] = Ui.Text(Content.QuarterNames[i], "serif");
                _quarters[i].AddToClassList("sky__quarter");
                Add(_quarters[i]);
                Add(_seasons[i] = new SignIcon(Signs.Season(Content.QuarterAct[i]), 34));
                _seasons[i].AddToClassList("sky__sign");
            }
            RegisterCallback<PointerMoveEvent>(e => SetHover(Pick(e.localPosition)));
            RegisterCallback<PointerLeaveEvent>(e => SetHover(-1));
            RegisterCallback<PointerDownEvent>(e =>
            {
                int i = Pick(e.localPosition);
                SetHover(i);
                if (i >= 0 && e.button == 0) Clicked?.Invoke(i);
                e.StopPropagation();
            });
        }

        /// <summary>지금 켤 수 있는 별에 두르는 금빛 고리. 켠 별과 색만으로 갈리지 않게 한다.</summary>
        static void Halo(Painter2D p, Vector2 c, float r, float a)
        {
            p.lineWidth = 1.5f;
            p.strokeColor = Ink.A(Palette.Gold, a);
            p.BeginPath();
            p.Arc(c, r, 0, 360);
            p.Stroke();
        }

        void SetHover(int i)
        {
            if (i == Hover) return;
            Hover = i;
            if (i >= 0) UiSound.Hover();
            Hovered?.Invoke(i);
        }

        public void Flash(int i) => _flash[i] = 1;

        public float Radius => _r;
        public Vector2 Middle => _c;

        public Vector2 Center(int i)
        {
            var (x, y) = Content.StarCenter((StarId)i);
            return _c + new Vector2(x, -y) * _r;
        }

        /// <summary>별이 하는 일을 그린 그림이 놓이는 자리.</summary>
        Vector2 Spot(int i) => Center(i) + new Vector2(0, _r * (i < 7 ? 0.053f : 0.112f));

        /// <summary>사방의 이름이 놓이는 자리.</summary>
        Vector2 Side(int q)
        {
            float a = (q == 1 ? 0 : q == 2 ? 270 : q == 3 ? 180 : 90) * Mathf.Deg2Rad;
            return _c + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * (_r * 0.385f);
        }

        int Pick(Vector2 at)
        {
            int best = -1;
            float d = _r * 0.105f;
            for (int i = 0; i < 35; i++)
            {
                float k = Vector2.Distance(Center(i), at) * (i < 7 ? 1.55f : 1);
                if (k < d) { d = k; best = i; }
            }
            return best;
        }

        public void Tick(float dt)
        {
            _t += dt;
            for (int i = 0; i < 35; i++) _flash[i] = Mathf.Max(0, _flash[i] - dt * 0.9f);
            _r = Mathf.Min(contentRect.width, contentRect.height) * 0.475f;
            _c = contentRect.size * 0.5f;
            if (!(_r > 1)) return; // 아직 자리를 잡지 않았다
            var g = _host.Game;
            // 글자를 키우면 천문도가 작아진다. 그림도 함께 줄여 이웃한 별에 닿지 않게 한다
            float fit = Mathf.Clamp(_r / 513, 0.74f, 1.2f);
            bool write = (_costT -= dt) <= 0;
            if (write) _costT = 0.2f;
            for (int i = 0; i < 35; i++)
            {
                bool open = g.StarUnlocked(i), can = open && !g.StarMaxed(i) && g.StarCost(i) <= g.Perm.afterglow, lit = g.Perm.stars[i] > 0;
                if (write)
                {
                    _costs[i].Show(can);
                    if (can) _costs[i].Set(Num.Format(g.StarCost(i)));
                }
                float size = (i < 7 ? 22 : 24) * fit, wide = _costs[i].Shown() ? _costs[i].resolvedStyle.width : 0;
                if (!(wide > 0)) wide = 0;
                var at = Spot(i);
                _signs[i].style.left = at.x - wide * 0.5f;
                _signs[i].style.top = _costs[i].style.top = at.y;
                _signs[i].style.width = _signs[i].style.height = size;
                _costs[i].style.left = at.x - wide * 0.5f + size * 0.5f + 1;
                var def = Content.Stars[i];
                Color c = can ? Palette.Gold : def.Boon == Boon.ToneUp ? Palette.Tones[def.Tone] : Palette.Paper;
                _signs[i].Tint = Ink.A(c, i == Hover ? 1 : can ? 0.95f : lit ? 0.85f : open ? 0.6f : 0.30f);
            }
            for (int q = 1; q < 5; q++)
            {
                var at = Side(q);
                bool open = g.QuarterUnlocked((Quarter)q);
                _quarters[q].style.left = _seasons[q].style.left = at.x;
                _quarters[q].style.top = _seasons[q].style.top = at.y;
                _quarters[q].Show(open);
                _quarters[q].style.color = Ink.A(QuarterColor[q], 0.75f);
                _seasons[q].Show(!open);
                _seasons[q].Tint = Ink.A(QuarterColor[q], 0.45f);
            }
            MarkDirtyRepaint();
        }

        void Ring(Painter2D p, float r, float w, Color c)
        {
            p.lineWidth = w;
            p.strokeColor = c;
            p.BeginPath();
            p.Arc(_c, r, 0, 360);
            p.Stroke();
        }

        void Draw(MeshGenerationContext ctx)
        {
            if (!(_r >= 20)) return;
            var p = ctx.painter2D;
            var g = _host.Game;
            var line = Ink.A(Palette.Paper, 0.16f);
            Ring(p, _r, 1.6f, Ink.A(Palette.Paper, 0.35f));
            Ring(p, _r * 0.955f, 0.8f, line);
            Ring(p, _r * 0.70f, 0.8f, line);
            Ring(p, _r * 0.29f, 1.0f, Ink.A(Palette.Paper, 0.24f));
            // 황도는 중심이 어긋난 원이다
            p.lineWidth = 0.8f;
            p.strokeColor = Ink.A(Palette.Gold, 0.22f);
            p.BeginPath();
            p.Arc(_c + new Vector2(_r * 0.10f, -_r * 0.06f), _r * 0.70f, 0, 360);
            p.Stroke();
            // 28수의 경계선과 가장자리 눈금
            for (int i = 0; i < 28; i++)
            {
                float a = (-45 + i * 90f / 7f) * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
                p.lineWidth = i % 7 == 0 ? 1.2f : 0.6f;
                p.strokeColor = i % 7 == 0 ? Ink.A(Palette.Paper, 0.26f) : Ink.A(Palette.Paper, 0.09f);
                p.BeginPath();
                p.MoveTo(_c + d * _r * 0.29f);
                p.LineTo(_c + d * _r * 0.955f);
                p.Stroke();
            }
            p.lineWidth = 0.8f;
            p.strokeColor = Ink.A(Palette.Paper, 0.25f);
            p.BeginPath();
            for (int i = 0; i < 120; i++)
            {
                float a = i * 3 * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                p.MoveTo(_c + d * _r * (i % 10 == 0 ? 0.966f : 0.980f));
                p.LineTo(_c + d * _r);
            }
            p.Stroke();
            // 이름 없는 잔별
            var rng = new Rng(41);
            for (int i = 0; i < 170; i++)
            {
                float a = rng.NextFloat() * Mathf.PI * 2, r = Mathf.Sqrt(rng.NextFloat()) * _r * 0.94f, s = rng.Range(0.5f, 1.3f);
                float tw = 0.13f + 0.10f * Mathf.Sin(_t * (0.6f + s) + i);
                p.fillColor = Ink.A(Palette.Paper, tw);
                p.BeginPath();
                p.Arc(_c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, s, 0, 360);
                p.Fill();
            }

            // 북두칠성을 잇는 줄
            for (int i = 0; i < 7; i++)
            {
                int j = i == 6 ? 3 : i + 1;
                if (i == 6) continue;
                bool lit = g.Perm.stars[i] > 0 && g.Perm.stars[j] > 0;
                Link(p, Center(i), Center(j), lit ? Ink.A(QuarterColor[0], 0.75f) : Ink.A(Palette.Paper, 0.18f), lit ? 1.8f : 1);
            }
            {
                bool lit = g.Perm.stars[0] > 0 && g.Perm.stars[3] > 0;
                Link(p, Center(3), Center(0), lit ? Ink.A(QuarterColor[0], 0.75f) : Ink.A(Palette.Paper, 0.18f), lit ? 1.8f : 1);
            }
            // 그림과 이름 밑을 지나는 줄은 밤하늘빛으로 지운다
            for (int i = 0; i < 35; i++) Glow(ctx, Spot(i), i < 7 ? 25 : 32, Night, 0.97f, 20);
            for (int q = 1; q < 5; q++) Glow(ctx, Side(q), 58, Night, 0.98f, 24);

            for (int i = 0; i < 35; i++)
            {
                var def = Content.Stars[i];
                int level = g.Perm.stars[i];
                bool open = g.StarUnlocked(i), max = g.StarMaxed(i);
                bool can = open && !max && g.StarCost(i) <= g.Perm.afterglow;
                Color q = QuarterColor[(int)def.Quarter];
                var c = Center(i);
                float size = i < 7 ? 0 : _r * 0.068f;
                float hover = i == Hover ? 1.16f : 1;
                int stars = def.Px.Length;
                int litStars = level <= 0 ? 0 : Mathf.CeilToInt(stars * Mathf.Min(1f, level / (float)Mathf.Min(def.Max, 20)));
                Vector2 P(int k) => c + new Vector2(def.Px[k], -def.Py[k]) * size * hover;

                if (can || i == Hover)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(_t * 3 + i);
                    Glow(ctx, c, i < 7 ? _r * 0.075f : size * 1.9f, Deep(can ? Palette.Gold : Palette.Paper), i == Hover ? 0.70f : 0.28f + 0.20f * pulse, 32);
                    if (can) Halo(p, c, i < 7 ? _r * 0.034f : size * 1.30f, 0.45f + 0.35f * pulse);
                }
                for (int k = 0; k < def.Lines.Length / 2; k++)
                {
                    int a = def.Lines[k * 2], b = def.Lines[k * 2 + 1];
                    bool on = a < litStars && b < litStars;
                    Link(p, P(a), P(b), on ? Ink.A(q, 0.7f) : Ink.A(Palette.Paper, open ? 0.34f : 0.17f), on ? 1.5f : 0.9f);
                }
                for (int k = 0; k < stars; k++)
                {
                    bool on = k < litStars;
                    float r = (i < 7 ? 5.2f : 2.7f) * hover * (on ? 1 : 0.75f);
                    if (on)
                    {
                        float tw = 0.75f + 0.25f * Mathf.Sin(_t * 2.1f + i * 3 + k);
                        Glow(ctx, P(k), r * 4.4f, q, 0.42f * tw, 14);
                    }
                    p.fillColor = on ? Color.Lerp(q, Color.white, 0.45f) : Ink.A(Palette.Paper, open ? 0.55f : 0.26f);
                    p.BeginPath();
                    p.Arc(P(k), r, 0, 360);
                    p.Fill();
                }
                if (i == Chosen)
                {
                    // 이름을 가리지 않게 네 귀퉁이만 두른다
                    p.lineWidth = 1.4f;
                    p.strokeColor = Ink.A(Palette.Paper, 0.75f);
                    for (int k = 0; k < 4; k++)
                    {
                        p.BeginPath();
                        p.Arc(c, i < 7 ? _r * 0.036f : size * 1.42f, 45 + k * 90 - 17, 45 + k * 90 + 17);
                        p.Stroke();
                    }
                }
                if (_flash[i] > 0)
                {
                    float f = _flash[i];
                    p.strokeColor = Ink.A(q, f);
                    p.lineWidth = 2;
                    p.BeginPath();
                    p.Arc(c, (1.2f - f) * _r * 0.15f, 0, 360);
                    p.Stroke();
                }
            }
            if (Chosen >= 0 && !g.StarUnlocked(Chosen)) Path(p, Chosen);
        }

        /// <summary>아직 켤 수 없는 별을 보고 있으면, 먼저 켜야 할 별들을 거슬러 점선으로 잇는다.</summary>
        void Path(Painter2D p, int i)
        {
            var g = _host.Game;
            for (int guard = 0; guard < 7 && i >= 0; guard++)
            {
                int need = Content.Stars[i].Requires;
                if (need < 0 || g.Perm.stars[need] > 0 || !g.QuarterUnlocked(Content.Stars[need].Quarter)) return;
                Vector2 a = Center(need), b = Center(i), d = (b - a).normalized;
                float from = (need < 7 ? 0.036f : 0.100f) * _r, to = Vector2.Distance(a, b) - (i < 7 ? 0.036f : 0.100f) * _r;
                p.lineWidth = 2;
                p.strokeColor = Ink.A(Palette.Gold, 0.8f);
                for (float s = from; s < to; s += 9)
                {
                    p.BeginPath();
                    p.MoveTo(a + d * s);
                    p.LineTo(a + d * Mathf.Min(to, s + 4));
                    p.Stroke();
                }
                p.lineWidth = 1.4f;
                p.BeginPath();
                p.Arc(a, from, 0, 360);
                p.Stroke();
                i = need;
            }
        }

        static readonly Color Night = new Color32(5, 8, 16, 255);

        // 투명도는 255단계뿐이라 밝은 색을 옅게 깔면 층이 진다. 어두운 색을 짙게 깔아 고르게 번지게 한다
        static Color Deep(Color c) => new Color(c.r * 0.62f, c.g * 0.62f, c.b * 0.62f);

        static readonly float[] GlowAt = { 0.14f, 0.28f, 0.44f, 0.62f, 0.80f, 1f };

        /// <summary>가운데가 밝고 가장자리로 스러지는 빛. 꼭짓점 색으로 번지게 해 테두리가 보이지 않는다.</summary>
        static void Glow(MeshGenerationContext ctx, Vector2 at, float r, Color c, float power, int sides)
        {
            int rings = GlowAt.Length;
            var m = ctx.Allocate(1 + rings * sides, (sides + (rings - 1) * sides * 2) * 3);
            c.a = power;
            m.SetNextVertex(new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = c });
            for (int k = 0; k < rings; k++)
            {
                float x = GlowAt[k];
                c.a = power * (Mathf.Exp(-4.2f * x * x) - 0.015f * x);
                if (k == rings - 1) c.a = 0;
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2 / sides;
                    m.SetNextVertex(new Vertex { position = new Vector3(at.x + Mathf.Cos(a) * r * x, at.y + Mathf.Sin(a) * r * x, Vertex.nearZ), tint = c });
                }
            }
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                m.SetNextIndex(0);
                m.SetNextIndex((ushort)(1 + s));
                m.SetNextIndex((ushort)(1 + n));
                for (int k = 1; k < rings; k++)
                {
                    int i = 1 + (k - 1) * sides, o = i + sides;
                    m.SetNextIndex((ushort)(i + s)); m.SetNextIndex((ushort)(o + s)); m.SetNextIndex((ushort)(o + n));
                    m.SetNextIndex((ushort)(i + s)); m.SetNextIndex((ushort)(o + n)); m.SetNextIndex((ushort)(i + n));
                }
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
