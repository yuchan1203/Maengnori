using System;
using System.Collections.Generic;
using Maengnori.Core;

namespace Maengnori.BalanceSim
{
    /// <summary>한 사람의 버릇. 얼마나 자주 두드리고, 얼마나 자주 사고, 얼마나 자리를 비우는지.</summary>
    sealed class Profile
    {
        public string Name;
        public double TapsPerSecond;
        /// <summary>전체 시간 가운데 손을 놀리는 비율. 나머지는 바라보거나 딴짓을 한다.</summary>
        public double Active;
        public double BuyEvery;
        public double Heavy;
        public double Fever;
        public double Visitor;
        public bool SmartPattern;
        /// <summary>악보를 채우는 비율. 0이면 악보와 찾아오는 이를 거들떠보지 않는다.</summary>
        public double Song;
        public int Seed = 1;

        public static readonly Profile Average = new Profile
        { Name = "보통", TapsPerSecond = 1.1, Active = 0.6, BuyEvery = 2.2, Heavy = 0.6, Fever = 0.8, Visitor = 0.65, SmartPattern = true, Song = 0.6, Seed = 11 };

        public static readonly Profile[] All =
        {
            new Profile { Name = "숙련", TapsPerSecond = 2.2, Active = 0.9, BuyEvery = 0.9, Heavy = 1, Fever = 1, Visitor = 0.95, SmartPattern = true, Song = 1, Seed = 5 },
            Average,
            new Profile { Name = "보통2", TapsPerSecond = 0.9, Active = 0.55, BuyEvery = 3, Heavy = 0.4, Fever = 0.6, Visitor = 0.5, SmartPattern = true, Song = 0.4, Seed = 23 },
            new Profile { Name = "느긋", TapsPerSecond = 0.6, Active = 0.35, BuyEvery = 6, Heavy = 0.25, Fever = 0.5, Visitor = 0.3, SmartPattern = true, Song = 0.3, Seed = 37 },
            new Profile { Name = "길 안 바꿈", TapsPerSecond = 1.1, Active = 0.6, BuyEvery = 2.2, Heavy = 0.5, Fever = 0.6, Visitor = 0.5, SmartPattern = false, Seed = 41 },
            new Profile { Name = "연타", TapsPerSecond = 5, Active = 0.95, BuyEvery = 1.5, Heavy = 1, Fever = 1, Visitor = 0.9, SmartPattern = true, Song = 0.8, Seed = 53 }
        };
    }

    /// <summary>사람처럼 노는 봇. 게임 규칙은 건드리지 않고 공개된 명령만 쓴다.</summary>
    sealed class Bot
    {
        readonly Game _g;
        readonly Profile _p;
        Rng _rng;
        double _tapIn, _buyIn = 2, _thinkIn = 5, _moodIn;
        bool _awake = true;
        double _ov, _streak;
        long _lastRes, _lastOv;
        double _lastStreakSum;

        public int Nights;
        public double Overhead;
        /// <summary>돌이 곧 깨질 때처럼 밤을 끝내지 않을 이유가 있다.</summary>
        public bool HoldStill;
        public bool ManualBell;
        public Action<string> Log;

        public Bot(Game g, Profile p)
        {
            _g = g;
            _p = p;
            _rng = new Rng((ulong)p.Seed * 977 + 3);
        }

        double R => _rng.NextFloat();

        public void Step()
        {
            const double dt = LakeSim.Dt;
            _moodIn -= dt;
            if (_moodIn <= 0)
            {
                _moodIn = 12 + R * 25;
                _awake = R < _p.Active || _g.Run.seconds < 30 || _g.Stage == 0;
            }

            if (_awake)
            {
                _tapIn -= dt;
                if (_tapIn <= 0)
                {
                    _tapIn = (0.5 + R) / _p.TapsPerSecond;
                    Poke();
                }
            }

            _buyIn -= dt;
            if (_buyIn <= 0)
            {
                _buyIn = _p.BuyEvery * (0.6 + 0.8 * R) * (_awake ? 1 : 2.5);
                Shop();
            }

            _thinkIn -= dt;
            if (_thinkIn <= 0)
            {
                _thinkIn = 4 + 4 * R;
                Think();
            }

            if (_awake) { Answer(dt); Help(dt); }
        }

        // ─── 노래 ─────────────────────────────────────────────────────

        double _answerIn = 1;
        int _scoreStage = -1;

