using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>
    /// 연꽃밭에 묻히기 쉬운 것 위에 세우는 작은 표식.
    /// 얼음꽃과 새싹은 채운 만큼, 손님은 더 머무를 시간만큼 고리가 찬다.
    /// </summary>
    public sealed class MarkLayer : VisualElement
    {
        const int Max = 6;
        const float Stem = 34, R = 16, K = 1.5f;

        struct Mark { public Vector2 At; public float Fill, Alpha, Size, Call; public Color C; public int Shape; }

        readonly Mark[] _marks = new Mark[Max];
        readonly object[] _who = new object[Max];
        readonly float[] _age = new float[Max], _was = new float[Max], _kick = new float[Max];
        int _n, _drawn;
        float _t;

        // 손님마다 하나씩 있는 이름표. 같은 손님인지 알아보는 데만 쓴다
        static readonly object[] Visitors = { new object(), new object(), new object() };

        public MarkLayer()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            generateVisualContent += Draw;
        }

        public void ClearAll()
        {
            _n = 0;
            for (int i = 0; i < Max; i++) _who[i] = null;
            MarkDirtyRepaint();
        }

        public void Tick(float dt, Game g, Camera cam, float right)
        {
            _t += dt;
            _n = 0;
            for (int i = 0; i < g.Run.targets.Count && _n < Max - 1; i++)
            {
                var t = g.Run.targets[i];
                var c = t.kind == 0 ? Palette.Frost : Palette.Sprout;
                Put(dt, t, new Vector3(t.x * g.LakeRadius, 1.15f, t.y * g.LakeRadius), t.got / Mathf.Max(1, t.need), 1, c, t.kind, cam, right);
            }
            if (g.Visitor.Active)
            {
                var v = g.Visitor;
                float left = 1 - v.Age / v.Life;
                // 곧 떠날 때는 깜박인다
                float a = Mathf.Clamp01(v.Age * 2) * (left < 0.3f ? 0.65f + 0.35f * Mathf.Sin(_t * 11) : 1);
                Put(dt, Visitors[(int)v.Kind], new Vector3(v.X, 1.55f, v.Y), left, a, Palette.Mark, 2, cam, right);
            }
            for (int i = _n; i < Max; i++) _who[i] = null;
            if (_n > 0 || _drawn > 0) MarkDirtyRepaint();
            _drawn = _n;
        }

        void Put(float dt, object who, Vector3 at, float fill, float alpha, Color c, int shape, Camera cam, float right)
        {
            if (FloatLayer.Behind(cam, at)) return;
            var p = RuntimePanelUtils.CameraTransformWorldToPanel(panel, at, cam);
            if (p.x < 0 || p.y < Stem + 2 * R + 12 || p.x > right - 24 || p.y > resolvedStyle.height) return;
            int i = _n++;
            if (!ReferenceEquals(_who[i], who)) { _who[i] = who; _age[i] = 0; _was[i] = fill; _kick[i] = 0; }
            _age[i] += dt;
            // 두드려 크게 찬 순간에는 표식이 한 번 튄다
            _kick[i] = fill > _was[i] + 0.02f ? 1 : Mathf.Max(0, _kick[i] - dt * 5);
            _was[i] = fill;
            // 아직 거의 손대지 않은 표적은 둘레에 물결을 보내 두드리기를 청한다
            float call = shape < 2 && fill < 0.12f ? Mathf.Repeat(_age[i] / 1.5f, 1) : 0;
            _marks[i] = new Mark { At = p, Fill = Mathf.Clamp01(fill), Alpha = alpha * Mathf.Clamp01(_age[i] * 3), Size = 1 + 0.28f * _kick[i], C = c, Shape = shape, Call = call };
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.lineCap = LineCap.Round;
            for (int i = 0; i < _n; i++)
            {
                var m = _marks[i];
                var c = m.At - new Vector2(0, Stem + R);
                p.lineWidth = 1.4f;
                p.strokeColor = Ink.A(m.C, 0.75f * m.Alpha);
                p.BeginPath();
                p.MoveTo(c + new Vector2(0, R + 1));
                p.LineTo(m.At);
                p.Stroke();
                if (m.Call > 0)
                {
                    var pen = new Pen(ctx, m.At, 1, m.Alpha * (1 - m.Call));
                    pen.Oval(Palette.Seal, 2.4f, 0, 0, 14 + 46 * m.Call, (14 + 46 * m.Call) * Pen.Flat);
                    p.lineWidth = 1.4f;
                }
                p.lineWidth = 2;
                p.fillColor = Ink.A(Palette.Ground, 0.94f * m.Alpha);
                p.strokeColor = Ink.A(Palette.Seal, m.Alpha);
                p.BeginPath();
                p.Arc(c, (R + 3.5f) * m.Size, 0, 360);
                p.Fill();
                p.Stroke();
                p.lineWidth = 1.2f;
                p.strokeColor = Ink.A(m.C, 0.35f * m.Alpha);
                p.BeginPath();
                p.Arc(c, R * m.Size, 0, 360);
                p.Stroke();
                if (m.Fill > 0.01f)
                {
                    p.lineWidth = 2.6f;
                    p.strokeColor = Ink.A(m.C, m.Alpha);
                    p.BeginPath();
                    p.Arc(c, R * m.Size, -90, -90 + 360 * m.Fill);
                    p.Stroke();
                }
                p.lineWidth = 1.5f;
                p.strokeColor = p.fillColor = Ink.A(m.C, 0.95f * m.Alpha);
                if (m.Shape == 0)
                {
                    // 눈꽃
                    for (int k = 0; k < 3; k++)
                    {
                        float a = (30 + k * 60) * Mathf.Deg2Rad;
                        var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 5.2f * K;
                        p.BeginPath();
                        p.MoveTo(c - d);
                        p.LineTo(c + d);
                        p.Stroke();
                    }
                }
                else if (m.Shape == 1)
                {
                    // 떡잎 둘
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(0, 5) * K);
                    p.LineTo(c + new Vector2(0, -0.5f) * K);
                    p.Stroke();
                    for (int s = -1; s <= 1; s += 2)
                    {
                        p.BeginPath();
                        p.MoveTo(c + new Vector2(0, 0.5f) * K);
                        p.BezierCurveTo(c + new Vector2(s * 1.5f, -4.5f) * K, c + new Vector2(s * 4.5f, -5.5f) * K, c + new Vector2(s * 6.2f, -4.2f) * K);
                        p.BezierCurveTo(c + new Vector2(s * 5.8f, -1.2f) * K, c + new Vector2(s * 3.2f, 0.8f) * K, c + new Vector2(0, 0.5f) * K);
                        p.Fill();
                    }
                }
                else
                {
                    // 펼친 날개
                    float flap = Mathf.Sin(_t * 7) * 1.4f;
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-6, -2.4f + flap) * K);
                    p.QuadraticCurveTo(c + new Vector2(-2.4f, -3.4f + flap) * K, c + new Vector2(0, 1.6f) * K);
                    p.QuadraticCurveTo(c + new Vector2(2.4f, -3.4f + flap) * K, c + new Vector2(6, -2.4f + flap) * K);
                    p.Stroke();
                }
            }
        }
    }
}
