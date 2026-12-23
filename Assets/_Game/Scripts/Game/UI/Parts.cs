using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>그림 하나에 수 하나. 글 없이 「무엇이 얼마」를 적는 가장 작은 단위다.</summary>
    public sealed class Worth : VisualElement
    {
        public readonly SignIcon Icon;
        readonly Label _v;

        public Worth(Sign sign, string cls = null, float size = 16)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("worth");
            Ui.Classes(this, cls);
            Add(Icon = new SignIcon(sign, size));
            Add(_v = Ui.Text("", "worth__v"));
        }

        public Worth Of(Color c)
        {
            Icon.Tint = c;
            return this;
        }

        public Worth Set(string v)
        {
            _v.Set(v);
            return this;
        }
    }

    /// <summary>둘레를 따라 차오르는 고리.</summary>
    public sealed class RingGauge : VisualElement
    {
        readonly float _w;
        float _v = -1;
        Color _c = Palette.Gold;

        public RingGauge(float width = 3)
        {
            _w = width;
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            generateVisualContent += Draw;
        }

        /// <param name="v">0에서 1. 0보다 작으면 아무것도 그리지 않는다.</param>
        public void Set(float v, Color c)
        {
            if (Mathf.Abs(_v - v) < 0.002f && _c == c) return;
            _v = v;
            _c = c;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height, r = Mathf.Min(w, h) * 0.5f - _w * 0.5f - 0.5f;
            if (_v < 0 || r < 3) return;
            var p = new Pen(ctx, new Vector2(w * 0.5f, h * 0.5f), 1);
            p.Oval(Ink.A(Palette.Empty, 0.75f), _w, 0, 0, r, r);
            if (_v > 0.004f) p.Arc(_c, _w, 0, 0, r, r, -90, -90 + 360 * Mathf.Min(0.9995f, _v));
        }
    }

    /// <summary>놀이의 이름. 처음과 끝에 같은 것을 건다.</summary>
    public sealed class Logo : VisualElement
    {
        public Logo(string cls)
        {
            pickingMode = PickingMode.Ignore;
            Ui.Classes(this, "logo " + cls);
            Add(Ui.Text("맥놀이", "logo__a").Rubbed(Rub.Big, 101));
            Add(Ui.Text("가라앉은 종", "logo__b").Rubbed(Rub.Small, 102));
        }
    }

    /// <summary>
    /// 목판본의 접는 줄에 새기던 물고기 꼬리 모양의 검은 표(어미). 흰 종이의 단추 줄 위아래에 하나씩 놓는다.
    /// </summary>
    public sealed class FishTail : VisualElement
    {
        readonly bool _up;

        public FishTail(bool up)
        {
            _up = up;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height;
            var p = ctx.painter2D;
            float At(float y) => _up ? h - y : y;
            p.fillColor = Palette.Ground;
            p.BeginPath();
            p.MoveTo(new Vector2(0, At(0)));
            p.LineTo(new Vector2(w, At(0)));
            p.LineTo(new Vector2(w, At(h)));
            p.LineTo(new Vector2(w * 0.5f, At(h * 0.42f)));
            p.LineTo(new Vector2(0, At(h)));
            p.ClosePath();
            p.Fill();
        }
    }
}
