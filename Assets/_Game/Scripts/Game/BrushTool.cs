using System.Collections.Generic;
using UnityEngine;
using Maengnori.Core;

namespace Maengnori
{
    /// <summary>호수에 끈 자국을 매끄러운 획으로 바꾼다. 좌표는 호수 반지름을 1로 본 값으로 넘긴다.</summary>
    public sealed class BrushTool
    {
        const int MaxPoints = 2000; // 큰 호수를 세 바퀴 도는 길이. 끝없이 문질러도 획이 무거워지지 않는다
        const float Step = 0.16f, Resample = 0.34f, CloseWithin = 1.0f, MinLength = 1.5f, MinLoop = 4f;

        readonly GameHost _host;
        readonly List<Stroke> _work = new List<Stroke>();
        readonly List<Vector2> _raw = new List<Vector2>();
        bool _drawing;

        public BrushTool(GameHost host) => _host = host;

        Game G => _host.Game;
        public bool Drawing => _drawing;
        public bool CanUndo => _work.Count > 0;
        /// <summary>마지막 획이 물결이 돌 수 있는 고리로 닫혔다.</summary>
        public bool Looped { get; private set; }

        /// <summary>붓을 들 때. 직접 그은 길이 있으면 거기에 이어서 긋는다.</summary>
        public void Begin()
        {
            _work.Clear();
            if (G.Pattern != PatternId.Free) return;
            foreach (var s in G.Perm.strokes) _work.Add(s.Clone());
        }

        public void Clear()
        {
            _work.Clear();
            Cancel();
        }

        public void Use(List<Stroke> strokes)
        {
            _work.Clear();
            _work.AddRange(strokes);
            Apply();
        }

        public void Undo()
        {
            if (_work.Count == 0) return;
            _work.RemoveAt(_work.Count - 1);
            Apply();
        }

        void Apply()
        {
            if (_work.Count == 0) { G.ChoosePattern(PatternId.Scatter); return; }
            var copy = new List<Stroke>();
            foreach (var s in _work) copy.Add(s.Clone());
            G.SetStrokes(copy);
        }

        Vector2 Inside(Vector2 p)
        {
            float d = p.magnitude, max = G.LakeRadius * 0.955f, min = G.P.InnerRadius + 0.35f;
            if (d > max) return p * (max / d);
            if (d < min) return d < 0.01f ? new Vector2(min, 0) : p * (min / d);
            return p;
        }

        public void Down(Vector2 at)
        {
            _drawing = true;
            _raw.Clear();
            _raw.Add(Inside(at));
        }

        public void Move(Vector2 at)
        {
            if (!_drawing || _raw.Count >= MaxPoints) return;
            at = Inside(at);
            var last = _raw[_raw.Count - 1];
            float d = Vector2.Distance(last, at);
            if (d < Step) return;
            // 빠르게 끌어 점이 드문 자리를 메운다
            int n = Mathf.Min(40, Mathf.FloorToInt(d / Step));
            for (int i = 1; i <= n; i++) _raw.Add(Inside(Vector2.Lerp(last, at, i / (float)n)));
            _host.Lake.Draft(Build(false));
            if (Random.value < 0.5f) _host.Lake.Mote(new Vector3(at.x, 0.1f, at.y), new Vector3(Random.Range(-.3f, .3f), Random.Range(.4f, .9f), Random.Range(-.3f, .3f)), Palette.Lin(Palette.Gold) * 1.5f, 0.07f, 0.8f);
        }

        public bool Up()
        {
            if (!_drawing) return false;
            _drawing = false;
            _host.Lake.Draft(null);
            var s = Build(true);
            if (s == null) return false;
            if (_work.Count >= LotusLayout.MaxStrokes) _work.RemoveAt(0);
            _work.Add(s);
            Looped = G.Circles(s);
            Apply();
            return true;
        }

        public void Cancel()
        {
            _drawing = false;
            _raw.Clear();
            _host.Lake.Draft(null);
        }

        Stroke Build(bool final)
        {
            if (_raw.Count < 3) return null;
            float length = 0;
            for (int i = 1; i < _raw.Count; i++) length += Vector2.Distance(_raw[i - 1], _raw[i]);
            if (final && length < MinLength) return null;
            bool closed = length > MinLoop && Vector2.Distance(_raw[0], _raw[_raw.Count - 1]) < CloseWithin;

            // 손떨림을 고른다
            var a = new List<Vector2>(_raw);
            var b = new List<Vector2>(_raw);
            for (int pass = 0; pass < 7; pass++)
            {
                for (int i = 0; i < a.Count; i++)
                {
                    if (!closed && (i == 0 || i == a.Count - 1)) { b[i] = a[i]; continue; }
                    var p = a[(i - 1 + a.Count) % a.Count];
                    var n = a[(i + 1) % a.Count];
                    b[i] = (p + a[i] * 2 + n) * 0.25f;
                }
                (a, b) = (b, a);
            }

            var s = new Stroke { closed = closed };
            float inv = 1f / G.LakeRadius, carry = 0;
            s.Add(a[0].x * inv, a[0].y * inv);
            for (int i = 1; i < a.Count; i++)
            {
                var from = a[i - 1];
                float seg = Vector2.Distance(from, a[i]);
                while (carry + seg >= Resample)
                {
                    from = Vector2.Lerp(from, a[i], (Resample - carry) / seg);
                    seg = Vector2.Distance(from, a[i]);
                    carry = 0;
                    var q = Inside(from);
                    s.Add(q.x * inv, q.y * inv);
                }
                carry += seg;
            }
            if (closed && s.Count > 3)
            {
                // 고리의 끝점이 시작점과 겹치면 물결이 제자리에서 맴돈다
                float dx = s.x[0] - s.x[s.Count - 1], dy = s.y[0] - s.y[s.Count - 1];
                if (Mathf.Sqrt(dx * dx + dy * dy) * G.LakeRadius < Resample * 0.6f)
                {
                    s.x.RemoveAt(s.x.Count - 1);
                    s.y.RemoveAt(s.y.Count - 1);
                }
            }
            return s.Count < 3 ? null : s;
        }
    }
}
