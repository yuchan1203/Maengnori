using System;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>
    /// 돌이 깨질 때 뜨는 탁본. 한 계절이 비석 한 장이다. 위에는 선으로 새긴 그림이, 아래에는 돌마다 한 칸씩 글이 있다.
    /// 젖은 종이를 돌에 붙이고 먹방망이로 두드리면 새긴 자리만 희게 남는다. 아직 깨지 않은 돌의 칸은 비어 있다.
    /// </summary>
    public sealed class Stele : VisualElement
    {
        const float W = 940, H = 730, Pad = 38, PictureHigh = 360, Col = (W - Pad * 2) / Content.StonesPerAct, TextHigh = 250, MultHigh = 46;
        /// <summary>종이가 붙고, 큰 방망이로 바탕을 덮고, 작은 방망이로 새 획을 두드리고, 글이 다 드러나는 때(초).</summary>
        const float Wet = 0.35f, Broad = 1.6f, Fine = 2.8f, Read = 3.7f;
        const float LeaveSeconds = 0.45f, LingerSeconds = 0.8f;

        readonly VisualElement _paper, _past, _now;
        readonly WetSheet _wet;
        readonly Jeonggan _table;
        readonly VisualElement[] _says = new VisualElement[Content.StonesPerAct], _mults = new VisualElement[Content.StonesPerAct];
        readonly Label[] _multText = new Label[Content.StonesPerAct];
        int _act, _layer;
        float _t, _gone;
        int _struck;
        bool _want, _still;

        public bool Shown => _want;

        public Stele(Texture2D ground)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("stele");
            Add(_paper = Ui.Box("fill", new Takbon(ground, 61, 12)));
            _paper.Add(_past = Ui.Box("stele__picture").Rubbed(Rub.Line, 62));
            _past.generateVisualContent += ctx => { for (int i = 0; i < _layer; i++) Paintings.Draw(Brush(ctx, 9, _layer == Content.StonesPerAct - 1 ? Mathf.Lerp(0.5f, 1, Bright(Fine, Read)) : 0.5f), _act, i); };
            _table = new Jeonggan(63, Jeonggan.Even(Content.StonesPerAct, Col), new[] { TextHigh, MultHigh });
            // 세로글은 오른쪽에서 왼쪽으로 읽는다. 첫 돌이 맨 오른쪽 칸이다
            for (int i = Content.StonesPerAct - 1; i >= 0; i--) _table.Put(_says[i] = Ui.Box("stele__say"), _mults[i] = Ui.Box(null, _multText[i] = Ui.Text("", "stele__mult")));
            _table.AddToClassList("stele__table");
            _paper.Add(_table);
            // 새 겹은 종이가 걷힌 뒤에도 밤하늘에 잠깐 남으므로 종이 밖에 둔다
            Add(_now = Ui.Box("stele__picture").Rubbed(Rub.Line, 64));
            _now.generateVisualContent += ctx => Paintings.Draw(Brush(ctx, _want ? Mathf.Clamp01((_t - Broad) / (Fine - Broad)) : 1, 1), _act, _layer);
            // 젖은 종이는 새긴 것을 모두 덮는다. 두드린 자리에서만 흰 획이 솟는다
            Add(_wet = new WetSheet());
            this.Show(false);
        }

        Groove Brush(MeshGenerationContext ctx, float k, float alpha)
        {
            var r = ctx.visualElement.contentRect;
            float s = Mathf.Min(r.width / Paintings.W, r.height / Paintings.H);
            return new Groove(new Pen(ctx, new Vector2((r.width - Paintings.W * s) * 0.5f, (r.height - Paintings.H * s) * 0.5f), s), k, alpha, over: _want);
        }

        float Bright(float from, float to) => Mathf.SmoothStep(0, 1, (_t - from) / (to - from));

        /// <param name="still">움직임을 줄인다. 다 뜬 종이를 바로 보인다.</param>
        public void Open(int act, int layer, bool still)
        {
            _act = act;
            _layer = layer;
            _want = true;
            _still = still;
            _t = _gone = 0;
            _struck = 0;
            var def = Content.Acts[act];
            for (int i = 0; i < _says.Length; i++)
            {
                _says[i].Clear();
                bool on = i <= layer;
                _multText[i].Set(!on ? "" : i == layer ? Words.AllEcho + " " + Num.Mult(def.StoneMult) : Num.Mult(def.StoneMult));
                _mults[i].RemoveFromClassList("cell--on");
                _says[i].EnableInClassList("stele__say--now", i == layer);
                if (!on) continue;
                foreach (string line in def.Epitaph[i].Split('\n')) _says[i].Add(new Down("stele__line", 33, line));
            }
            _wet.Begin(act * Content.StonesPerAct + layer);
            _past.MarkDirtyRepaint();
            _now.MarkDirtyRepaint();
            this.Show(true);
            Tick(0);
            if (still) Finish();
        }

        /// <summary>다 드러났는가.</summary>
        public bool Done => _t >= Read;

        /// <summary>두드리는 것을 건너뛰고 다 뜬 종이를 보인다.</summary>
        public void Finish()
        {
            if (Done) return;
            _t = Read;
            Dress();
            _now.MarkDirtyRepaint();
        }

        public void Close()
        {
            if (!_want) return;
            _want = false;
            // 뒤의 선을 끊던 먹빛은 종이와 함께 사라져야 한다
            _now.MarkDirtyRepaint();
        }

        /// <summary>종이는 옆으로 걷히고, 새로 드러난 획만 밤하늘에 조금 더 머문다.</summary>
        void Leave(float dt)
        {
            _gone += dt;
            float k = Mathf.Clamp01(_gone / LeaveSeconds), m = _still ? k : Mathf.Clamp01(_gone / LingerSeconds);
            _paper.style.opacity = 1 - k;
            _paper.style.translate = new Translate(_still ? 0 : 70 * k * k, 0);
            _now.style.opacity = 1 - m * m;
            _now.style.scale = new Scale(Vector2.one * (_still ? 1 : 1 + 0.04f * m));
            if (m >= 1) this.Show(false);
        }

        public void Tick(float dt)
        {
            if (!this.Shown()) return;
            Fit();
            if (!_want) { Leave(dt); return; }
            if (Done && _t > Read) return;
            _t += dt;
            Dress();
        }

        // 화면이 좁거나 글자를 키우면 통째로 줄인다. 왼쪽 절반은 종각의 자리다
        void Fit()
        {
            float w = parent.resolvedStyle.width, h = parent.resolvedStyle.height;
            if (!(w > 1) || !(h > 1)) return;
            style.scale = new Scale(Vector2.one * Mathf.Min(1, w * 0.5f / W, h * 0.9f / H));
        }

        void Dress()
        {
            float lay = Mathf.Clamp01(_t / Wet);
            _paper.style.opacity = lay;
            _paper.style.translate = StyleKeyword.Null;
            _wet.style.opacity = _now.style.opacity = lay;
            int struck = _wet.Set(_t - Wet, Broad - Wet, Fine - Wet);
            // 방망이가 닿을 때마다 소리가 하나씩 난다. 건너뛴 것은 울리지 않는다
            if (struck > _struck && _t < Fine) UiSound.Play?.Invoke(_t < Broad ? "dab" : "pat");
            _struck = struck;
            _now.style.scale = StyleKeyword.Null;
            // 바탕을 덮는 동안에는 새 획이 그대로다
            if (_t >= Broad && _t < Fine + 0.1f) _now.MarkDirtyRepaint();
            if (_layer == Content.StonesPerAct - 1 && _t > Fine) _past.MarkDirtyRepaint();
            // 새 글은 읽는 차례로 밝아진다
            int all = 0, i = 0;
            foreach (var line in _says[_layer].Children()) all += line.childCount;
            foreach (var line in _says[_layer].Children())
            foreach (var letter in line.Children())
                letter.style.opacity = Mathf.Lerp(0.12f, 1, Mathf.Clamp01(((_t - Fine) / (Read - Fine) * (all + 3) - i++) / 3));
            _multText[_layer].style.opacity = _t >= Read ? 1 : 0;
            _mults[_layer].EnableInClassList("cell--on", _t >= Read);
        }
    }

    /// <summary>
    /// 돌에 붙인 젖은 종이. 먹방망이가 닿은 자리부터 걷혀 아래의 먹빛이 드러난다.
    /// 큰 방망이로 바탕을 덮은 뒤 작은 방망이로 그림을 메운다. 두 번, 한 번, 세 번으로 묶어 친다.
    /// </summary>
    sealed class WetSheet : VisualElement
    {
        const int Nx = 62, Ny = 49, Across = 5, Large = 15, Small = 10;
        const float Inset = 13;
        static readonly Color Damp = Palette.Hex(0xBBB8AF);
        static readonly float[] Beat = { 0, -0.40f, 0.15f, 0, -0.42f, -0.84f };

        struct Dab { public Vector2 At; public float R, When; }

        readonly Dab[] _dabs = new Dab[Large + Small];
        readonly float[] _left = new float[(Nx + 1) * (Ny + 1)];

        public WetSheet()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            this.Rubbed(Rub.Wet, 65);
            generateVisualContent += Draw;
        }

        /// <summary>두드릴 자리와 차례를 정한다.</summary>
        public void Begin(int seed)
        {
            var rng = new Rng((uint)(seed * 7919 + 31));
            // 왼쪽 위에서 시작해 줄을 바꿔 가며 바탕을 덮는다
            for (int i = 0; i < Large; i++)
            {
                int row = i / Across, col = row % 2 == 0 ? i % Across : Across - 1 - i % Across;
                _dabs[i] = new Dab
                {
                    At = new Vector2((col + 0.5f + rng.Range(-0.16f, 0.16f)) / Across, (row + 0.5f + rng.Range(-0.14f, 0.14f)) / (Large / Across)),
                    R = 196 * rng.Range(0.92f, 1.12f), When = (i + Beat[i % 6]) / Large
                };
            }
            for (int i = 0; i < Small; i++)
                _dabs[Large + i] = new Dab { At = new Vector2((i * 0.382f + rng.Range(-0.04f, 0.04f)) % 1 * 0.8f + 0.1f, rng.Range(0.10f, 0.46f)), R = 128 * rng.Range(0.9f, 1.15f), When = (i + Beat[i % 6]) / Small };
        }

        /// <param name="t">종이가 다 붙은 뒤로 흐른 때. 붙는 동안에는 음수이고 아직 두드리지 않는다.</param>
        /// <returns>지금까지 두드린 수.</returns>
        public int Set(float t, float broad, float fine)
        {
            this.Show(t < fine);
            int struck = 0;
            float w = contentRect.width, h = contentRect.height;
            for (int i = 0; i < _dabs.Length; i++) if (t >= When(i, broad, fine)) struck++;
            // 다 걷힌 종이는 보이지 않는다. 마디마다 거리를 재는 일이 무거우므로 그만둔다
            if (t >= fine) return struck;
            for (int y = 0, k = 0; y <= Ny; y++)
            for (int x = 0; x <= Nx; x++, k++)
            {
                var at = new Vector2(w * x / Nx, h * y / Ny);
                float left = 1;
                for (int i = 0; i < _dabs.Length; i++)
                {
                    ref var d = ref _dabs[i];
                    float when = When(i, broad, fine);
                    if (t < when) continue;
                    float far = Vector2.Distance(at, new Vector2(d.At.x * w, d.At.y * h)) / d.R;
                    if (far >= 1) continue;
                    // 큰 방망이는 바탕만 지난다. 새 획이 있는 그림 둘레에는 종이를 남긴다
                    float deep = i >= Large ? 0.97f : Mathf.Lerp(0.62f, 0.94f, Mathf.SmoothStep(0, 1, (y / (float)Ny - 0.46f) * 9));
                    left *= 1 - deep * Mathf.SmoothStep(0, 1, (1 - far) * 2.4f) * Mathf.Clamp01((t - when) * 16);
                }
                _left[k] = left * (1 - Mathf.Clamp01((t - fine + 0.30f) / 0.30f));
            }
            MarkDirtyRepaint();
            return struck;
        }

        float When(int i, float broad, float fine) => i < Large ? _dabs[i].When * broad : broad + _dabs[i].When * (fine - broad) * 0.86f;

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width - Inset * 2, h = contentRect.height - Inset * 2;
            if (w < 40 || h < 40) return;
            var m = ctx.Allocate((Nx + 1) * (Ny + 1), Nx * Ny * 6);
            for (int y = 0, k = 0; y <= Ny; y++)
            for (int x = 0; x <= Nx; x++, k++)
                m.SetNextVertex(new Vertex { position = new Vector3(Inset + w * x / Nx, Inset + h * y / Ny, Vertex.nearZ), tint = Ink.A(Damp, _left[k]) });
            for (int y = 0; y < Ny; y++)
            for (int x = 0; x < Nx; x++)
            {
                // 대각선이 한쪽으로 쏠리면 자국에 빗금이 생긴다. 바둑판처럼 번갈아 가른다
                int a = y * (Nx + 1) + x, b = a + Nx + 1;
                bool flip = (x + y) % 2 == 0;
                m.SetNextIndex((ushort)a); m.SetNextIndex((ushort)(a + 1)); m.SetNextIndex((ushort)(flip ? b + 1 : b));
                m.SetNextIndex((ushort)(flip ? a : a + 1)); m.SetNextIndex((ushort)(b + 1)); m.SetNextIndex((ushort)b);
            }
        }
    }

    /// <summary>
    /// 돌에 새긴 획. 획마다 두드리는 차례 가운데 제 몫이 있어, 먹이 닿는 대로 밝아진다.
    /// 사람과 종은 굵은 홈으로, 물과 눈과 바람은 가는 홈으로 새겼다.
    /// </summary>
    public readonly struct Groove
    {
        /// <summary>먹이 닿기 전에 젖은 종이에 비치는 만큼.</summary>
        const float Dim = 0.22f;

        public readonly Pen P;
        readonly float _k, _a, _wide;
        readonly bool _over;

        /// <param name="over">돌 위에 새긴다. 앞에 놓인 것이 제 둘레만큼 뒤의 선을 끊는다. 종이를 걷고 밤하늘에 남은 획에서는 끊지 않는다.</param>
        public Groove(in Pen p, float k, float alpha, float wide = 1, bool over = true)
        {
            P = p;
            _k = k;
            _a = alpha;
            _wide = wide;
            _over = over;
        }

        public Groove Fine => new Groove(P, _k, _a * 0.86f, 0.74f, _over);

        /// <summary>뒤의 선을 지우고 새 것을 새길 자리를 비운다. 둘레까지 조금 더 지운다.</summary>
        public void Clear(in Pen p, params float[] q)
        {
            if (!_over) return;
            p.Area(Palette.Ground, q);
            p.Poly(Palette.Ground, 7, q);
        }

        public float U(float from, float to)
        {
            float u = Mathf.Clamp01((_k - from) / (to - from));
            return Mathf.Lerp(Dim, 1, u * u * (3 - 2 * u));
        }

        public Color Cut(float from, float to, float a = 1) => Ink.A(Palette.Mark, a * _a * U(from, to));

        /// <summary>그림마다 다른 붓을 쓸 때 획의 굵기를 맞춘다.</summary>
        public float Thick(float w) => w * _wide;

        public void Line(float from, float to, float w, params float[] q) => P.Brush(Cut(from, to), w * _wide, 1, q);
        public void Thin(float from, float to, float w, params float[] q) => P.Brush(Cut(from, to, 0.82f), w * _wide, 1, q);

        /// <summary>속까지 다 파낸 면. 통째로 희게 남는다.</summary>
        public void Mass(float from, float to, params float[] q) => P.Blob(Cut(from, to), q);

        /// <summary>파낸 면 위에 남겨 둔 돌. 먹이 묻어 검은 선이 된다.</summary>
        public Color Left(float a = 1) => Ink.A(Palette.Ground, a);

        public void Dot(float from, float to, float x, float y, float r, float a = 1) => P.Dot(Cut(from, to, a), x, y, r);

        public void Ring(float from, float to, float w, float x, float y, float rx, float ry, float a = 1, float start = -90, float sweep = 359.9f) =>
            P.BrushArc(Cut(from, to, a), w * _wide, 1, x, y, rx, ry, start, sweep);
    }

    /// <summary>다섯 폭, 스무 겹. 가로 360, 세로 150칸에 새긴다. 돌에 새긴 것이라 움직이지 않는다.</summary>
    public static class Paintings
    {
        public const float W = 360, H = 150;

        public static void Draw(in Groove g, int act, int layer)
        {
            var m = g.Fine;
            switch (act * 4 + layer)
            {
                // ─── 늦여름: 해마다 울리던 종 ───
                case 0: // 종이 울린다
                    Hall(g, 180, 0, 0.35f);
                    Bell(g, 180, 38, 3.5f, 0.15f, 0.55f);
                    for (int i = 0; i < 3; i++)
                    {
                        float r = 46 + i * 15, a = 0.9f - i * 0.25f;
                        g.Ring(0.55f + i * 0.1f, 0.85f + i * 0.07f, 1.5f, 180, 72, r, r * 0.8f, a, -38, 76);
                        g.Ring(0.55f + i * 0.1f, 0.85f + i * 0.07f, 1.5f, 180, 72, r, r * 0.8f, a, 142, 76);
                    }
                    break;
                case 1: // 새해가 뜬다
                    m.Line(0, 0.35f, 1.8f, 238, 122, 262, 100, 280, 112, 300, 88, 322, 110, 336, 101, 354, 118);
                    g.Ring(0.3f, 0.6f, 2, 312, 74, 17, 17);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = (-172 + i * 20.5f) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        g.Thin(0.55f + i * 0.03f, 0.75f + i * 0.03f, 1.4f, 312 + c * 24, 74 + s * 24, 312 + c * 36, 74 + s * 36);
                    }
                    break;
                case 2: // 손으로 듣는 종지기
                    Keeper(g, 112, 128, 1.25f, 0, 0.7f, true);
                    for (int i = 0; i < 3; i++) g.Ring(0.7f + i * 0.08f, 0.88f + i * 0.06f, 1.1f, 152, 88, 6 + i * 5, 6 + i * 5, 0.9f - i * 0.25f);
                    break;
                case 3: // 긴 겨울
                    g.Line(0, 0.4f, 2.2f, 0, 40, 24, 46, 46, 36, 70, 42);
                    g.Thin(0.25f, 0.5f, 1.5f, 24, 46, 36, 60, 52, 64);
                    g.Thin(0.3f, 0.5f, 1.4f, 46, 36, 56, 22, 70, 18);
                    Snow(m, 0.35f, 7, 0, 360);
                    break;

                // ─── 가을: 이름을 부르던 밤 ───
                case 4: // 홀로 오르는 계단
                    for (int i = 0; i < 9; i++)
                    {
                        float x = 14 + i * 23, y = 142 - i * 9.4f;
                        g.Line(i * 0.05f, 0.18f + i * 0.05f, 1.8f, x, y, x + 23, y);
                        g.Thin(0.04f + i * 0.05f, 0.18f + i * 0.05f, 1.3f, x + 23, y, x + 23, y - 9.4f);
                    }
                    Keeper(g, 72, 118, 0.8f, 0.45f, 0.8f, false);
                    g.Dot(0.75f, 0.95f, 92, 98, 3);
                    m.Ring(0.5f, 0.9f, 1.3f, 60, 32, 14, 14, 0.8f);
                    break;
                case 5: // 치고 이름을 부른다
                    Hall(g, 282, 0, 0.35f);
                    Bell(g, 282, 40, 2.8f, 0.2f, 0.5f);
                    g.Line(0.45f, 0.6f, 5, 222, 76, 256, 74);
                    g.Thin(0.4f, 0.55f, 1.2f, 230, 34, 228, 74);
                    g.Thin(0.4f, 0.55f, 1.2f, 250, 34, 250, 73);
                    for (int i = 0; i < 4; i++) g.Ring(0.6f + i * 0.07f, 0.85f + i * 0.05f, 1.4f, 282, 66, 34 + i * 13, 27 + i * 10, 0.9f - i * 0.2f, 118, 124);
                    break;
                case 6: // 떠난 이 서른셋
                    for (int i = 0; i < 33; i++)
                    {
                        float a = i * 2.39996f, r = Mathf.Sqrt((i + 0.6f) / 33f);
                        float x = 156 + Mathf.Cos(a) * r * 118, y = 50 + Mathf.Sin(a) * r * 38;
                        g.Dot(i * 0.024f, 0.12f + i * 0.024f, x, y, 2.6f);
                    }
                    break;
                case 7: // 한 번에 한 사람씩. 종을 칠 때마다 등 하나가 뜬다
                {
                    const float x = 156, y = 36;
                    m.Thin(0, 0.6f, 1.2f, 250, 72, 214, 84, 186, 74, 166, 62, x, y + 16);
                    g.Clear(g.P, x - 8, y - 15, x + 8, y - 15, x + 14, y - 4, x + 14, y + 5, x + 7, y + 15, x - 7, y + 15, x - 14, y + 5, x - 14, y - 4);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        g.Line(0.5f, 0.8f, 2, x + s * 7, y - 14, x + s * 13, y - 7, x + s * 14, y + 3, x + s * 7, y + 14);
                        g.Thin(0.6f, 0.85f, 1.1f, x + s * 3, y - 14, x + s * 6.5f, y - 6, x + s * 7, y + 3, x + s * 3, y + 14);
                    }
                    g.Line(0.45f, 0.65f, 3, x - 8, y - 15, x + 8, y - 15);
                    g.Line(0.5f, 0.7f, 3, x - 8, y + 15, x + 8, y + 15);
                    g.Thin(0.45f, 0.65f, 1.4f, x - 5, y - 16, x, y - 23, x + 5, y - 16);
                    g.Mass(0.8f, 1, x, y - 7, x + 3.2f, y + 1, x + 2.2f, y + 5.5f, x - 2.2f, y + 5.5f, x - 3.2f, y + 1);
                    g.Ring(0.7f, 1, 1.2f, x, y, 30, 30, 0.7f);
                    break;
                }

                // ─── 겨울: 마지막 밤 ───
                case 8: // 눈 내리는 밤
                    Hall(g, 262, 0, 0.35f);
                    Bell(g, 262, 40, 2.9f, 0.2f, 0.5f);
                    m.Line(0.3f, 0.6f, 1.8f, 120, 137, 170, 133, 226, 139, 290, 136, 356, 139);
                    Snow(m, 0.3f, 11, 0, 360);
                    break;
                case 9: // 언 손
                    Keeper(g, 190, 131, 1.2f, 0, 0.55f, true);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = (i * 60 + 15) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        m.Line(0.55f + i * 0.03f, 0.78f + i * 0.03f, 1.6f, 230, 92, 230 + c * 15, 92 + s * 15);
                        m.Line(0.7f + i * 0.03f, 0.85f + i * 0.02f, 1.1f, 230 + c * 9 - s * 4, 92 + s * 9 + c * 4, 230 + c * 11, 92 + s * 11, 230 + c * 9 + s * 4, 92 + s * 9 - c * 4);
                    }
                    break;
                case 10: // 호수를 건너는 소리
                    m.Line(0, 0.3f, 1.4f, 2, 66, 22, 54, 44, 64, 66, 48, 92, 66);
                    m.Thin(0.1f, 0.4f, 1.2f, 2, 71, 60, 72, 140, 71);
                    for (int i = 0; i < 6; i++) g.Ring(0.25f + i * 0.09f, 0.55f + i * 0.09f, 2.1f - i * 0.22f, 206, 106, 30 + i * 31, 8 + i * 6.6f, 1 - i * 0.11f, 112, 136);
                    break;
                case 11: // 제 이름
                    g.Ring(0, 0.6f, 2, 190, 90, 46, 46);
                    g.Ring(0.35f, 0.9f, 1, 190, 90, 52, 52, 0.6f);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 30 * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        g.Thin(0.6f + i * 0.02f, 0.78f + i * 0.02f, 1.3f, 190 + c * 56, 90 + s * 56, 190 + c * 60, 90 + s * 60);
                    }
                    break;

                // ─── 봄: 울지 못한 종 ───
                case 12: // 밤이 붙들린다
                    // 바람 다섯 줄이 종에 붙들려 감긴다. 종은 그 앞에 서서 줄을 끊는다
                    for (int i = 0; i < 5; i++)
                    {
                        float y = 34 + i * 13, d = i % 2 == 0 ? 1 : -1;
                        m.Line(0.25f + i * 0.1f, 0.6f + i * 0.09f, 1.9f, 216 - d * 124, y + 10, 216 - d * 74, y - 7, 216 - d * 36, y + 4, 216, y + 9, 216 + d * 36, y + 1, 216 + d * 48, y - 12, 216 + d * 36, y - 17, 216 + d * 30, y - 9);
                    }
                    Bell(g, 216, 25, 2.75f, 0, 0.35f);
                    break;
                case 13: // 오지 않는 해. 물 밑에서 빛살만 뻗는다
                    m.Line(0, 0.4f, 1.8f, 4, 112, 96, 110, 180, 112, 264, 110, 356, 112);
                    g.Ring(0.35f, 0.6f, 1.9f, 296, 131, 7.5f, 7.5f);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 30 * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        g.Thin(0.55f + i * 0.02f, 0.75f + i * 0.02f, 1.3f, 296 + c * 11, 131 + s * 11, 296 + c * 15.5f, 131 + s * 15.5f);
                    }
                    break;
                case 14: // 가라앉는 종각
                    Hall(g, 84, 0, 0.55f, 14, 26);
                    for (int i = 0; i < 4; i++) m.Line(0.5f + i * 0.08f, 0.8f + i * 0.06f, 1.5f, 34 + i * 7, 114 + i * 9, 66, 111 + i * 9, 98, 115 + i * 9, 130, 111 + i * 9, 158 - i * 7, 114 + i * 9);
                    break;
                case 15: // 멀어지는 소리
                    for (int i = 0; i < 6; i++) g.Ring(i * 0.1f, 0.35f + i * 0.1f, 2.2f - i * 0.24f, 212, 52, 34 + i * 18, 28 + i * 6.6f, 0.95f - i * 0.12f, -46, 84);
                    g.Dot(0.75f, 1, 344, 34, 2.6f);
                    break;

                // ─── 여름: 돌아온 소리 ───
                case 16: // 떠도는 소리. 한 바퀴 감겼다가 종 뒤를 지나 물가로 내려온다
                    g.Line(0, 0.9f, 1.9f, 356, 30, 343, 25, 329, 22, 318, 20, 308, 25, 304, 34, 307, 42, 315, 45, 322, 41, 323, 31, 318, 22, 304, 16, 284, 17, 262, 28, 238, 36, 212, 32, 188, 27, 144, 40, 120, 43, 98, 35, 78, 33, 64, 42, 58, 54);
                    g.Dot(0.85f, 1, 58, 54, 3.2f);
                    break;
                case 17: // 흔들리는 꽃 한 송이
                    Lotus(g, 292, 120, 1.15f, 0, 0.7f, 5);
                    m.Line(0.6f, 0.85f, 1.4f, 254, 76, 246, 88, 252, 100);
                    m.Line(0.65f, 0.9f, 1.4f, 330, 76, 338, 88, 332, 100);
                    break;
                case 18: // 물을 두드린다
                    g.Thin(0, 0.25f, 1.3f, 58, 54, 70, 74, 80, 100, 86, 120);
                    for (int i = 0; i < 4; i++) m.Ring(0.25f + i * 0.13f, 0.55f + i * 0.13f, 2.2f - i * 0.3f, 88, 126, 14 + i * 17, 4.4f + i * 5.2f, 1 - i * 0.18f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (-150 + i * 30) * Mathf.Deg2Rad;
                        g.Thin(0.3f + i * 0.04f, 0.5f + i * 0.04f, 1.6f, 88 + Mathf.Cos(a) * 9, 118 + Mathf.Sin(a) * 9, 88 + Mathf.Cos(a) * 20, 118 + Mathf.Sin(a) * 22);
                    }
                    break;
                default: // 물 위로 오르는 종
                    Bell(g, 166, 34, 3.4f, 0.05f, 0.5f);
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * 22.5f * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        g.Thin(0.45f + i * 0.02f, 0.65f + i * 0.02f, 1.5f, 166 + c * 46, 66 + s * 46, 166 + c * (i % 2 == 0 ? 66 : 57), 66 + s * (i % 2 == 0 ? 66 : 57));
                    }
                    break;
            }
        }

        // ─── 되풀이해 나오는 것 ───────────────────────────────────────

        // 어깨가 좁고 아래로 부풀다가 입에서 살짝 오므라드는 우리 범종. 오른쪽 절반이고 왼쪽은 뒤집어 쓴다
        static readonly float[] BellSide = { 0, 1.2f, 2.9f, 1.5f, 4.0f, 2.4f, 4.7f, 5.0f, 5.35f, 9.0f, 5.7f, 12.5f, 5.65f, 14.6f, 5.3f, 17.0f };

        /// <summary>
        /// 종. 속까지 희게 파내고 무늬만 먹선으로 남긴다. 위에는 구부린 용(용뉴)과 소리통(음통), 어깨와 입에는 띠, 가운데에는 젖꼭지 밭(유곽)과 당목이 닿는 연꽃 자리(당좌)가 있다.
        /// </summary>
        static void Bell(in Groove g, float x, float y, float s, float from, float to)
        {
            float d = to - from;
            int n = BellSide.Length / 2;
            var q = new float[(n * 2 + 1) * 2];
            for (int i = 0; i < n; i++)
            {
                q[i * 2] = x + BellSide[i * 2] * s;
                q[i * 2 + 1] = q[(n * 2 - i) * 2 + 1] = y + BellSide[i * 2 + 1] * s;
                q[(n * 2 - i) * 2] = x - BellSide[i * 2] * s;
            }
            q[n * 2] = x;
            q[n * 2 + 1] = y + 17.6f * s;
            g.Clear(g.P, q);
            g.Clear(g.P, x - 2.4f * s, y + 2 * s, x - 2.4f * s, y - 2.6f * s, x + 2.8f * s, y - 2.6f * s, x + 2.8f * s, y + 2 * s);
            g.Line(from + d * 0.2f, from + d * 0.6f, 0.95f * s, x - 1.9f * s, y + 1.8f * s, x - 2.0f * s, y - 1.0f * s, x - 0.6f * s, y - 2.6f * s, x + 0.8f * s, y - 1.3f * s, x + 0.8f * s, y + 1.8f * s);
            g.Line(from + d * 0.3f, from + d * 0.7f, 1.0f * s, x + 2.4f * s, y + 1.8f * s, x + 2.4f * s, y - 2.3f * s);
            g.Mass(from, from + d * 0.5f, q);
            var p = g.P;
            Color ink = g.Left();
            foreach (float h in BellBands) p.Curve(ink, 1.1f, x - 7 * s, y + h * s, x, y + (h + 0.6f) * s, x + 7 * s, y + h * s);
            p.Poly(ink, 1.1f, x - 2.3f * s, y + 6.4f * s, x + 2.3f * s, y + 6.4f * s, x + 2.5f * s, y + 9.8f * s, x - 2.5f * s, y + 9.8f * s, x - 2.3f * s, y + 6.4f * s);
            for (int i = 0; i < 9; i++) p.Dot(ink, x + (i % 3 - 1) * 1.35f * s, y + (7.15f + i / 3 * 1.0f) * s, 0.34f * s);
            p.Dot(ink, x, y + 12.2f * s, 0.42f * s);
            for (int i = 0; i < 8; i++) p.Dot(ink, x + Mathf.Cos(i * 45 * Mathf.Deg2Rad) * 1.15f * s, y + (12.2f + Mathf.Sin(i * 45 * Mathf.Deg2Rad) * 1.15f) * s, 0.36f * s);
        }

        static readonly float[] BellBands = { 3.7f, 4.9f, 14.3f, 15.5f };

        /// <summary>종각. 물에 잠기는 그림에서는 기울고 다리가 짧다.</summary>
        static void Hall(in Groove g, float x, float from, float to, float turn = 0, float down = 0)
        {
            var p = g.P.At(x, 132 + down, 1, 1, turn);
            float d = to - from;
            Roof(g, p, from, from + d * 0.55f, from + d * 0.3f, from + d * 0.8f, from + d * 0.5f, to, down > 0);
        }

        /// <summary>용마루가 살짝 처지고 처마 끝이 들린 팔작지붕.</summary>
        static void Roof(in Groove g, in Pen p, float a0, float a1, float b0, float b1, float c0, float c1, bool sunk)
        {
            g.Clear(p, -23, -122, 0, -120, 23, -122, 36, -111, 52, -102, 69, -99, 40, -93, 0, -91, -40, -93, -69, -99, -52, -102, -36, -111, -23, -122);
            p.Brush(g.Cut(a0, a1), g.Thick(2.4f), 1, -69, -99, -52, -102, -36, -111, -23, -122, 0, -120, 23, -122, 36, -111, 52, -102, 69, -99);
            p.Brush(g.Cut(b0, b1, 0.9f), g.Thick(2), 1, -69, -99, -40, -93, 0, -91, 40, -93, 69, -99);
            for (int i = -5; i <= 5; i++)
            {
                float e = i * 11.4f / 68;
                p.Brush(g.Cut(b0 + (b1 - b0) * 0.3f, b1, 0.55f), g.Thick(1), 1, i * 3.9f, -118.5f, i * 7.2f, -106 + Mathf.Abs(i) * 0.4f, i * 11.4f, -92.5f - 7 * e * e);
            }
            float foot = sunk ? -38 : 0;
            for (int s = -1; s <= 1; s += 2)
            {
                p.Brush(g.Cut(c0, c1, 0.9f), g.Thick(1.7f), 1, s * 49, -92, s * 49, foot);
                p.Brush(g.Cut(c0, c1, 0.6f), g.Thick(1.1f), 1, s * 45, -92, s * 45, foot);
            }
            p.Brush(g.Cut(c0, c1, 0.7f), g.Thick(1.3f), 1, -49, -84, 0, -83.4f, 49, -84);
            if (sunk) return;
            p.Brush(g.Cut(c0, c1, 0.9f), g.Thick(1.8f), 1, -60, 0, 60, 0);
            p.Brush(g.Cut(c0, c1, 0.65f), g.Thick(1.4f), 1, -67, 5, 67, 5);
        }

        static void Keeper(in Groove g, float x, float y, float s, float from, float to, bool reach)
        {
            float d = to - from;
            g.Clear(g.P, x - 3.6f * s, y - 30 * s, x - 9 * s, y - 20 * s, x - 12 * s, y - 8 * s, x - 13.5f * s, y, x, y + 1.4f * s, x + 11.5f * s, y, x + 10 * s, y - 8 * s, x + 8 * s, y - 20 * s, x + 3.6f * s, y - 30 * s, x - 3.6f * s, y - 30 * s);
            g.Ring(from, from + d * 0.35f, 1.8f, x, y - 37 * s, 5 * s, 5.8f * s);
            g.Line(from + d * 0.2f, from + d * 0.75f, 2, x - 3.6f * s, y - 30 * s, x - 9 * s, y - 20 * s, x - 12 * s, y - 8 * s, x - 13.5f * s, y);
            g.Line(from + d * 0.3f, from + d * 0.8f, 2, x + 3.6f * s, y - 30 * s, x + 8 * s, y - 20 * s, x + 10 * s, y - 8 * s, x + 11.5f * s, y);
            g.Line(from + d * 0.6f, from + d * 0.9f, 1.8f, x - 13.5f * s, y, x, y + 1.4f * s, x + 11.5f * s, y);
            g.Thin(from + d * 0.6f, to, 1.3f, x - 3 * s, y - 29 * s, x + 1 * s, y - 18 * s, x - 1 * s, y - 2 * s);
            // 삿갓
            g.Line(from + d * 0.45f, from + d * 0.8f, 1.8f, x - 11 * s, y - 40 * s, x, y - 48 * s, x + 11 * s, y - 40 * s, x, y - 41.6f * s, x - 11 * s, y - 40 * s);
            if (reach) g.Line(from + d * 0.65f, to, 2, x + 4 * s, y - 28 * s, x + 16 * s, y - 25 * s, x + 31 * s, y - 32 * s);
            else g.Line(from + d * 0.65f, to, 2, x + 4 * s, y - 27 * s, x + 14 * s, y - 20 * s, x + 24 * s, y - 28 * s);
        }

        static readonly float[] PetalAt = { -58, 58, -32, 32, 0 };

        static void Lotus(in Groove g, float x, float y, float s, float from, float to, float sway)
        {
            float d = to - from;
            for (int i = 0; i < 5; i++)
            {
                float a = (PetalAt[i] + sway) * Mathf.Deg2Rad, c = Mathf.Cos(a), n = Mathf.Sin(a), l = (i == 4 ? 46 : i > 1 ? 43 : 36) * s, w = 9 * s;
                float A = from + d * i * 0.13f;
                g.Line(A, A + d * 0.4f, 1.9f, x, y, x + n * l * 0.45f - c * w, y - c * l * 0.45f - n * w, x + n * l, y - c * l, x + n * l * 0.45f + c * w, y - c * l * 0.45f + n * w, x, y);
            }
            g.Thin(from + d * 0.7f, to, 1.5f, x - 46 * s, y + 4, x - 18 * s, y + 8, x + 18 * s, y + 8, x + 46 * s, y + 4);
        }

        static void Snow(in Groove g, float from, int seed, float x0, float x1)
        {
            var rng = new Rng((uint)seed);
            for (int i = 0; i < 46; i++)
            {
                float x = rng.Range(x0, x1), y = rng.Range(3f, 147f), r = rng.Range(0.9f, 2.0f), at = rng.Range(0f, 0.4f);
                g.Dot(from + at, from + at + 0.2f, x, y, r, 0.9f);
            }
        }
    }
}
