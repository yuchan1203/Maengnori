using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Maengnori.UI
{
    /// <summary>왼쪽 아래에 쌓이는 알림. 한 줄 글로 적는다. 세 줄까지만 보이고 나머지는 기다린다.</summary>
    public sealed class ToastList : VisualElement
    {
        const float FadeSeconds = 0.35f;
        const string Keep = "toast--keep";

        readonly Queue<VisualElement> _wait = new Queue<VisualElement>();
        readonly List<(VisualElement e, float until)> _live = new List<(VisualElement, float)>();
        // 줄마다 뜨지 않고 통째로 뜬다. 필터 하나마다 그림 한 장을 따로 그린다
        readonly VisualElement _lines;
        readonly InkWash _wash;
        static readonly Color Night = Ink.A(Palette.Shade, 0.86f), Noon = Ink.A(Palette.Leaf, 0.92f);
        float _t, _gap, _shown = 1;

        public ToastList()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("toasts");
            // 먹은 줄마다 깔지 않고 한 장으로 깐다. 아랫줄의 먹이 윗줄의 글을 덮지 않는다
            _wash = new InkWash(Night);
            _wash.AddToClassList("toasts__wash");
            Add(_wash);
            Add(_lines = Ui.Box("toasts__in").Rubbed(Rub.Small, 70));
        }

        /// <param name="mark">글 앞에 놓는 그림. 어느 음의 일인지 알릴 때 쓴다.</param>
        /// <param name="keep">계절이 바뀌어도 지우지 않는다. 다른 데서는 알리지 않는 일에 쓴다.</param>
        public void Push(string text, VisualElement mark = null, bool keep = false)
        {
            if (_wait.Count > 12) return;
            mark?.AddToClassList("toast__mark");
            var e = Ui.Box("toast", mark, Ui.Text(text, "toast__text"));
            if (keep) e.AddToClassList(Keep);
            _wait.Enqueue(e);
        }

        /// <summary>해가 떠 있는 동안에는 흰 종이에 먹으로 적는다.</summary>
        public void Day(bool on)
        {
            EnableInClassList("day", on);
            _wash.Tint = on ? Noon : Night;
        }

        public void ClearAll()
        {
            _wait.Clear();
            _lines.Clear();
            _live.Clear();
        }

        /// <summary>계절이 바뀐다. 비석이 이미 알린 것은 지우고, 막을 마치는 동안 쌓인 업적은 남겨 둔다.</summary>
        public void Turn()
        {
            var kept = new List<VisualElement>();
            foreach (var (e, _) in _live) kept.Add(e);
            kept.AddRange(_wait);
            ClearAll();
            foreach (var e in kept)
            {
                if (!e.ClassListContains(Keep)) continue;
                e.RemoveFromClassList("toast--in");
                _wait.Enqueue(e);
            }
        }

        /// <param name="hold">창이나 이야기가 떴다. 떠 있던 것도 거두어 두었다가, 닫힌 뒤에 남은 동안을 마저 보인다.</param>
        public void Tick(float dt, bool hold)
        {
            float was = _shown;
            _shown = Mathf.MoveTowards(_shown, hold ? 0 : 1, dt / FadeSeconds);
            if (was != _shown)
            {
                style.opacity = _shown;
                this.Show(_shown > 0);
            }
            if (hold) return;
            EnableInClassList("toasts--any", _live.Count > 1 || _live.Count == 1 && _live[0].until - _t > 0.4f);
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
            if (_wait.Count == 0 || _live.Count >= 3 || _gap > 0) return;
            _gap = 0.28f;
            var e = _wait.Dequeue();
            _lines.Add(e);
            e.schedule.Execute(() => e.AddToClassList("toast--in")).StartingIn(16);
            _live.Add((e, _t + (_wait.Count > 3 ? 3.2f : 5.2f)));
        }
    }

    /// <summary>호수 위에서 떠오르는 짧은 글.</summary>
    public sealed class FloatLayer : VisualElement
    {
        /// <summary>카메라 뒤의 점은 화면 반대편에 뒤집혀 나오므로 그리지 않는다.</summary>
        public static bool Behind(Camera cam, Vector3 at) => Vector3.Dot(at - cam.transform.position, cam.transform.forward) < 0.1f;

        sealed class F
        {
            public VisualElement Box, Wash;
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
                var f = _all[i] = new F { L = Ui.Text("", "float__text"), Wash = new InkWash(Ink.A(Palette.Shade, 0.72f)) };
                f.Wash.AddToClassList("float__wash");
                Add(f.Box = Ui.Box("float", Ui.Box("float__in", f.Wash, f.L)));
                f.Box.Show(false);
            }
        }

        /// <param name="key">같은 이름의 것이 아직 떠 있으면 새로 띄우지 않고 그것을 바꾼다. 잇달아 나와도 겹쳐 쓰이지 않는다.</param>
        public void Pop(Vector3 at, string text, float size = 20, float life = 1.1f, string key = null)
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
            f.L.style.fontSize = size;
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
