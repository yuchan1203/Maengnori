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

        public static VisualElement Button(string text, string cls, Action act, Func<bool> can = null)
        {
            var b = Box("btn " + cls, Text(text));
            return b.Press(act, can);
        }

        /// <summary>앞말의 받침에 맞는 조사를 고른다. 은/는, 이/가, 을/를.</summary>
        public static string Josa(string word, string closed, string open)
        {
            int c = word.Length == 0 ? -1 : word[word.Length - 1] - 0xAC00;
            return c >= 0 && c < 11172 && c % 28 != 0 ? closed : open;
        }

        static readonly string[] First = { "", "첫", "둘", "셋", "넷", "다섯", "여섯", "일곱", "여덟", "아홉" };
        static readonly string[] Unit = { "", "한", "두", "세", "네", "다섯", "여섯", "일곱", "여덟", "아홉" };
        static readonly string[] Ten = { "", "열", "스물", "서른", "마흔", "쉰", "예순", "일흔", "여든", "아흔" };

        public static string Ordinal(int n)
        {
            if (n <= 0) return "첫째";
            if (n < 10) return First[n] + "째";
            if (n >= 100) return n + "번째";
            if (n == 20) return "스무째";
            return Ten[n / 10] + (n % 10 == 0 ? "" : Unit[n % 10]) + "째";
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
            _down = true;
            _count = 0;
            _pointer = e.pointerId;
            target.CapturePointer(_pointer);
            e.StopPropagation();
            if (!_repeat) return;
            Fire();
            if (_count == 0) return;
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
            float k = 1 - Mathf.Pow(1 - _c.a, 1 / 2.2f);
            var m = ctx.Allocate((Nx + 1) * (Ny + 1), Nx * Ny * 6);
            for (int y = 0; y <= Ny; y++)
            for (int x = 0; x <= Nx; x++)
            {
                float u = x * 2f / Nx - 1, v = y * 2f / Ny - 1;
                float a = Mathf.SmoothStep(0, 1, (1 - Mathf.Abs(u)) / 0.6f) * Mathf.SmoothStep(0, 1, (1 - Mathf.Abs(v)) / 0.8f);
                a = 1 - Mathf.Pow(1 - k * a, 2.2f);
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

    /// <summary>붓으로 그은 듯 끝이 가늘어지는 선.</summary>
    public sealed class BrushRule : VisualElement
    {
        readonly Color _c;
        public BrushRule(Color c)
        {
            _c = c;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height;
            if (w < 2) return;
            var p = ctx.painter2D;
            p.fillColor = _c;
            p.BeginPath();
            float y = h * 0.5f;
            p.MoveTo(new Vector2(0, y - 1.1f));
            p.BezierCurveTo(new Vector2(w * 0.25f, y - 1.9f), new Vector2(w * 0.6f, y - 0.4f), new Vector2(w, y));
            p.BezierCurveTo(new Vector2(w * 0.6f, y + 0.7f), new Vector2(w * 0.25f, y + 1.3f), new Vector2(0, y + 1.0f));
            p.ClosePath();
            p.Fill();
        }
    }

    /// <summary>음마다 색과 모양이 다른 연꽃.</summary>
    public sealed class LotusIcon : VisualElement
    {
        readonly int _tone;
        bool _lit = true;

        public LotusIcon(int tone)
        {
            _tone = tone;
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            generateVisualContent += Draw;
        }

        public bool Lit
        {
            get => _lit;
            set { if (_lit != value) { _lit = value; MarkDirtyRepaint(); } }
        }

        void Draw(MeshGenerationContext ctx)
        {
            float s = Mathf.Min(contentRect.width, contentRect.height);
            if (s < 4) return;
            var p = ctx.painter2D;
            var shape = Palette.ToneShapes[_tone];
            Color c = _lit ? Palette.Tones[_tone] : Ink.A(Palette.Paper, 0.25f);
            var root = new Vector2(contentRect.width * 0.5f, contentRect.height * 0.80f);
            float len = s * 0.62f * shape.x, wid = s * 0.155f * shape.y;
            float[] ang = { -74, 74, -46, 46, -21, 21, 0 };
            for (int i = 0; i < ang.Length; i++)
            {
                float a = ang[i] * Mathf.Deg2Rad * Mathf.Lerp(0.75f, 1.05f, shape.z);
                float l = len * (Mathf.Abs(ang[i]) > 60 ? 0.80f : Mathf.Abs(ang[i]) > 30 ? 0.94f : 1);
                var dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
                var side = new Vector2(-dir.y, dir.x) * wid;
                var tip = root + dir * l;
                float bulge = Mathf.Lerp(0.62f, 0.42f, shape.w);
                p.BeginPath();
                p.MoveTo(root);
                p.BezierCurveTo(root + dir * l * 0.25f + side * 1.15f, root + dir * l * bulge + side * 1.25f, tip);
                p.BezierCurveTo(root + dir * l * bulge - side * 1.25f, root + dir * l * 0.25f - side * 1.15f, root);
                p.ClosePath();
                float k = 0.52f + 0.48f * (i / (float)(ang.Length - 1));
                p.fillColor = new Color(c.r * k, c.g * k, c.b * k, c.a);
                p.Fill();
                p.strokeColor = Ink.A(Palette.Outline, 0.55f);
                p.lineWidth = 1f;
                p.Stroke();
            }
        }
    }

    public enum GlyphKind { Brush, Sky, Still, Feat, Gear, Hand }

    public sealed class Glyph : VisualElement
    {
        readonly GlyphKind _kind;
        public Color Tint = Palette.Paper;

        public Glyph(GlyphKind kind, float size = 30)
        {
            _kind = kind;
            pickingMode = PickingMode.Ignore;
            style.width = size;
            style.height = size;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            float s = contentRect.width / 30f;
            var p = ctx.painter2D;
            p.strokeColor = Tint;
            p.fillColor = Tint;
            p.lineWidth = 1.8f * s;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            Vector2 V(float x, float y) => new Vector2(x, y) * s;
            void Dot(float x, float y, float r)
            {
                p.BeginPath();
                p.Arc(V(x, y), r * s, 0, 360);
                p.Fill();
            }
            void Line(float a, float b, float c, float d)
            {
                p.BeginPath();
                p.MoveTo(V(a, b));
                p.LineTo(V(c, d));
                p.Stroke();
            }
            switch (_kind)
            {
                case GlyphKind.Brush:
                    Line(24, 5, 15.5f, 14.5f);
                    p.BeginPath();
                    p.MoveTo(V(16.8f, 12.2f));
                    p.BezierCurveTo(V(19, 16), V(14, 20), V(8, 22));
                    p.BezierCurveTo(V(9, 17), V(11, 12.5f), V(16.8f, 12.2f));
                    p.Fill();
                    p.BeginPath();
                    p.MoveTo(V(5, 26));
                    p.BezierCurveTo(V(11, 23.5f), V(17, 28), V(25, 24.5f));
                    p.Stroke();
                    break;
                case GlyphKind.Sky:
                    float[] q = { 4, 9, 9.5f, 7.5f, 14, 10.5f, 17, 14.5f, 16, 21, 23.5f, 23, 25.5f, 16 };
                    p.lineWidth = 1f * s;
                    p.strokeColor = Ink.A(Tint, 0.55f);
                    p.BeginPath();
                    p.MoveTo(V(q[0], q[1]));
                    for (int i = 1; i < 7; i++) p.LineTo(V(q[i * 2], q[i * 2 + 1]));
                    p.LineTo(V(q[6], q[7]));
                    p.Stroke();
                    for (int i = 0; i < 7; i++) Dot(q[i * 2], q[i * 2 + 1], 1.9f);
                    break;
                case GlyphKind.Still:
                    p.BeginPath();
                    p.Arc(V(15, 15), 10.5f * s, 40, 320);
                    p.Stroke();
                    p.lineWidth = 1.1f * s;
                    p.BeginPath();
                    p.Arc(V(15, 15), 6 * s, 60, 300);
                    p.Stroke();
                    Dot(15, 15, 2.2f);
                    break;
                case GlyphKind.Feat:
                    p.BeginPath();
                    p.Arc(V(15, 12), 7.5f * s, 0, 360);
                    p.Stroke();
                    Line(11, 18.5f, 9, 26);
                    Line(19, 18.5f, 21, 26);
                    Dot(15, 12, 2.6f);
                    break;
                case GlyphKind.Gear:
                    for (int i = 0; i < 3; i++)
                    {
                        float y = 8 + i * 7, x = i == 1 ? 19 : 11;
                        Line(5, y, 25, y);
                        Dot(x, y, 3f);
                    }
                    break;
                case GlyphKind.Hand:
                    p.BeginPath();
                    p.Arc(V(15, 15), 4 * s, 0, 360);
                    p.Fill();
                    p.lineWidth = 1.2f * s;
                    p.BeginPath();
                    p.Arc(V(15, 15), 10 * s, 0, 360);
                    p.Stroke();
                    break;
            }
        }
    }

    /// <summary>기예마다 하나씩 있는 그림. 이름을 읽지 않아도 무엇이 자라는지 알게 한다.</summary>
    public sealed class ArtGlyph : VisualElement
    {
        readonly ArtId _art;

        public ArtGlyph(ArtId art)
        {
            _art = art;
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            float s = Mathf.Min(contentRect.width, contentRect.height) / 30f;
            if (s < 0.2f) return;
            var p = ctx.painter2D;
            Color ink = Palette.Paper;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            Vector2 V(float x, float y) => new Vector2(x, y) * s;
            void Pen(float width, float alpha = 1)
            {
                p.lineWidth = width * s;
                p.strokeColor = p.fillColor = Ink.A(ink, alpha);
            }
            void Dot(float x, float y, float r)
            {
                p.BeginPath();
                p.Arc(V(x, y), r * s, 0, 360);
                p.Fill();
            }
            void Line(float a, float b, float c, float d)
            {
                p.BeginPath();
                p.MoveTo(V(a, b));
                p.LineTo(V(c, d));
                p.Stroke();
            }
            void Arc(float x, float y, float rx, float ry, float from, float to)
            {
                p.BeginPath();
                for (int i = 0; i <= 28; i++)
                {
                    float a = Mathf.Lerp(from, to, i / 28f) * Mathf.Deg2Rad;
                    var at = V(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry);
                    if (i == 0) p.MoveTo(at); else p.LineTo(at);
                }
                p.Stroke();
            }
            switch (_art)
            {
                case ArtId.Clear: // 작은 종과 맑게 번지는 소리
                    Pen(1.6f);
                    p.BeginPath();
                    p.MoveTo(V(8.5f, 20.5f));
                    p.BezierCurveTo(V(11, 17.5f), V(9.2f, 8), V(15, 8));
                    p.BezierCurveTo(V(20.8f, 8), V(19, 17.5f), V(21.5f, 20.5f));
                    p.ClosePath();
                    p.Stroke();
                    Dot(15, 5.6f, 1.5f);
                    Dot(15, 23.6f, 1.7f);
                    Pen(1.3f, 0.6f);
                    Arc(15, 14, 11.5f, 10.5f, -32, 24);
                    Arc(15, 14, 11.5f, 10.5f, 156, 212);
                    break;
                case ArtId.Strike: // 당목이 종의 허리를 친다
                    Pen(1.2f, 0.6f);
                    Line(4.6f, 5, 4.6f, 14);
                    Line(10.4f, 5, 10.4f, 14);
                    Pen(4.2f);
                    Line(4, 15.6f, 11, 15.6f);
                    Pen(1.6f);
                    p.BeginPath();
                    p.MoveTo(V(15.4f, 23.2f));
                    p.BezierCurveTo(V(18, 20), V(16.4f, 8.4f), V(21.4f, 8.4f));
                    p.BezierCurveTo(V(26.4f, 8.4f), V(24.8f, 20), V(27.4f, 23.2f));
                    p.ClosePath();
                    p.Stroke();
                    Dot(21.4f, 6, 1.4f);
                    Pen(1.3f, 0.75f);
                    Line(14.6f, 11.4f, 13.4f, 9.4f);
                    Line(14.2f, 19.8f, 12.8f, 21.6f);
                    break;
                case ArtId.Wide: // 멀리 퍼지는 물결
                    Pen(1.7f);
                    Dot(15, 15, 1.9f);
                    Arc(15, 15, 5.6f, 3.1f, 0, 360);
                    Pen(1.4f, 0.75f);
                    Arc(15, 15, 9.4f, 5.8f, 0, 360);
                    Pen(1.2f, 0.5f);
                    Arc(15, 15, 13.2f, 8.8f, 0, 360);
                    break;
                case ArtId.Breath: // 스치는 바람
                    Pen(1.7f);
                    p.BeginPath();
                    p.MoveTo(V(4, 12));
                    p.LineTo(V(17.5f, 12));
                    p.Arc(V(17.5f, 8.6f), 3.4f * s, 90, -130, ArcDirection.CounterClockwise);
                    p.Stroke();
                    p.BeginPath();
                    p.MoveTo(V(7, 16.4f));
                    p.LineTo(V(22.4f, 16.4f));
                    p.Arc(V(22.4f, 19.6f), 3.2f * s, -90, 130, ArcDirection.Clockwise);
                    p.Stroke();
                    Pen(1.4f, 0.6f);
                    p.BeginPath();
                    p.MoveTo(V(4.5f, 20.8f));
                    p.LineTo(V(13, 20.8f));
                    p.Arc(V(13, 23.3f), 2.5f * s, -90, 130, ArcDirection.Clockwise);
                    p.Stroke();
                    break;
                case ArtId.Overlap: // 겹친 두 물결. 겹친 자리가 밝다
                    p.fillColor = Ink.A(ink, 0.85f);
                    p.BeginPath();
                    p.Arc(V(10.8f, 15), 7.4f * s, -55.4f, 55.4f, ArcDirection.Clockwise);
                    p.Arc(V(19.2f, 15), 7.4f * s, 124.6f, 235.4f, ArcDirection.Clockwise);
                    p.ClosePath();
                    p.Fill();
                    Pen(1.6f);
                    Arc(10.8f, 15, 7.4f, 7.4f, 0, 360);
                    Arc(19.2f, 15, 7.4f, 7.4f, 0, 360);
                    break;
                case ArtId.Ensemble: // 이어질수록 커지는 울림
                    Pen(1.2f, 0.5f);
                    p.BeginPath();
                    p.MoveTo(V(4.5f, 23));
                    p.BezierCurveTo(V(11, 22), V(18, 17), V(23.5f, 9));
                    p.Stroke();
                    Pen(1);
                    Dot(4.8f, 22.9f, 1.5f);
                    Dot(10.4f, 20.9f, 2.1f);
                    Dot(16.6f, 16.6f, 3.0f);
                    Dot(23.2f, 9.2f, 4.3f);
                    break;
                case ArtId.Harmony: // 낳고 낳는 다섯 음
                    Pen(1.2f, 0.5f);
                    Arc(15, 15.4f, 10, 10, 0, 360);
                    Pen(1);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (i * 72 - 90) * Mathf.Deg2Rad;
                        Dot(15 + Mathf.Cos(a) * 10, 15.4f + Mathf.Sin(a) * 10, i == 0 ? 3.4f : 2.3f);
                    }
                    break;
                case ArtId.Loop: // 꼬리를 무는 고리
                    Pen(1.8f);
                    Arc(15, 15, 9.6f, 9.6f, -50, 250);
                    p.BeginPath();
                    p.MoveTo(V(8.4f, 2.6f));
                    p.LineTo(V(12.6f, 5.6f));
                    p.LineTo(V(9.4f, 9.8f));
                    p.Stroke();
                    Dot(15, 15, 2.4f);
                    break;
            }
        }
    }

    /// <summary>값이 적힌 쪽에서 스며 나오는 금빛. 지금 살 수 있다는 표시다.</summary>
    public sealed class Sheen : VisualElement
    {
        const int N = 10;

        public Sheen()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("sheen");
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height;
            if (w < 2 || h < 2) return;
            var m = ctx.Allocate((N + 1) * 2, N * 6);
            for (int i = 0; i <= N; i++)
            {
                float x = i / (float)N;
                var c = Ink.A(Palette.GoldDeep, 0.05f + 0.55f * x * x);
                m.SetNextVertex(new Vertex { position = new Vector3(x * w, 0, Vertex.nearZ), tint = c });
                m.SetNextVertex(new Vertex { position = new Vector3(x * w, h, Vertex.nearZ), tint = c });
            }
            for (int i = 0; i < N; i++)
            {
                int k = i * 2;
                m.SetNextIndex((ushort)k); m.SetNextIndex((ushort)(k + 2)); m.SetNextIndex((ushort)(k + 1));
                m.SetNextIndex((ushort)(k + 2)); m.SetNextIndex((ushort)(k + 3)); m.SetNextIndex((ushort)(k + 1));
            }
        }
    }

    /// <summary>옛 책의 겹줄 테두리. 바깥 줄은 붓으로 굵게, 안쪽 줄은 가늘게 긋는다.</summary>
    public sealed class BrushFrame : VisualElement
    {
        const int N = 16;
        const float Inset = 6, Cross = 5;
        static readonly Vector2[] Over = new Vector2[N + 1], Under = new Vector2[N + 1];
        readonly Color _c;
        readonly bool _spine;

        /// <param name="spine">참이면 책등처럼 왼쪽에만 긋는다.</param>
        public BrushFrame(Color c, bool spine = false)
        {
            _c = c;
            _spine = spine;
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height;
            if (w < 40 || h < 40) return;
            var p = ctx.painter2D;
            var rng = new Rng(17);
            p.fillColor = _c;
            p.strokeColor = Ink.A(_c, _c.a * 0.36f);
            p.lineWidth = 0.9f;
            Pull(p, rng, new Vector2(0, _spine ? 0 : -Cross), new Vector2(0, _spine ? h : h + Cross * 0.4f));
            if (_spine)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(Inset, 0));
                p.LineTo(new Vector2(Inset, h));
                p.Stroke();
                return;
            }
            Pull(p, rng, new Vector2(-Cross, 0), new Vector2(w + Cross * 0.4f, 0));
            Pull(p, rng, new Vector2(w, -Cross * 0.4f), new Vector2(w, h + Cross));
            Pull(p, rng, new Vector2(-Cross * 0.4f, h), new Vector2(w + Cross, h));
            p.BeginPath();
            p.MoveTo(new Vector2(Inset, Inset));
            p.LineTo(new Vector2(w - Inset, Inset));
            p.LineTo(new Vector2(w - Inset, h - Inset));
            p.LineTo(new Vector2(Inset, h - Inset));
            p.ClosePath();
            p.Stroke();
        }

        // 붓을 눌러 대고 끌다가 힘을 뺀다. 굵기가 조금씩 흔들린다
        static void Pull(Painter2D p, Rng rng, Vector2 a, Vector2 b)
        {
            Vector2 d = (b - a).normalized, n = new Vector2(-d.y, d.x);
            float len = Vector2.Distance(a, b);
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N, half = Mathf.Lerp(1.25f, 0.75f, t) + 0.7f * Mathf.Exp(-t * 16) + rng.Range(-0.22f, 0.22f);
                var at = a + d * (len * t) + n * rng.Range(-0.3f, 0.3f);
                Over[i] = at + n * half;
                Under[i] = at - n * half;
            }
            p.BeginPath();
            p.MoveTo(Over[0]);
            for (int i = 1; i <= N; i++) p.LineTo(Over[i]);
            for (int i = N; i >= 0; i--) p.LineTo(Under[i]);
            p.ClosePath();
            p.Fill();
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
                var c = Ink.A(Palette.Shade, 0.985f * Mathf.SmoothStep(0, 1, y * 1.7f));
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
            p.strokeColor = Ink.A(Palette.Paper, 0.7f);
            p.BeginPath();
            p.MoveTo(new Vector2(w * 0.5f - 7, h - 17));
            p.LineTo(new Vector2(w * 0.5f, h - 11));
            p.LineTo(new Vector2(w * 0.5f + 7, h - 17));
            p.Stroke();
        }
    }

    /// <summary>돌 네 개의 진행과 지금 돌의 남은 힘.</summary>
    public sealed class StoneBar : VisualElement
    {
        float _value;
        int _broken;
        public StoneBar()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Set(int broken, float value)
        {
            if (_broken == broken && Mathf.Abs(_value - value) < 0.0008f) return;
            _broken = broken;
            _value = value;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height, gap = 6, cell = (w - gap * 3) / 4;
            if (w < 8) return;
            var p = ctx.painter2D;
            for (int i = 0; i < 4; i++)
            {
                float x = i * (cell + gap);
                float v = i < _broken ? 1 : i == _broken ? _value : 0;
                Bar(p, x, 0, cell, h, 1, Ink.A(Palette.Empty, 0.55f));
                if (v > 0.001f) Bar(p, x, 0, cell, h, v, i < _broken ? Ink.A(Palette.Gold, 0.55f) : Palette.Gold);
            }
        }

        // 깨진 돌처럼 비스듬한 칸
        static void Bar(Painter2D p, float x, float y, float w, float h, float v, Color c)
        {
            float cut = h * 0.45f;
            p.fillColor = c;
            p.BeginPath();
            p.MoveTo(new Vector2(x + cut, y));
            p.LineTo(new Vector2(x + cut + (w - cut) * v, y));
            p.LineTo(new Vector2(x + (w - cut) * v, y + h));
            p.LineTo(new Vector2(x, y + h));
            p.ClosePath();
            p.Fill();
        }
    }

    /// <summary>맥 게이지. 세 배까지 모을 수 있어 세 칸이다.</summary>
    public sealed class PulseBar : VisualElement
    {
        float _v, _fever, _t;
        public PulseBar()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Set(float v, float fever, float t)
        {
            _v = v;
            _fever = fever;
            _t = t;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height;
            if (w < 8) return;
            var p = ctx.painter2D;
            float mid = h * 0.5f;
            float full = _fever > 0 ? _fever : _v / 3f;
            Color hot = _fever > 0 ? Palette.Vermilion : _v >= 1 ? Palette.Gold : Ink.A(Palette.Paper, 0.75f);
            // 두 소리가 겹쳐 커졌다 작아졌다 하는 맥놀이 파형
            const int N = 90;
            float amp = h * 0.42f;
            for (int layer = 0; layer < 2; layer++)
            {
                p.lineWidth = layer == 0 ? 1.4f : 2.4f;
                p.lineCap = LineCap.Round;
                p.strokeColor = layer == 0 ? Ink.A(Palette.Paper, 0.20f) : hot;
                p.BeginPath();
                int to = layer == 0 ? N : Mathf.FloorToInt(N * full);
                if (to < 1) continue;
                for (int i = 0; i <= to; i++)
                {
                    float x = i / (float)N, a = x * 58 - _t * (_fever > 0 ? 9 : 3.2f), b = x * 51 - _t * (_fever > 0 ? 7.4f : 2.7f);
                    float y = (Mathf.Sin(a) + Mathf.Sin(b)) * 0.5f * amp * (0.45f + 0.55f * Mathf.Min(1, Mathf.Sin(x * Mathf.PI) * 1.6f));
                    var q = new Vector2(x * w, mid + y);
                    if (i == 0) p.MoveTo(q);
                    else p.LineTo(q);
                }
                p.Stroke();
            }
            p.lineWidth = 1.2f;
            for (int i = 1; i <= 2; i++)
            {
                float x = w * i / 3f;
                p.strokeColor = _v >= i ? Palette.Gold : Ink.A(Palette.Paper, 0.35f);
                p.BeginPath();
                p.MoveTo(new Vector2(x, 1));
                p.LineTo(new Vector2(x, h - 1));
                p.Stroke();
            }
        }
    }

    /// <summary>오행 상생도. 열린 음이 켜지고, 낳는 순서로 화살이 돈다.</summary>
    public sealed class WuxingDial : VisualElement
    {
        readonly bool[] _on = new bool[5];
        readonly Label[] _names = new Label[5];
        readonly Label _center;
        float _t, _heat;
        int _season, _streak = -1;

        public WuxingDial()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            for (int i = 0; i < 5; i++)
            {
                _names[i] = Ui.Text(Content.Tones[i].Name);
                _names[i].style.position = Position.Absolute;
                _names[i].style.width = 30;
                _names[i].style.height = 24;
                _names[i].style.unityTextAlign = TextAnchor.MiddleCenter;
                _names[i].style.fontSize = 14;
                _names[i].AddToClassList("serif");
                Add(_names[i]);
            }
            _center = Ui.Text("", "serif");
            _center.style.position = Position.Absolute;
            _center.style.left = 0;
            _center.style.right = 0;
            _center.style.top = 66;
            _center.style.unityTextAlign = TextAnchor.MiddleCenter;
            _center.style.fontSize = 18;
            Add(_center);
        }

        static Vector2 At(int i, float r, Vector2 c)
        {
            float a = (-90 + i * 72) * Mathf.Deg2Rad;
            return c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        public void Set(Game g, float t, float heat, int streak)
        {
            _t = t;
            _heat = heat;
            _season = g.Perm.act;
            var c = new Vector2(contentRect.width, contentRect.height) * 0.5f;
            for (int i = 0; i < 5; i++)
            {
                _on[i] = g.ToneUnlocked(i);
                var at = At(i, 58, c);
                _names[i].style.left = at.x - 15;
                _names[i].style.top = at.y - 12;
                _names[i].style.color = _on[i] ? Palette.Ink : Ink.A(Palette.Paper, 0.25f);
            }
            if (streak != _streak)
            {
                _streak = streak;
                _center.Set(streak > 0 ? streak + "단" : "상생");
                _center.style.color = streak > 0 ? Palette.Gold : Ink.A(Palette.Paper, 0.5f);
            }
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            if (contentRect.width < 10) return;
            var p = ctx.painter2D;
            var c = contentRect.size * 0.5f;
            for (int i = 0; i < 5; i++)
            {
                int j = (i + 1) % 5;
                bool on = _on[i] && _on[j];
                Vector2 a = At(i, 58, c), b = At(j, 58, c), d = (b - a).normalized;
                a += d * 19;
                b -= d * 20;
                p.lineWidth = on ? 2f : 1f;
                p.strokeColor = on ? Ink.A(Palette.Tones[j], 0.45f + 0.4f * _heat) : Ink.A(Palette.Paper, 0.12f);
                p.BeginPath();
                p.MoveTo(a);
                p.LineTo(b);
                p.Stroke();
                if (!on) continue;
                var n = new Vector2(-d.y, d.x);
                p.fillColor = Ink.A(Palette.Tones[j], 0.9f);
                p.BeginPath();
                p.MoveTo(b + d * 3);
                p.LineTo(b - d * 5 + n * 4);
                p.LineTo(b - d * 5 - n * 4);
                p.ClosePath();
                p.Fill();
                float run = Mathf.Repeat(_t * 0.8f - i * 0.2f, 1);
                p.fillColor = Ink.A(Palette.Paper, 0.25f + 0.75f * _heat);
                p.BeginPath();
                p.Arc(Vector2.Lerp(a, b, run), 2.2f, 0, 360);
                p.Fill();
            }
            for (int i = 0; i < 5; i++)
            {
                var at = At(i, 58, c);
                p.fillColor = _on[i] ? Palette.Tones[i] : Ink.A(Palette.Asleep, 0.8f);
                p.BeginPath();
                p.Arc(at, 15, 0, 360);
                p.Fill();
                if (i == _season && _on[i])
                {
                    p.strokeColor = Palette.Paper;
                    p.lineWidth = 1.6f;
                    p.BeginPath();
                    p.Arc(at, 18.5f, 0, 360);
                    p.Stroke();
                }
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
                p.strokeColor = Ink.A(Palette.Paper, 0.6f);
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
            p.strokeColor = Ink.A(Palette.Paper, 0.22f);
            p.BeginPath();
            p.Arc(c, r, 0, 360);
            p.Stroke();
            Color ink = On ? Palette.Gold : Palette.Paper;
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
            p.lineWidth = _strokes.Count > 9 ? 1.4f : 2.1f;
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

    public sealed class InkSlider : VisualElement
    {
        float _v;
        readonly Action<float> _changed;

        public InkSlider(float v, Action<float> changed)
        {
            _v = v;
            _changed = changed;
            AddToClassList("slider");
            generateVisualContent += Draw;
            RegisterCallback<PointerDownEvent>(e => { this.CapturePointer(e.pointerId); Move(e.localPosition.x); e.StopPropagation(); });
            RegisterCallback<PointerMoveEvent>(e => { if (this.HasPointerCapture(e.pointerId)) Move(e.localPosition.x); });
            RegisterCallback<PointerUpEvent>(e => { this.ReleasePointer(e.pointerId); UiSound.Click(); });
        }

        public void Set(float v)
        {
            _v = v;
            MarkDirtyRepaint();
        }

        void Move(float x)
        {
            _v = Mathf.Clamp01((x - 8) / Mathf.Max(1, contentRect.width - 16));
            _changed(_v);
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, y = contentRect.height * 0.5f;
            var p = ctx.painter2D;
            p.lineCap = LineCap.Round;
            p.lineWidth = 3;
            p.strokeColor = Ink.A(Palette.Paper, 0.2f);
            p.BeginPath(); p.MoveTo(new Vector2(8, y)); p.LineTo(new Vector2(w - 8, y)); p.Stroke();
            float x = 8 + (w - 16) * _v;
            p.strokeColor = Palette.Gold;
            p.BeginPath(); p.MoveTo(new Vector2(8, y)); p.LineTo(new Vector2(x, y)); p.Stroke();
            p.fillColor = Palette.Paper;
            p.BeginPath(); p.Arc(new Vector2(x, y), 7, 0, 360); p.Fill();
        }
    }
}
