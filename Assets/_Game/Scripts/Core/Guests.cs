using System;

namespace Maengnori.Core
{
    /// <summary>제야의 종이 부르는 이들 가운데 저마다의 놀이를 들고 찾아오는 넷. 저장된 차례이므로 바꾸지 않는다.</summary>
    public enum GuestId { Sweeper, Planter, Writer, Dog }

    public enum GuestPhase { Away, Coming, Playing, Thanks, Leaving }

    public sealed class GuestDef
    {
        /// <summary>종이 부르는 차례(BellLines), 처음 찾아오는 단계, 제철.</summary>
        public int Line, Stage, Act;
        /// <summary>도와준 뒤에 종이 부르는 이름.</summary>
        public string Helped;
        /// <summary>오고, 고마워하고, 떠나는 데 걸리는 시간.</summary>
        public float Comes, Thanks, Leaves;
    }

    /// <summary>
    /// 호수에 찾아오는 이들의 차례. 조각배의 사람까지 다섯이 한 번에 하나씩만 온다. 놀이는 저마다 다르고,
    /// 도와주면 호수에 무언가를 남긴다. 모른 체해도 잃는 것은 없고 나중에 다시 온다.
    /// </summary>
    public sealed partial class Game
    {
        public struct GuestInfo
        {
            public GuestPhase Phase;
            public GuestId Who;
            /// <summary>이 장면에 든 뒤 지난 시간과, 그 가운데 손을 대지 않은 채 지난 시간.</summary>
            public float Age, Idle;
            /// <summary>놀이의 한가운데. 개는 누각 앞 물가다.</summary>
            public float X, Y;
            /// <summary>전에 도와준 이가 다시 놀러 왔다.</summary>
            public bool Known;
            /// <summary>이번에 온 뒤로 손을 대 보았다.</summary>
            public bool Met;
            /// <summary>해낸 수. 산벚은 자란 마디, 개는 물어 온 것이다.</summary>
            public int Step;
            public int Misses;
        }

        /// <summary>한 사람을 도울 때마다 업적처럼 모든 울림에 더하는 몫.</summary>
        public const double GuestGain = 0.05;
        const float GuestPatience = 75;

        public GuestInfo Guest;
        public bool GuestHere => Guest.Phase != GuestPhase.Away;
        public GuestDef GuestRule => Content.Guests[(int)Guest.Who];
        public bool Playing(GuestId who) => Guest.Phase == GuestPhase.Playing && Guest.Who == who;
        public bool Helped(GuestId who) => Perm.guests[(int)who] > 0;
        public int GuestCount
        {
            get
            {
                int n = 0;
                foreach (int k in Perm.guests) if (k > 0) n++;
                return n;
            }
        }

        /// <summary>노래를 주고받거나 다독이는 박자를 맞추는 동안 악보와 호수가 숨을 죽인다.</summary>
        public bool Hushed => BoatHushes || Playing(GuestId.Planter) && !GuestWaits && Guest.Idle < 14;
        /// <summary>창이 호수를 가렸거나 다른 창을 보고 있어 손님이 제자리에 멎어 있다. 오는 길은 마저 와서, 소리를 듣고 돌아올 수 있다.</summary>
        public bool GuestWaits => Unwatched || Elsewhere && Guest.Phase == GuestPhase.Playing;

        // ─── 누가 언제 오는가 ─────────────────────────────────────────

        const int Singer = 0;
        /// <summary>다음 사람이 올 때까지 남은 시간.</summary>
        float _callIn;
        /// <summary>지금까지 다녀간 수와, 저마다 몇 번째로 다녀갔는지.</summary>
        int _calls;
        readonly int[] _came = new int[Content.Guests.Length + 1];
        // 자리를 못 찾고 있는 이와 그 번수, 그래서 잠시 건너뛸 이
        int _stuck = -1, _noRoom, _skip = -1;

        /// <summary>처음 올 때가 되었거나, 아직 이어 주지 못한 것이 있다. 0은 조각배의 사람, 그다음은 GuestId의 차례다.</summary>
        bool Due(int who) => who == Singer ? NextPhrase >= 0 : Stage >= Content.Guests[who - 1].Stage && Perm.guests[who - 1] == 0;
        bool Returns(int who) => who == Singer ? AnyPhrase() >= 0 : Stage >= Content.Guests[who - 1].Stage && Perm.guests[who - 1] > 0;

        bool AnyoneDue
        {
            get
            {
                for (int who = 0; who <= Content.Guests.Length; who++) if (Due(who)) return true;
                return false;
            }
        }

        /// <summary>기다리는 이가 있으면 그 가운데서, 없으면 아는 이 가운데서 고른다. 다녀간 지 오랜 이가 먼저이고 제철이면 조금 앞당긴다.</summary>
        int PickCaller()
        {
            for (int pass = 0; pass < 2; pass++)
            {
                int best = -1;
                float top = 0;
                for (int who = 0; who <= Content.Guests.Length; who++)
                {
                    if (who == _skip || !(pass == 0 ? Due(who) : Returns(who))) continue;
                    int since = _calls - _came[who];
                    float w = 0.01f + since + _rng.NextFloat();
                    if (since > 0 && who != Singer && Content.Guests[who - 1].Act == SeasonNow) w += 1.5f;
                    if (w <= top) continue;
                    top = w;
                    best = who;
                }
                if (best >= 0) return best;
            }
            return -1;
        }