        /// <summary>조각배의 사람이 부른 마디를 받는다. 이따금 틀린다.</summary>
        void Answer(double dt)
        {
            if (_p.Song <= 0 || _g.Boat.Phase != BoatPhase.Listening) return;
            _answerIn -= dt;
            if (_answerIn > 0) return;
            _answerIn = 0.45 + 0.5 * R;
            int k = _g.BlossomOf(Score.ToneOf(_g.PhraseCode(_g.Boat.Step)));
            if (R < 0.06) k = (k + 1) % _g.BlossomCount;
            _g.BlossomPosition(k, out float x, out float y);
            _g.TouchBoat(x, y);
        }

        double _helpIn = 1;
        bool _late;

        /// <summary>찾아온 이의 놀이를 거든다. 박자는 사람만큼 어긋난다.</summary>
        void Help(double dt)
        {
            if (_p.Song <= 0 || _g.Guest.Phase != GuestPhase.Playing) return;
            float s = _g.BoatScale;
            if (_g.Guest.Who == GuestId.Planter)
            {
                // 물결이 테에 닿을 무렵 한 번 누른다
                double off = (R - 0.5) * 0.5;
                if (_g.PatAge < 0.1) _late = false;
                else if (!_late && _g.PatAge >= _g.PatBeat + off) { _late = true; _g.TouchGuest(_g.Guest.X, _g.Guest.Y); }
                return;
            }
            _helpIn -= dt;
            if (_helpIn > 0) return;
            _helpIn = _g.Guest.Who == GuestId.Sweeper ? 0.2 : 0.8 + 0.7 * R;
            switch (_g.Guest.Who)
            {
                case GuestId.Sweeper:
                    for (int c = Game.SnowColumns - 1; c >= Game.SnowColumns / 2; c--)
                    for (int r = 0; r < Game.SnowRows; r++)
                    {
                        if (!_g.Snow(c, r)) continue;
                        _g.SnowAt(c, r, out float x, out float y);
                        _g.TouchGuest(x, y);
                        return;
                    }
                    break;
                case GuestId.Writer:
                    _g.Tap(_g.LetterX + (float)(R - 0.5) * s, _g.LetterY - (0.6f + 0.8f * (float)R) * s);
                    break;
                case GuestId.Dog:
                    if (_g.Dog.Act != Game.DogAct.Sit) return;
                    for (int i = 0; i < Game.LostThings; i++)
                    {
                        if (_g.LostFound(i)) continue;
                        _g.LostAt(i, out float x, out float y);
                        _g.Tap(x + (float)(R - 0.5) * 4 * s, y + (float)(R - 0.5) * 4 * s);
                        break;
                    }
                    break;
            }
        }

        /// <summary>깨어난 음을 상생 차례로 적는다. 채우는 만큼은 사람마다 다르다.</summary>
        void Compose()
        {
            if (!_g.ScoreUnlocked || _p.Song <= 0 || _scoreStage == _g.Stage) return;
            _scoreStage = _g.Stage;
            int tone = 0;
            for (int cell = 0; cell < _g.ScoreColumns * Score.Rows; cell++)
            {
                _g.WriteScore(cell, 0);
                if (R > _p.Song) continue;
                _g.WriteScore(cell, Score.Note(tone, _rng.Range(3)));
                tone = (tone + 1) % _g.UnlockedTones;
            }
        }

        // ─── 두드리기 ─────────────────────────────────────────────────

        void Poke()
        {
            var v = _g.Visitor;
            if (v.Active && v.Age > 1.2 && R < _p.Visitor * 0.5)
            {
                _g.Tap(v.X, v.Y);
                return;
            }
            if (_g.HeavyUnlocked && _g.Run.breath >= 1 && R < _p.Heavy * 0.5)
            {
                if (_g.StoneActive)
                {
                    var s = _g.StonePosition(_g.Perm.stones);
                    _g.Heavy(s.x + (float)(R - 0.5) * 1.5f, s.y + (float)(R - 0.5) * 1.5f, 0.6f + 0.4f * (float)R);
                }
                else TapGap(_g, _rng.Range(1 << 20));
                return;
            }
            // 물결이 비어 있을 때 더 자주, 돌고 있을 때는 이따금 두드린다
            if (_g.Sim.Saturation() > 0.85f && R < 0.55) return;
            if (_g.StoneActive && R < 0.25)
            {
                var s = _g.StonePosition(_g.Perm.stones);
                double a = R * Math.PI * 2, r = _g.StoneRadius + 0.8;
                _g.Tap(s.x + (float)(Math.Cos(a) * r), s.y + (float)(Math.Sin(a) * r));
                return;
            }
            TapGap(_g, _rng.Range(1 << 20));
        }

