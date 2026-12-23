using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>붓을 든 동안 아래에 뜨는 도안 모음.</summary>
    public sealed class BrushBar : VisualElement
    {
        const int Slots = 3;
        const string Help = "호수 위를 끌어 길을 긋는다. 처음과 끝을 맞대면 고리가 된다.";

        readonly GameUi _ui;
        readonly GameHost _host;
        readonly VisualElement[] _pats = new VisualElement[Content.PatternList.Length];
        readonly PatternIcon[] _icons = new PatternIcon[Content.PatternList.Length];
        readonly VisualElement[] _saves = new VisualElement[Slots];
        readonly PatternIcon[] _saveIcons = new PatternIcon[Slots];
        readonly Label[] _saveNames = new Label[Slots];
        readonly VisualElement _undo, _keep;
        readonly Label _help;
        Game G => _host.Game;

        public BrushBar(GameUi ui)
        {
            _ui = ui;
            _host = ui.Host;
            pickingMode = PickingMode.Ignore;
            AddToClassList("brushbar");
            var row = Ui.Box("brushbar__row");
            for (int i = 0; i < _pats.Length; i++)
            {
                int k = i;
                var def = Content.PatternList[i];
                _icons[i] = new PatternIcon();
                _pats[i] = Ui.Box("pat", _icons[i], Ui.Text(def.name, "pat__name"));
                _pats[i].Press(() =>
                {
                    UiSound.Play?.Invoke("brush");
                    _ui.Input.Brush.Clear();
                    G.ChoosePattern(def.id);
                    Refresh();
                });
                _ui.Tip.Attach(_pats[i], Side.Above, t => t.Title(def.name).Body(def.desc + "."));
                row.Add(_pats[k]);
            }
            var line = Ui.Box("brushbar__gap");
            row.Add(line);
            for (int i = 0; i < Slots; i++)
            {
                int k = i;
                _saveIcons[i] = new PatternIcon();
                _saves[i] = Ui.Box("pat", _saveIcons[i], _saveNames[i] = Ui.Text("", "pat__name"));
                _saves[i].Press(() => LoadSlot(k));
                _ui.Tip.Attach(_saves[i], Side.Above, t => t.Title("간직한 길").Body(Has(k) ? "간직해 둔 길로 바꾼다." : "직접 그은 길을 「간직하기」로 남겨 둘 수 있다."));
                row.Add(_saves[i]);
            }
            _undo = Ui.Button("한 획 지우기 (Z)", "minibtn", () => { UiSound.Click(); _ui.Input.Brush.Undo(); }, () => _ui.Input.Brush.CanUndo);
            _keep = Ui.Button("간직하기", "minibtn", Keep, () => G.Pattern == PatternId.Free && G.Perm.strokes.Count > 0);
            var done = Ui.Button("붓 놓기 (B)", "minibtn btn--gold", () => _ui.Input.ToggleBrush());
            var box = Ui.Box("brushbar__in",
                Ui.Box("brushbar__row", _help = Ui.Text(Help, "brushbar__help"), _undo, _keep, done), row);
            box.pickingMode = PickingMode.Position;
            Add(box);
            this.Show(false);
        }

        bool Has(int k) => k < G.Perm.saved.Count && G.Perm.saved[k].strokes.Count > 0;

        void LoadSlot(int k)
        {
            if (!Has(k)) { UiSound.Deny(); return; }
            var copy = new List<Stroke>();
            foreach (var s in G.Perm.saved[k].strokes) copy.Add(s.Clone());
            UiSound.Play?.Invoke("brush");
            _ui.Input.Brush.Use(copy);
            Refresh();
        }

        void Keep()
        {
            var slot = new PatternSlot();
            foreach (var s in G.Perm.strokes) slot.strokes.Add(s.Clone());
            // 빈 자리부터 채우고, 다 찼으면 가장 오래된 것을 내보낸다
            if (G.Perm.saved.Count >= Slots) G.Perm.saved.RemoveAt(0);
            G.Perm.saved.Add(slot);
            UiSound.Click();
            _ui.Toasts.Push("길을 간직했다", "붓을 들 때마다 다시 고를 수 있다.", Palette.Gold);
            Refresh();
        }

        public void Refresh()
        {
            var ctx = G.PatternContext();
            for (int i = 0; i < _pats.Length; i++)
            {
                bool on = G.PatternUnlocked(i);
                _pats[i].Show(on);
                if (!on) continue;
                bool chosen = G.Pattern == Content.PatternList[i].id;
                _pats[i].EnableInClassList("pat--on", chosen);
                _icons[i].Set(Patterns.Build(Content.PatternList[i].id, ctx), chosen);
            }
            for (int i = 0; i < Slots; i++)
            {
                bool has = Has(i);
                _saves[i].Show(has || i == G.Perm.saved.Count);
                _saveNames[i].Set(has ? "간직한 길 " + (i + 1) : "빈자리");
                _saves[i].EnableInClassList("item--locked", !has);
                _saveIcons[i].Vacant = !has;
                _saveIcons[i].Set(has ? G.Perm.saved[i].strokes : null, false);
            }
        }

        float _t;
        PatternId _seen;

        public void Tick(float dt)
        {
            _t -= dt;
            if (_t > 0 && _seen == G.Pattern) return;
            _t = 0.5f;
            _seen = G.Pattern;
            Refresh();
            int need = G.LotusShort;
            _help.text = need > 0
                ? $"연꽃이 성기어 물결이 길을 건너지 못한다. <color=#F2B84B>{need}송이</color>를 더 심거나 길을 줄인다."
                : G.LoopTooShort ? "고리가 짧아 물결이 제 꼬리에 닿아 꺼진다. 더 크게 긋거나 <color=#F2B84B>빠른 숨결</color>을 익힌다."
                : Help;
            _undo.EnableInClassList("btn--off", !_ui.Input.Brush.CanUndo);
            _keep.EnableInClassList("btn--off", G.Pattern != PatternId.Free || G.Perm.strokes.Count == 0);
        }
    }
}
