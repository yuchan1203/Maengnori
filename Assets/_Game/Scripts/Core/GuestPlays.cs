using System;
using System.Collections.Generic;

namespace Maengnori.Core
{
    /// <summary>찾아온 이들의 놀이 넷. 문지르기, 박자 맞추기, 물결로 밀기, 던지고 물어 오기다.</summary>
    public sealed partial class Game
    {
        // ─── 손이 닿는 길 ─────────────────────────────────────────────

        /// <summary>손님의 자리를 눌렀으면 참. 이때는 물을 두드리지 않는다.</summary>
        public bool TouchGuest(float x, float y)
        {
            if (ActClearPending || Guest.Phase != GuestPhase.Playing) return false;
            float dx = x - Guest.X, dy = y - Guest.Y, s = BoatScale;
            switch (Guest.Who)
            {
                case GuestId.Sweeper:
                    if (!OnPath(x, y)) return false;
                    Meet();
                    _rubX = x;
                    _rubY = y;
                    Rub(x, y);
                    return true;
                case GuestId.Planter:
                    if (Far(dx, dy) > RimRadius + 0.45f * s) return false;
                    Meet();
                    Answer();
                    return true;
                default: return false;
            }
        }

        /// <summary>누른 채로 끈다. 빨리 움직여도 지나온 길을 빠짐없이 쓴다.</summary>
        public void DragGuest(float x, float y)
        {
            if (ActClearPending || !Playing(GuestId.Sweeper)) return;
            float dx = x - _rubX, dy = y - _rubY, d = Far(dx, dy), step = 0.35f * BoatScale;
            for (float at = step; at < d; at += step) Rub(_rubX + dx * at / d, _rubY + dy * at / d);
            Rub(x, y);
            _rubX = x;
            _rubY = y;
        }

        /// <summary>물을 두드린 자리가 손님에게 닿는다. 편지는 물결에 밀리고, 개는 던진 막대를 쫓는다.</summary>
        bool Reach(float x, float y, float radius, float power)
        {
            if (Playing(GuestId.Writer)) return Swell(x, y, radius, power);
            return Playing(GuestId.Dog) && Throw(x, y);
        }

        /// <summary>무위의 밤에는 물을 두드리지 못하지만 손님에게는 손이 닿는다.</summary>
        public bool Nudge(float x, float y) => !ActClearPending && InsideLake(x, y) && Reach(x, y, TapRadius, 1);

        // ─── 눈을 쓸던 벗 ─────────────────────────────────────────────

        // 얼어붙은 길을 왼쪽 끝에서부터 쓸어 온다. 오른쪽 절반을 손으로 문질러 쓸어 주면 길을 건너와 만난다
        public const int SnowColumns = 32, SnowRows = 5, SweepStrokes = 9;
        const float SweepSeconds = 10;

        readonly bool[] _snow = new bool[SnowColumns * SnowRows];
        int _snowLeft;
        float _rubX, _rubY;

        public float PathHalf => 3.4f * BoatScale;
        public float PathWide => 0.85f * BoatScale;
        public bool Snow(int column, int row) => _snow[row * SnowColumns + column];
        /// <summary>벗이 쓸어 온 만큼. 0은 왼쪽 끝, 1은 한가운데다.</summary>
        public float Swept { get; private set; }

        /// <summary>붓으로 그은 획처럼 길이 휘는 만큼. u는 왼쪽 끝(-1)에서 오른쪽 끝(1)이고, 값에 BoatScale을 곱해 쓴다.</summary>
        public static float PathBend(float u) => 0.24f * (float)Math.Sin(u * 2.7f + 0.5f);
        public float PathY(float x) => Guest.Y + PathBend((x - Guest.X) / PathHalf) * BoatScale;
        public bool OnPath(float x, float y) => Math.Abs(x - Guest.X) < PathHalf + 0.4f * BoatScale && Math.Abs(y - PathY(x)) < PathWide + 0.45f * BoatScale;

