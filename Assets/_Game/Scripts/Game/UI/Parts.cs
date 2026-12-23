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
        readonly float _size;
        SignIcon _by, _to;

        public Worth(Sign sign, string cls = null, float size = 16)
        {
            _size = size;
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

        /// <summary>이 값을 부르는 일을 앞에 그린다. 비우면 감춘다.</summary>
        public void By(Sign? sign)
        {
            if (_by == null)
            {
                if (sign == null) return;
                Insert(0, _by = new SignIcon(sign.Value, _size));
                Insert(1, _to = new SignIcon(Sign.Next, _size * 0.6f).Of(Ink.A(Palette.Paper, 0.55f)));
            }
            _by.Show(sign != null);
            _to.Show(sign != null);
            if (sign != null) _by.Sign = sign.Value;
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

    /// <summary>아직 잠긴 것이 기다리는 때. 어느 계절에 돌을 몇 개 깨면 되는지를 그림으로 센다.</summary>
    public sealed class NeedMark : VisualElement
    {
        const float High = 26;
        int _season = -2, _stones = -1;

        public NeedMark()
        {
            pickingMode = PickingMode.Ignore;
            style.height = High;
            generateVisualContent += Draw;
        }

        public void Set(Game g, int stage)
        {
            int act = stage / Content.StonesPerAct, stone = stage % Content.StonesPerAct;
            bool later = act > g.Perm.act;
            Set(later ? act : -1, later ? stone : Mathf.Max(1, stage - g.Stage));
        }

        public void Set(int season, int stones)
        {
            if (_season == season && _stones == stones) return;
            _season = season;
            _stones = stones;
            style.width = (season >= 0 ? High + 5 : 0) + stones * 17 + 2;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = new Pen(ctx, Vector2.zero, High / 30f);
            float x = 0;
            if (_season >= 0)
            {
                Signs.Draw(p, Signs.Season(_season), Ink.A(Palette.Paper, 0.9f));
                x = 36;
            }
            for (int i = 0; i < _stones; i++) p.Stone(x + 9 + i * 19.6f, 26, 14.5f, 0.9f);
        }
    }

    /// <summary>이름 대신 생김새로 그린 글쇠. 스페이스와 엔터는 이름을 쓰면 길다.</summary>
    public sealed class KeyShape : VisualElement
    {
        readonly bool _enter;

        public KeyShape(bool enter)
        {
            _enter = enter;
            pickingMode = PickingMode.Ignore;
            Ui.Classes(this, enter ? "keyshape keyshape--enter" : "keyshape");
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height;
            if (w < 8 || h < 8) return;
            var p = new Pen(ctx, new Vector2(w * 0.5f, h * 0.5f), 1);
            if (_enter)
            {
                p.Poly(Palette.Gold, 1.8f, 7, -4.5f, 7, 2, -6, 2);
                p.Tip(Palette.Gold, -8, 2, 3.6f, -90);
            }
            else p.Poly(Palette.Gold, 1.8f, -w * 0.28f, -2, -w * 0.28f, 3, w * 0.28f, 3, w * 0.28f, -2);
        }
    }

    /// <summary>놀이의 이름. 처음과 끝에 같은 것을 건다.</summary>
    public sealed class Logo : VisualElement
    {
        public Logo(string cls)
        {
            pickingMode = PickingMode.Ignore;
            Ui.Classes(this, "logo " + cls);
            Add(Ui.Text("맥놀이", "logo__a"));
            Add(Ui.Text("가라앉은 종", "logo__b"));
        }
    }
}
