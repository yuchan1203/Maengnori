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

    /// <summary>왼쪽 아래에 쌓이는 알림. 네 개까지만 보이고 나머지는 기다린다.</summary>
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
            if (hold || _wait.Count == 0 || _live.Count >= 4 || _gap > 0) return;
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
        sealed class F
        {
            public Label L;
            public Vector3 At;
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
                _all[i] = new F { L = Ui.Text("", "float") };
                _all[i].L.Show(false);
                Add(_all[i].L);
            }
        }

        public void Pop(Vector3 at, string text, Color c, float size = 19, float life = 1.1f)
        {
            var f = _all[_next];
            _next = (_next + 1) % _all.Length;
            f.At = at;
            f.Age = 0;
            f.Life = life;
            f.Rise = 46 + size;
            f.L.text = text;
            f.L.style.color = c;
            f.L.style.fontSize = size;
            f.L.Show(true);
        }

        public void Tick(float dt, Camera cam)
        {
            foreach (var f in _all)
            {
                if (f.Age >= f.Life) continue;
                f.Age += dt;
                if (f.Age >= f.Life) { f.L.Show(false); continue; }
                float t = f.Age / f.Life, e = 1 - (1 - t) * (1 - t);
                var p = RuntimePanelUtils.CameraTransformWorldToPanel(panel, f.At, cam);
                f.L.style.left = p.x;
                f.L.style.top = p.y - 24 - e * f.Rise;
                f.L.style.opacity = Mathf.Clamp01((1 - t) * 2.4f) * Mathf.Clamp01(t * 14);
                f.L.style.scale = new Scale(Vector3.one * (1 + 0.35f * Mathf.Exp(-f.Age * 14)));
            }
        }
    }

    /// <summary>이야기 글과 장막. 시간은 StoryDirector가 잰다.</summary>
    public sealed class StoryOverlay : VisualElement
    {
        readonly VisualElement _veil, _skip;
        readonly Label _line, _sub, _bigA, _bigB;
        readonly InkWash _wash;
        float _veilNow, _veilTo, _veilSpeed = 1;

        public StoryOverlay()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            Add(_veil = Ui.Box("fill veil"));
            Add(Ui.Box("big", _bigA = Ui.Text("", "big__a"), _bigB = Ui.Text("", "big__b")));
            Add(Ui.Box("epitaph", _wash = new InkWash(NightInk), _line = Ui.Text("", "epitaph__text"), _sub = Ui.Text("", "epitaph__sub")));
            Add(_skip = Ui.Text("누르면 넘어간다", "skip"));
            _line.style.opacity = _sub.style.opacity = _bigA.style.opacity = _bigB.style.opacity = _wash.style.opacity = 0;
            _skip.style.opacity = 0;
        }

        static readonly Color NightInk = new Color(0.012f, 0.016f, 0.030f, 0.90f), DayInk = new Color(0.10f, 0.045f, 0.030f, 0.86f);

        public float VeilNow => _veilNow;

        /// <summary>해가 뜨면 글씨를 종이 위의 먹빛으로 바꾼다.</summary>
        public void Day(bool on)
        {
            _wash.Tint = on ? DayInk : NightInk;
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
        }

        static readonly Step[] Steps =
        {
            new Step { Text = "물을 눌러 연꽃을 울린다", When = g => true, Done = g => g.Stats.taps >= 3 && g.Stats.resonances >= 6 },
            new Step { Text = "모인 울림으로 오른쪽에서 <color=#F2B84B>궁 연꽃</color>을 심는다", When = g => g.Run.echo >= g.LotusCost(0) || g.Stats.lotusBought > 0, Done = g => g.Stats.lotusBought >= 2 },
            new Step { Text = "기예에서 <color=#F2B84B>맑은 소리</color>를 익힌다", When = g => g.Run.echo >= g.ArtCost(0), Done = g => g.ArtLevel(ArtId.Clear) > 0 || g.Stage > 0 },
            new Step { Text = "검은 돌은 소리를 삼키는 <color=#F2B84B>침묵석</color>이다. 곁의 연꽃을 울려 금을 낸다", When = g => g.Stats.lotusBought >= 3, Done = g => g.Stage >= 1 || (g.StoneActive && g.StoneProgress > 0.35) },
            new Step { Text = "<color=#F2B84B>B</color>를 눌러 붓을 들고, 호수에 길을 긋거나 도안을 고른다", When = g => g.BrushUnlocked, Done = g => g.Perm.pattern != 0 || g.Stats.strokesDrawn > 0 || g.Stage >= 3 },
            new Step { Text = "길 위를 누르면 물결이 그은 방향으로 꼬리를 물고 흐른다", When = g => g.BrushUnlocked && g.Layout.StrokeCount > 0, Done = g => g.Stats.longestHandsOff >= 12 || g.Stage >= 3 },
            new Step { Text = "<color=#E6EEF5>상 연꽃</color>을 심는다. 궁 다음에 상이 울리면 상생이 이어진다", When = g => g.ToneUnlocked(1) && g.Run.echo >= g.LotusCost(1), Done = g => g.Run.lotus[1] > 0 || g.Stats.bestStreak > 0 },
            new Step { Text = "맥이 한 칸 찼다. <color=#F2B84B>스페이스</color>로 맥놀이를 일으킨다", When = g => g.CanRelease, Done = g => g.Stats.fevers > 0 },
            new Step { Text = "길게 눌러 숨을 모았다가 놓는다. <color=#F2B84B>모아 치기</color>는 멀리까지 울린다", When = g => g.HeavyUnlocked, Done = g => g.Stats.heavies > 0 },
            new Step { Text = "손님이 지나간다. 그 곁을 눌러 물결로 맞이한다", When = g => g.Visitor.Active, Done = g => g.Stats.visitors > 0 },
            new Step { Text = "막히면 <color=#F2B84B>고요(Q)</color>에 든다. 오늘 밤의 울림이 여운으로 남는다", When = g => g.StillUnlocked, Done = g => g.Perm.nights > 0 },
            new Step { Text = "<color=#F2B84B>천문도(S)</color>에서 여운으로 별자리를 켠다", When = g => g.StarsUnlocked && g.Perm.afterglow >= 1, Done = g => Content.LitStars(g) > 0 },
            new Step { Text = "울림이 모일 때마다 <color=#F2B84B>범종</color>을 친다. 서른세 번이면 밤이 끝난다", When = g => g.InFinale, Done = g => g.Perm.bell >= 2 }
        };

        readonly Label _text;
        int _shown = -1;
        float _hold, _wait = 1.2f;

        public GuideLine()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("guide");
            Add(Ui.Box("guide__box", _text = Ui.Text("", "guide__text")));
            style.opacity = 0;
        }

        public void Tick(float dt, Game g, bool quiet)
        {
            int want = -1;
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
                if (want < 0 && Steps[i].When(g)) want = i;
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
        }
    }

    public sealed class TitleScreen : VisualElement
    {
        readonly Label _prompt, _state;
        float _t;

        public TitleScreen(GameUi ui)
        {
            pickingMode = PickingMode.Ignore;
            Ui.Classes(this, "fill title");
            Add(Ui.Box("title__col", Ui.Text("맥놀이", "title__name"), Ui.Text("가라앉은 종", "title__sub")));
            Add(Ui.Box("title__start", _prompt = Ui.Text("", "title__prompt"), _state = Ui.Text("", "title__state")));
            Add(Ui.Box("title__menu",
                Ui.Text("설정", "link").Press(() => { UiSound.Click(); ui.Open(ui.Settings); }),
                Ui.Text("끝내기", "link").Press(ui.Quit)));
        }

        public void Refresh(GameHost host)
        {
            var g = host.Game;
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