        public void SnowAt(int column, int row, out float x, out float y)
        {
            x = Guest.X + ((column + 0.5f) / SnowColumns * 2 - 1) * PathHalf;
            y = PathY(x) + ((row + 0.5f) / SnowRows * 2 - 1) * PathWide;
        }

        /// <summary>벗이 쥔 비의 끝.</summary>
        public void BroomAt(out float x, out float y)
        {
            x = Guest.X + (Swept - 1) * PathHalf;
            y = PathY(x) + (float)Math.Sin(Swept * SweepStrokes * Math.PI) * PathWide * 0.7f;
        }

        void LaySnow()
        {
            for (int i = 0; i < _snow.Length; i++) _snow[i] = true;
            _snowLeft = _snow.Length;
            Swept = 0;
        }

        int ClearSnow(float x, float y, float radius)
        {
            int n = 0;
            for (int r = 0; r < SnowRows; r++)
            for (int c = 0; c < SnowColumns; c++)
            {
                if (!Snow(c, r)) continue;
                SnowAt(c, r, out float sx, out float sy);
                if (Far(sx - x, sy - y) > radius) continue;
                _snow[r * SnowColumns + c] = false;
                n++;
            }
            _snowLeft -= n;
            return n;
        }

        void Rub(float x, float y)
        {
            if (!Playing(GuestId.Sweeper) || ClearSnow(x, y, 0.62f * BoatScale) == 0) return;
            Guest.Idle = 0;
            Events.Push(GameEventKind.GuestHand, x, y, 1 - _snowLeft / (double)_snow.Length, (int)GuestId.Sweeper);
            PathOpens();
        }

        /// <summary>길이 다 뚫렸으면 벗이 건너온다. 구석에 남은 몇 송이까지 찾아 쓸게 하지는 않는다.</summary>
        void PathOpens()
        {
            if (_snowLeft > _snow.Length * 0.04f) return;
            Array.Clear(_snow, 0, _snow.Length);
            _snowLeft = 0;
            GuestThanks();
        }

        void Sweep(float dt)
        {
            if (Swept >= 1) return;
            int stroke = (int)(Swept * SweepStrokes);
            Swept = Math.Min(1, Guest.Age / SweepSeconds);
            BroomAt(out float x, out float y);
            ClearSnow(x, y, 0.62f * BoatScale);
            if (Swept >= 1)
                for (int r = 0; r < SnowRows; r++)
                for (int c = 0; c < SnowColumns / 2; c++)
                {
                    if (!Snow(c, r)) continue;
                    _snow[r * SnowColumns + c] = false;
                    _snowLeft--;
                }
            if ((int)(Swept * SweepStrokes) != stroke || Guest.Age <= dt) Events.Push(GameEventKind.GuestActs, x, y, stroke, (int)GuestId.Sweeper);
            PathOpens();
        }

        // ─── 산벚을 심던 이 ───────────────────────────────────────────

        // 흙을 다독이면 물결이 테까지 번진다. 닿는 때에 맞춰 물을 두드리면 나무가 한 마디 자란다.
        // 다독임과 두드림이 같은 간격으로 번갈아 떨어져 다듬이질처럼 박자가 된다
        public const int TreeSteps = 5;
        // 궁 상 각 치 우. 한 마디 자랄 때마다 한 음씩 오른다
        static readonly int[] Rising = { 0, 1, 3, 4, 2 };
        /// <summary>나무의 step번째 마디가 내는 음. 1부터 센다.</summary>
        public static int TreeTone(int step) => Rising[Math.Max(1, Math.Min(TreeSteps, step)) - 1];

        float _patIn;
        bool _answered;

        public float RimRadius => 2.1f * BoatScale;
        /// <summary>물결이 테에 닿기까지 걸리는 시간. 자랄수록 조금씩 빨라진다.</summary>
        public float PatBeat { get; private set; }
        /// <summary>마지막으로 다독인 뒤 지난 시간. 아직 다독이기 전이면 음수다.</summary>
        public float PatAge { get; private set; }
        /// <summary>거듭 놓치면 너그러워진다.</summary>
        float PatWindow => 0.24f + 0.04f * Math.Min(4, Guest.Misses);