        /// <summary>쉬고 있는 연꽃 가운데 가장 오래 쉰 자리를 두드린다.</summary>
        public static void TapGap(Game g, int salt)
        {
            var rng = new Rng((ulong)salt * 2654435761UL + 17);
            int best = -1, rest = -1;
            for (int k = 0; k < 6; k++)
            {
                if (g.Sim.Count == 0) return;
                int j = rng.Range(g.Sim.Count);
                int r = g.Sim.Tick - g.Sim.ReadyTick[j];
                if (r > rest) { rest = r; best = j; }
            }
            if (best >= 0 && rest >= 0) g.Tap(g.Sim.X[best], g.Sim.Y[best]);
        }

        // ─── 가게 ─────────────────────────────────────────────────────

        /// <summary>지금 벌이를 기준으로 본전을 뽑는 데 걸리는 시간이 가장 짧은 것을 산다.</summary>
        void Shop()
        {
            var g = _g;
            long dr = g.Sim.TotalResonances - _lastRes;
            if (dr > 50)
            {
                double w = 0.4;
                _ov += ((g.Sim.TotalOverlaps - _lastOv) / (double)dr - _ov) * w;
                _streak += ((g.Sim.StreakSum - _lastStreakSum) / dr - _streak) * w;
                _lastRes = g.Sim.TotalResonances;
                _lastOv = g.Sim.TotalOverlaps;
                _lastStreakSum = g.Sim.StreakSum;
            }

            for (int guard = 0; guard < 6; guard++)
            {
                double echo = g.Run.echo;
                double sum = 0;
                for (int t = 0; t < LakeParams.Tones; t++) sum += g.P.Value[t] * g.Run.lotus[t];
                double best = double.MaxValue, bestAffordable = double.MaxValue;
                int pick = -1, count = 1;
                double pickCost = 0;

                void Offer(int id, int n, double cost, double frac)
                {
                    if (frac <= 0 || cost <= 0) return;
                    double pay = cost / frac;
                    if (pay < best) best = pay;
                    if (cost <= echo && pay < bestAffordable)
                    {
                        bestAffordable = pay;
                        pick = id;
                        count = n;
                        pickCost = cost;
                    }
                }

                double connect = g.TotalLotus < 40 ? 2.2 : g.TotalLotus < 80 ? 1.4 : 1.05;
                for (int t = 0; t < LakeParams.Tones; t++)
                {
                    if (!g.ToneUnlocked(t) || g.TotalLotus >= g.LotusCapacity) continue;
                    int n = g.Run.lotus[t];
                    double v = g.P.Value[t];
                    Offer(t, 1, g.LotusCost(t), v / sum * connect + (n == 0 ? 0.4 : 0));
                    int next = Game.NextMilestone(n);
                    if (next > 0)
                    {
                        int k = Math.Min(next - n, g.LotusCapacity - g.TotalLotus);
                        if (k > 0 && k <= 25) Offer(t, k, g.LotusCostTotal(t, k), (v * k * 2 + v * n) / sum);
                    }
                }
                for (int i = 0; i < Content.Arts.Length; i++)
                {
                    if (!g.ArtUnlocked(i) || g.ArtMaxed(i)) continue;
                    double f = 0;
                    switch ((ArtId)i)
                    {
                        case ArtId.Clear: f = 1; break;
                        case ArtId.Strike: f = 0.15 / (1 + 0.15 * g.ArtLevel(ArtId.Strike)) * 0.4; break;
                        case ArtId.Wide: f = 0.10; break;
                        case ArtId.Breath: f = 0.10; break;
                        case ArtId.Overlap: f = g.ArtLevel(ArtId.Overlap) == 0 ? 0.8 : 0.05 + 0.15 * _ov / (1 + _ov * g.P.OverlapBonus); break;
                        case ArtId.Ensemble: f = Math.Pow(1 + g.Sim.Chain, 0.015) - 1; break;
                        case ArtId.Harmony: f = 0.03 + _streak * 0.05 / g.P.StreakBase; break;
                        case ArtId.Loop: f = 0.35; break;
                    }
                    Offer(100 + i, 1, g.ArtCost(i), f);
                }
                for (int i = 0; i < Content.Instruments.Length; i++)
                    if (g.InstrumentUnlocked(i)) Offer(200 + i, 1, g.InstrumentCost(i), 0.2);

                if (pick < 0) return;
                // 훨씬 좋은 것이 곧 손에 닿으면 기다린다. 푼돈은 그냥 쓴다
                if (bestAffordable > best * 3.5 && pickCost > echo * 0.12) return;
                if (pick < 100) g.BuyLotus(pick, count);
                else if (pick < 200) g.BuyArt(pick - 100);
                else g.BuyInstrument(pick - 200);
                if (g.Run.seconds > 5) g.Step();
            }
        }

