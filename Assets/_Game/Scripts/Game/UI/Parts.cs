using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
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
