using System;

namespace Maengnori.Core
{
    public enum BoatPhase { Away, Coming, Singing, Listening, Thanks, Leaving }

    /// <summary>
    /// 노래를 못 끝낸 이의 조각배. 잊어버린 노래를 한 마디씩 불러 보고, 물에 띄운 꽃을 차례로 두드려
    /// 받아 주면 그 마디를 되찾는다. 메기고 받는 소리다. 틀려도 잃는 것은 없다.
    /// </summary>
    public sealed partial class Game
    {
        public struct BoatInfo
        {
            public BoatPhase Phase;
            /// <summary>이 장면에 든 뒤 지난 시간. 다시 부르기 전에 숨을 고를 때는 음수다.</summary>
            public float Age;
            /// <summary>머무는 자리와, 오고 가는 먼 물가.</summary>
            public float X, Y, FarX, FarY;
            public int Phrase;
            /// <summary>이미 되찾은 마디를 다시 부르러 왔다.</summary>
            public bool Known;
            /// <summary>적어도 한 번은 끝까지 들었다.</summary>
            public bool Heard;
            /// <summary>이번에 온 뒤로 꽃이나 배를 눌러 보았다.</summary>
            public bool Met;
            /// <summary>부르는 중이면 지금까지 부른 음, 듣는 중이면 지금까지 받은 음의 수.</summary>
            public int Step;
            public int Misses, Rounds;
        }

        public const float BoatComes = 7f, BoatThanks = 2.6f, BoatLeaves = 9f;
        /// <summary>꽃을 따라 두드리는 놀이라서 악보보다 조금 천천히 부른다.</summary>
        public const float BoatHalf = 0.36f;
        const float BoatPatience = 9f;
        const int BoatRounds = 4;

        /// <summary>호수가 화면에 없거나 다른 일을 하고 있다. 배가 새로 오지 않고, 와 있던 배는 부르기 전으로 돌아가 기다린다.</summary>
        public bool Unwatched;

        public BoatInfo Boat;
        float _boatIn;
        readonly int[] _phraseCode = new int[Score.MostNotes], _phraseAt = new int[Score.MostNotes];
        public int PhraseNotes { get; private set; }
        public int PhraseCode(int k) => _phraseCode[k];
        /// <summary>k번째 음을 부르는 시각.</summary>
        public float PhraseTime(int k) => 0.6f + _phraseAt[k] * BoatHalf;

        public bool BoatHere => Boat.Phase != BoatPhase.Away;
        public bool BoatSings => Boat.Phase == BoatPhase.Singing || Boat.Phase == BoatPhase.Listening || Boat.Phase == BoatPhase.Thanks;
        /// <summary>노래를 주고받는 동안 악보와 호수가 숨을 죽인다. 한 번 불러도 대꾸가 없으면 다시 저 할 일을 한다.</summary>
        public bool BoatHushes => BoatSings && !Unwatched && (Boat.Met || Boat.Rounds == 0);
        /// <summary>두 번 틀리면 다음 꽃이 스스로 흔들려 알려 준다.</summary>
        public bool BoatHints => Boat.Phase == BoatPhase.Listening && Boat.Misses >= 2 && Boat.Age > 1.2f;

        // ─── 물에 띄운 꽃 ─────────────────────────────────────────────

        // 왼쪽부터 낮은 소리. 궁상각치우
        static readonly int[] Pitch = { (int)Tone.Gung, (int)Tone.Sang, (int)Tone.Gak, (int)Tone.Chi, (int)Tone.U };

        /// <summary>호수가 넓어지면 멀리서 보므로 배와 꽃도 함께 커진다.</summary>
        public float BoatScale => LakeRadius / 10.5f;
        public int BlossomCount => UnlockedTones;

        public int BlossomTone(int k)
        {
            foreach (int t in Pitch)
                if (ToneUnlocked(t) && k-- == 0) return t;
            return 0;
        }

        /// <summary>그 음의 꽃이 놓인 차례. 아직 깨어나지 않은 음이면 첫 꽃이다.</summary>
        public int BlossomOf(int tone)
        {
            for (int k = 0; k < BlossomCount; k++) if (BlossomTone(k) == tone) return k;
            return 0;
        }

        public void BlossomPosition(int k, out float x, out float y)
        {
            float s = BoatScale, off = k - (BlossomCount - 1) * 0.5f;
            x = Boat.X + off * 1.55f * s;
            y = Boat.Y - (1.75f - off * off * 0.10f) * s;
        }

        int BlossomAt(float x, float y)
        {
            float r = 0.76f * BoatScale;
            for (int k = 0; k < BlossomCount; k++)
            {
                BlossomPosition(k, out float bx, out float by);
                if ((x - bx) * (x - bx) + (y - by) * (y - by) <= r * r) return k;
            }
            return -1;
        }