        void SendCallersAway(float wait)
        {
            Boat = default;
            Guest = default;
            _callIn = wait;
        }

        /// <summary>한 사람이 떠난 뒤 다음 사람까지의 틈. 해가 뜬 뒤에는 달리 할 일이 없으므로 더 자주 온다. 못 만난 이가 있으면 더욱 그렇다.</summary>
        float NextCallIn() => AnyoneDue ? _rng.Range(130f, 190f) * (Perm.finished ? 0.2f : 1) : _rng.Range(280f, 400f) * (Perm.finished ? 0.3f : 1);

        void UpdateCallers(float dt)
        {
            if (!ScoreUnlocked || ActClearPending) return;
            if (BoatHere) UpdateBoat(dt);
            else if (GuestHere) UpdateGuest(dt);
            else if (!Unwatched && (_callIn -= dt) <= 0 && Sim.Count > 0)
            {
                int who = PickCaller();
                // 올 이가 없거나 댈 자리가 없으면 조금 뒤에 다시 본다
                if (who < 0)
                {
                    _callIn = _skip < 0 ? 30 : 10;
                    _skip = -1;
                }
                else if (who == Singer ? BoatArrives() : GuestArrives((GuestId)(who - 1)))
                {
                    _came[who] = ++_calls;
                    _noRoom = 0;
                    _skip = -1;
                }
                else
                {
                    _callIn = 10;
                    if (who != _stuck) _noRoom = 0;
                    _stuck = who;
                    if (++_noRoom < 6) return;
                    // 1분을 찾아도 자리가 없으면 다음 사람이 먼저 온다. 얼음꽃에 막힌 이가 남의 길까지 막지 않는다
                    _noRoom = 0;
                    _skip = who;
                    _callIn = 0;
                }
            }
        }

        /// <summary>기다리지 않고 바로 부른다. 시험하고 둘러볼 때 쓴다.</summary>
        public bool Summon(GuestId who)
        {
            SendCallersAway(45);
            return GuestArrives(who);
        }

        bool GuestArrives(GuestId who)
        {
            float s = BoatScale, x, y;
            switch (who)
            {
                case GuestId.Sweeper:
                    if (!FindRoom(PathHalf + 0.5f * s, PathWide + 0.4f * s, PathWide + 1.1f * s, 0.6f, -0.62f, 0.62f, out x, out y)) return false;
                    LaySnow();
                    break;
                case GuestId.Planter:
                    if (!FindRoom(RimRadius + 0.2f * s, RimRadius + 0.2f * s, RimRadius + 0.2f * s, 0.62f, -0.6f, 0.55f, out x, out y)) return false;
                    RestPat(1);
                    break;
                case GuestId.Writer:
                    if (!FindRoom(LaneWide + 0.2f * s, LaneHalf, LaneHalf, 0.62f, -0.24f, 0.24f, out x, out y)) return false;
                    FoldLetter(x, y);
                    break;
                default:
                    if (!HideLost()) return false;
                    DogHome(out x, out y);
                    Dog = new DogInfo { X = x, Y = y, Carry = -1 };
                    break;
            }
            Guest = new GuestInfo { Phase = GuestPhase.Coming, Who = who, X = x, Y = y, Known = Helped(who) };
            Events.Push(GameEventKind.GuestCame, x, y, Guest.Known ? 1 : 0, (int)who);
            return true;
        }

        void UpdateGuest(float dt)
        {
            if (GuestWaits)
            {
                // 다독이던 박자는 돌아왔을 때 처음부터 다시 센다
                if (Playing(GuestId.Planter)) RestPat(0.8f);
                return;
            }
            Guest.Age += dt;
            switch (Guest.Phase)
            {
                case GuestPhase.Coming:
                    if (Guest.Age < GuestRule.Comes) break;
                    Guest.Phase = GuestPhase.Playing;
                    Guest.Age = 0;
                    break;
                case GuestPhase.Playing:
                    Guest.Idle += dt;
                    switch (Guest.Who)
                    {
                        case GuestId.Sweeper: Sweep(dt); break;
                        case GuestId.Planter: Pat(dt); break;
                        case GuestId.Writer: Drift(dt); break;
                        default: Fetch(dt); break;
                    }
                    if (Guest.Phase == GuestPhase.Playing && Guest.Idle > GuestPatience) GuestDeparts();
                    break;
                case GuestPhase.Thanks:
                    if (Guest.Age >= GuestRule.Thanks) GuestDeparts();
                    break;
                case GuestPhase.Leaving:
                    if (Guest.Age >= GuestRule.Leaves) SendCallersAway(NextCallIn());
                    break;
            }
        }

