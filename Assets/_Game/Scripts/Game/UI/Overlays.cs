using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    public enum Side { Left, Above, Right }

    /// <summary>마우스를 올린 것의 설명 쪽지. 열려 있는 동안 값이 계속 새로 고쳐진다.</summary>
    public sealed class Tip : VisualElement
    {
        readonly Label _title, _body;
        readonly VisualElement _rows;
        readonly List<(VisualElement row, Label k, Label v)> _pool = new List<(VisualElement, Label, Label)>();
        VisualElement _anchor;
        Side _side;
        Action<Tip> _fill;
        float _timer;
        int _used;

        public Tip()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("tip");
            Add(_title = Ui.Text("", "tip__title"));
            Add(_body = Ui.Text("", "tip__body"));
            Add(_rows = Ui.Box("tip__rows"));
            style.opacity = 0;
            this.Show(false);
        }

        public void Attach(VisualElement e, Side side, Action<Tip> fill)
        {
            e.RegisterCallback<PointerEnterEvent>(_ => Open(e, side, fill));
            e.RegisterCallback<PointerLeaveEvent>(_ => { if (_anchor == e) Close(); });
            e.RegisterCallback<DetachFromPanelEvent>(_ => { if (_anchor == e) Close(); });
        }

        void Open(VisualElement e, Side side, Action<Tip> fill)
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
            _used = 0;
            _body.Set("");
            _fill(this);
            for (int i = 0; i < _pool.Count; i++) _pool[i].row.Show(i < _used);
            _rows.Show(_used > 0);
            _body.Show(_body.text != "");
        }

        public Tip Title(string s) { _title.Set(s); return this; }
        public Tip Body(string s) { _body.Set(s); return this; }

        public Tip Row(string k, string v)
        {
            if (_used == _pool.Count)
            {
                var a = Ui.Text("", "tip__k");
                var b = Ui.Text("", "tip__v");
                var r = Ui.Box("tip__r", a, b);
                _rows.Add(r);
                _pool.Add((r, a, b));
            }
            _pool[_used].k.Set(k);
            _pool[_used].v.Set(v);
            _used++;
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
            if (float.IsNaN(w) || h < 2) return;
            float x, y;
            switch (_side)
            {
                case Side.Left: x = a.xMin - w - 14; y = a.center.y - h * 0.5f; break;
                case Side.Right: x = a.xMax + 14; y = a.yMin; break;
                default: x = a.center.x - w * 0.5f; y = a.yMin - h - 12; break;
            }
            style.left = Mathf.Clamp(x, 12, Mathf.Max(12, area.width - w - 12));
            style.top = Mathf.Clamp(y, 12, Mathf.Max(12, area.height - h - 12));
            style.opacity = 1;
        }
    }

    /// <summary>왼쪽 아래에 쌓이는 알림. 세 개까지만 보이고 나머지는 기다린다.</summary>
    public sealed class ToastList : VisualElement
    {
        struct Item { public string Title, Body; public Color Color; public VisualElement Icon; }

        readonly Queue<Item> _wait = new Queue<Item>();
        readonly List<(VisualElement e, float until)> _live = new List<(VisualElement, float)>();
        float _t, _gap;

        public ToastList()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("toasts");
        }

        public void Push(string title, string body, Color color, VisualElement icon = null)
        {
            if (_wait.Count > 12) return;
            _wait.Enqueue(new Item { Title = title, Body = body, Color = color, Icon = icon });
        }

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
            var text = Ui.Box("grow", Ui.Text(it.Title, "toast__title"));
            if (!string.IsNullOrEmpty(it.Body)) text.Add(Ui.Text(it.Body, "toast__body"));
            text.style.flexShrink = 1;
            VisualElement icon = null;
            if (it.Icon != null)
            {
                icon = Ui.Box("item__icon", it.Icon);
                icon.style.width = 32;
                icon.style.height = 32;
            }
            var e = Ui.Box("toast", icon, text);
            e.style.borderLeftColor = it.Color;
            Add(e);
            e.schedule.Execute(() => e.AddToClassList("toast--in")).StartingIn(16);
            _live.Add((e, _t + (_wait.Count > 3 ? 3.2f : 5f)));
        }
    }

    /// <summary>호수 위에서 떠오르는 글자.</summary>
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

        /// <param name="key">같은 이름의 글자가 아직 떠 있으면 새로 띄우지 않고 그 글자를 바꾼다. 잇달아 나와도 겹쳐 쓰이지 않는다.</param>
        public void Pop(Vector3 at, string text, Color c, float size = 19, float life = 1.1f, string key = null)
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
            f.Wash.Show(size >= 22);
            f.Box.Show(true);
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

    /// <summary>
    /// 연꽃밭에 묻히기 쉬운 것 위에 세우는 작은 표식.
    /// 얼음꽃과 새싹은 채운 만큼, 손님은 더 머무를 시간만큼 고리가 찬다.
    /// </summary>
    public sealed class MarkLayer : VisualElement
    {
        const int Max = 6;
        const float Stem = 34, R = 16, K = 1.5f, NameSeconds = 7;

        struct Mark { public Vector2 At; public float Fill, Alpha, Size; public Color C; public int Shape; public bool Stays; }

        readonly Mark[] _marks = new Mark[Max];
        readonly Label[] _names = new Label[Max];
        readonly object[] _who = new object[Max];
        readonly float[] _age = new float[Max], _was = new float[Max], _kick = new float[Max];
        int _n, _drawn;
        float _t;

        static readonly string[] VisitorNames = { "두루미", "불나비", "제비" };

        public MarkLayer()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            generateVisualContent += Draw;
            for (int i = 0; i < Max; i++) Add(_names[i] = Ui.Text("", "mark__name"));
        }

        public void Tick(float dt, Game g, Camera cam, float right)
        {
            _t += dt;
            _n = 0;
            for (int i = 0; i < g.Run.targets.Count && _n < Max - 1; i++)
            {
                var t = g.Run.targets[i];
                var c = t.kind == 0 ? Palette.Frost : Palette.Sprout;
                Put(dt, t, new Vector3(t.x * g.LakeRadius, 1.15f, t.y * g.LakeRadius), t.got / Mathf.Max(1, t.need), 1, c, t.kind, t.kind == 0 ? "얼음꽃" : "새싹", true, cam, right);
            }
            if (g.Visitor.Active)
            {
                var v = g.Visitor;
                float left = 1 - v.Age / v.Life;
                // 곧 떠날 때는 깜박인다
                float a = Mathf.Clamp01(v.Age * 2) * (left < 0.3f ? 0.65f + 0.35f * Mathf.Sin(_t * 11) : 1);
                Put(dt, VisitorNames[(int)v.Kind], new Vector3(v.X, 1.55f, v.Y), left, a, Palette.Gold, 2, VisitorNames[(int)v.Kind], false, cam, right);
            }
            for (int i = 0; i < Max; i++)
            {
                if (i >= _n) _who[i] = null;
                _names[i].Show(i < _n && (_marks[i].Stays || _age[i] < NameSeconds));
            }
            if (_n > 0 || _drawn > 0) MarkDirtyRepaint();
            _drawn = _n;
        }

        // 꽃밭에 머무는 표적은 이름표를 늘 달고, 지나가는 손님은 처음에만 단다
        void Put(float dt, object who, Vector3 at, float fill, float alpha, Color c, int shape, string name, bool stays, Camera cam, float right)
        {
            if (FloatLayer.Behind(cam, at)) return;
            var p = RuntimePanelUtils.CameraTransformWorldToPanel(panel, at, cam);
            if (p.x < 0 || p.y < 60 || p.x > right - 24 || p.y > resolvedStyle.height) return;
            int i = _n++;
            if (!ReferenceEquals(_who[i], who)) { _who[i] = who; _age[i] = 0; _was[i] = fill; _kick[i] = 0; }
            _age[i] += dt;
            // 두드려 크게 찬 순간에는 표식이 한 번 튄다
            _kick[i] = fill > _was[i] + 0.02f ? 1 : Mathf.Max(0, _kick[i] - dt * 5);
            _was[i] = fill;
            _marks[i] = new Mark { At = p, Fill = Mathf.Clamp01(fill), Alpha = alpha * Mathf.Clamp01(_age[i] * 3), Size = 1 + 0.28f * _kick[i], C = c, Shape = shape, Stays = stays };
            _names[i].Set(name);
            _names[i].style.left = p.x + R + 7;
            _names[i].style.top = p.y - Stem - R - 10;
            _names[i].style.opacity = Mathf.Clamp01(_age[i] * 3) * (stays ? 1 : Mathf.Clamp01((NameSeconds - _age[i]) * 1.5f));
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.lineCap = LineCap.Round;
            for (int i = 0; i < _n; i++)
            {
                var m = _marks[i];
                var c = m.At - new Vector2(0, Stem + R);
                p.lineWidth = 1.4f;
                p.strokeColor = Ink.A(m.C, 0.75f * m.Alpha);
                p.BeginPath();
                p.MoveTo(c + new Vector2(0, R + 1));
                p.LineTo(m.At);
                p.Stroke();
                p.fillColor = Ink.A(Palette.Shade, 0.90f * m.Alpha);
                p.strokeColor = Ink.A(Palette.Paper, 0.80f * m.Alpha);
                p.BeginPath();
                p.Arc(c, (R + 3.5f) * m.Size, 0, 360);
                p.Fill();
                p.Stroke();
                p.lineWidth = 1.2f;
                p.strokeColor = Ink.A(m.C, 0.35f * m.Alpha);
                p.BeginPath();
                p.Arc(c, R * m.Size, 0, 360);
                p.Stroke();
                if (m.Fill > 0.01f)
                {
                    p.lineWidth = 2.6f;
                    p.strokeColor = Ink.A(m.C, m.Alpha);
                    p.BeginPath();
                    p.Arc(c, R * m.Size, -90, -90 + 360 * m.Fill);
                    p.Stroke();
                }
                p.lineWidth = 1.5f;
                p.strokeColor = p.fillColor = Ink.A(m.C, 0.95f * m.Alpha);
                if (m.Shape == 0)
                {
                    // 눈꽃
                    for (int k = 0; k < 3; k++)
                    {
                        float a = (30 + k * 60) * Mathf.Deg2Rad;
                        var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 5.2f * K;
                        p.BeginPath();
                        p.MoveTo(c - d);
                        p.LineTo(c + d);
                        p.Stroke();
                    }
                }
                else if (m.Shape == 1)
                {
                    // 떡잎 둘
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(0, 5) * K);
                    p.LineTo(c + new Vector2(0, -0.5f) * K);
                    p.Stroke();
                    for (int s = -1; s <= 1; s += 2)
                    {
                        p.BeginPath();
                        p.MoveTo(c + new Vector2(0, 0.5f) * K);
                        p.BezierCurveTo(c + new Vector2(s * 1.5f, -4.5f) * K, c + new Vector2(s * 4.5f, -5.5f) * K, c + new Vector2(s * 6.2f, -4.2f) * K);
                        p.BezierCurveTo(c + new Vector2(s * 5.8f, -1.2f) * K, c + new Vector2(s * 3.2f, 0.8f) * K, c + new Vector2(0, 0.5f) * K);
                        p.Fill();
                    }
                }
                else
                {
                    // 펼친 날개
                    float flap = Mathf.Sin(_t * 7) * 1.4f;
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-6, -2.4f + flap) * K);
                    p.QuadraticCurveTo(c + new Vector2(-2.4f, -3.4f + flap) * K, c + new Vector2(0, 1.6f) * K);
                    p.QuadraticCurveTo(c + new Vector2(2.4f, -3.4f + flap) * K, c + new Vector2(6, -2.4f + flap) * K);
                    p.Stroke();
                }
            }
        }
    }

    /// <summary>이야기 글과 장막. 시간은 StoryDirector가 잰다.</summary>
    public sealed class StoryOverlay : VisualElement
    {
        readonly VisualElement _veil, _skip, _words;
        readonly Label _line, _sub, _bigA, _bigB;
        readonly InkWash _wash, _skipWash;
        float _veilNow, _veilTo, _veilSpeed = 1;

        public StoryOverlay()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            Add(_veil = Ui.Box("fill veil"));
            Add(Ui.Box("big", _bigA = Ui.Text("", "big__a"), _bigB = Ui.Text("", "big__b")));
            Add(_words = Ui.Box("epitaph", _wash = new InkWash(NightInk), _line = Ui.Text("", "epitaph__text"), _sub = Ui.Text("", "epitaph__sub")));
            _skipWash = new InkWash(NightInk);
            _skipWash.AddToClassList("skip__wash");
            Add(_skip = Ui.Box("skip", _skipWash, Ui.Text("누르면 넘어간다")));
            _line.style.opacity = _sub.style.opacity = _bigA.style.opacity = _bigB.style.opacity = _wash.style.opacity = 0;
            _skip.style.opacity = 0;
        }

        internal static readonly Color NightInk = Ink.A(Palette.Shade, 0.90f), DayWash = Ink.A(Palette.DayPaper, 0.84f);

        public float VeilNow => _veilNow;

        /// <summary>상점이 열려 있으면 그만큼 비켜 호수 가운데에 글을 놓는다.</summary>
        public void Beside(float panel) => _words.style.right = panel;

        /// <summary>해가 뜨면 글씨를 종이 위의 먹빛으로 바꾼다.</summary>
        public void Day(bool on)
        {
            _wash.Tint = _skipWash.Tint = on ? DayWash : NightInk;
            EnableInClassList("day", on);
        }

        public void Line(string text, string sub = "")
        {
            _line.text = text;
            _sub.text = sub;
            _line.style.opacity = 1;
            _wash.style.opacity = 1;
            _sub.style.opacity = sub == "" ? 0 : 1;
        }

        public void HideLine()
        {
            _line.style.opacity = 0;
            _wash.style.opacity = 0;
            _sub.style.opacity = 0;
        }

        public void Big(string a, string b)
        {
            _bigA.text = a;
            _bigB.text = b;
            _bigA.style.opacity = 1;
            _bigB.style.opacity = 1;
        }

        public void HideBig()
        {
            _bigA.style.opacity = 0;
            _bigB.style.opacity = 0;
        }

        public void Veil(float to, float seconds)
        {
            _veilTo = to;
            _veilSpeed = Mathf.Abs(to - _veilNow) / Mathf.Max(0.01f, seconds);
        }

        public void Skippable(bool on) => _skip.style.opacity = on ? 1 : 0;

        public void Clear_()
        {
            HideLine();
            HideBig();
            Skippable(false);
            Day(false);
            Veil(0, 0.6f);
        }

        public void Tick(float dt)
        {
            _veilNow = Mathf.MoveTowards(_veilNow, _veilTo, _veilSpeed * dt);
            _veil.style.opacity = _veilNow;
        }
    }

    /// <summary>한 번에 한 가지씩만 알려 주는 안내. 해내면 다시 나오지 않는다.</summary>
    public sealed class GuideLine : VisualElement
    {
        sealed class Step
        {
            public string Text;
            public Func<Game, bool> When, Done;
            /// <summary>해낼 때까지 거두지 않는다. 이것을 모르면 놀이가 시작되지 않는다.</summary>
            public bool Stay;
            /// <summary>때가 온 일이라 다른 안내보다 먼저 보인다.</summary>
            public bool Now;
        }

        static readonly Step[] Steps =
        {
            new Step { Stay = true, Text = "물을 눌러 연꽃을 울린다", When = g => true, Done = g => g.Stats.taps >= 3 && g.Stats.resonances >= 6 },
            new Step { Stay = true, Text = "모인 울림으로 오른쪽에서 <color=#F2B84B>궁 연꽃</color>을 심는다", When = g => g.Run.echo >= g.LotusCost(0) || g.Stats.lotusBought > 0, Done = g => g.Stats.lotusBought >= 2 },
            new Step { Stay = true, Text = "기예에서 <color=#F2B84B>맑은 소리</color>를 익힌다", When = g => g.Run.echo >= g.ArtCost(0), Done = g => g.ArtLevel(ArtId.Clear) > 0 || g.Stage > 0 },
            new Step { Text = "검은 돌은 소리를 삼키는 <color=#F2B84B>침묵석</color>이다. 곁의 연꽃을 울려 금을 낸다", When = g => g.Stats.lotusBought >= 3, Done = g => g.Stage >= 1 || (g.StoneActive && g.StoneProgress > 0.35) },
            new Step { Text = "<color=#F2B84B>붓(B)</color>을 들고 호수에 길을 긋거나 도안을 고른다", When = g => g.BrushUnlocked, Done = g => g.Perm.pattern != 0 || g.Stats.strokesDrawn > 0 || g.Stage >= 3 },
            new Step { Text = "길 위를 누르면 물결이 그은 방향으로 꼬리를 물고 흐른다", When = g => g.BrushUnlocked && g.Layout.StrokeCount > 0, Done = g => g.Stats.longestHandsOff >= 12 || g.Stage >= 3 },
            new Step { Text = "<color=#E6EEF5>상 연꽃</color>을 심는다. 궁 다음에 상이 울리면 상생이 이어진다", When = g => g.ToneUnlocked(1) && g.Run.echo >= g.LotusCost(1), Done = g => g.Run.lotus[1] > 0 || g.Stats.bestStreak > 0 },
            new Step { Now = true, Text = "맥이 찼다. <color=#F2B84B>스페이스</color>나 아래의 맥을 눌러 맥놀이를 일으킨다. 잠시 모든 울림이 커진다", When = g => g.CanRelease, Done = g => g.Stats.fevers > 0 },
            new Step { Text = "길게 눌러 숨을 모았다가 놓는다. <color=#F2B84B>모아 치기</color>는 멀리까지 울린다", When = g => g.HeavyUnlocked, Done = g => g.Stats.heavies > 0 },
            new Step { Now = true, Text = "손님이 지나간다. 그 곁을 눌러 물결로 맞이한다", When = g => g.Visitor.Active, Done = g => g.Stats.visitors > 0 },
            new Step { Text = "막히면 <color=#F2B84B>고요(Q)</color>에 든다. 오늘 밤의 울림이 여운으로 남는다", When = g => g.StillUnlocked, Done = g => g.Perm.nights > 0 },
            new Step { Text = "<color=#F2B84B>천문도(S)</color>에서 여운으로 별자리를 켠다", When = g => g.StarsUnlocked && g.Perm.afterglow >= 1, Done = g => Content.LitStars(g) > 0 },
            new Step { Text = "울림이 모일 때마다 <color=#F2B84B>범종</color>을 친다. 서른세 번이면 밤이 끝난다", When = g => g.InFinale, Done = g => g.Perm.bell >= 2 }
        };

        readonly Label _text;
        readonly VisualElement _box;
        int _shown = -1;
        float _hold, _wait = 1.2f, _clock;

        // 하지 않은 안내가 자리를 차지하고 있으면 뒤의 안내가 영영 나오지 못한다. 한동안 보인 뒤에는 물러났다가 나중에 다시 나온다
        const float First = 40, Again = 16, Rest = 150;
        readonly float[] _left = new float[Steps.Length], _until = new float[Steps.Length];

        /// <summary>떠 있는 안내의 반 폭. 없으면 0.</summary>
        public float HalfWidth => _shown >= 0 && style.opacity.value > 0 ? _box.resolvedStyle.width * 0.5f : 0;

        public GuideLine()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("guide");
            // 테두리를 두르면 누르는 단추처럼 보인다. 먹만 번지게 한다
            var under = new InkWash(Ink.A(Palette.Shade, 0.90f));
            under.AddToClassList("guide__wash");
            Add(_box = Ui.Box("guide__box", under, _text = Ui.Text("", "guide__text")));
            style.opacity = 0;
            for (int i = 0; i < _left.Length; i++) _left[i] = First;
        }

        public void Tick(float dt, Game g, bool quiet)
        {
            _clock += dt;
            int want = -1;
            bool now = false;
            for (int i = 0; i < Steps.Length; i++)
            {
                if ((g.Perm.guide & (1 << i)) != 0) continue;
                if (Steps[i].Done(g))
                {
                    // 보이던 안내를 해냈으면 잠깐 두었다가 거둔다
                    if (_shown == i && _hold > 0) { _hold -= dt; want = i; break; }
                    g.Perm.guide |= 1 << i;
                    continue;
                }
                if (now || _until[i] > _clock || (want >= 0 && !Steps[i].Now) || !Steps[i].When(g)) continue;
                want = i;
                now = Steps[i].Now;
            }
            if (quiet) want = -1;
            if (want != _shown)
            {
                _wait -= dt;
                style.opacity = 0;
                if (_wait > 0) return;
                _shown = want;
                _wait = 0.5f;
                _hold = 0.7f;
                if (want >= 0) _text.text = Steps[want].Text;
            }
            style.opacity = _shown >= 0 && !quiet ? 1 : 0;
            if (_shown < 0 || quiet || Steps[_shown].Stay || (_left[_shown] -= dt) > 0) return;
            _left[_shown] = Again;
            _until[_shown] = _clock + Rest;
        }
    }

    public sealed class TitleScreen : VisualElement
    {
        readonly Label _prompt, _state;
        readonly InkWash _under;
        float _t;

        public TitleScreen(GameUi ui)
        {
            pickingMode = PickingMode.Ignore;
            Ui.Classes(this, "fill title");
            Add(Ui.Box("title__col", Ui.Text("맥놀이", "title__name"), Ui.Text("가라앉은 종", "title__sub")));
            Add(Ui.Box("title__start", _prompt = Ui.Text("", "title__prompt"), _state = Ui.Text("", "title__state")));
            // 후반에는 이 자리까지 연꽃이 찬다
            _under = new InkWash(StoryOverlay.NightInk);
            _under.AddToClassList("title__wash");
            Add(Ui.Box("title__menu", _under,
                Ui.Text("설정", "link").Press(() => { UiSound.Click(); ui.Open(ui.Settings); }),
                Ui.Text("끝내기", "link").Press(ui.Quit)));
        }

        public void Refresh(GameHost host)
        {
            var g = host.Game;
            // 밤을 마친 뒤에는 해가 뜬 호수에서 시작한다. 흰 글씨는 밝은 하늘에 묻히므로 먹빛으로 바꾼다
            EnableInClassList("day", g.Perm.finished);
            _under.Tint = g.Perm.finished ? StoryOverlay.DayWash : StoryOverlay.NightInk;
            _prompt.text = !host.HadSave ? "물을 눌러 시작" : g.Perm.finished ? "물을 눌러 그날의 해돋이로" : "물을 눌러 이어서";
            _state.text = !host.HadSave ? "" : g.Perm.finished
                ? "서른세 번의 종이 모두 울렸다 · " + Num.Time(g.Stats.playSeconds)
                : g.Act.Season + " · " + (g.InFinale ? "범종 " + g.Perm.bell + "/33" : "침묵석 " + g.Perm.stones + "/4") + " · " + Num.Time(g.Stats.playSeconds);
        }

        public void Tick(float dt)
        {
            _t += dt;
            _prompt.style.opacity = 0.62f + 0.38f * Mathf.Sin(_t * 1.7f);
        }
    }
}
