using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>붓을 든 동안 아래에 뜨는 표. 도안은 그 모양 그대로가 이름이고, 고른 칸은 흑백이 뒤집힌다.</summary>
    public sealed class BrushBar : VisualElement
    {
        const int Slots = 3;
        const float Cell = 74, High = 80, KeyHigh = 26;

        readonly GameUi _ui;
        readonly GameHost _host;
        readonly VisualElement[] _pats = new VisualElement[Content.PatternList.Length], _saves = new VisualElement[Slots];
        readonly PatternIcon[] _icons = new PatternIcon[Content.PatternList.Length], _saveIcons = new PatternIcon[Slots];
        readonly Jeonggan _paths, _kept;
        readonly VisualElement _undo, _keep, _hint;
        readonly Label _say;
        Game G => _host.Game;

        public BrushBar(GameUi ui)
        {
            _ui = ui;
            _host = ui.Host;
            pickingMode = PickingMode.Ignore;
            AddToClassList("brushbar");
            _paths = new Jeonggan(81, Jeonggan.Even(_pats.Length, Cell), new[] { High }, false);
            for (int i = 0; i < _pats.Length; i++)
            {
                var id = Content.PatternList[i].id;
                _pats[i] = _paths.Put(Ui.Box("path", _icons[i] = new PatternIcon()));
                _pats[i].Press(() =>
                {
                    UiSound.Play?.Invoke("brush");
                    _ui.Input.Brush.Clear();
                    G.ChoosePattern(id);
                    Refresh();
                });
            }
            _kept = new Jeonggan(82, Jeonggan.Even(Slots, Cell), new[] { High }, false);
            for (int i = 0; i < Slots; i++)
            {
                int k = i;
                _saves[i] = _kept.Put(Ui.Box("path", _saveIcons[i] = new PatternIcon()));
                _saves[i].Press(() => { if (Has(k)) LoadSlot(k); else Keep(); }, () => Has(k) || CanKeep);
                _ui.Tip.Attach(_saves[i], Side.Above, t => { if (Has(k)) t.Name("간직한 길"); else KeepTip(t); });
            }
            var tools = new Jeonggan(83, Jeonggan.Even(3, 84), new[] { KeyHigh, High - KeyHigh });
            _undo = Tool(tools, "Z", "되돌리기", () => { UiSound.Click(); _ui.Input.Brush.Undo(); }, () => _ui.Input.Brush.CanUndo);
            _keep = Tool(tools, "", Words.Keep, Keep, () => CanKeep);
            _ui.Tip.Attach(_keep, Side.Above, KeepTip);
            Tool(tools, "B", "마치기", () => _ui.Input.ToggleBrush(), null);

            // 그은 길이 울리지 않을 때 무엇이 모자란지 알려 준다
            _hint = Ui.Box("brushbar__hint", _say = Ui.Text("", "brushbar__say")).Rubbed(Rub.Small, 84);
            var box = Ui.Box("brushbar__in", new Takbon(_host.Art.rubbing, 12, 6), _hint, Ui.Box("brushbar__row", _paths, _kept, tools));
            box.pickingMode = PickingMode.Position;
            Add(box);
            this.Show(false);
        }

        static VisualElement Tool(Jeonggan table, string key, string word, Action act, Func<bool> can) =>
            table.Put(Ui.Box("key-cell", Ui.Text(key, "key-cell__k")), Ui.Box("tool", Ui.Text(word, "tool__word"))).Press(act, can);

        bool Has(int k) => k < G.Perm.saved.Count && G.Perm.saved[k].strokes.Count > 0;
        bool CanKeep => G.Pattern == PatternId.Free && G.Perm.strokes.Count > 0;

        static void KeepTip(Tip t) => t.Name(Words.Keep).Note("그은 길을 두었다가 다시 쓴다");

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
            int paths = 0, kept = 0;
            for (int i = 0; i < _pats.Length; i++)
            {
                bool on = G.PatternUnlocked(i);
                _pats[i].Show(on);
                if (!on) continue;
                paths++;
                bool chosen = G.Pattern == Content.PatternList[i].id;
                _pats[i][0].EnableInClassList("cell--on", chosen);
                _icons[i].Set(Patterns.Build(Content.PatternList[i].id, ctx), chosen);
            }
            for (int i = 0; i < Slots; i++)
            {
                bool has = Has(i), on = has || i == G.Perm.saved.Count;
                _saves[i].Show(on);
                if (on) kept++;
                _saves[i].EnableInClassList("col--off", !has && !CanKeep);
                _saveIcons[i].Vacant = !has;
                _saveIcons[i].Set(has ? G.Perm.saved[i].strokes : null, false);
            }
            _paths.Fit(paths);
            _kept.Fit(kept);
            int need = G.LotusShort;
            _say.Set(need > 0 ? Words.Short(need) : G.LoopTooShort ? Words.SmallLoop : "");
            _hint.Show(_say.text != "");
            _undo.EnableInClassList("col--off", !_ui.Input.Brush.CanUndo);
            _keep.EnableInClassList("col--off", !CanKeep);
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
