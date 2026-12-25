using System;

namespace Maengnori.Core
{
    /// <summary>되찾을 노래 한 마디. [From, To)를 부르고 받으면 Fills의 자리가 악보에 돌아온다.</summary>
    public sealed class PhraseDef
    {
        public int Stage;
        public int From, To;
        public (int from, int to)[] Fills;
    }

    /// <summary>정간보. 한 줄이 열두 칸이고 위에서 아래로, 오른쪽 줄에서 왼쪽 줄로 읽는다.</summary>
    public static class Score
    {
        public const int Rows = 12, Columns = 4, Cells = Rows * Columns;
        /// <summary>한 칸은 반 칸 둘이다. 옛 노래만 반 칸에 음을 둔다.</summary>
        public const int RowHalves = Rows * 2, Halves = Cells * 2;
        public const float CellSeconds = 0.6f, HalfSeconds = CellSeconds / 2;
        public const int Octaves = 3;
        const int BandBase = 16;

        public static int Note(int tone, int octave) => 1 + tone + octave * LakeParams.Tones;
        public static int Band(int instrument) => BandBase + instrument;
        public static bool IsNote(int code) => code > 0 && code < BandBase;
        public static bool IsBand(int code) => code >= BandBase && code < BandBase + 4;
        public static int ToneOf(int code) => (code - 1) % LakeParams.Tones;
        public static int OctaveOf(int code) => (code - 1) / LakeParams.Tones;
        public static int InstrumentOf(int code) => code - BandBase;

        /// <summary>같은 음을 다시 누르면 가운데, 높은, 낮은 소리를 돌아 빈 칸이 된다.</summary>
        public static int Next(int code, int pick)
        {
            if (IsBand(pick)) return code == pick ? 0 : pick;
            if (!IsNote(code) || ToneOf(code) != ToneOf(pick)) return Note(ToneOf(pick), 1);
            int octave = OctaveOf(code);
            return octave == 1 ? Note(ToneOf(pick), 2) : octave == 2 ? Note(ToneOf(pick), 0) : 0;
        }

        // 본조 아리랑. 글자 여섯이 한 마디(세 칸)이고 점은 앞의 음을 끈다.
        // c 치, u 우는 가운데 소리, G 궁, S 상, K 각, C 치는 높은 소리다
        const string Arirang =
            "c..ucu" + "G..SGS" + "K.SGuc" + "c..ucu" +
            "G..SGS" + "KSGucu" + "G..SG." + "G....." +
            "C..CC." + "C.K.S." + "K.SGuc" + "c..ucu" +
            "G..SGS" + "KSGucu" + "G..SG." + "G.....";

        /// <summary>반 칸마다의 음. 0은 앞의 음이 이어지거나 쉬는 자리다.</summary>
        public static readonly int[] Song = Read(Arirang);

        static int[] Read(string text)
        {
            var song = new int[Halves];
            for (int i = 0; i < Halves; i++)
                song[i] = text[i] switch
                {
                    'c' => Note((int)Tone.Chi, 1),
                    'u' => Note((int)Tone.U, 1),
                    'G' => Note((int)Tone.Gung, 2),
                    'S' => Note((int)Tone.Sang, 2),
                    'K' => Note((int)Tone.Gak, 2),
                    'C' => Note((int)Tone.Chi, 2),
                    _ => 0
                };
            return song;
        }

        /// <summary>부르는 차례. 그때까지 깨어난 음만 쓰는 마디를 골랐다.</summary>
        public static readonly PhraseDef[] Phrases =
        {
            new PhraseDef { Stage = 5, From = 6, To = 12, Fills = new[] { (6, 12) } },
            new PhraseDef { Stage = 6, From = 14, To = 17, Fills = new[] { (14, 17), (31, 34) } },
            new PhraseDef { Stage = 7, From = 36, To = 48, Fills = new[] { (36, 48) } },
            new PhraseDef { Stage = 10, From = 12, To = 17, Fills = new[] { (12, 14), (30, 31), (60, 65) } },
            new PhraseDef { Stage = 12, From = 24, To = 34, Fills = new[] { (24, 30), (72, 82) } },
            new PhraseDef { Stage = 14, From = 0, To = 6, Fills = new[] { (0, 6), (18, 24), (66, 72) } },
            new PhraseDef { Stage = 15, From = 12, To = 24, Fills = new[] { (17, 18), (34, 36), (65, 66) } },
            new PhraseDef { Stage = 16, From = 48, To = 60, Fills = new[] { (48, 60) } },
            new PhraseDef { Stage = 18, From = 82, To = 96, Fills = new[] { (82, 96) } }
        };

