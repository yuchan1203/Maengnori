using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Maengnori.UI
{
    /// <summary>왼쪽 아래에 쌓이는 알림. 그림 한두 개와 수로 적는다. 세 개까지만 보이고 나머지는 기다린다.</summary>
    public sealed class ToastList : VisualElement
    {
        struct Item { public Color Color; public VisualElement[] Bits; }

        readonly Queue<Item> _wait = new Queue<Item>();
        readonly List<(VisualElement e, float until)> _live = new List<(VisualElement, float)>();
        float _t, _gap;

        public ToastList()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("toasts");
        }

        public void Push(Color color, params VisualElement[] bits)
        {
            if (_wait.Count > 12) return;
            _wait.Enqueue(new Item { Color = color, Bits = bits });
        }

        /// <summary>알림에 넣는 그림 하나.</summary>
        public static VisualElement Pic(VisualElement icon) => Ui.Box("toast__pic", icon);
        public static VisualElement Pic(Sign sign, Color c, bool barred = false) => Pic(new SignIcon(sign) { Barred = barred }.Of(c));
        public static VisualElement Num(string v) => Ui.Text(v, "toast__v");

        public void ClearAll()
        {
            _wait.Clear();
            foreach (var l in _live) l.e.RemoveFromHierarchy();
            _live.Clear();
        }

        public void Tick(float dt, bool hold)
        {
            _t += dt;
            _gap -= dt;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                float left = _live[i].until - _t;
                if (left < 0.4f) _live[i].e.RemoveFromClassList("toast--in");
                if (left > 0) continue;
                _live[i].e.RemoveFromHierarchy();
                _live.RemoveAt(i);
            }
            if (hold || _wait.Count == 0 || _live.Count >= 3 || _gap > 0) return;
            _gap = 0.28f;
            var it = _wait.Dequeue();
            var e = Ui.Box("toast", it.Bits);
            e.style.borderLeftColor = it.Color;
            Add(e);
            e.schedule.Execute(() => e.AddToClassList("toast--in")).StartingIn(16);
            _live.Add((e, _t + (_wait.Count > 3 ? 2.8f : 4.4f)));
        }
    }

    /// <summary>호수 위에서 떠오르는 그림과 수.</summary>
    public sealed class FloatLayer : VisualElement
    {
        /// <summary>카메라 뒤의 점은 화면 반대편에 뒤집혀 나오므로 그리지 않는다.</summary>
        public static bool Behind(Camera cam, Vector3 at) => Vector3.Dot(at - cam.transform.position, cam.transform.forward) < 0.1f;

        sealed class F
        {
            public VisualElement Box, Wash;
            public SignIcon Icon;
            public Label L;
            public Vector3 At;
            public string Key;
            public float Age = 99, Life = 1, Rise;
        }

        readonly F[] _all = new F[28];
        int _next;

        public FloatLayer()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            for (int i = 0; i < _all.Length; i++)
            {
                var f = _all[i] = new F { L = Ui.Text("", "float__text"), Icon = new SignIcon(Sign.Echo, 20), Wash = new InkWash(Ink.A(Palette.Shade, 0.72f)) };
                f.Wash.AddToClassList("float__wash");
                Add(f.Box = Ui.Box("float", Ui.Box("float__in", f.Wash, f.Icon, f.L)));
                f.Box.Show(false);
            }
        }

        public void Pop(Vector3 at, string text, Color c, float size = 19, float life = 1.1f) => Pop(at, null, text, c, size, life);

        /// <param name="key">같은 이름의 것이 아직 떠 있으면 새로 띄우지 않고 그것을 바꾼다. 잇달아 나와도 겹쳐 쓰이지 않는다.</param>
        public void Pop(Vector3 at, Sign? sign, string text, Color c, float size = 19, float life = 1.1f, string key = null, bool barred = false)
        {
            var f = key == null ? null : Array.Find(_all, o => o.Key == key && o.Age < o.Life);
            if (f == null)
            {
                f = _all[_next];
                _next = (_next + 1) % _all.Length;
            }
            f.Key = key;
            f.At = at;
            f.Age = 0;
            f.Life = life;
            f.Rise = 46 + size;
            f.L.text = text;
            f.L.style.color = c;
            f.L.style.fontSize = size;
            f.L.Show(text != "");
            f.Icon.Show(sign.HasValue);
            if (sign.HasValue)
            {
                f.Icon.Sign = sign.Value;
                f.Icon.Tint = c;
                f.Icon.Barred = barred;
                f.Icon.style.width = f.Icon.style.height = size * 1.25f;
            }
            f.Wash.Show(size >= 22);
            f.Box.Show(true);
        }

        public void ClearAll()
        {
            foreach (var f in _all)
            {
                f.Age = f.Life;
                f.Box.Show(false);
            }
        }

        public void Tick(float dt, Camera cam)
        {
            foreach (var f in _all)
            {
                if (f.Age >= f.Life) continue;
                f.Age += dt;
                if (f.Age >= f.Life) { f.Box.Show(false); continue; }
                float t = f.Age / f.Life, e = 1 - (1 - t) * (1 - t);
                if (Behind(cam, f.At)) { f.Box.style.opacity = 0; continue; }
                var p = RuntimePanelUtils.CameraTransformWorldToPanel(panel, f.At, cam);
                f.Box.style.left = p.x;
                f.Box.style.top = p.y - 24 - e * f.Rise;
                f.Box.style.opacity = Mathf.Clamp01((1 - t) * 2.4f) * Mathf.Clamp01(t * 14);
                f.Box.style.scale = new Scale(Vector3.one * (1 + 0.35f * Mathf.Exp(-f.Age * 14)));
            }
        }
    }
}