        /// <summary>배나 꽃을 눌렀으면 참. 이때는 물을 두드리지 않는다.</summary>
        public bool TouchBoat(float x, float y)
        {
            if (ActClearPending || Boat.Phase != BoatPhase.Singing && Boat.Phase != BoatPhase.Listening) return false;
            int k = BlossomAt(x, y);
            if (k < 0)
            {
                float dx = x - Boat.X, dy = y - Boat.Y, r = 0.8f * BoatScale;
                if (dx * dx + dy * dy > r * r) return false;
                // 배를 두드리면 다시 불러 준다
                Boat.Met = true;
                if (Boat.Phase == BoatPhase.Listening) SingAgain(0.3f);
                return true;
            }
            Boat.Met = true;
            if (Boat.Phase == BoatPhase.Singing)
            {
                // 처음 한 번은 끝까지 들어야 한다. 다시 부르는 중이면 바로 받아도 된다
                if (!Boat.Heard) return true;
                Boat.Phase = BoatPhase.Listening;
                Boat.Step = 0;
            }
            Boat.Age = 0;
            BlossomPosition(k, out float bx, out float by);
            int tone = BlossomTone(k);
            if (Score.ToneOf(_phraseCode[Boat.Step]) != tone)
            {
                Boat.Misses++;
                Events.Push(GameEventKind.BoatMissed, bx, by, k, tone);
                SingAgain(1.1f);
                return true;
            }
            Events.Push(GameEventKind.BoatHeard, bx, by, k, _phraseCode[Boat.Step]);
            if (++Boat.Step >= PhraseNotes) Recover();
            return true;
        }

        void SingAgain(float rest)
        {
            Boat.Phase = BoatPhase.Singing;
            Boat.Age = -rest;
            Boat.Step = 0;
        }

        void Recover()
        {
            Boat.Phase = BoatPhase.Thanks;
            Boat.Age = 0;
            // 끝을 본 뒤에는 셈이 멈춰 있다. 노래만 돌아온다
            double gain = Perm.finished ? 0 : Boat.Known ? Math.Max(Run.rate * 45, AverageValue * 60) : Math.Max(Run.rate * 90, AverageValue * 120);
            Gain(gain);
            if (!Boat.Known)
            {
                Perm.phrases |= 1 << Boat.Phrase;
                _paramsDirty = true;
                // 노래가 다 이어지면 호수가 처음부터 끝까지 부른다
                if (SongWhole) Perm.scoreOld = Perm.scoreOn = true;
            }
            Events.Push(GameEventKind.PhraseFound, Boat.X, Boat.Y, gain, Boat.Known ? -1 - Boat.Phrase : Boat.Phrase);
        }

        // ─── 오고 가기 ────────────────────────────────────────────────

        /// <summary>지금 되찾을 수 있는 다음 마디. 없으면 -1.</summary>
        public int NextPhrase
        {
            get
            {
                for (int i = 0; i < Score.Phrases.Length; i++)
                    if (!HasPhrase(i)) return Stage >= Score.Phrases[i].Stage ? i : -1;
                return -1;
            }
        }

        /// <summary>되찾은 마디에서 다시 부를 하나를 고른다. 깨어나지 않은 음이 든 마디는 받아 줄 꽃이 없어 부르지 않는다.</summary>
        int AnyPhrase()
        {
            int from = _rng.Range(Score.Phrases.Length);
            for (int n = 0; n < Score.Phrases.Length; n++)
            {
                int i = (from + n) % Score.Phrases.Length;
                if (HasPhrase(i) && Stage >= Score.Phrases[i].Stage) return i;
            }
            return -1;
        }

        void SendBoatAway(float wait)
        {
            Boat = default;
            _boatIn = wait;
        }