        /// <summary>한 마디의 음을 차례로 담는다. at은 첫 음에서 떨어진 반 칸 수다.</summary>
        public static int Notes(PhraseDef p, int[] codes, int[] at)
        {
            int n = 0;
            for (int h = p.From; h < p.To; h++)
            {
                if (Song[h] == 0) continue;
                codes[n] = Song[h];
                at[n++] = h - p.From;
            }
            return n;
        }

        /// <summary>한 마디에 들어가는 가장 많은 음.</summary>
        public const int MostNotes = 12;
    }

    public sealed partial class Game
    {
        public const int ScoreStage = 5;
        /// <summary>적은 음 하나는 손으로 한 번 두드리는 것보다 여리다.</summary>
        const double SongPower = 0.6, SongPay = 0.5;
        const float SongReach = 0.85f;

        public bool ScoreUnlocked => Stage >= ScoreStage;
        /// <summary>지금 쓸 수 있는 줄. 한 계절이 지날 때마다 하나씩 는다.</summary>
        public int ScoreColumns => !ScoreUnlocked ? 0 : Math.Min(Score.Columns, 1 + (Stage - ScoreStage) / 4);

        public bool HasPhrase(int i) => (Perm.phrases >> i & 1) != 0;
        public int PhraseCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Score.Phrases.Length; i++) if (HasPhrase(i)) n++;
                return n;
            }
        }
        public bool SongWhole => PhraseCount == Score.Phrases.Length;

        /// <summary>종이 부르는 사람. 노래를 다 이어 주었거나 찾아온 이를 도왔으면 그 이름이 달라진다.</summary>
        public string BellLine(int who)
        {
            if (who == Content.Singer && SongWhole) return Content.SingerDone;
            for (int i = 0; i < Content.Guests.Length; i++)
                if (Content.Guests[i].Line == who && Perm.guests[i] > 0) return Content.Guests[i].Helped;
            return Content.BellLines[who];
        }
        /// <summary>되찾은 마디 하나가 업적처럼 모든 울림에 더하는 몫.</summary>
        public const double PhraseGain = 0.05;

        /// <summary>옛 노래에서 되찾은 자리인가.</summary>
        public bool Recovered(int half)
        {
            for (int i = 0; i < Score.Phrases.Length; i++)
            {
                if (!HasPhrase(i)) continue;
                foreach (var (from, to) in Score.Phrases[i].Fills) if (half >= from && half < to) return true;
            }
            return false;
        }

        /// <summary>지금 옛 노래를 펴 두었는가.</summary>
        public bool OldSong => Perm.scoreOld && Perm.phrases != 0;

        /// <summary>펴 둔 악보의 반 칸에 적힌 음.</summary>
        public int ScoreCode(int half)
        {
            if (OldSong) return Recovered(half) ? Score.Song[half] : 0;
            if ((half & 1) != 0 || half / Score.RowHalves >= ScoreColumns) return 0;
            return Perm.score[half >> 1];
        }

        public bool CanWrite(int code) =>
            code == 0 || Score.IsNote(code) && ToneUnlocked(Score.ToneOf(code)) || Score.IsBand(code) && InstrumentUnlocked(Score.InstrumentOf(code));

        /// <summary>한 칸을 적거나 지운다.</summary>
        public bool WriteScore(int cell, int code)
        {
            if (cell < 0 || cell >= ScoreColumns * Score.Rows || !CanWrite(code) || Perm.score[cell] == code) return false;
            Perm.score[cell] = code;
            return true;
        }

        bool ColumnFilled(int c)
        {
            for (int h = c * Score.RowHalves; h < (c + 1) * Score.RowHalves; h++) if (ScoreCode(h) != 0) return true;
            return false;
        }

        // ─── 울리기 ───────────────────────────────────────────────────

        int _scoreHalf = -1;
        float _scoreWait;
        int _songTone = -1, _songStreak;

        /// <summary>지금 지나는 반 칸. 멎어 있으면 -1이다.</summary>
        public int ScoreHalf => _scoreHalf;
        /// <summary>그 반 칸을 지나온 정도(0~1).</summary>
        public float ScorePhase => _scoreHalf < 0 ? 0 : 1 - Math.Max(0, Math.Min(1, _scoreWait / Score.HalfSeconds));
        /// <summary>처음부터 지나온 반 칸의 수. 소리가 이것으로 박자를 맞춘다.</summary>
        public int ScoreBeats { get; private set; }
        /// <summary>찾아온 이와 소리를 주고받는 동안에는 호수가 숨을 죽인다.</summary>
        public bool ScorePlaying => ScoreUnlocked && Perm.scoreOn && !ActClearPending && !Hushed;

        void UpdateScore(float dt)
        {
            int next = -1;
            if (ScorePlaying)
            {
                _scoreWait -= dt;
                if (_scoreWait > 0) return;
                next = NextHalf(_scoreHalf);
            }
            _scoreHalf = next;
            if (next < 0)
            {
                _scoreWait = 0;
                _songTone = -1;
                return;
            }
            _scoreWait += Score.HalfSeconds;
            ScoreBeats++;
            int code = ScoreCode(next);
            if (code != 0) Sing(code, next % Score.RowHalves);
        }

        /// <summary>적힌 줄만 돌아가며 읽는다. 빈 줄은 건너뛴다.</summary>
        int NextHalf(int at)
        {
            // 읽던 줄이 비었거나 다른 악보로 갈아 폈으면 끝까지 기다리지 않고 다음 줄로 간다
            if (at >= 0 && (at + 1) % Score.RowHalves != 0 && ColumnFilled(at / Score.RowHalves)) return at + 1;
            int from = at < 0 ? Score.Columns - 1 : at / Score.RowHalves;
            for (int k = 1; k <= Score.Columns; k++)
            {
                int c = (from + k) % Score.Columns;
                if (ColumnFilled(c)) return c * Score.RowHalves;
            }
            return -1;
        }

        /// <summary>한 줄이 호수 한 바퀴다. 첫 칸은 북쪽이고, 낮은 소리일수록 물가에서 울린다.</summary>
        void Sing(int code, int half)
        {
            if (Score.IsBand(code))
            {
                bool played = PlayInstrument(Score.InstrumentOf(code));
                Events.Push(GameEventKind.ScoreNote, 0, 0, ScoreBeats, played ? code : -code);
                return;
            }
            int tone = Score.ToneOf(code), octave = Score.OctaveOf(code);
            if (!ToneUnlocked(tone)) return;
            // 앞의 음이 낳은 음이면 상생이 이어진다
            _songStreak = _songTone < 0 ? 0 : (_songTone + 1) % LakeParams.Tones == tone ? Math.Min(_songStreak + 1, 4) : _songTone == tone ? _songStreak : 0;
            _songTone = tone;

            double a = Math.PI / 2 - half * Math.PI * 2 / Score.RowHalves;
            float r = LakeRadius * (octave == 0 ? 0.80f : octave == 1 ? 0.60f : 0.42f);
            float x = (float)Math.Cos(a) * r, y = (float)Math.Sin(a) * r;
            int best = -1;
            float near = float.MaxValue;
            for (int j = 0; j < Sim.Count; j++)
            {
                if (Sim.ToneOf[j] != tone) continue;
                float dx = Sim.X[j] - x, dy = Sim.Y[j] - y, d = dx * dx + dy * dy + (Sim.IsReady(j) ? 0 : 4);
                if (d < near) { near = d; best = j; }
            }
            byte streak = (byte)Math.Min(_songStreak, P.StreakCap);
            double pay = P.TapPay * SongPay;
            float power = (float)(TapMult * SongPower), reach = TapRadius * SongReach;
            if (best >= 0)
            {
                x = Sim.X[best];
                y = Sim.Y[best];
                Sim.EmitAlongPath(best, x, y, reach, TapSpeed, RippleKind.Song, pay, power, (byte)tone, streak);
            }
            else Sim.EmitAt(x, y, reach, TapSpeed, RippleKind.Song, pay, power, tone: (byte)tone, streak: streak);
            Events.Push(GameEventKind.ScoreNote, x, y, ScoreBeats, code);
        }
    }
}