        void RestPat(float rest)
        {
            _patIn = rest;
            _answered = true;
            PatAge = -1;
            PatBeat = 1;
        }

        void Pat(float dt)
        {
            if (PatAge >= 0) PatAge += dt;
            if ((_patIn -= dt) > 0) return;
            PatBeat = 1 - 0.05f * Guest.Step;
            PatAge = 0;
            _patIn += 2 * PatBeat;
            _answered = false;
            Events.Push(GameEventKind.GuestActs, Guest.X, Guest.Y, PatBeat, (int)GuestId.Planter);
        }

        /// <summary>한 번 다독일 때 한 번만 받는다. 마구 두드려서는 자라지 않는다.</summary>
        void Answer()
        {
            if (_answered) return;
            _answered = true;
            if (Math.Abs(PatAge - PatBeat) > PatWindow)
            {
                Guest.Misses++;
                Events.Push(GameEventKind.GuestMiss, Guest.X, Guest.Y, index: (int)GuestId.Planter);
                return;
            }
            Guest.Step++;
            Events.Push(GameEventKind.GuestHand, Guest.X, Guest.Y, Guest.Step, (int)GuestId.Planter);
            if (Guest.Step >= TreeSteps) GuestThanks();
        }

        // ─── 편지를 못 부친 이 ────────────────────────────────────────

        struct Wash
        {
            public float In, X, Y, Power;
        }

        // 종이배로 접은 편지를 물에 띄운다. 물을 두드리면 물결이 배를 밀어, 건너편의 등불까지 보낼 수 있다
        readonly List<Wash> _washes = new List<Wash>();
        float _letterVX, _letterVY;

        public float LaneHalf => LakeRadius * 0.42f;
        public float LaneWide => 1.2f * BoatScale;
        public float LetterX { get; private set; }
        public float LetterY { get; private set; }
        /// <summary>쓴 이가 앉은 뗏목과, 편지를 받아 갈 등불. 둘 다 물길의 한가운데에 있다.</summary>
        public float RaftY => Guest.Y - LaneHalf + 0.4f * BoatScale;
        public float BeaconY => Guest.Y + LaneHalf - 0.6f * BoatScale;

        void FoldLetter(float x, float y)
        {
            _washes.Clear();
            _letterVX = _letterVY = 0;
            LetterX = x;
            LetterY = y - LaneHalf + 1.7f * BoatScale;
        }

        bool Swell(float x, float y, float radius, float power)
        {
            float dx = LetterX - x, dy = LetterY - y, d = Far(dx, dy), reach = Math.Max(radius * 1.35f, 2.8f * BoatScale);
            if (d > reach || _washes.Count >= 12) return false;
            Meet();
            _washes.Add(new Wash { In = d / (TapSpeed * 1.5f), X = x, Y = y, Power = power * (1 - 0.5f * d / reach) });
            return true;
        }

        void Drift(float dt)
        {
            float s = BoatScale;
            for (int i = _washes.Count - 1; i >= 0; i--)
            {
                var w = _washes[i];
                w.In -= dt;
                _washes[i] = w;
                if (w.In > 0) continue;
                _washes.RemoveAt(i);
                float dx = LetterX - w.X, dy = LetterY - w.Y, d = Far(dx, dy);
                // 배를 바로 눌렀으면 앞으로 민다
                if (d < 0.3f * s) { dx = 0; dy = d = 1; }
                _letterVX += dx / d * w.Power * 2.7f * s;
                _letterVY += dy / d * w.Power * 2.7f * s;
                Events.Push(GameEventKind.GuestHand, LetterX, LetterY, w.Power, (int)GuestId.Writer);
            }
            // 옆으로는 물길을 벗어나지 않고, 가만두면 바람에 조금씩 흔들린다
            _letterVX += (float)Math.Sin(Guest.Age * 0.8f) * 0.5f * s * dt;
            _letterVX *= (float)Math.Exp(-2.6f * dt);
            _letterVY *= (float)Math.Exp(-1.9f * dt);
            LetterX += _letterVX * dt;
            LetterY += _letterVY * dt;
            float side = LaneWide - 0.35f * s, off = LetterX - Guest.X, start = Guest.Y - LaneHalf + 1.7f * s;
            if (Math.Abs(off) > side)
            {
                LetterX = Guest.X + Math.Sign(off) * side;
                _letterVX *= -0.4f;
            }
            if (LetterY < start)
            {
                LetterY = start;
                _letterVY = 0;
            }
            if (Far(LetterX - Guest.X, LetterY - BeaconY) < 0.85f * s || LetterY > BeaconY) GuestThanks();
        }