        // ─── 궁리 ─────────────────────────────────────────────────────

        int _patternStage = -1, _patternLotus;

        void Think()
        {
            var g = _g;
            if (g.ActClearPending) return;
            Compose();

            if (g.CanRingBell && !ManualBell) g.RingBell();

            // 길
            if (g.BrushUnlocked)
            {
                bool stale = _p.SmartPattern
                    ? _patternStage != g.Stage || g.TotalLotus > _patternLotus * 1.5
                    : _patternStage < 0 || g.Pattern == PatternId.Scatter;
                if (stale)
                {
                    _patternStage = g.Stage;
                    _patternLotus = g.TotalLotus;
                    g.ChoosePattern(_p.SmartPattern ? (g.InFinale ? PatternId.Petals : PatternId.Embrace) : PatternId.BigRing);
                }
            }

            // 맥: 여름에는 많이 모아서 터뜨린다
            double want = g.Perm.act == 4 ? 2.2 : 1.25;
            if (g.CanRelease && g.Run.pulse >= want && R < _p.Fever) g.ReleasePulse();
            else if (g.Run.pulse > 1.9 && R < 0.3)
                for (int i = 3; i >= 0; i--) if (g.CanPlay(i)) { g.PlayInstrument(i); break; }

            SpendStars();
            if (WantStill())
            {
                double gain = g.AfterglowGain;
                float a = (float)(R * Math.PI * 2), r = g.LakeRadius * (0.35f + 0.5f * (float)R);
                int koan = 0;
                for (int k = 1; k < Content.Koans.Length; k++)
                    if (g.KoanUnlocked(k) && !g.Perm.enlightened[k] && k != (int)KoanId.NonAction
                        && !(k == (int)KoanId.Dissonance && g.LoopClosed)) { koan = k; break; }
                if (g.Still((float)Math.Cos(a) * r, (float)Math.Sin(a) * r, koan))
                {
                    Nights++;
                    Overhead += 40;
                    Log?.Invoke($"고요 · 여운 +{gain:F0} (누적 {g.Perm.afterglowTotal:F0}) 화두 {koan}");
                    SpendStars();
                }
            }
        }

        public void OnActStarted()
        {
            Overhead += 35;
            SpendStars();
        }

        bool WantStill()
        {
            var g = _g;
            if (!g.StillUnlocked || g.InFinale || HoldStill) return false;
            double gain = g.AfterglowGain, had = g.Perm.afterglowTotal;
            if (gain < 5) return false;
            // 돌이 곧 깨질 것 같으면 버틴다
            double eta = g.StonePowerRate > 0 ? g.Perm.stoneHp / g.StonePowerRate : double.MaxValue;
            if (eta < 120) return false;
            // 얻을 여운이 넉넉하고 벌이가 더뎌지면 잠재운다. 오래 끌수록 눈높이가 낮아진다
            double doubling = g.Run.rate > 0 ? g.Run.echoTotal / g.Run.rate : 0;
            double minutes = g.Run.seconds / 60;
            double need = minutes < 6 ? 1.2 : minutes < 10 ? 0.7 : minutes < 16 ? 0.4 : minutes < 25 ? 0.2 : 0.05;
            return gain >= had * need && doubling > 45;
        }

        void SpendStars()
        {
            var g = _g;
            for (int guard = 0; guard < 200; guard++)
            {
                int best = -1;
                double cost = double.MaxValue;
                for (int i = 0; i < Content.Stars.Length; i++)
                {
                    if (!g.StarUnlocked(i) || g.StarMaxed(i)) continue;
                    double c = g.StarCost(i);
                    if (c < cost) { cost = c; best = i; }
                }
                if (best < 0 || !g.BuyStar(best)) return;
            }
        }
    }
}
