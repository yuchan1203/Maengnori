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
            /// <summary>띄운 꽃의 음을 자리 하나씩에 적은 것. 머무는 동안 새 음이 깨어나도 꽃이 늘거나 자리를 바꾸지 않는다.</summary>
            public int Tones;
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
        /// <summary>다른 창을 보고 있다. 누가 와서 부르기는 하지만, 돌아올 때까지 제자리에서 기다린다.</summary>
        public bool Elsewhere;

        public BoatInfo Boat;
        readonly int[] _phraseCode = new int[Score.MostNotes], _phraseAt = new int[Score.MostNotes];
        public int PhraseNotes { get; private set; }
        public int PhraseCode(int k) => _phraseCode[k];
        /// <summary>k번째 음을 부르는 시각.</summary>
        public float PhraseTime(int k) => 0.6f + _phraseAt[k] * BoatHalf;

        public bool BoatHere => Boat.Phase != BoatPhase.Away;
        public bool BoatSings => Boat.Phase == BoatPhase.Singing || Boat.Phase == BoatPhase.Listening || Boat.Phase == BoatPhase.Thanks;
        /// <summary>노래를 주고받는 동안 악보와 호수가 숨을 죽인다. 한 번 불러도 대꾸가 없으면 다시 저 할 일을 한다.</summary>
        public bool BoatHushes => BoatSings && !Unwatched && !(Elsewhere && Boat.Phase == BoatPhase.Listening) && (Boat.Met || Boat.Rounds == 0);
        /// <summary>두 번 틀리면 다음 꽃이 스스로 흔들려 알려 준다.</summary>
        public bool BoatHints => Boat.Phase == BoatPhase.Listening && Boat.Misses >= 2 && Boat.Age > 1.2f;

        // ─── 물에 띄운 꽃 ─────────────────────────────────────────────

        // 왼쪽부터 낮은 소리. 궁상각치우
        static readonly int[] Pitch = { (int)Tone.Gung, (int)Tone.Sang, (int)Tone.Gak, (int)Tone.Chi, (int)Tone.U };

        /// <summary>호수가 넓어지면 멀리서 보므로 배와 꽃도 함께 커진다.</summary>
        public float BoatScale => LakeRadius / 10.5f;
        bool Floats(int tone) => BoatHere ? (Boat.Tones & 1 << tone) != 0 : ToneUnlocked(tone);
        public int BlossomCount
        {
            get
            {
                int n = 0;
                foreach (int t in Pitch) if (Floats(t)) n++;
                return n;
            }
        }

        public int BlossomTone(int k)
        {
            foreach (int t in Pitch)
                if (Floats(t) && k-- == 0) return t;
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
            double gain = Repay(Boat.Known);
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

        bool BoatArrives()
        {
            int phrase = NextPhrase;
            bool known = phrase < 0;
            if (known) phrase = AnyPhrase();
            float s = BoatScale, half = (BlossomCount - 1) * 0.775f * s + 0.95f * s;
            if (phrase < 0 || !FindRoom(half, 2.6f * s, 0.9f * s, 0.62f, -0.18f, 0.74f, out float x, out float y)) return false;
            // 늘 가까운 물가에서 온다. 누각을 가로지르지 않는다
            float far = (LakeRadius + 5) / Math.Max(1, Far(x, y));
            int tones = 0;
            foreach (int t in Pitch) if (ToneUnlocked(t)) tones |= 1 << t;
            Boat = new BoatInfo { Phase = BoatPhase.Coming, X = x, Y = y, FarX = x * far, FarY = y * far, Phrase = phrase, Tones = tones, Known = known };
            PhraseNotes = Score.Notes(Score.Phrases[phrase], _phraseCode, _phraseAt);
            Events.Push(GameEventKind.BoatCame, x, y, known ? 1 : 0, phrase);
            return true;
        }

        void UpdateBoat(float dt)
        {
            if (Unwatched && (Boat.Phase == BoatPhase.Singing || Boat.Phase == BoatPhase.Listening)) { SingAgain(0.8f); return; }
            Boat.Age += dt;
            switch (Boat.Phase)
            {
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
                    if (Elsewhere) Boat.Age = 0;
                    if (Boat.Age < BoatPatience) break;
                    if (++Boat.Rounds >= BoatRounds) Depart();
                    else SingAgain(0);
                    break;
                case BoatPhase.Thanks:
                    if (Boat.Age >= BoatThanks) Depart();
                    break;
                case BoatPhase.Leaving:
                    if (Boat.Age >= BoatLeaves) SendCallersAway(NextCallIn());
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
    }
}
