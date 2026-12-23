using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>붓을 든 동안 아래에 뜨는 도안 모음. 도안은 그 모양 그대로가 이름이다.</summary>
    public sealed class BrushBar : VisualElement
    {
        const int Slots = 3;

        readonly GameUi _ui;
        readonly GameHost _host;
        readonly VisualElement[] _pats = new VisualElement[Content.PatternList.Length];
        readonly PatternIcon[] _icons = new PatternIcon[Content.PatternList.Length];
        readonly VisualElement[] _saves = new VisualElement[Slots];
        readonly PatternIcon[] _saveIcons = new PatternIcon[Slots];
        readonly VisualElement _undo, _keep, _hint;
        readonly Worth _short, _loop;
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
                var id = Content.PatternList[i].id;
                _icons[i] = new PatternIcon();
                _pats[i] = Ui.Box("pat", _icons[i]);
                _pats[i].Press(() =>
                {
                    UiSound.Play?.Invoke("brush");
                    _ui.Input.Brush.Clear();
                    G.ChoosePattern(id);
                    Refresh();
                });
                row.Add(_pats[i]);
            }
            row.Add(Ui.Box("brushbar__gap"));
            for (int i = 0; i < Slots; i++)
            {
                int k = i;
                _saveIcons[i] = new PatternIcon();
                _saves[i] = Ui.Box("pat", _saveIcons[i]);
                _saves[i].Press(() => { if (Has(k)) LoadSlot(k); else Keep(); }, () => Has(k) || CanKeep);
                _ui.Tip.Attach(_saves[i], Side.Above, t => { if (Has(k)) t.Name("간직한 길"); else KeepTip(t); });
                row.Add(_saves[i]);
            }
            row.Add(Ui.Box("brushbar__gap"));
            _undo = Ui.Icon(Sign.Undo, "brushbar__b", () => { UiSound.Click(); _ui.Input.Brush.Undo(); }, () => _ui.Input.Brush.CanUndo, 26);
            _undo.Add(Ui.Text("Z", "tool__key"));
            _keep = Ui.Icon(Sign.Keep, "brushbar__b", Keep, () => CanKeep, 26);
            _ui.Tip.Attach(_keep, Side.Above, KeepTip);
            var done = Ui.Icon(Sign.Close, "brushbar__b", () => _ui.Input.ToggleBrush(), null, 24);
            done.Add(Ui.Text("B", "tool__key"));
            row.Add(_undo);
            row.Add(_keep);
            row.Add(done);
            // 그은 길이 울리지 않을 때 무엇이 모자란지 알려 준다
            _hint = Ui.Box("brushbar__hint", _short = new Worth(Sign.Flower, "brushbar__need", 28).Of(Palette.Gold), _loop = new Worth(Sign.Loop, "brushbar__need", 28));
            var also = new SignIcon(Sign.Next, 16).Of(Ink.A(Palette.Paper, 0.6f));
            _loop.Icon.Barred = true;
            _loop.Add(also);
            // 더 큰 고리를 긋거나 빠른 숨결을 익히면 된다
            _loop.Add(new SignIcon(Sign.Loop, 40).Of(Palette.Gold));
            _loop.Add(new SignIcon(Sign.Breath, 28).Of(Palette.Gold));
            var box = Ui.Box("brushbar__in", _hint, row);
            box.pickingMode = PickingMode.Position;
            Add(box);
            this.Show(false);
        }

        bool Has(int k) => k < G.Perm.saved.Count && G.Perm.saved[k].strokes.Count > 0;
        bool CanKeep => G.Pattern == PatternId.Free && G.Perm.strokes.Count > 0;

        static void KeepTip(Tip t) => t.Name("길 간직하기");

        void LoadSlot(int k)
        {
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
                _saves[i].EnableInClassList("item--locked", !has && !CanKeep);
                _saveIcons[i].Vacant = !has;
                _saveIcons[i].Set(has ? G.Perm.saved[i].strokes : null, false);
            }
            int need = G.LotusShort;
            bool loop = need <= 0 && G.LoopTooShort;
            _short.Show(need > 0);
            _short.Set("+" + need);
            _loop.Show(loop);
            _hint.Show(need > 0 || loop);
            _undo.EnableInClassList("btn--off", !_ui.Input.Brush.CanUndo);
            _keep.EnableInClassList("btn--off", !CanKeep);
        }

        float _t;
        PatternId _seen;
        int _strokes;

        public void Tick(float dt)
        {
            _t -= dt;
            // 획을 긋거나 되돌리면 단추와 모자란 것을 바로 고쳐 보인다
            if (_t > 0 && _seen == G.Pattern && _strokes == G.Perm.strokes.Count) return;
            _t = 0.5f;
            _seen = G.Pattern;
            _strokes = G.Perm.strokes.Count;
            Refresh();
        }
    }
}
