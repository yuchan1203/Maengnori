using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    public enum Side { Left, Above, Right, Below }

    /// <summary>마우스를 올린 것을 풀어 보이는 쪽지. 이름과 움직이는 그림, 한 줄 풀이, 값의 차례로 적는다.</summary>
    public sealed class Tip : VisualElement
    {
        /// <summary>이름과 값 한 줄.</summary>
        sealed class Line : VisualElement
        {
            public readonly Label Name, Value;

            public Line()
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("tip__line");
                Add(Name = Ui.Text("", "tip__k"));
                Add(Value = Ui.Text("", "tip__v"));
            }
        }

        readonly Label _name, _level, _note;
        readonly Picto _picto = new Picto();
        readonly VisualElement _head, _lines;
        readonly List<Line> _said = new List<Line>();
        VisualElement _anchor;
        Side _side;
        Action<Tip> _fill;
        float _timer;
        int _saidUsed;
        bool _played;

        /// <summary>왼쪽에 펼 때 넘어서야 하는 판. 상점의 다른 칸을 가리지 않는다.</summary>
        public VisualElement Panel;

        /// <param name="ground">쪽지의 바탕. 없으면 창 안에 박아 두고 쓰는 풀이가 된다.</param>
        public Tip(Texture2D ground = null)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("tip");
            if (ground != null) Add(new Takbon(ground, 7, 5));
            else AddToClassList("tip--set");
            var body = Ui.Box();
            body.Add(_head = Ui.Box("tip__head", _name = Ui.Text("", "tip__name"), _level = Ui.Text("", "tip__level")).Rubbed(Rub.Small, 61));
            body.Add(_picto.Rubbed(Rub.Small, 62));
            body.Add(_note = Ui.Text("", "tip__note").Rubbed(Rub.Small, 63));
            body.Add(_lines = Ui.Box().Rubbed(Rub.Small, 64));
            Add(body);
            style.opacity = 0;
            this.Show(false);
        }

        public void Attach(VisualElement e, Side side, Action<Tip> fill) => Attach(e, () => side, fill);

        /// <param name="side">자리에 따라 펴는 쪽이 달라지는 것에 쓴다.</param>
        public void Attach(VisualElement e, Func<Side> side, Action<Tip> fill)
        {
            e.RegisterCallback<PointerEnterEvent>(_ => Open(e, side(), fill));
            e.RegisterCallback<PointerLeaveEvent>(_ => { if (_anchor == e) Close(); });
            e.RegisterCallback<DetachFromPanelEvent>(_ => { if (_anchor == e) Close(); });
        }

        public void Open(VisualElement e, Side side, Action<Tip> fill)
        {
            _anchor = e;
            _side = side;
            _fill = fill;
            _timer = 0;
            this.Show(true);
            Refill();
            style.opacity = 0;
        }

        /// <summary>박아 둔 풀이에 적는다.</summary>
        public void Tell(Action<Tip> fill)
        {
            _fill = fill;
            Refill();
            style.opacity = 1;
        }

        public void Close()
        {
            _anchor = null;
            style.opacity = 0;
            this.Show(false);
        }

        void Refill()
        {
            _saidUsed = 0;
            _played = false;
            _name.Set("");
            _level.Set("");
            _note.Set("");
            _fill(this);
            _head.Show(_name.text != "" || _level.text != "");
            _level.Show(_level.text != "");
            _picto.Show(_played);
            _note.Show(_note.text != "");
            for (int i = 0; i < _said.Count; i++) _said[i].Show(i < _saidUsed);
            _lines.Show(_saidUsed > 0);
            // 이름 한 줄뿐이면 가운데에 놓는다
            _head.EnableInClassList("tip__head--only", !_played && _saidUsed == 0 && _note.text == "" && _level.text == "");
            visible = _head.Shown() || _played || _saidUsed > 0;
        }

        public Tip Name(string name, string level = "")
        {
            _name.Set(name);
            _level.Set(level);
            return this;
        }

        /// <summary>규칙을 보여 주는 움직이는 그림. 흰 자국으로만 그리고, 음을 풀이하는 그림에만 그 음의 색을 쓴다.</summary>
        public Tip Play(Scene scene, int tone = 0, bool tinted = false)
        {
            _played = true;
            _picto.Set(scene, tone, tinted);
            return this;
        }

        /// <summary>무엇을 하는지 한 줄로 적는다.</summary>
        public Tip Note(string text)
        {
            _note.Set(text);
            return this;
        }

        /// <summary>이름과 값 한 줄. 표처럼 아래로 쌓인다.</summary>
        public Tip Say(string name, string v)
        {
            if (_saidUsed == _said.Count)
            {
                var l = new Line();
                _lines.Add(l);
                _said.Add(l);
            }
            var line = _said[_saidUsed++];
            line.Name.Set(name);
            line.Value.Set(v);
            return this;
        }

        public void Tick(float dt)
        {
            if (_anchor == null) return;
            // 가려지거나 사라진 요소를 붙들고 있지 않는다
            if (_anchor.panel == null || _anchor.resolvedStyle.display == DisplayStyle.None || _anchor.resolvedStyle.visibility == Visibility.Hidden || _anchor.worldBound.width < 1) { Close(); return; }
            _timer -= dt;
            if (_timer <= 0) { _timer = 0.2f; Refill(); }
            var a = _anchor.worldBound;
            var area = parent.worldBound;
            float w = resolvedStyle.width, h = resolvedStyle.height;
            if (!(w > 0) || !(h >= 2)) return;
            float x, y;
            switch (_side)
            {
                case Side.Left: x = Mathf.Min(a.xMin, Panel != null ? Panel.worldBound.xMin : a.xMin) - w - 30; y = a.center.y - h * 0.5f; break;
                case Side.Right: x = a.xMax + 14; y = a.yMin; break;
                case Side.Below: x = a.center.x - w * 0.5f; y = a.yMax + 12; break;
                default: x = a.center.x - w * 0.5f; y = a.yMin - h - 12; break;
            }
            style.left = Mathf.Clamp(x, 12, Mathf.Max(12, area.width - w - 12));
            style.top = Mathf.Clamp(y, 12, Mathf.Max(12, area.height - h - 12));
            style.opacity = 1;
        }
    }
}