        void GuestDeparts()
        {
            Guest.Phase = GuestPhase.Leaving;
            Guest.Age = 0;
            Events.Push(GameEventKind.GuestLeft, Guest.X, Guest.Y, index: (int)Guest.Who);
        }

        void Meet()
        {
            Guest.Met = true;
            Guest.Idle = 0;
        }

        /// <summary>도운 값. 끝을 본 뒤에는 셈이 멈춰 있어 아무것도 더하지 않는다.</summary>
        double Repay(bool known)
        {
            double gain = Perm.finished ? 0 : known ? Math.Max(Run.rate * 45, AverageValue * 60) : Math.Max(Run.rate * 90, AverageValue * 120);
            Gain(gain);
            return gain;
        }

        void GuestThanks()
        {
            int who = (int)Guest.Who;
            Guest.Phase = GuestPhase.Thanks;
            Guest.Age = 0;
            double gain = Repay(Guest.Known);
            Perm.guests[who] = Math.Min(99, Perm.guests[who] + 1);
            _paramsDirty = true;
            Events.Push(GameEventKind.GuestHelped, Guest.X, Guest.Y, gain, Guest.Known ? -1 - who : who);
        }

        // ─── 자리 ─────────────────────────────────────────────────────

        /// <summary>
        /// 돌과 누각, 돌볼 것을 비켜 연꽃이 가장 성긴 자리를 찾는다. 양옆 wide, 앞 low, 뒤 high만큼 비어야 한다.
        /// side와 front, back은 살펴볼 곳이고 호수 반지름의 비다.
        /// </summary>
        bool FindRoom(float wide, float low, float high, float side, float front, float back, out float x, out float y)
        {
            float best = float.MaxValue, edge = LakeRadius * 0.97f;
            x = y = 0;
            for (int tries = 0; tries < 90; tries++)
            {
                float cx = _rng.Range(-side, side) * LakeRadius, cy = _rng.Range(front, back) * LakeRadius;
                float l = cx - wide, r = cx + wide, b = cy - low, t = cy + high;
                if (Far(l, b) > edge || Far(r, b) > edge || Far(l, t) > edge || Far(r, t) > edge) continue;
                // 누각은 높아서 그 뒤까지 가린다
                if (Covers(l, r, b, t, 0, 0, P.InnerRadius + 0.5f) || t > 0 && b < LakeRadius * 0.45f && l < 1.9f && r > -1.9f) continue;
                bool clear = true;
                for (int k = Perm.stones; k <= Perm.stones + 1 && k < Content.StonesPerAct && !InFinale; k++)
                {
                    var stone = StonePosition(k);
                    // 돌은 솟아 있어 바로 뒤의 물도 가린다
                    if (Covers(l, r, b, t, stone.x, stone.y, StoneRadius + 0.5f) || Covers(l, r, b, t, stone.x, stone.y + 1.1f, StoneRadius + 0.2f)) clear = false;
                }
                foreach (var g in Run.targets) if (Covers(l, r, b, t, g.x * LakeRadius, g.y * LakeRadius, 0.9f)) clear = false;
                if (!clear) continue;
                // 먼 물은 작게 보인다. 되도록 앞에서 맞는다
                float cost = _rng.NextFloat() * 6 + Math.Max(0, cy / LakeRadius + 0.1f) * 40;
                for (int j = 0; j < Sim.Count; j++)
                    if (Sim.X[j] > l && Sim.X[j] < r && Sim.Y[j] > b && Sim.Y[j] < t) cost += Sim.StrokeOf[j] >= 0 ? 1 : 0.5f;
                if (cost >= best) continue;
                best = cost;
                x = cx;
                y = cy;
            }
            return best < float.MaxValue;
        }

        /// <summary>찾아온 이가 벌인 자리다. 여기에는 얼음꽃이나 새싹을 틔우지 않는다.</summary>
        bool InTheWay(float x, float y)
        {
            float s = BoatScale;
            if (BoatHere) return Math.Abs(x - Boat.X) < 3 * s && Math.Abs(y - Boat.Y + 0.85f * s) < 2.6f * s;
            float dx = Math.Abs(x - Guest.X), dy = Math.Abs(y - Guest.Y);
            if (!GuestHere) return false;
            switch (Guest.Who)
            {
                case GuestId.Sweeper: return dx < PathHalf + 0.9f * s && dy < PathWide + 1.2f * s;
                case GuestId.Planter: return Far(dx, dy) < RimRadius + 0.9f * s;
                case GuestId.Writer: return dx < LaneWide + 0.9f * s && dy < LaneHalf + 0.5f * s;
            }
            for (int i = 0; i < LostThings; i++) if (Far(_lostX[i] - x, _lostY[i] - y) < 1.5f * s) return true;
            return Far(dx, dy) < 1.6f * s;
        }

        static float Far(float x, float y) => (float)Math.Sqrt(x * x + y * y);

        static bool Covers(float l, float r, float b, float t, float x, float y, float radius)
        {
            float dx = x - Math.Max(l, Math.Min(r, x)), dy = y - Math.Max(b, Math.Min(t, y));
            return dx * dx + dy * dy < radius * radius;
        }
    }
}