        void UpdateBoat(float dt)
        {
            if (!ScoreUnlocked || ActClearPending) return;
            if (Unwatched)
            {
                if (Boat.Phase == BoatPhase.Away) return;
                if (Boat.Phase == BoatPhase.Singing || Boat.Phase == BoatPhase.Listening) { SingAgain(0.8f); return; }
            }
            Boat.Age += dt;
            switch (Boat.Phase)
            {
                case BoatPhase.Away:
                    _boatIn -= dt;
                    if (_boatIn > 0 || Sim.Count == 0) break;
                    int phrase = NextPhrase;
                    bool known = phrase < 0;
                    if (known) phrase = AnyPhrase();
                    if (phrase < 0) { _boatIn = 30; break; }
                    if (!FindBerth(out float x, out float y)) { _boatIn = 10; break; }
                    // 늘 가까운 물가에서 온다. 누각을 가로지르지 않는다
                    float far = (LakeRadius + 5) / Math.Max(1, (float)Math.Sqrt(x * x + y * y));
                    Boat = new BoatInfo { Phase = BoatPhase.Coming, X = x, Y = y, FarX = x * far, FarY = y * far, Phrase = phrase, Known = known };
                    PhraseNotes = Score.Notes(Score.Phrases[phrase], _phraseCode, _phraseAt);
                    Events.Push(GameEventKind.BoatCame, x, y, known ? 1 : 0, phrase);
                    break;
                case BoatPhase.Coming:
                    if (Boat.Age >= BoatComes) SingAgain(0.4f);
                    break;
                case BoatPhase.Singing:
                    if (Boat.Step < PhraseNotes)
                    {
                        if (Boat.Age < PhraseTime(Boat.Step)) break;
                        int code = _phraseCode[Boat.Step], k = BlossomOf(Score.ToneOf(code));
                        BlossomPosition(k, out float bx, out float by);
                        Events.Push(GameEventKind.BoatSang, bx, by, k, code);
                        Boat.Step++;
                    }
                    else if (Boat.Age >= PhraseTime(PhraseNotes - 1) + 0.9f)
                    {
                        Boat.Phase = BoatPhase.Listening;
                        Boat.Heard = true;
                        Boat.Age = 0;
                        Boat.Step = 0;
                    }
                    break;
                case BoatPhase.Listening:
                    if (Boat.Age < BoatPatience) break;
                    if (++Boat.Rounds >= BoatRounds) Depart();
                    else SingAgain(0);
                    break;
                case BoatPhase.Thanks:
                    if (Boat.Age >= BoatThanks) Depart();
                    break;
                case BoatPhase.Leaving:
                    if (Boat.Age >= BoatLeaves) SendBoatAway(NextPhrase >= 0 ? _rng.Range(130f, 190f) : _rng.Range(280f, 400f));
                    break;
            }
        }

        void Depart()
        {
            Boat.Phase = BoatPhase.Leaving;
            Boat.Age = 0;
            Boat.Step = 0;
            Events.Push(GameEventKind.BoatLeft, Boat.X, Boat.Y);
        }

        /// <summary>돌과 누각, 돌볼 것을 비켜 연꽃이 가장 성긴 자리를 찾는다.</summary>
        bool FindBerth(out float x, out float y)
        {
            float s = BoatScale, half = (BlossomCount - 1) * 0.775f * s + 0.95f * s, low = 2.6f * s, high = 0.9f * s;
            float best = float.MaxValue;
            x = y = 0;
            for (int tries = 0; tries < 90; tries++)
            {
                float cx = _rng.Range(-0.62f, 0.62f) * LakeRadius, cy = _rng.Range(-0.18f, 0.74f) * LakeRadius;
                float l = cx - half, r = cx + half, b = cy - low, t = cy + high;
                float edge = LakeRadius * 0.97f;
                if (Far(l, b) > edge || Far(r, b) > edge || Far(l, t) > edge || Far(r, t) > edge) continue;
                // 누각은 높아서 그 뒤까지 가린다
                if (Covers(l, r, b, t, 0, 0, P.InnerRadius + 0.5f) || t > 0 && b < LakeRadius * 0.45f && l < 1.9f && r > -1.9f) continue;
                bool clear = true;
                for (int k = Perm.stones; k <= Perm.stones + 1 && k < Content.StonesPerAct && !InFinale; k++)
                {
                    var stone = StonePosition(k);
                    if (Covers(l, r, b, t, stone.x, stone.y, StoneRadius + 0.5f)) clear = false;
                }
                foreach (var g in Run.targets) if (Covers(l, r, b, t, g.x * LakeRadius, g.y * LakeRadius, 0.9f)) clear = false;
                if (!clear) continue;
                float cost = _rng.NextFloat() * 6;
                for (int j = 0; j < Sim.Count; j++)
                    if (Sim.X[j] > l && Sim.X[j] < r && Sim.Y[j] > b && Sim.Y[j] < t) cost += Sim.StrokeOf[j] >= 0 ? 1 : 0.5f;
                if (cost >= best) continue;
                best = cost;
                x = cx;
                y = cy;
            }
            return best < float.MaxValue;
        }

        static float Far(float x, float y) => (float)Math.Sqrt(x * x + y * y);

        static bool Covers(float l, float r, float b, float t, float x, float y, float radius)
        {
            float dx = x - Math.Max(l, Math.Min(r, x)), dy = y - Math.Max(b, Math.Min(t, y));
            return dx * dx + dy * dy < radius * radius;
        }
    }
}
