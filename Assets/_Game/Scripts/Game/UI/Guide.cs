using System;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    public enum Move { Tap, Hold, Drag, Press, Rub }

    /// <summary>시범을 보이는 손. 어디를 어떻게 누르는지 글 대신 몸짓으로 보여 준다.</summary>
    public sealed class GhostHand : VisualElement
    {
        const float Size = 1.12f;
        static readonly float[] Period = { 2.1f, 3.4f, 3.8f, 1.9f, 3.0f };

        Move _move;
        Vector2 _at, _from;
        Rect _on;
        float _turn, _t, _alpha;
        bool _want, _aside;

        public GhostHand()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            generateVisualContent += Draw;
        }

        /// <summary>물 위의 한 자리에서 보인다. from을 주면 거기서 at으로 이어지는 화살이 함께 그려진다.</summary>
        public void Aim(Move move, Vector2 at, Vector2? to = null)
        {
            Begin(move);
            _at = at;
            _aside = to.HasValue;
            _from = to ?? at;
        }

        /// <summary>단추 하나를 가리킨다. 오른쪽 상점은 왼쪽에서, 아래의 것은 위에서 짚어 값을 가리지 않는다.</summary>
        public void Aim(VisualElement on, bool fromLeft)
        {
            Begin(Move.Press);
            _on = this.WorldToLocal(on.worldBound);
            _turn = fromLeft ? 78 : -100;
            _at = fromLeft ? new Vector2(_on.xMin + 12, _on.center.y) : new Vector2(_on.center.x, _on.yMin + 12);
        }

        /// <summary>몸짓을 박자에 맞춘다. u는 한 번 도는 동안의 때(0~1)이고, Tap은 0.3에 손끝이 닿는다.</summary>
        public void Keep(float u) => _t = Mathf.Repeat(u, 1) * Period[(int)_move];

        public void Off() => _want = false;

        /// <summary>화면 왼쪽 아래의 도구 줄을 위에서 짚고 있다. 손이 바로 위의 알림을 가린다.</summary>
        public bool AtCorner => _want && _move == Move.Press && _turn < 0 && _on.xMin < 460;

        void Begin(Move move)
        {
            if (!_want || _move != move) _t = 0;
            _want = true;
            _move = move;
            _turn = 0;
            _aside = false;
        }

        public void Tick(float dt)
        {
            _t += dt;
            float was = _alpha;
            _alpha = Mathf.MoveTowards(_alpha, _want ? 1 : 0, dt / 0.35f);
            if (_alpha > 0 || was > 0) MarkDirtyRepaint();
        }

        static float K(float u, float a, float b) => Mathf.Clamp01((u - a) / (b - a));
        static float E(float k) => k * k * (3 - 2 * k);

        void Draw(MeshGenerationContext ctx)
        {
            if (_alpha < 0.01f) return;
            var p = new Pen(ctx, Vector2.zero, 1, _alpha);
            float u = Mathf.Repeat(_t / Period[(int)_move], 1);
            Color seal = Palette.Seal, mark = Palette.Mark;
            switch (_move)
            {
                case Move.Tap:
                {
                    float press = u < 0.3f ? E(K(u, 0.2f, 0.3f)) : 1 - E(K(u, 0.38f, 0.52f));
                    float show = E(K(u, 0, 0.14f)) * (1 - E(K(u, 0.84f, 1)));
                    if (_aside && u > 0.3f)
                    {
                        // 이 물결이 가 닿을 곳
                        float k = E(K(u, 0.3f, 0.62f)), fade = 1 - K(u, 0.8f, 1);
                        for (int i = 1; i <= 9; i++)
                        {
                            float q = i / 10f;
                            if (q < k) p.Dot(Ink.A(seal, fade), Mathf.Lerp(_at.x, _from.x, q), Mathf.Lerp(_at.y, _from.y, q) - 26 * Mathf.Sin(q * Mathf.PI), 3.2f);
                        }
                        if (k > 0.95f) p.Oval(Ink.A(seal, fade), 2.6f, _from.x, _from.y, 30 + 16 * K(u, 0.62f, 0.8f), 30 + 16 * K(u, 0.62f, 0.8f));
                    }
                    if (u > 0.28f && u < 0.86f)
                    {
                        float k = K(u, 0.28f, 0.86f);
                        p.Oval(Ink.A(mark, 1 - k), 2.6f, _at.x, _at.y, 10 + 86 * k, (10 + 86 * k) * Pen.Flat);
                        if (k > 0.2f) p.Oval(Ink.A(seal, 1 - k), 2, _at.x, _at.y, 86 * (k - 0.2f), 86 * (k - 0.2f) * Pen.Flat);
                    }
                    p.At(0, 0, 1, show).Hand(_at.x + 26 * (1 - E(K(u, 0, 0.2f))), _at.y + 22 * (1 - E(K(u, 0, 0.2f))), Size, press);
                    break;
                }
                case Move.Hold:
                {
                    float press = u < 0.16f ? E(K(u, 0.08f, 0.16f)) : 1 - E(K(u, 0.62f, 0.70f));
                    float show = E(K(u, 0, 0.08f)) * (1 - E(K(u, 0.90f, 1)));
                    float charge = K(u, 0.16f, 0.60f);
                    if (u < 0.62f)
                    {
                        // 붙들고 있는 동안 고리가 손끝으로 모이며 찬다
                        float r = Mathf.Lerp(66, 30, E(charge));
                        p.Oval(Ink.A(mark, 0.45f * show), 2, _at.x, _at.y, r, r * Pen.Flat);
                        if (charge > 0.01f) p.Arc(seal, 4, _at.x, _at.y, r, r * Pen.Flat, -90, -90 + 359 * charge);
                    }
                    else
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            float k = K(u, 0.62f + i * 0.04f, 0.94f);
                            if (k > 0 && k < 1) p.Oval(Ink.A(seal, 1 - k), 3.4f, _at.x, _at.y, 24 + 170 * k, (24 + 170 * k) * Pen.Flat);
                        }
                    }
                    p.At(0, 0, 1, show).Hand(_at.x, _at.y, Size, press);
                    break;
                }
                case Move.Drag:
                {
                    // 호수 위로 둥근 길을 긋는다
                    float show = E(K(u, 0, 0.08f)) * (1 - E(K(u, 0.90f, 1))), k = E(K(u, 0.12f, 0.80f));
                    float rx = _from.x - _at.x, ry = _from.y - _at.y;
                    Vector2 On(float q) => new Vector2(_at.x + Mathf.Cos((-90 + 360 * q) * Mathf.Deg2Rad) * rx, _at.y + Mathf.Sin((-90 + 360 * q) * Mathf.Deg2Rad) * ry);
                    if (k > 0.01f) p.Arc(Ink.A(seal, show), 5, _at.x, _at.y, rx, ry, -90, -90 + 359.5f * k);
                    var tip = On(k);
                    p.At(0, 0, 1, show).Hand(tip.x, tip.y, Size, 1);
                    break;
                }
                case Move.Rub:
                {
                    // 붙든 채 오가며 문지른다. 지나간 자리가 붓 자국처럼 남는다
                    float show = E(K(u, 0, 0.10f)) * (1 - E(K(u, 0.88f, 1))), k = K(u, 0.14f, 0.86f);
                    Vector2 On(float q) => Vector2.Lerp(_at, _from, E(Mathf.PingPong(q * 3, 1))) + new Vector2(0, (q - 0.5f) * 34);
                    int n = Mathf.CeilToInt(k * 36);
                    if (n > 1)
                    {
                        var line = new float[n * 2 + 2];
                        for (int i = 0; i <= n; i++)
                        {
                            var q = On(k * i / n);
                            line[i * 2] = q.x;
                            line[i * 2 + 1] = q.y;
                        }
                        p.Poly(Ink.A(seal, 0.8f * show), 4, line);
                    }
                    var tip = On(k);
                    p.At(0, 0, 1, show).Hand(tip.x, tip.y, Size, E(K(u, 0.06f, 0.14f)) * (1 - E(K(u, 0.86f, 0.92f))));
                    break;
                }
                default:
                {
                    float press = u < 0.42f ? E(K(u, 0.30f, 0.42f)) : 1 - E(K(u, 0.50f, 0.66f));
                    float wave = K(u, 0.40f, 0.95f), grow = 3 + 9 * wave, breath = 0.55f + 0.45f * Mathf.Cos(u * Mathf.PI * 2);
                    Frame(p, _on, 2, Ink.A(seal, 0.45f + 0.5f * breath), 3f);
                    if (wave > 0 && wave < 1) Frame(p, _on, grow, Ink.A(seal, 0.9f * (1 - wave)), 2.4f);
                    float back = 20 * (1 - E(K(u, 0.12f, 0.40f))) + 20 * E(K(u, 0.62f, 0.95f)), a = (_turn - 34 + 90 + 34) * Mathf.Deg2Rad;
                    var off = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * back;
                    var q = p.At(_at.x + off.x, _at.y + off.y, 1, 1, _turn);
                    q.Hand(0, 0, Size, press);
                    break;
                }
            }
        }

        static void Frame(in Pen p, Rect r, float out_, Color c, float w)
        {
            float x0 = r.xMin - out_, x1 = r.xMax + out_, y0 = r.yMin - out_, y1 = r.yMax + out_;
            p.Poly(c, w, x0, y0, x1, y0, x1, y1, x0, y1, x0, y0);
        }
    }

    /// <summary>한 번에 한 가지씩만 보여 주는 시범. 해내면 다시 나오지 않는다.</summary>
    public sealed class GuideLine : VisualElement
    {
        sealed class Step
        {
            public Func<Game, bool> When, Done;
            /// <summary>손을 어디에 놓을지 정한다. 놓을 자리가 없으면 거짓.</summary>
            public Func<GhostHand, GameUi, bool> Aim;
            /// <summary>해낼 때까지 거두지 않는다. 이것을 모르면 놀이가 시작되지 않는다.</summary>
            public bool Stay;
            /// <summary>때가 온 일이라 다른 시범보다 먼저 보인다.</summary>
            public bool Now;
        }

        // 순서는 저장 데이터의 비트 번호이므로 바꾸지 않는다
        static readonly Step[] Steps =
        {
            // 물을 눌러 연꽃을 울린다
            new Step { Stay = true, When = g => true, Done = g => g.Stats.taps >= 3 && g.Stats.resonances >= 6, Aim = (h, ui) => Lake(h, ui, Move.Tap, Near(ui, 0, 0)) },
            // 모인 울림으로 궁 연꽃을 심는다. 한 송이를 심은 뒤에도 살 수 있을 때만 짚는다
            new Step { Stay = true, When = g => g.Run.echo >= g.LotusCost(0), Done = g => g.Stats.lotusBought >= 2, Aim = (h, ui) => On(h, ui.Shop.Plate(0), true) },
            // 맑은 소리를 익힌다
            new Step { Stay = true, When = g => g.Run.echo >= g.ArtCost(0), Done = g => g.ArtLevel(ArtId.Clear) > 0 || g.Stage > 0, Aim = (h, ui) => On(h, ui.Shop.Tile(ArtId.Clear), true) },
            // 침묵석 곁의 연꽃을 울려 금을 낸다
            new Step { When = g => g.Stats.lotusBought >= 3, Done = g => g.Stage >= 1 || (g.StoneActive && g.StoneProgress > 0.35), Aim = Stone },
            // 붓을 든다
            new Step { When = g => g.BrushUnlocked, Done = g => g.Perm.pattern != 0 || g.Stats.strokesDrawn > 0 || g.Stage >= 3, Aim = (h, ui) => On(h, ui.Hud.ToolBrush, false) },
            // 길 위를 누르면 물결이 그은 방향으로 흐른다
            new Step { When = g => g.BrushUnlocked && g.Layout.StrokeCount > 0, Done = g => g.Stats.longestHandsOff >= 12 || g.Stage >= 3, Aim = Path },
            // 상 연꽃을 심는다
            new Step { When = g => g.ToneUnlocked(1) && g.Run.echo >= g.LotusCost(1), Done = g => g.Run.lotus[1] > 0 || g.Stats.bestStreak > 0, Aim = (h, ui) => On(h, ui.Shop.Plate(1), true) },
            // 맥이 찼다. 맥놀이를 일으킨다
            new Step { Now = true, When = g => g.CanRelease, Done = g => g.Stats.fevers > 0, Aim = (h, ui) => On(h, ui.Hud.PulseCore, false) },
            // 길게 눌러 모았다가 놓는다
            new Step { When = g => g.HeavyUnlocked && g.CanTap, Done = g => g.Stats.heavies > 0, Aim = (h, ui) => Lake(h, ui, Move.Hold, Near(ui, 0, -0.45f)) },
            // 지나가는 손님을 물결로 맞이한다
            new Step { Now = true, When = g => g.Visitor.Active && g.CanTap, Done = g => g.Stats.visitors > 0, Aim = (h, ui) => Lake(h, ui, Move.Tap, new Vector2(ui.Host.Game.Visitor.X, ui.Host.Game.Visitor.Y)) },
            // 고요에 든다
            new Step { When = g => g.StillUnlocked, Done = g => g.Perm.nights > 0, Aim = (h, ui) => On(h, ui.Hud.ToolStill, false) },
            // 별자리를 켠다
            new Step { When = g => g.StarsUnlocked && g.Perm.afterglow >= 1, Done = g => Content.LitStars(g) > 0, Aim = (h, ui) => On(h, ui.Hud.ToolSky, false) },
            // 범종을 친다. 칠 만큼 모였을 때만 짚는다
            new Step { When = g => g.CanRingBell, Done = g => g.Perm.bell >= 2, Aim = (h, ui) => On(h, ui.Hud.BellButton, false) },
            // 악보를 펴고 첫 칸에 음을 적는다
            new Step { When = g => g.ScoreUnlocked, Done = Wrote, Aim = (h, ui) => ui.ScoreOn ? On(h, ui.Sheet.FirstCell, true) : On(h, ui.Hud.ToolScore, false) },
            // 조각배에서 들은 가락을 차례로 받아 준다
            new Step { Now = true, When = g => g.Boat.Phase == BoatPhase.Listening && g.BoatHushes, Done = g => g.Perm.phrases != 0, Aim = Answer },
            // 눈길의 이쪽 끝을 문질러 쓸어 준다
            new Step { Now = true, When = g => g.Playing(GuestId.Sweeper) && g.Guest.Age > 1.5f, Done = g => g.Helped(GuestId.Sweeper), Aim = Sweep },
            // 다독인 물결이 테에 닿을 때 두드린다
            new Step { Now = true, When = g => g.Playing(GuestId.Planter), Done = g => g.Helped(GuestId.Planter), Aim = Beat },
            // 종이배 뒤의 물을 두드려 등불까지 민다
            new Step { Now = true, When = g => g.Playing(GuestId.Writer), Done = g => g.Helped(GuestId.Writer), Aim = Push },
            // 잃어버린 것이 떠 있는 곳을 두드려 막대를 던진다
            new Step { Now = true, When = g => g.Playing(GuestId.Dog), Done = g => g.Helped(GuestId.Dog), Aim = Fetch }
        };

        /// <summary>악보를 가르치는 시범의 번호와, 조각배와 찾아온 이를 맞는 시범이 시작되는 번호.</summary>
        public const int Compose = 13, Callers = 14;

        static bool Wrote(Game g)
        {
            foreach (int code in g.Perm.score) if (code != 0) return true;
            return false;
        }

        static bool Answer(GhostHand h, GameUi ui)
        {
            var g = ui.Host.Game;
            if (g.Boat.Step >= g.PhraseNotes) return false;
            g.BlossomPosition(g.BlossomOf(Score.ToneOf(g.PhraseCode(g.Boat.Step))), out float x, out float y);
            return Lake(h, ui, Move.Tap, new Vector2(x, y));
        }

        // 손님의 놀이는 손이 멎어 있을 때만 거든다. 스스로 하고 있으면 물러난다
        static bool Busy(Game g, float rest) => g.Guest.Met && g.Guest.Idle < rest;

        static readonly int[] Rows = { 2, 1, 3, 0, 4 };

        static bool Sweep(GhostHand h, GameUi ui)
        {
            var g = ui.Host.Game;
            if (Busy(g, 4)) return false;
            // 가운데 줄부터 짚고, 가장자리에만 남았으면 그 줄을 짚는다
            foreach (int r in Rows)
            for (int c = Game.SnowColumns - 1; c >= 0; c--)
            {
                if (!g.Snow(c, r)) continue;
                g.SnowAt(c, r, out float x, out float y);
                h.Aim(Move.Rub, Panel(ui, new Vector2(x, y)), Panel(ui, new Vector2(x - 1.8f * g.BoatScale, y)));
                return true;
            }
            return false;
        }

        static bool Beat(GhostHand h, GameUi ui)
        {
            var g = ui.Host.Game;
            // 두 번 맞추면 손을 거둔다. 거듭 놓치면 다시 나온다
            if (g.PatAge < 0 || g.Guest.Step >= 2 && g.Guest.Misses < 4) return false;
            Lake(h, ui, Move.Tap, new Vector2(g.Guest.X, g.Guest.Y - g.RimRadius));
            h.Keep(0.3f + (g.PatAge / g.PatBeat - 1) * 0.5f);
            return true;
        }

        static bool Push(GhostHand h, GameUi ui)
        {
            var g = ui.Host.Game;
            if (Busy(g, 5)) return false;
            h.Aim(Move.Tap, Panel(ui, new Vector2(g.LetterX, g.LetterY - 0.9f * g.BoatScale)), Panel(ui, new Vector2(g.Guest.X, g.BeaconY)));
            return true;
        }

        static bool Fetch(GhostHand h, GameUi ui)
        {
            var g = ui.Host.Game;
            if (g.Dog.Act != Game.DogAct.Sit || Busy(g, 4)) return false;
            for (int i = 0; i < Game.LostThings; i++)
            {
                if (g.LostFound(i)) continue;
                g.LostAt(i, out float x, out float y);
                return Lake(h, ui, Move.Tap, new Vector2(x, y));
            }
            return false;
        }

        static bool On(GhostHand h, VisualElement e, bool fromLeft)
        {
            if (e == null || e.panel == null || e.worldBound.width < 2 || e.resolvedStyle.display == DisplayStyle.None) return false;
            h.Aim(e, fromLeft);
            return true;
        }

        static Vector2 Panel(GameUi ui, Vector2 at) =>
            RuntimePanelUtils.CameraTransformWorldToPanel(ui.Root.panel, new Vector3(at.x, 0.12f, at.y), ui.Host.MainCamera);

        static bool Lake(GhostHand h, GameUi ui, Move move, Vector2 at)
        {
            h.Aim(move, Panel(ui, at));
            return true;
        }

        /// <summary>호수의 한 자리(반지름의 비)에서 가장 가까운 연꽃.</summary>
        static Vector2 Near(GameUi ui, float x, float y)
        {
            var g = ui.Host.Game;
            return Closest(g, new Vector2(x, y) * g.LakeRadius);
        }

        static Vector2 Closest(Game g, Vector2 to)
        {
            var best = to;
            float d = float.MaxValue;
            for (int i = 0; i < g.Sim.Count; i++)
            {
                var at = new Vector2(g.Sim.X[i], g.Sim.Y[i]);
                float k = (at - to).sqrMagnitude;
                if (k < d) { d = k; best = at; }
            }
            return best;
        }

        static bool Stone(GhostHand h, GameUi ui)
        {
            var g = ui.Host.Game;
            if (!g.StoneActive) return false;
            var (x, y) = g.StonePosition(g.Perm.stones);
            var stone = new Vector2(x, y);
            var from = Closest(g, stone);
            var to = RuntimePanelUtils.CameraTransformWorldToPanel(ui.Root.panel, new Vector3(x, 0.7f, y), ui.Host.MainCamera);
            h.Aim(Move.Tap, Panel(ui, from), to);
            return true;
        }

        static bool Path(GhostHand h, GameUi ui)
        {
            var g = ui.Host.Game;
            int best = -1;
            float d = float.MaxValue;
            for (int i = 0; i < g.Sim.Count; i++)
            {
                if (g.Layout.StrokeOf[i] < 0) continue;
                // 화면 앞쪽의 길 위를 짚는다
                float k = Mathf.Abs(g.Sim.X[i]) + (g.Sim.Y[i] > 0 ? g.Sim.Y[i] + 3 : 0);
                if (k < d) { d = k; best = i; }
            }
            if (best < 0) return false;
            return Lake(h, ui, Move.Tap, new Vector2(g.Sim.X[best], g.Sim.Y[best]));
        }

        readonly GameUi _ui;
        readonly GhostHand _hand;
        int _shown;
        float _hold, _wait, _clock;
        bool _aimed;

        // 하지 않은 시범이 자리를 차지하고 있으면 뒤의 것이 영영 나오지 못한다. 한동안 보인 뒤에는 물러났다가 나중에 다시 나온다
        const float First = 40, Again = 16, Rest = 150;
        readonly float[] _left = new float[Steps.Length], _until = new float[Steps.Length];

        /// <summary>지금 보이는 시범의 번호. 없으면 -1.</summary>
        public int Shown { get; private set; } = -1;
        /// <summary>알림이 쌓이는 자리 바로 아래를 짚고 있는가.</summary>
        public bool AtCorner => _hand.AtCorner;

        public GuideLine(GameUi ui = null)
        {
            _ui = ui;
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            Add(_hand = new GhostHand());
            Forget();
        }

        /// <summary>저장을 새로 열었다. 앞 판에서 물러나 있던 시범도 처음부터 다시 보인다.</summary>
        public void Forget()
        {
            Shown = _shown = -1;
            _hold = _clock = 0;
            _wait = 1.2f;
            _aimed = false;
            for (int i = 0; i < _left.Length; i++)
            {
                _left[i] = First;
                _until[i] = 0;
            }
        }

        /// <summary>차례와 상관없이 지금 해야 할 몸짓. 고요의 자리를 고를 때와 첫 획을 그을 때 쓴다.</summary>
        public void Ask(Move move, Vector2 at, Vector2? to = null)
        {
            Shown = -1;
            _hand.Aim(move, at, to);
            _aimed = true;
        }

        /// <summary>끝을 본 뒤에는 찾아오는 이를 맞는 법만 가르친다.</summary>
        public void Tick(float dt, Game g, bool quiet)
        {
            Choose(dt, g, quiet);
            if (_ui != null) _aimed = Shown >= 0 && Steps[Shown].Aim(_hand, _ui);
        }

        /// <summary>손을 거두는 것은 여기서 한다. 앞에서 거두면 Ask가 부르는 몸짓이 프레임마다 처음으로 돌아간다.</summary>
        public void Animate(float dt)
        {
            if (!_aimed) _hand.Off();
            _hand.Tick(dt);
        }

        void Choose(float dt, Game g, bool quiet)
        {
            _clock += dt;
            int want = -1;
            bool now = false;
            for (int i = 0; i < Steps.Length; i++)
            {
                if ((g.Perm.guide & (1 << i)) != 0) continue;
                if (Steps[i].Done(g))
                {
                    // 보이던 시범을 해냈으면 잠깐 두었다가 거둔다
                    if (_shown == i && _hold > 0) { _hold -= dt; want = i; break; }
                    g.Perm.guide |= 1 << i;
                    continue;
                }
                if (now || g.Perm.finished && i < Callers || _until[i] > _clock || (want >= 0 && !Steps[i].Now) || !Steps[i].When(g)) continue;
                want = i;
                now = Steps[i].Now;
            }
            if (quiet) want = -1;
            if (want != _shown)
            {
                _wait -= dt;
                Shown = -1;
                if (_wait > 0) return;
                _shown = want;
                _wait = 0.5f;
                _hold = 0.3f;
            }
            Shown = quiet ? -1 : _shown;
            if (Shown < 0 || Steps[_shown].Stay) return;
            // 손님과 스스로 놀고 있어 손을 거둔 동안은 보인 것으로 치지 않는다
            if (_shown >= Callers && _ui != null && !_aimed) return;
            if ((_left[_shown] -= dt) > 0) return;
            _left[_shown] = Again;
            _until[_shown] = _clock + Rest;
        }
    }
}