        // ─── 함께 늙은 개 ─────────────────────────────────────────────

        public enum DogAct { Sit, Out, Back }

        public struct DogInfo
        {
            public DogAct Act;
            public float X, Y, AimX, AimY;
            /// <summary>물고 있는 것. 없으면 -1, 막대면 -2, 나머지는 잃어버린 것의 차례다.</summary>
            public int Carry;
            /// <summary>한 번에 헤엄친 시간.</summary>
            public float Swim;
        }

        public const int LostThings = 3;
        // 이름 없던 아이의 바람개비, 우물을 지킨 이의 두레박, 신을 벗어 준 이의 신, 바다를 못 본 이의 소라, 웃음이 크던 이의 탈
        static readonly int[] Keepsakes = { 2, 5, 7, 21, 22 };

        public DogInfo Dog;
        readonly float[] _lostX = new float[LostThings], _lostY = new float[LostThings];
        readonly int[] _lost = new int[LostThings];
        int _lostFound;

        /// <summary>잃어버린 것의 주인. BellLines의 차례다.</summary>
        public int LostOwner(int i) => _lost[i];
        public bool LostFound(int i) => (_lostFound >> i & 1) != 0;
        public void LostAt(int i, out float x, out float y)
        {
            x = _lostX[i];
            y = _lostY[i];
        }

        /// <summary>누각 앞 돌계단에 닿은 물가. 누각이 비스듬히 앉은 만큼 돌아가 있다.</summary>
        public void DogHome(out float x, out float y)
        {
            float r = P.InnerRadius + 0.35f;
            x = -0.407f * r;
            y = -0.914f * r;
        }

        /// <summary>잃어버린 것 셋을 서로 멀리, 누각에 가리지 않는 물에 둔다.</summary>
        bool HideLost()
        {
            _lostFound = 0;
            int from = _rng.Range(Keepsakes.Length);
            for (int i = 0; i < LostThings; i++)
            {
                bool placed = false;
                for (int tries = 0; tries < 80 && !placed; tries++)
                {
                    double a = _rng.NextFloat() * Math.PI * 2;
                    float r = _rng.Range(0.42f, 0.82f) * LakeRadius, x = (float)Math.Cos(a) * r, y = (float)Math.Sin(a) * r;
                    if (y > 0 && Math.Abs(x) < 0.34f * LakeRadius || y > 0.6f * LakeRadius) continue;
                    bool clear = !StoneActive;
                    if (StoneActive)
                    {
                        var stone = StonePosition(Perm.stones);
                        clear = Far(stone.x - x, stone.y - y) > StoneRadius + 1.4f;
                    }
                    for (int j = 0; j < i; j++) clear &= Far(_lostX[j] - x, _lostY[j] - y) > 0.5f * LakeRadius;
                    if (!clear) continue;
                    _lostX[i] = x;
                    _lostY[i] = y;
                    _lost[i] = Keepsakes[(from + i) % Keepsakes.Length];
                    placed = true;
                }
                if (!placed) return false;
            }
            return true;
        }

