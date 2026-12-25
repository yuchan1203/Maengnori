using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>요소를 짧게 만드는 도구. 기본 스킨이 붙는 Button 대신 직접 만든 누름판을 쓴다.</summary>
    public static class Ui
    {
        public static VisualElement Box(string cls = null, params VisualElement[] kids)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Classes(e, cls);
            foreach (var k in kids) if (k != null) e.Add(k);
            return e;
        }

        public static Label Text(string text, string cls = null)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.enableRichText = true;
            Classes(l, cls);
            return l;
        }

        public static void Classes(VisualElement e, string cls)
        {
            if (string.IsNullOrEmpty(cls)) return;
            foreach (string c in cls.Split(' ')) if (c.Length > 0) e.AddToClassList(c);
        }

        public static void Show(this VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        public static bool Shown(this VisualElement e) => e.style.display != DisplayStyle.None;

        public static void Set(this Label l, string text)
        {
            if (l.text != text) l.text = text;
        }

        public static T Press<T>(this T e, Action act, Func<bool> can = null, bool repeat = false) where T : VisualElement
        {
            e.pickingMode = PickingMode.Position;
            e.AddManipulator(new Presser(act, can, repeat));
            return e;
        }
    }

    /// <summary>누름. 길게 누르면 점점 빠르게 되풀이한다.</summary>
    public sealed class Presser : PointerManipulator
    {
        readonly Action _act;
        readonly Func<bool> _can;
        readonly bool _repeat;
        IVisualElementScheduledItem _timer;
        int _count, _pointer = -1;
        bool _down;

        public Presser(Action act, Func<bool> can, bool repeat)
        {
            _act = act;
            _can = can;
            _repeat = repeat;
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(Down);
            target.RegisterCallback<PointerUpEvent>(Up);
            target.RegisterCallback<PointerCaptureOutEvent>(Out);
            target.RegisterCallback<PointerEnterEvent>(Enter);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(Down);
            target.UnregisterCallback<PointerUpEvent>(Up);
            target.UnregisterCallback<PointerCaptureOutEvent>(Out);
            target.UnregisterCallback<PointerEnterEvent>(Enter);
        }

        void Enter(PointerEnterEvent e) => UiSound.Hover();

        void Fire()
        {
            if (_can != null && !_can())
            {
                if (_count == 0) UiSound.Deny();
                Stop();
                return;
            }
            _count++;
            _act();
        }

        void Down(PointerDownEvent e)
        {
            if (e.button != 0) return;
            // 다른 손가락이 겹쳐 눌러도 앞의 되풀이를 남기지 않는다
            if (_down) Stop();
            _down = true;
            _count = 0;
            _pointer = e.pointerId;
            target.CapturePointer(_pointer);
            e.StopPropagation();
            if (!_repeat) return;
            Fire();
            // 사자마자 칸이 사라져 손을 놓쳤으면 되풀이하지 않는다
            if (_count == 0 || !_down) return;
            _timer = target.schedule.Execute(Repeat).StartingIn(380).Every(75);
        }

        void Repeat()
        {
            int n = _count > 40 ? 4 : _count > 15 ? 2 : 1;
            for (int i = 0; i < n && _down; i++) Fire();
        }

        void Stop()
        {
            _down = false;
            _timer?.Pause();
            _timer = null;
            // 살 수 없어 그만둘 때도 붙든 포인터를 놓는다. 쥐고 있으면 다음 클릭이 모두 이 칸으로 온다
            int p = _pointer;
            _pointer = -1;
            if (p >= 0 && target.HasPointerCapture(p)) target.ReleasePointer(p);
        }

        void Up(PointerUpEvent e)
        {
            // 왼쪽을 누른 채 다른 단추를 뗀 것은 놓은 것이 아니다
            if (!_down || (e.pressedButtons & 1) != 0) return;
            bool inside = target.worldBound.Contains(e.position);
            Stop();
            e.StopPropagation();
            if (!_repeat && inside) Fire();
        }

        void Out(PointerCaptureOutEvent e) => Stop();
    }

    /// <summary>흐려지며 사라지는 동안 눌리지도, 뒤의 호수를 가리지도 않게 하는 문.</summary>
    public sealed class PickGate
    {
        readonly VisualElement _root;
        readonly List<VisualElement> _shut = new List<VisualElement>();
        public bool Open { get; private set; } = true;

        public PickGate(VisualElement root) => _root = root;

        public void Set(bool open)
        {
            if (Open == open) return;
            Open = open;
            if (!open) { Shut(_root); return; }
            foreach (var e in _shut) e.pickingMode = PickingMode.Position;
            _shut.Clear();
        }

        void Shut(VisualElement e)
        {
            if (e.pickingMode == PickingMode.Position)
            {
                // 누른 채로 닫히면 되풀이도 여기서 끝난다
                if (e.HasPointerCapture(PointerId.mousePointerId)) e.ReleasePointer(PointerId.mousePointerId);
                e.pickingMode = PickingMode.Ignore;
                _shut.Add(e);
            }
            for (int i = 0; i < e.hierarchy.childCount; i++) Shut(e.hierarchy[i]);
        }
    }

    /// <summary>화면 소리로 가는 길. AudioDirector가 채운다.</summary>
    public static class UiSound
    {
        public static Action<string> Play;
        /// <summary>악보에 적은 음 하나를 바로 들려준다.</summary>
        public static Action<int> Note;
        static float _last;
        public static void Hover()
        {
            if (Time.unscaledTime - _last < 0.04f) return;
            _last = Time.unscaledTime;
            Play?.Invoke("hover");
        }
        public static void Click() => Play?.Invoke("click");
        public static void Deny() => Play?.Invoke("deny");
        public static void Open() => Play?.Invoke("open");
        public static void Close() => Play?.Invoke("close");
    }

    public static class Ink
    {
        public static readonly Color Paper = Palette.Paper, Gold = Palette.Gold;
        public static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }

    // ─── 그려 넣는 부품 ───────────────────────────────────────────────

    /// <summary>글 뒤에 번지는 먹. 가장자리로 갈수록 물에 풀린다.</summary>
    public sealed class InkWash : VisualElement
    {
        const int Nx = 18, Ny = 8;
        Color _c;

        public InkWash(Color c)
        {
            _c = c;
            pickingMode = PickingMode.Ignore;
            AddToClassList("wash");
            generateVisualContent += Draw;
        }

        public Color Tint
        {
            get => _c;
            set { if (_c != value) { _c = value; MarkDirtyRepaint(); } }
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height;
            if (w < 2 || h < 2) return;
            // 선형 색 공간에서 옅은 먹은 눈에 거의 보이지 않아 가운데만 네모나게 뭉친다. 눈에 고르게 번지도록 되짚는다
            // 흰 종이빛은 거꾸로 조금만 섞여도 도드라지므로 반대로 되짚는다
            bool light = _c.grayscale > 0.5f;
            float k = light ? Mathf.Pow(_c.a, 1 / 2.2f) : 1 - Mathf.Pow(1 - _c.a, 1 / 2.2f);
            var m = ctx.Allocate((Nx + 1) * (Ny + 1), Nx * Ny * 6);
            for (int y = 0; y <= Ny; y++)
            for (int x = 0; x <= Nx; x++)
            {
                float u = x * 2f / Nx - 1, v = y * 2f / Ny - 1;
                float a = Mathf.SmoothStep(0, 1, (1 - Mathf.Abs(u)) / 0.6f) * Mathf.SmoothStep(0, 1, (1 - Mathf.Abs(v)) / 0.8f);
                a = light ? Mathf.Pow(k * a, 2.2f) : 1 - Mathf.Pow(1 - k * a, 2.2f);
                m.SetNextVertex(new Vertex { position = new Vector3((u * 0.5f + 0.5f) * w, (v * 0.5f + 0.5f) * h, Vertex.nearZ), tint = new Color(_c.r, _c.g, _c.b, a) });
            }
            for (int y = 0; y < Ny; y++)
            for (int x = 0; x < Nx; x++)
            {
                int i = y * (Nx + 1) + x;
                m.SetNextIndex((ushort)i);
                m.SetNextIndex((ushort)(i + 1));
                m.SetNextIndex((ushort)(i + Nx + 1));
                m.SetNextIndex((ushort)(i + 1));
                m.SetNextIndex((ushort)(i + Nx + 2));
                m.SetNextIndex((ushort)(i + Nx + 1));
            }
        }
    }

    /// <summary>아래에 더 있다는 표시. 목록의 끝이 어둠에 잠기듯 스러진다.</summary>
    public sealed class FadeDown : VisualElement
    {
        const int N = 6;

        public FadeDown()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("more");
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height;
            if (w < 2 || h < 2) return;
            var m = ctx.Allocate((N + 1) * 2, N * 6);
            for (int i = 0; i <= N; i++)
            {
                float y = i / (float)N;
                // 반쯤 잘린 칸이 화살표와 겹쳐 읽히지 않게 아래 절반은 거의 덮는다
                var c = Ink.A(Palette.Ground, 0.985f * Mathf.SmoothStep(0, 1, y * 1.7f));
                m.SetNextVertex(new Vertex { position = new Vector3(0, y * h, Vertex.nearZ), tint = c });
                m.SetNextVertex(new Vertex { position = new Vector3(w, y * h, Vertex.nearZ), tint = c });
            }
            for (int i = 0; i < N; i++)
            {
                int k = i * 2;
                m.SetNextIndex((ushort)k); m.SetNextIndex((ushort)(k + 1)); m.SetNextIndex((ushort)(k + 2));
                m.SetNextIndex((ushort)(k + 1)); m.SetNextIndex((ushort)(k + 3)); m.SetNextIndex((ushort)(k + 2));
            }
            var p = ctx.painter2D;
            p.lineWidth = 2;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.strokeColor = Palette.Mark;
            p.BeginPath();
            p.MoveTo(new Vector2(w * 0.5f - 7, h - 17));
            p.LineTo(new Vector2(w * 0.5f, h - 11));
            p.LineTo(new Vector2(w * 0.5f + 7, h - 17));
            p.Stroke();
        }
    }

    /// <summary>맥. 두 소리가 겹쳐 커졌다 작아졌다 하는 맥놀이의 파형 그대로다. 모인 만큼 굵게 긋고, 세 배까지 모을 수 있어 세 마디다.</summary>
    public sealed class PulseWave : VisualElement
    {
        const float Pad = 6;
        static readonly Vector2[] Line = new Vector2[420];
        float _v, _fever, _t, _spend;

        public PulseWave()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <param name="spend">손을 댄 악기가 쓸 맥. 그만큼이 끝에서 가늘게 깜박인다.</param>
        public void Set(float v, float fever, float t, float spend = 0)
        {
            _v = v;
            _spend = spend;
            _fever = fever;
            _t = t;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width - Pad * 2, h = contentRect.height;
            if (w < 40) return;
            var p = ctx.painter2D;
            bool hot = _fever > 0;
            float mid = h * 0.5f, amp = h * (hot ? 0.46f : 0.39f), full = hot ? _fever : Mathf.Clamp01(_v / 3f);
            // 폭이 달라져도 물결의 촘촘함은 같다
            float turns = Mathf.PI * 2 * w / 36, apart = Mathf.PI * 6;
            int n = Mathf.Min(Line.Length - 1, Mathf.CeilToInt(w / 2f));
            float a0 = _t * (hot ? 9 : 2.6f), b0 = _t * (hot ? 7 : 2.0f);
            for (int i = 0; i <= n; i++)
            {
                float x = i / (float)n, y = (Mathf.Sin(x * (turns + apart * 0.5f) - a0) + Mathf.Sin(x * (turns - apart * 0.5f) - b0)) * 0.5f;
                Line[i] = new Vector2(Pad + x * w, mid + y * amp * Mathf.Min(1, 0.35f + 6 * Mathf.Min(x, 1 - x)));
            }
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            void Wave(float from, float to, Color c, float wide)
            {
                int a = Mathf.RoundToInt(from * n), b = Mathf.RoundToInt(to * n);
                if (b - a < 1) return;
                p.lineWidth = wide;
                p.strokeColor = c;
                p.BeginPath();
                p.MoveTo(Line[a]);
                for (int i = a + 1; i <= b; i++) p.LineTo(Line[i]);
                p.Stroke();
            }
            float keep = full;
            if (_spend > 0 && !hot)
            {
                // 모자라면 더 채워야 할 만큼까지 보인다
                keep = _v >= _spend ? (_v - _spend) / 3 : full;
                float blink = 0.5f + 0.5f * Mathf.Sin(_t * 7);
                Wave(keep, Mathf.Max(full, _spend / 3), Color.Lerp(Palette.MarkFaint, Palette.Mark, blink), 2);
            }
            Wave(0, keep, Palette.Mark, 3.6f);
            Wave(Mathf.Max(full, _spend > 0 && !hot ? _spend / 3 : 0), 1, Palette.MarkFaint, 1.5f);
            for (int i = 1; i <= 3; i++)
            {
                bool on = _v >= i - 0.001f;
                p.lineWidth = on ? 2.6f : 1.6f;
                p.strokeColor = on ? Palette.Mark : Palette.MarkFaint;
                p.BeginPath();
                p.MoveTo(new Vector2(Pad + w * i / 3f, 2));
                p.LineTo(new Vector2(Pad + w * i / 3f, h - 2));
                p.Stroke();
            }
        }
    }

    /// <summary>붓길 도안의 작은 그림.</summary>
    public sealed class PatternIcon : VisualElement
    {
        System.Collections.Generic.List<Stroke> _strokes;
        public bool On;
        /// <summary>아직 아무것도 간직하지 않은 칸.</summary>
        public bool Vacant;

        public PatternIcon()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("pat__icon");
            generateVisualContent += Draw;
        }

        public void Set(System.Collections.Generic.List<Stroke> s, bool on)
        {
            _strokes = s;
            On = on;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            float s = contentRect.width;
            if (s < 4) return;
            var p = ctx.painter2D;
            var c = contentRect.size * 0.5f;
            float r = s * 0.47f;
            if (Vacant)
            {
                p.lineCap = LineCap.Round;
                p.lineWidth = 1.4f;
                p.strokeColor = Palette.MarkDim;
                for (int i = 0; i < 14; i++)
                {
                    float a = i * 360f / 14;
                    p.BeginPath();
                    p.Arc(c, r, a, a + 13);
                    p.Stroke();
                }
                p.lineWidth = 2f;
                p.BeginPath();
                p.MoveTo(c - new Vector2(r * 0.30f, 0));
                p.LineTo(c + new Vector2(r * 0.30f, 0));
                p.MoveTo(c - new Vector2(0, r * 0.30f));
                p.LineTo(c + new Vector2(0, r * 0.30f));
                p.Stroke();
                return;
            }
            p.lineWidth = 1f;
            p.strokeColor = On ? Palette.MarkDim : Palette.MarkFaint;
            p.BeginPath();
            p.Arc(c, r, 0, 360);
            p.Stroke();
            Color ink = On ? Palette.Ground : Palette.Mark;
            if (_strokes == null || _strokes.Count == 0)
            {
                p.fillColor = Ink.A(ink, 0.8f);
                var rng = new Rng(5);
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 2.4f, d = Mathf.Sqrt((i + 0.6f) / 16f) * r * 0.86f;
                    p.BeginPath();
                    p.Arc(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d, 1.7f, 0, 360);
                    p.Fill();
                }
                return;
            }
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.lineWidth = _strokes.Count > 9 ? 1.6f : 2.6f;
            p.strokeColor = ink;
            foreach (var k in _strokes)
            {
                if (k.Count < 2) continue;
                p.BeginPath();
                for (int i = 0; i < k.Count; i++)
                {
                    // 화면은 아래가 +이므로 세로를 뒤집는다
                    var q = c + new Vector2(k.x[i], -k.y[i]) * r;
                    if (i == 0) p.MoveTo(q);
                    else p.LineTo(q);
                }
                if (k.closed) p.ClosePath();
                p.Stroke();
            }
        }
    }

    /// <summary>
    /// 소리의 크기를 고르는 줄. 흰 칸을 끌어 올리면 줄이 그만큼 길게, 크게 떤다. 칸 위의 줄은 가만히 있다.
    /// 만지는 동안과 그 뒤 잠깐만 움직인다.
    /// </summary>
    public sealed class VolumeString : VisualElement
    {
        const float Knob = 46, Step = 0.05f, Ring = 1.4f;

        readonly Action<float> _changed;
        readonly VisualElement _line, _knob;
        readonly Label _text;
        readonly int _seed;
        float _v, _t, _ring;
        bool _held;

        public VolumeString(Action<float> changed, int seed)
        {
            _changed = changed;
            _seed = seed;
            AddToClassList("string");
            Add(_line = Ui.Box("fill"));
            _line.generateVisualContent += Draw;
            Add(_knob = Ui.Box("string__knob", _text = Ui.Text("")));
            _knob.style.height = Knob;
            RegisterCallback<GeometryChangedEvent>(_ => Set(_v));
            RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) return; this.CapturePointer(e.pointerId); _held = true; Move(e.localPosition.y); e.StopPropagation(); });
            RegisterCallback<PointerMoveEvent>(e => { if (this.HasPointerCapture(e.pointerId)) Move(e.localPosition.y); });
            RegisterCallback<PointerUpEvent>(e => { if (!this.HasPointerCapture(e.pointerId) || (e.pressedButtons & 1) != 0) return; this.ReleasePointer(e.pointerId); UiSound.Click(); });
            RegisterCallback<PointerCaptureOutEvent>(e => _held = false);
        }

        float Reach => Mathf.Max(1, contentRect.height - Knob - 8);

        public void Set(float v)
        {
            _v = v;
            _text.Set(Core.Num.Percent(v));
            _knob.style.top = 4 + (1 - v) * Reach;
            _line.MarkDirtyRepaint();
        }

        void Move(float y)
        {
            float v = Mathf.Clamp01(Mathf.Round((1 - (y - 4 - Knob * 0.5f) / Reach) / Step) * Step);
            _ring = Ring;
            if (Mathf.Approximately(v, _v)) return;
            _changed(v);
            Set(v);
        }

        /// <param name="still">움직임을 줄인다. 떠는 모양만 남긴다.</param>
        public void Tick(float dt, bool still)
        {
            if (_held) _ring = Ring;
            if (_ring <= 0 || still) return;
            _ring -= dt;
            _t += dt * Mathf.Clamp01(_ring);
            _line.MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height, top = 4 + (1 - _v) * Reach, low = top + Knob, x = w * 0.5f;
            if (h < 40) return;
            var p = ctx.painter2D;
            p.strokeColor = Palette.MarkFaint;
            p.lineWidth = 1.4f;
            if (top > 12)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(x, 5));
                p.LineTo(new Vector2(x, top));
                p.Stroke();
            }
            float len = h - 5 - low;
            if (len < 3) return;
            // 두 끝을 매어 둔 줄이라 가운데가 가장 크게 떤다
            float swing = (3 + 21 * _v) * Mathf.Cos(_t * 34 + _seed), turns = Mathf.Max(1, Mathf.Round(len / 34));
            p.strokeColor = Palette.Mark;
            p.lineWidth = 2.6f;
            p.BeginPath();
            const int N = 64;
            for (int i = 0; i <= N; i++)
            {
                float k = i / (float)N;
                var at = new Vector2(x + swing * Mathf.Sin(k * turns * Mathf.PI) * Mathf.Sin(Mathf.Min(1, k * 6) * Mathf.PI * 0.5f), low + len * k);
                if (i == 0) p.MoveTo(at);
                else p.LineTo(at);
            }
            p.Stroke();
        }
    }
}
