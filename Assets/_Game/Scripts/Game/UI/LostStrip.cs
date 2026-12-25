using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>
    /// 개가 물어 온 것을 놓는 빈 칸 셋. 종각의 현판처럼 지붕 앞에 걸고, 건져 올 때마다 주인의 그림이 한 칸씩 찍힌다.
    /// 제야에 종이 부를 때 새겨지는 그림과 같은 것이라, 누구의 것이었는지는 그때 알게 된다.
    /// </summary>
    public sealed class LostStrip : VisualElement
    {
        const float Cell = 42, Fresh = 1.1f;

        readonly VisualElement _strip, _cells, _lines;
        readonly int[] _who = new int[Game.LostThings];
        readonly float[] _age = new float[Game.LostThings];
        float _alpha;

        public LostStrip()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            Add(_strip = Ui.Box("phrase", Ui.Box("jeong__ink")));
            _strip.style.width = Cell * Game.LostThings;
            _strip.style.height = Cell;
            _strip.Add(_cells = Ui.Box("fill").Rubbed(Rub.Small, 153));
            _cells.generateVisualContent += Prints;
            _strip.Add(_lines = Ui.Box("jeong__lines").Rubbed(Rub.Line, 154));
            _lines.generateVisualContent += Rules;
            this.Show(false);
        }

        void Prints(MeshGenerationContext ctx)
        {
            for (int i = 0; i < _who.Length; i++)
            {
                if (_who[i] < 0) continue;
                // 막 찍힌 칸은 흰 바탕에 검게 두었다가 가라앉힌다
                bool fresh = _age[i] < Fresh;
                if (fresh)
                {
                    var p = ctx.painter2D;
                    p.fillColor = Palette.Mark;
                    p.BeginPath();
                    p.MoveTo(new Vector2(i * Cell + 3, 3));
                    p.LineTo(new Vector2((i + 1) * Cell - 3, 3));
                    p.LineTo(new Vector2((i + 1) * Cell - 3, Cell - 3));
                    p.LineTo(new Vector2(i * Cell + 3, Cell - 3));
                    p.ClosePath();
                    p.Fill();
                }
                Keepsakes.Draw(new Pen(ctx, new Vector2(i * Cell + 6, 6), (Cell - 12) / 30f), _who[i], fresh ? Palette.Ground : Palette.Mark);
            }
        }

        static void Rules(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.strokeColor = Palette.Mark;
            void Rule(float x0, float y0, float x1, float y1, float wide)
            {
                p.lineWidth = wide;
                p.BeginPath();
                p.MoveTo(new Vector2(5 + x0, 5 + y0));
                p.LineTo(new Vector2(5 + x1, 5 + y1));
                p.Stroke();
            }
            const float W = Cell * Game.LostThings;
            for (int i = 1; i < Game.LostThings; i++) Rule(i * Cell, 0, i * Cell, Cell, 1.4f);
            Rule(-1, 0, W + 1, 0, 3);
            Rule(-1, Cell, W + 1, Cell, 3);
            Rule(0, 0, 0, Cell, 3);
            Rule(W, 0, W, Cell, 3);
        }

        /// <param name="roof">종각 지붕의 앞면 한가운데.</param>
        public void Tick(float dt, Game g, Vector3 roof, Camera cam, bool on)
        {
            bool live = on && g.Guest.Who == GuestId.Dog && (g.Guest.Phase == GuestPhase.Playing || g.Guest.Phase == GuestPhase.Thanks);
            _alpha = Mathf.MoveTowards(_alpha, live ? 1 : 0, dt / 0.4f);
            this.Show(_alpha > 0);
            style.opacity = _alpha;
            if (_alpha <= 0 || !live) return;
            bool changed = false;
            for (int i = 0; i < _who.Length; i++)
            {
                int who = g.LostFound(i) ? g.LostOwner(i) : -1;
                bool was = _age[i] < Fresh;
                _age[i] = who != _who[i] ? 0 : _age[i] + dt;
                changed |= who != _who[i] || was != _age[i] < Fresh;
                _who[i] = who;
            }
            if (changed) _cells.MarkDirtyRepaint();
            // 물 위에 두면 떠 있는 보따리를 가린다
            var at = RuntimePanelUtils.CameraTransformWorldToPanel(panel, roof, cam);
            _strip.style.left = at.x - Cell * Game.LostThings * 0.5f;
            _strip.style.top = at.y - Cell * 0.5f;
        }
    }
}