        bool Throw(float x, float y)
        {
            DogHome(out float hx, out float hy);
            if (Dog.Act != DogAct.Sit || Far(x - hx, y - hy) < 0.8f * BoatScale || Far(x, y) < P.InnerRadius * 0.9f) return false;
            Meet();
            float far = Far(x, y), keep = Math.Max(P.InnerRadius + 0.3f, Math.Min(LakeRadius * 0.96f, far)) / far;
            x *= keep;
            y *= keep;
            if (StoneActive)
            {
                // 돌에 바싹 던진 막대는 돌 곁에 떨어진다
                var stone = StonePosition(Perm.stones);
                float d = Far(x - stone.x, y - stone.y), off = StoneRadius + 0.6f;
                if (d < off && d > 1e-3f)
                {
                    x = stone.x + (x - stone.x) * off / d;
                    y = stone.y + (y - stone.y) * off / d;
                }
            }
            Dog.Act = DogAct.Out;
            Dog.AimX = x;
            Dog.AimY = y;
            Dog.Carry = -1;
            Dog.Swim = 0;
            Events.Push(GameEventKind.GuestActs, Dog.AimX, Dog.AimY, 0, (int)GuestId.Dog);
            return true;
        }

        void Fetch(float dt)
        {
            if (Dog.Act == DogAct.Sit) return;
            Guest.Idle = 0;
            if (Dog.Act == DogAct.Back) DogHome(out Dog.AimX, out Dog.AimY);
            if (!Paddle(dt)) return;
            if (Dog.Act == DogAct.Out)
            {
                // 던진 막대 가까이에 잃어버린 것이 있으면 그것을 물고 온다
                int near = -1;
                float least = 1.7f * BoatScale;
                for (int i = 0; i < LostThings; i++)
                {
                    float d = Far(_lostX[i] - Dog.X, _lostY[i] - Dog.Y);
                    if (LostFound(i) || d >= least) continue;
                    least = d;
                    near = i;
                }
                if (near >= 0 && least > 0.35f * BoatScale)
                {
                    Dog.AimX = _lostX[near];
                    Dog.AimY = _lostY[near];
                    return;
                }
                Dog.Carry = near >= 0 ? near : -2;
                Dog.Act = DogAct.Back;
                Dog.Swim = 0;
                Events.Push(GameEventKind.GuestActs, Dog.X, Dog.Y, near >= 0 ? 2 : 1, (int)GuestId.Dog);
                return;
            }
            Dog.Act = DogAct.Sit;
            int brought = Dog.Carry;
            Dog.Carry = -1;
            if (brought < 0) return;
            _lostFound |= 1 << brought;
            Guest.Step++;
            Events.Push(GameEventKind.GuestHand, Dog.X, Dog.Y, Guest.Step, (int)GuestId.Dog);
            if (Guest.Step >= LostThings) GuestThanks();
        }

        /// <summary>겨눈 곳으로 헤엄친다. 돌과 누각은 돌아서 간다. 닿으면 참.</summary>
        bool Paddle(float dt)
        {
            float step = 2.9f * BoatScale * dt, dx = Dog.AimX - Dog.X, dy = Dog.AimY - Dog.Y, d = Far(dx, dy);
            // 그새 돌이 솟아 닿을 수 없게 된 자리에서도 멎지 않는다
            if (d <= step || (Dog.Swim += dt) > 9)
            {
                Dog.X = Dog.AimX;
                Dog.Y = Dog.AimY;
                return true;
            }
            float x = Dog.X + dx / d * step, y = Dog.Y + dy / d * step;
            Round(ref x, ref y, 0, 0, P.InnerRadius + 0.2f, dx, dy, step);
            if (StoneActive)
            {
                var stone = StonePosition(Perm.stones);
                Round(ref x, ref y, stone.x, stone.y, StoneRadius + 0.5f, dx, dy, step);
            }
            Dog.X = x;
            Dog.Y = y;
            return false;
        }

        /// <summary>둥근 것 안으로 들어섰으면 가장자리로 밀어내고 가려던 쪽으로 돈다.</summary>
        static void Round(ref float x, ref float y, float cx, float cy, float radius, float dx, float dy, float step)
        {
            float ox = x - cx, oy = y - cy, o = Far(ox, oy);
            if (o >= radius || o < 1e-4f) return;
            ox /= o;
            oy /= o;
            float side = ox * dy - oy * dx >= 0 ? 1 : -1;
            x = cx + ox * radius - oy * side * step;
            y = cy + oy * radius + ox * side * step;
        }
    }
}
