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

        readonly Label _name, _level, _note, _now, _next;
        readonly Picto _picto = new Picto();
        readonly SignIcon _what = new SignIcon(Sign.Echo, 24);
        readonly VisualElement _head, _change, _arrow, _rows, _lines;
        readonly NeedMark _need = new NeedMark();
        readonly List<Worth> _pool = new List<Worth>();
        readonly List<Line> _said = new List<Line>();
        VisualElement _anchor;
        Side _side;
        Action<Tip> _fill;
        float _timer;
        int _used, _saidUsed;
        bool _played, _changed, _locked;
        Rub _way;

        /// <summary>왼쪽에 펼 때 넘어서야 하는 판. 상점의 다른 칸을 가리지 않는다.</summary>
        public VisualElement Panel;

        public Tip(Texture2D ground)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("tip");
            Add(new Takbon(ground, 7, 5));
            var body = Ui.Box();
            body.Add(_head = Ui.Box("tip__head", _name = Ui.Text("", "tip__name"), _level = Ui.Text("", "tip__level")).Rubbed(Rub.Small, 61));
            body.Add(_picto);
            body.Add(_note = Ui.Text("", "tip__note").Rubbed(Rub.Small, 63));
            body.Add(_change = Ui.Box("tip__change", _what, _now = Ui.Text("", "tip__now"), _arrow = new SignIcon(Sign.Next, 15).Of(Palette.MarkDim), _next = Ui.Text("", "tip__next")));
            body.Add(_rows = Ui.Box("tip__rows"));
            body.Add(_lines = Ui.Box().Rubbed(Rub.Small, 64));
            body.Add(_need);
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

        public void Close()
        {
            _anchor = null;
            style.opacity = 0;
            this.Show(false);
        }

        void Refill()
        {
            _used = _saidUsed = 0;
            _played = _changed = _locked = false;
            _name.Set("");
            _level.Set("");
            _note.Set("");
            _fill(this);
            _head.Show(_name.text != "" || _level.text != "");
            _picto.Show(_played);
            _note.Show(_note.text != "");
            _change.Show(_changed);
            _need.Show(_locked);
            for (int i = 0; i < _pool.Count; i++) _pool[i].Show(i < _used);
            _rows.Show(_used > 0);
            for (int i = 0; i < _said.Count; i++) _said[i].Show(i < _saidUsed);
            _lines.Show(_saidUsed > 0);
            visible = _head.Shown() || _played || _changed || _used > 0 || _saidUsed > 0 || _locked;
        }

        public Tip Name(string name, string level = "")
        {
            _name.Set(name);
            _level.Set(level);
            return this;
        }

        /// <summary>규칙을 보여 주는 움직이는 그림. 그림도 색을 거두고 탁본으로 뜬다. 음의 그림만 그 음의 색을 남긴다.</summary>
        public Tip Play(Scene scene, int tone = 0, bool colored = false)
        {
            _played = true;
            _picto.Set(scene, tone);
            var way = colored ? Rub.Small : Rub.Gray;
            if (_way != way) _picto.Rubbed(_way = way, 62);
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

        /// <summary>지금 값과 다음 값. 다음이 비어 있으면 지금 값만 적는다.</summary>
        public Tip Change(Sign what, string now, string next)
        {
            _changed = true;
            _what.Sign = what;
            _now.Set(now);
            _now.Show(now != "");
            _next.Set(next);
            _next.Show(next != "");
            _arrow.Show(now != "" && next != "");
            return this;
        }

        public Tip Row(Sign what, string v, Color? tint = null, bool barred = false)
        {
            if (_used == _pool.Count)
            {
                var w = new Worth(what, "tip__row", 20);
                _rows.Add(w);
                _pool.Add(w);
            }
            var row = _pool[_used++];
            row.Icon.Sign = what;
            row.Icon.Tint = tint ?? Palette.Paper;
            row.Icon.Barred = barred;
            row.Set(v);
            return this;
        }

        /// <summary>아직 잠겼다. 열리는 때를 보여 준다.</summary>
        public Tip Need(Game g, int stage)
        {
            _locked = true;
            _need.Set(g, stage);
            return this;
        }

        /// <summary>그 계절이 와야 열린다.</summary>
        public Tip Need(int season)
        {
            _locked = true;
            _need.Set(season, 0);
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
