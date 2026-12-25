using System;
using System.Collections.Generic;

namespace Maengnori.Core
{
    public enum VisitorKind { Bounty, Pulse, Tailwind }

    /// <summary>
    /// 게임의 규칙 전체. Unity를 모르며, 같은 코드를 콘솔 시뮬레이터가 그대로 돌린다.
    /// 화면은 상태를 읽고 명령 메서드를 부르고 Events를 비우기만 한다.
    /// </summary>
    public sealed partial class Game
    {
        public const int MaxGhosts = 24;
        public const float TapSpeed = 3.2f;
        const float LayoutInterval = 0.2f;

        public SaveData Data { get; private set; }
        public RunState Run => Data.run;
        public PermState Perm => Data.perm;
        public StatState Stats => Data.stats;

        public readonly LakeParams P = new LakeParams();
        public readonly LakeSim Sim;
        public readonly LotusLayout Layout = new LotusLayout();
        public readonly EventQueue Events = new EventQueue();

        Rng _rng;
        double _accumulator;
        bool _paramsDirty = true;
        bool _layoutDirty = true;
        bool _layoutInstant = true;
        float _layoutTimer;
        readonly List<Obstacle> _obstacles = new List<Obstacle>();
        readonly float[] _ghostX = new float[LakeSim.MaxTargets + MaxGhosts + 16];
        readonly float[] _ghostY = new float[LakeSim.MaxTargets + MaxGhosts + 16];

        /// <summary>막을 마쳐 계절이 바뀌기를 기다리는 중. 화면이 연출을 끝내고 AdvanceAct를 부른다.</summary>
        public bool ActClearPending { get; private set; }
        /// <summary>화면이 연출이나 메뉴 때문에 시간을 멈출 때 쓴다.</summary>
        public bool Paused;

        public Game(SaveData data = null)
        {
            Data = data ?? new SaveData();
            Repair(Data);
            Sim = new LakeSim(P);
            _rng = new Rng(Run.seed * 31 + 7);
            if (Perm.stoneHp < 0 && Perm.act < Content.SeasonActs) Perm.stoneHp = StoneMaxHp;
            // 막을 마친 연출 도중에 꺼졌다면 그 자리부터 다시 잇는다
            ActClearPending = Perm.act < Content.SeasonActs && Perm.stones >= Content.StonesPerAct;
            _selfRinging = Stats.longestHandsOff >= 30;
            // 타이틀 뒤에서 호수가 다시 깨어나는 동안 초당 울림이 낮아지므로, 떠나던 때의 값을 따로 쥐고 있는다
            _leftRate = Run.calm;
            bool fresh = Run.echoTotal <= 0 && Run.seconds <= 0;
            StartNight(fresh);
            if (!fresh) Rouse();
        }

        static void Repair(SaveData d)
        {
            d.run ??= new RunState();
            d.perm ??= new PermState();
            d.stats ??= new StatState();
            d.settings ??= new SettingState();
            d.run.lotus = Fit(d.run.lotus, LakeParams.Tones);
            d.run.arts = Fit(d.run.arts, Content.Arts.Length);
            d.run.instruments = Fit(d.run.instruments, Content.Instruments.Length);
            d.perm.stars = Fit(d.perm.stars, Content.Stars.Length);
            d.perm.enlightened = Fit(d.perm.enlightened, Content.Koans.Length);
            d.perm.achievements = Fit(d.perm.achievements, 64);
            foreach (var a in new[] { d.run.lotus, d.run.arts, d.run.instruments, d.perm.stars })
                for (int i = 0; i < a.Length; i++) a[i] = Math.Max(0, a[i]);
            d.perm.score = Fit(d.perm.score, Score.Cells);
            for (int i = 0; i < Score.Cells; i++)
                if (!Score.IsNote(d.perm.score[i]) && !Score.IsBand(d.perm.score[i])) d.perm.score[i] = 0;
            d.perm.phrases &= (1 << Score.Phrases.Length) - 1;
            d.perm.guests = Fit(d.perm.guests, Content.Guests.Length);
            for (int i = 0; i < d.perm.guests.Length; i++) d.perm.guests[i] = Math.Max(0, Math.Min(99, d.perm.guests[i]));
            d.run.specials ??= new List<GhostState>();
            d.run.targets ??= new List<SeasonTargetState>();
            d.perm.ghosts ??= new List<GhostState>();
            d.perm.strokes ??= new List<Stroke>();
            d.perm.saved ??= new List<PatternSlot>();
            // 손상되었거나 손으로 고친 저장도 끝까지 이어 갈 수 있게 범위를 벗어난 값을 바로잡는다
            d.perm.act = Math.Max(0, Math.Min(Content.FinaleAct, d.perm.act));
            d.perm.stones = Math.Max(0, Math.Min(Content.StonesPerAct, d.perm.stones));
            d.perm.bell = Math.Max(0, Math.Min(Content.BellCount, d.perm.bell));
            if (!(d.perm.hour >= 0 && d.perm.hour < 1)) d.perm.hour = 0;
            d.perm.days = Math.Max(0, Math.Min(99999, d.perm.days));
            if (d.perm.act >= Content.FinaleAct || d.run.koan < 0 || d.run.koan >= Content.Koans.Length) d.run.koan = 0;
            d.run.specials.RemoveAll(g => g == null);
            d.perm.ghosts.RemoveAll(g => g == null);
            d.run.targets.RemoveAll(t => t == null || !(t.need > 0) || float.IsInfinity(t.need) || !(t.got >= 0));
            if (d.run.targets.Count > LakeSim.MaxTargets - 1) d.run.targets.RemoveRange(LakeSim.MaxTargets - 1, d.run.targets.Count - LakeSim.MaxTargets + 1);
            d.run.echo = Sane(d.run.echo);
            d.run.calm = Sane(d.run.calm);
            d.run.rate = Sane(d.run.rate);
            d.run.echoTotal = Sane(d.run.echoTotal);
            d.run.growth = Sane(d.run.growth);
            d.run.pulse = Math.Min(3, Sane(d.run.pulse));
            d.perm.afterglow = Sane(d.perm.afterglow);
            d.perm.afterglowTotal = Sane(d.perm.afterglowTotal);
        }

        static double Sane(double v) => v >= 0 && !double.IsInfinity(v) ? v : 0;

        static T[] Fit<T>(T[] a, int n)
        {
            if (a == null) return new T[n];
            if (a.Length != n) Array.Resize(ref a, n);
            return a;
        }

        // ─── 진행 단계 ────────────────────────────────────────────────

        public ActDef Act => Content.Acts[Math.Min(Perm.act, Content.Acts.Length - 1)];
        public int Stage => Content.StageOf(Perm.act, Perm.stones);
        public bool InFinale => Perm.act >= Content.FinaleAct;
        public float LakeRadius => Act.LakeRadius;

        public bool ToneUnlocked(int t) => Stage >= Content.Tones[t].Stage;
        public int UnlockedTones
        {
            get
            {
                int n = 0;
                for (int t = 0; t < LakeParams.Tones; t++) if (ToneUnlocked(t)) n++;
                return n;
            }
        }
        public bool BrushUnlocked => Stage >= 1;
        public bool HeavyUnlocked => Stage >= 3;
        public bool PulseUnlocked => Run.arts[(int)ArtId.Overlap] > 0;
        public bool StillUnlocked => !InFinale && (Perm.nights > 0 || (Stage >= 2 && AfterglowGain >= 8));
        public bool StarsUnlocked => Perm.nights > 0;
        public bool KoansUnlocked => Stage >= Content.Koans[0].Stage;
        public bool KoanUnlocked(int k) => Stage >= Content.Koans[k].Stage;
        public bool PatternUnlocked(int i) => Stage >= Content.PatternList[i].stage;
        public bool InstrumentUnlocked(int i) => Stage >= Content.Instruments[i].Stage;
        public bool LoopClosed => ToneUnlocked(4);

        public int ArtLevel(ArtId id) => Run.arts[(int)id];
        public int StarLevel(StarId id) => Perm.stars[(int)id];
        public KoanId Koan => (KoanId)Run.koan;

        // ─── 밤의 시작과 끝 ───────────────────────────────────────────

        void StartNight(bool fresh)
        {
            Sim.Clear();
            P.LakeRadius = Act.LakeRadius;
            P.InnerRadius = 1.7f + Perm.act * 0.12f;
            _windTimer = 3;
            _rainTimer = 10;
            _drumTimer = 14;
            _lightningTimer = 10;
            _silenceTimer = 12;
            _rainLeft = _koiLeft = 0;
            _visitorTimer = Perm.nights == 0 && Perm.act == 0 ? 75 : 35;
            Visitor.Active = false;
            SendCallersAway(Perm.finished ? 12 : 45);
            _scoreHalf = -1;
            _songTone = -1;
            _songStreak = 0;
            _scoreWait = 0;
            TailwindLeft = 0;
            _handsOff = 0;
            _lastTapAt = -100;
            _moonPull = 0;
            _secondPulseIn = 0;
            // 지난 밤의 울림이 새 밤의 초당 울림에 섞이지 않게 한다
            _rateWindow = _calmWindow = 0;
            _rateTicks = 0;
            StonePowerRate = 0;
            _stoneDamageWindow = 0;
            _stoneWindowTimer = 0;
            P.ZoneX = LakeRadius * 0.4f;
            P.ZoneY = LakeRadius * 0.3f;

            if (fresh)
            {
                int first = Perm.nights == 0 && Perm.act == 0 ? 6 : 3 + StarLevel(StarId.Cheonchu) * 10;
                int each = StarLevel(StarId.GakHorn) * 10;
                for (int t = 0; t < LakeParams.Tones; t++)
                    if (ToneUnlocked(t)) Run.lotus[t] = Math.Max(Run.lotus[t], each + (t == 0 ? first : 0));
                if (InFinale)
                    for (int t = 0; t < LakeParams.Tones; t++) Run.lotus[t] = Math.Max(Run.lotus[t], 60);
                Run.breath = MaxBreath;
            }
            _paramsDirty = true;
            _layoutDirty = true;
            _layoutInstant = true;
            Recalculate();
            RefreshPattern();
            RebuildLayout();
            // 첫 틱이 돌기 전에 두드려도 지난 밤의 배율로 받지 않게 한다
            P.LiveMult = 1;
            P.FeverActive = false;
            P.RechargeRate = 1;
            P.TapPay = AverageValue * TapMult * 2;
        }

        /// <summary>물결은 저장하지 않는다. 불러온 호수를 길마다 깨워 떠나던 때처럼 다시 돌게 한다.</summary>
        void Rouse()
        {
            if (Sim.Count == 0) return;
            float reach = 0, rest = LakeSim.MinRecharge;
            for (int t = 0; t < LakeParams.Tones; t++)
            {
                if (Run.lotus[t] == 0) continue;
                reach = Math.Max(reach, P.Radius[t]);
                rest = Math.Max(rest, P.Recharge[t]);
            }
            // 고리에는 연꽃이 쉬고 깨어나는 간격만큼 떨어뜨려 여러 줄을 띄운다
            float apart = Math.Max(P.WaveSpeed * rest * 1.2f, TapRadius * 2 + reach);
            for (int s = 0; s < Layout.StrokeCount; s++)
            {
                float length = Sim.StrokeLength[s];
                int waves = Sim.StrokeClosed[s] ? Math.Max(1, (int)(length / apart)) : 1;
                for (int w = 0; w < waves; w++)
                {
                    int at = -1;
                    float near = float.MaxValue;
                    for (int j = 0; j < Sim.Count; j++)
                    {
                        if (Sim.StrokeOf[j] != s) continue;
                        float d = Math.Abs(Sim.AlongDelta(s, length * w / waves, Sim.AlongOf[j]));
                        if (d < near) { near = d; at = j; }
                    }
                    if (at >= 0) Sim.EmitAlongPath(at, Sim.X[at], Sim.Y[at], TapRadius, TapSpeed, RippleKind.Wind, 0, 1f);
                }
            }
            // 길이 없는 호수는 아무 데나 몇 번 두드려 깨운다
            for (int k = 0; k < 3 && Layout.StrokeCount == 0; k++)
            {
                int j = _rng.Range(Sim.Count);
                Sim.EmitAt(Sim.X[j], Sim.Y[j], TapRadius, TapSpeed, RippleKind.Wind);
            }
        }

        const double GainScale = 0.20, GainPower = 3.3;

        double GainMult => 1 + 0.25 * StarLevel(StarId.Okhyeong) + 0.40 * StarLevel(StarId.Gi);

        /// <summary>한 밤의 울림이 남길 수 있는 여운의 전체 양.</summary>
        double AfterglowFor(double total)
        {
            double lg = total > 1 ? Math.Log10(total) - 3 : 0;
            return lg <= 0 ? 0 : Math.Floor(GainScale * Math.Pow(lg, GainPower) * GainMult);
        }

        /// <summary>지금 고요에 들면 얻는 여운. 지난 어느 밤보다 크게 울린 만큼만 남는다.</summary>
        public double AfterglowGain => Math.Max(0, AfterglowFor(Run.echoTotal) - Perm.afterglowTotal);

        /// <summary>여운이 하나 더 느는 데 필요한 이번 밤의 울림.</summary>
        public double NextAfterglowAt()
        {
            double want = Perm.afterglowTotal + AfterglowGain + 1;
            return Math.Pow(10, 3 + Math.Pow(want / (GainScale * GainMult), 1 / GainPower));
        }

        /// <summary>화두를 지킨 밤이 깨달음을 남기는 데 드는 울림. 지난 밤들이 남긴 여운의 7할만큼 울리면 된다.</summary>
        public double EnlightenAt =>
            Math.Pow(10, 3 + Math.Pow(Math.Max(1, 0.7 * Perm.afterglowTotal) / (GainScale * GainMult), 1 / GainPower));

        /// <summary>지금 밤을 마치면 화두를 깨닫는가.</summary>
        public bool WillEnlighten => Koan != KoanId.None && !Perm.enlightened[Run.koan] && Run.echoTotal >= EnlightenAt;

        /// <summary>고요에 든다. 여운이 남는 밤이면 고른 자리에 여운꽃이 핀다.</summary>
        public bool Still(float x, float y, int nextKoan = 0)
        {
            if (!StillUnlocked || ActClearPending) return false;
            FinishNight(x, y, AfterglowGain >= 1);
            BeginFreshNight(nextKoan);
            Events.Push(GameEventKind.Still, x, y, LastGain);
            return true;
        }

        public double LastGain { get; private set; }

        void FinishNight(float x, float y, bool blooms)
        {
            double gain = AfterglowGain;
            LastGain = gain;
            if (WillEnlighten)
            {
                Perm.enlightened[Run.koan] = true;
                Events.Push(GameEventKind.Enlightened, index: Run.koan);
            }
            Perm.afterglow += gain;
            Perm.afterglowTotal += gain;
            Perm.bestGain = Math.Max(Perm.bestGain, gain);
            Perm.nights++;
            if (!blooms) return;

            float nx = x / LakeRadius, ny = y / LakeRadius;
            float d = (float)Math.Sqrt(nx * nx + ny * ny);
            if (d > 0.93f) { nx *= 0.93f / d; ny *= 0.93f / d; }
            float minD = (P.InnerRadius + 0.7f) / LakeRadius;
            if (d < minD)
            {
                double a = d < 1e-3f ? Perm.nights * 2.4 : Math.Atan2(ny, nx);
                nx = (float)Math.Cos(a) * minD;
                ny = (float)Math.Sin(a) * minD;
            }
            GhostState near = null;
            foreach (var g in Perm.ghosts)
            {
                float dx = g.x - nx, dy = g.y - ny;
                if (dx * dx + dy * dy < 0.012f) near = g;
            }
            if (near == null && Perm.ghosts.Count < MaxGhosts)
                Perm.ghosts.Add(new GhostState { x = nx, y = ny, act = Perm.act, total = Run.echoTotal, chain = _bestChainThisNight });
            else (near ?? Perm.ghosts[Perm.nights % Perm.ghosts.Count]).strength += 1;
        }

        void BeginFreshNight(int koan)
        {
            ulong seed = Run.seed + 1;
            // 제야에는 고요에 들 수 없어 화두를 내려놓을 길도 없다
            Data.run = new RunState { seed = seed, koan = !InFinale && KoansUnlocked && KoanUnlocked(koan) ? koan : 0 };
            _bestChainThisNight = 0;
            StartNight(fresh: true);
        }

        /// <summary>막을 마친 연출이 끝나면 화면이 부른다. 다음 계절로 넘어간다.</summary>
        public void AdvanceAct(int nextKoan = 0)
        {
            if (!ActClearPending) return;
            ActClearPending = false;
            var stone = StonePosition(Perm.stones - 1);
            FinishNight(stone.x, stone.y, true);
            StampAct(Perm.act + 1);
            Perm.act++;
            Perm.stones = 0;
            Perm.stoneHp = InFinale ? 0 : StoneMaxHp;
            BeginFreshNight(nextKoan);
            Events.Push(GameEventKind.ActStarted, index: Perm.act);
            AnnounceUnlocks(Stage - 1, Stage);
        }

        void StampAct(int act)
        {
            double t = Stats.playSeconds;
            switch (act)
            {
                case 1: Stats.secondsAtAct1 = t; break;
                case 2: Stats.secondsAtAct2 = t; break;
                case 3: Stats.secondsAtAct3 = t; break;
                case 4: Stats.secondsAtAct4 = t; break;
                case 5: Stats.secondsAtAct5 = t; break;
            }
        }

        void AnnounceUnlocks(int from, int to)
        {
            for (int t = 0; t < LakeParams.Tones; t++)
                if (Content.Tones[t].Stage > from && Content.Tones[t].Stage <= to) Events.Push(GameEventKind.ToneUnlocked, index: t);
            for (int i = 0; i < Content.PatternList.Length; i++)
                if (Content.PatternList[i].stage > from && Content.PatternList[i].stage <= to) Events.Push(GameEventKind.PatternUnlocked, index: i);
            for (int i = 0; i < Content.Instruments.Length; i++)
                if (Content.Instruments[i].Stage > from && Content.Instruments[i].Stage <= to) Events.Push(GameEventKind.InstrumentUnlocked, index: i);
            if (Content.Koans[0].Stage > from && Content.Koans[0].Stage <= to) Events.Push(GameEventKind.KoanUnlocked);
            if (ScoreStage > from && ScoreStage <= to) Events.Push(GameEventKind.ScoreUnlocked);
            // 새로 부를 마디나 처음 올 이가 생겼으면 오래 기다리게 하지 않는다
            if (AnyoneDue && !BoatHere && !GuestHere) _callIn = Math.Min(_callIn, 70);
        }

        // ─── 강화가 반영된 수치 ───────────────────────────────────────

        public double GlobalMult { get; private set; } = 1;
        public double AverageValue { get; private set; } = 1;
        public double AchievementMult { get; private set; } = 1;
        public double TapMult { get; private set; } = 1;
        public float TapRadius { get; private set; } = 1.8f;
        public int MaxBreath => 1 + StarLevel(StarId.Ru);
        public float BreathSeconds => 9f;

        public void MarkDirty() => _paramsDirty = true;

        double MilestoneMult(int count)
        {
            double b = 2 + 0.15 * StarLevel(StarId.Bang), m = 1;
            foreach (int at in Content.Milestones)
            {
                if (count < at) break;
                m *= b;
            }
            return m;
        }

        public static int NextMilestone(int count)
        {
            foreach (int at in Content.Milestones) if (count < at) return at;
            return -1;
        }

        public void Recalculate()
        {
            _paramsDirty = false;
            var k = Koan;

            int got = 0;
            for (int i = 0; i < Perm.achievements.Length; i++) if (Perm.achievements[i]) got++;
            AchievementMult = 1 + 0.05 * got;
            int enlightened = 0;
            for (int i = 1; i < Perm.enlightened.Length; i++) if (Perm.enlightened[i]) enlightened++;

            double g = Math.Pow(2, ArtLevel(ArtId.Clear));
            g *= Math.Pow(2, StarLevel(StarId.Cheonseon));
            g *= Math.Pow(2, StarLevel(StarId.Gyu));
            g *= Math.Pow(4, StarLevel(StarId.Byeok));
            g *= Math.Pow(4, StarLevel(StarId.Mi));
            g *= Math.Pow(4, StarLevel(StarId.Ik));
            g *= (AchievementMult + PhraseGain * PhraseCount + GuestGain * GuestCount) * Math.Pow(1.6, enlightened) * StoneMult;
            g *= 1 + 0.005 * Run.lotus[0];
            for (int i = 0; i < Run.instruments.Length; i++)
                if (Run.instruments[i] > 0) g *= Math.Pow(InstrumentStep, Run.instruments[i]);
            if (k == KoanId.Alone) g *= 6;
            if (k == KoanId.NonAction) g *= 2.5;
            if (InFinale) g *= Math.Pow(BellMult, Perm.bell);
            GlobalMult = g;

            float radius = 1.75f * (1 + 0.06f * ArtLevel(ArtId.Wide) + 0.05f * StarLevel(StarId.WiStomach));
            if (k == KoanId.Wide) radius *= 1.45f;
            if (k == KoanId.Haste) radius *= 0.75f;
            float recharge = 4f * (float)(Math.Pow(0.93, ArtLevel(ArtId.Breath)) * Math.Pow(0.95, StarLevel(StarId.Du)));
            if (k == KoanId.Wide) recharge *= 1.35f;
            if (k == KoanId.Haste) recharge *= 0.6f;

            double[] star = { 1, Math.Pow(3, StarLevel(StarId.Pil)), 1, 1, Math.Pow(6, StarLevel(StarId.Ryu)) };
            double sum = 0;
            int n = 0;
            for (int t = 0; t < LakeParams.Tones; t++)
            {
                var def = Content.Tones[t];
                double v = def.Value * MilestoneMult(Run.lotus[t]) * star[t] * g;
                if (t == Perm.act) v *= 3; // 제철 음
                if (t == (int)Tone.Gak) v *= GrowthMult;
                P.Value[t] = v;
                P.Radius[t] = radius * def.RadiusMult;
                P.Recharge[t] = Math.Max(LakeSim.MinRecharge, recharge * def.RechargeMult);
                sum += v * Run.lotus[t];
                n += Run.lotus[t];
            }
            AverageValue = n > 0 ? sum / n : g;

            float merged = 0;
            foreach (var gh in Perm.ghosts) merged += gh.strength - 1;
            P.Value[(int)Tone.Ghost] = AverageValue * 3 * Math.Pow(3, StarLevel(StarId.WiRoof)) * (1 + 0.25 * merged);
            P.Radius[(int)Tone.Ghost] = 2.4f * (1 + 0.25f * StarLevel(StarId.Yogwang));
            P.Recharge[(int)Tone.Ghost] = Math.Max(LakeSim.MinRecharge, recharge);

            P.OverlapMax = 3 + StarLevel(StarId.UOx);
            P.OverlapBonus = 0.20 + 0.15 * ArtLevel(ArtId.Overlap) + 0.25 * StarLevel(StarId.Yeo);
            if (k == KoanId.Dissonance) P.OverlapBonus *= 5;
            P.StreakBase = 1.40 + 0.03 * ArtLevel(ArtId.Harmony) + 0.05 * StarLevel(StarId.Seong);
            P.StreakCap = k == KoanId.Dissonance ? 0 : Math.Min(33, (LoopClosed ? 9 : 5) + ArtLevel(ArtId.Loop) + StarLevel(StarId.Jang) + (Perm.act >= 4 ? Perm.stones : 0) + (InFinale ? 4 : 0));
            P.LoopBonus = Stage >= 15 ? 1.6 : 1;
            P.ChainExp = 0.10 + 0.015 * ArtLevel(ArtId.Ensemble) + 0.015 * StarLevel(StarId.Myo);

            P.ZoneActive = !Perm.finished && (Perm.act == 1 || InFinale);
            P.ZoneRadius = LakeRadius * 0.26f;
            P.ZoneMult = 3;

            TapMult = (1 + 0.15 * ArtLevel(ArtId.Strike)) * Math.Pow(1.25, StarLevel(StarId.Sam));
            TapRadius = Math.Max(1.5f, radius * 0.95f);
        }

        /// <summary>깨진 침묵석이 풀어 준 소리. 영구히 남는다.</summary>
        public double StoneMult
        {
            get
            {
                double m = 1;
                for (int a = 0; a < Content.SeasonActs && a <= Perm.act; a++)
                    m *= Math.Pow(Content.Acts[a].StoneMult, a < Perm.act ? Content.StonesPerAct : Perm.stones);
                return m;
            }
        }

        /// <summary>각의 자람. 이번 밤에 울린 각의 횟수로 커진다.</summary>
        public double GrowthMult => 1 + Math.Pow(Run.growth * Math.Pow(3, StarLevel(StarId.Hang)) / 100.0, 0.5);

        /// <summary>악기를 한 단 익힐 때마다 모든 울림에 붙는 배율.</summary>
        public double InstrumentStep => 1.15 + 0.02 * StarLevel(StarId.Jin);

        // ─── 배치 ─────────────────────────────────────────────────────

        public PatternId Pattern => (PatternId)Perm.pattern;

        public Patterns.Context PatternContext()
        {
            int n = 0;
            for (int t = 0; t < LakeParams.Tones; t++) n += Run.lotus[t];
            var stone = StoneActive ? StonePosition(Perm.stones) : default;
            return new Patterns.Context
            {
                Lake = LakeRadius, Inner = P.InnerRadius, Lotus = n,
                MinLoop = P.WaveSpeed * P.Recharge[0],
                HasStone = StoneActive, StoneX = stone.x, StoneY = stone.y, StoneRadius = StoneRadius
            };
        }

        /// <summary>도안을 고른다. 언제든 공짜다.</summary>
        public void ChoosePattern(PatternId id)
        {
            if (!BrushUnlocked) return;
            Perm.pattern = (int)id;
            Perm.strokes = Patterns.Build(id, PatternContext());
            Perm.lotusAtPattern = TotalLotus;
            _layoutDirty = true;
            _layoutTimer = 0;
        }

        /// <summary>직접 그린 획을 심는다. 좌표는 호수 반지름을 1로 본 값이다.</summary>
        public void SetStrokes(List<Stroke> strokes)
        {
            if (!BrushUnlocked) return;
            Perm.pattern = (int)PatternId.Free;
            Perm.strokes = strokes;
            Stats.strokesDrawn += strokes.Count;
            _layoutDirty = true;
            _layoutTimer = 0;
        }

        /// <summary>돌이나 연꽃 수가 달라져 도안을 새로 맞춰야 할 때 부른다. 직접 그린 길은 건드리지 않는다.</summary>
        void RefreshPattern()
        {
            if (!BrushUnlocked || Pattern == PatternId.Free) return;
            Perm.strokes = Patterns.Build(Pattern, PatternContext());
            Perm.lotusAtPattern = TotalLotus;
            _layoutDirty = true;
        }

        public int TotalLotus
        {
            get
            {
                int n = 0;
                for (int t = 0; t < LakeParams.Tones; t++) n += Run.lotus[t];
                return n;
            }
        }

        /// <summary>물결이 길을 끝까지 건너가려면 더 심어야 하는 연꽃 수. 0이면 이어져 있다.</summary>
        public int LotusShort
        {
            get
            {
                if (Layout.StrokeCount == 0) return 0;
                float reach = float.MaxValue;
                for (int t = 0; t < LakeParams.Tones; t++) if (Run.lotus[t] > 0) reach = Math.Min(reach, P.Radius[t]);
                if (reach == float.MaxValue || Layout.WidestGap <= reach) return 0;
                return Math.Max(1, (int)Math.Ceiling(Layout.TotalLength / (reach * 0.97f)) - TotalLotus);
            }
        }

        /// <summary>물결이 돌고 돌 만큼 긴 고리인가. 짧으면 제 꼬리를 물고 꺼진다.</summary>
        public bool Circles(Stroke s) => s.closed && s.Length(LakeRadius) >= P.WaveSpeed * P.Recharge[0];

        /// <summary>직접 그은 고리 가운데 물결이 돌지 못할 만큼 짧은 것이 있는가.</summary>
        public bool LoopTooShort
        {
            get
            {
                if (Pattern != PatternId.Free) return false;
                foreach (var s in Perm.strokes) if (s.closed && !Circles(s)) return true;
                return false;
            }
        }

        void RebuildLayout()
        {
            _layoutDirty = false;
            _layoutTimer = LayoutInterval;
            _obstacles.Clear();
            if (StoneActive)
            {
                var s = StonePosition(Perm.stones);
                _obstacles.Add(new Obstacle(s.x, s.y, StoneRadius + 0.45f));
                Sim.Targets[0].Active = true;
                Sim.Targets[0].X = s.x;
                Sim.Targets[0].Y = s.y;
                Sim.Targets[0].Radius = StoneRadius;
                Sim.Targets[0].Rule = Act.StoneRule;
            }
            else Sim.Targets[0].Active = false;

            for (int i = 1; i < LakeSim.MaxTargets; i++)
            {
                bool on = i - 1 < Run.targets.Count;
                Sim.Targets[i].Active = on;
                if (!on) continue;
                var t = Run.targets[i - 1];
                Sim.Targets[i].X = t.x * LakeRadius;
                Sim.Targets[i].Y = t.y * LakeRadius;
                Sim.Targets[i].Radius = 0.4f;
                Sim.Targets[i].Rule = t.kind == 0 ? TargetRule.Overlap : TargetRule.Streak;
                _obstacles.Add(new Obstacle(Sim.Targets[i].X, Sim.Targets[i].Y, 0.75f));
            }

            int g = 0;
            foreach (var gh in Perm.ghosts) AddGhost(gh, ref g);
            foreach (var gh in Run.specials) AddGhost(gh, ref g);

            var rng = new Rng(Run.seed);
            if (BrushUnlocked)
            {
                Layout.Build(Perm.strokes, TotalLotus, LakeRadius, P.InnerRadius, _obstacles, ref rng);
                Layout.AssignTones(Run.lotus, Layout.StrokeCount > 0, ref rng);
            }
            else
            {
                // 붓을 얻기 전에는 첫 침묵석 곁에 한 무더기로 핀다. 첫 두드림부터 물결이 이어진다
                var s0 = StonePosition(0);
                float sd = (float)Math.Sqrt(s0.x * s0.x + s0.y * s0.y), sa = (float)Math.Atan2(s0.y, s0.x) - 0.62f;
                Layout.BuildCluster(TotalLotus, (float)Math.Cos(sa) * sd, (float)Math.Sin(sa) * sd, 1.12f, LakeRadius, P.InnerRadius, _obstacles, ref rng);
                Layout.AssignTones(Run.lotus, false, ref rng);
            }
            Sim.ApplyLayout(Layout, _ghostX, _ghostY, g, _layoutInstant);
            _layoutInstant = false;
            Events.Push(GameEventKind.LayoutChanged);
        }

        void AddGhost(GhostState gh, ref int g)
        {
            if (g >= _ghostX.Length) return;
            float x = gh.x * LakeRadius, y = gh.y * LakeRadius;
            // 침묵석과 겹치면 곁으로 비켜 앉는다
            if (StoneActive)
            {
                var s = StonePosition(Perm.stones);
                float dx = x - s.x, dy = y - s.y, min = StoneRadius + 0.6f;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d < min)
                {
                    if (d < 0.01f) { dx = 1; dy = 0; d = 1; }
                    x = s.x + dx / d * min;
                    y = s.y + dy / d * min;
                }
            }
            _ghostX[g] = x;
            _ghostY[g] = y;
            _obstacles.Add(new Obstacle(x, y, 0.62f));
            g++;
        }

        public int GhostCount => Math.Min(_ghostX.Length, Perm.ghosts.Count + Run.specials.Count);

        // ─── 침묵석 ───────────────────────────────────────────────────

        public bool StoneActive => !InFinale && !ActClearPending && Perm.stones < Content.StonesPerAct;
        public float StoneRadius => 0.62f + 0.09f * Perm.stones + 0.03f * Perm.act;
        public double StoneMaxHp => Perm.act < Content.SeasonActs && Perm.stones < Content.StonesPerAct ? Act.StoneHp[Perm.stones] : 1;
        public double StoneProgress => StoneActive ? 1 - Perm.stoneHp / StoneMaxHp : 0;
        public double StonePowerRate { get; private set; }
        double _stoneDamageWindow;
        float _stoneWindowTimer;
        float _stoneQuiet;

        public (float x, float y) StonePosition(int index)
        {
            var list = Act.Stones;
            if (list.Length == 0) return (0, 0);
            var (dist, deg) = list[Math.Max(0, Math.Min(index, list.Length - 1))];
            double a = deg * Math.PI / 180;
            return ((float)Math.Cos(a) * dist * LakeRadius, (float)Math.Sin(a) * dist * LakeRadius);
        }

        void DamageStone(double amount, int hits, int good)
        {
            if (!StoneActive || amount <= 0) return;
            amount *= Math.Pow(1.6, StarLevel(StarId.Cheongwon));
            _stoneDamageWindow += amount;
            _stoneQuiet = 0;
            Perm.stoneHp -= amount;
            var s = StonePosition(Perm.stones);
            if (hits > 0) Events.Push(GameEventKind.StoneHit, s.x, s.y, amount / StoneMaxHp, good);
            if (Perm.stoneHp > 0) return;

            int broken = Perm.stones;
            int before = Stage;
            Perm.stones++;
            // 깨진 자리를 지나는 물결이 아직 떠오르지도 않은 다음 돌을 깎지 않게 한다
            Sim.Targets[0] = default;
            Events.Push(GameEventKind.StoneBroken, s.x, s.y, 0, broken);
            // 갇혀 있던 소리가 한꺼번에 풀려난다
            double burst = Math.Max(Run.rate * 20, AverageValue * TotalLotus * 2);
            Gain(burst);
            Sim.EmitAt(s.x, s.y, LakeRadius * 1.2f, 5f, RippleKind.Heavy, 0, 1.5f, piercing: true, keepsRest: true);
            _paramsDirty = true;

            if (Perm.stones >= Content.StonesPerAct)
            {
                ActClearPending = true;
                Events.Push(GameEventKind.ActCleared, s.x, s.y, AfterglowGain, Perm.act);
                return;
            }
            Perm.stoneHp = StoneMaxHp;
            _silenceTimer = 14;
            AnnounceUnlocks(before, Stage);
            RefreshPattern();
            _layoutDirty = true;
            _layoutTimer = 1.2f;
            var next = StonePosition(Perm.stones);
            Events.Push(GameEventKind.StoneRises, next.x, next.y, 0, Perm.stones);
        }

        /// <summary>오래 조용하면 금이 아문다. 몰아쳐야 하는 이유가 된다.</summary>
        void HealStone(float dt)
        {
            if (!StoneActive) return;
            _stoneQuiet += dt;
            if (_stoneQuiet > 6f && Perm.stoneHp < StoneMaxHp)
                Perm.stoneHp = Math.Min(StoneMaxHp, Perm.stoneHp + StoneMaxHp * 0.004 * dt);
            _stoneWindowTimer += dt;
            if (_stoneWindowTimer >= 2f)
            {
                StonePowerRate = StonePowerRate * 0.6 + _stoneDamageWindow / _stoneWindowTimer * 0.4;
                _stoneDamageWindow = 0;
                _stoneWindowTimer = 0;
            }
        }

        // ─── 구매 ─────────────────────────────────────────────────────

        const double LotusA = 0.13, LotusB = 0.0009;

        double LotusDiscount => Math.Pow(5, StarLevel(StarId.Jeo)) / (Koan == KoanId.Alone ? 40 : 1);

        public double LotusCost(int t, int ahead = 0)
        {
            double n = Run.lotus[t] + ahead;
            return Content.Tones[t].Cost * Math.Exp(LotusA * n + LotusB * n * n) / LotusDiscount;
        }

        public double LotusCostTotal(int t, int count)
        {
            double sum = 0;
            for (int i = 0; i < count; i++) sum += LotusCost(t, i);
            return sum;
        }

        public int MaxAffordableLotus(int t, double budget, int limit = 200)
        {
            // LotusCostTotal과 같은 차례로 더해야 큰 수에서도 한 송이가 어긋나지 않는다
            int n = 0;
            double sum = 0;
            while (n < limit && TotalLotus + n < LotusCapacity)
            {
                sum += LotusCost(t, n);
                if (sum > budget) break;
                n++;
            }
            return n;
        }

        /// <summary>호수에 심을 수 있는 연꽃의 한계.</summary>
        public int LotusCapacity
        {
            get
            {
                float area = (float)Math.PI * (LakeRadius * LakeRadius - P.InnerRadius * P.InnerRadius);
                return Math.Min(LakeSim.MaxLotus - 64, (int)(area / 0.46f));
            }
        }

        public bool BuyLotus(int t, int count = 1)
        {
            if (!ToneUnlocked(t) || count <= 0 || TotalLotus + count > LotusCapacity) return false;
            double cost = LotusCostTotal(t, count);
            if (cost > Run.echo) return false;
            Run.echo -= cost;
            int before = NextMilestone(Run.lotus[t]);
            Run.lotus[t] += count;
            Stats.lotusBought += count;
            _paramsDirty = true;
            _layoutDirty = true;
            bool reached = before > 0 && Run.lotus[t] >= before;
            Events.Push(GameEventKind.LotusBought, value: reached ? before : 0, index: t);
            if (Pattern == PatternId.Beads && TotalLotus > Perm.lotusAtPattern * 1.4f) RefreshPattern();
            return true;
        }

        public bool ArtUnlocked(int i) => Stage >= Content.Arts[i].Stage;
        public bool ArtMaxed(int i) => Run.arts[i] >= Content.Arts[i].Max;
        public double ArtCost(int i) => Content.Arts[i].Cost * Math.Pow(Content.Arts[i].Ratio, Run.arts[i]);

        public bool BuyArt(int i)
        {
            if (!ArtUnlocked(i) || ArtMaxed(i)) return false;
            double cost = ArtCost(i);
            if (cost > Run.echo) return false;
            Run.echo -= cost;
            Run.arts[i]++;
            _paramsDirty = true;
            Events.Push(GameEventKind.ArtBought, index: i);
            return true;
        }

        public double InstrumentCost(int i) => Content.Instruments[i].Cost * Math.Pow(Content.Instruments[i].Ratio, Run.instruments[i]);

        public bool BuyInstrument(int i)
        {
            if (!InstrumentUnlocked(i)) return false;
            double cost = InstrumentCost(i);
            if (cost > Run.echo) return false;
            Run.echo -= cost;
            Run.instruments[i]++;
            _paramsDirty = true;
            Events.Push(GameEventKind.InstrumentBought, index: i);
            return true;
        }

        public bool QuarterUnlocked(Quarter q) => StarsUnlocked && Perm.act >= Content.QuarterAct[(int)q];
        public bool StarUnlocked(int i)
        {
            var s = Content.Stars[i];
            return QuarterUnlocked(s.Quarter) && (s.Requires < 0 || Perm.stars[s.Requires] > 0);
        }
        public bool StarMaxed(int i) => Perm.stars[i] >= Content.Stars[i].Max;
        public double StarCost(int i) => Math.Ceiling(Content.Stars[i].Cost * Math.Pow(Content.Stars[i].Ratio, Perm.stars[i]));

        public bool BuyStar(int i)
        {
            if (!StarUnlocked(i) || StarMaxed(i)) return false;
            double cost = StarCost(i);
            if (cost > Perm.afterglow) return false;
            Perm.afterglow -= cost;
            Perm.stars[i]++;
            _paramsDirty = true;
            if (i == (int)StarId.Ru) Run.breath = Math.Min(MaxBreath, Run.breath + 1);
            Events.Push(GameEventKind.StarBought, index: i);
            return true;
        }

        void AutoBuy()
        {
            if (StarLevel(StarId.Cheongi) > 0 && Perm.autoLotus)
            {
                for (int guard = 0; guard < 12; guard++)
                {
                    int best = -1;
                    double cheapest = Run.echo * 0.15;
                    for (int t = 0; t < LakeParams.Tones; t++)
                    {
                        if (!ToneUnlocked(t)) continue;
                        double c = LotusCost(t);
                        if (c <= cheapest) { cheapest = c; best = t; }
                    }
                    if (best < 0 || !BuyLotus(best)) break;
                }
            }
            if (StarLevel(StarId.Gaeyang) > 0 && Perm.autoArts)
            {
                for (int i = 0; i < Content.Arts.Length; i++)
                    if (ArtUnlocked(i) && !ArtMaxed(i) && ArtCost(i) <= Run.echo * 0.25) BuyArt(i);
                for (int i = 0; i < Content.Instruments.Length; i++)
                    if (InstrumentUnlocked(i) && InstrumentCost(i) <= Run.echo * 0.25) BuyInstrument(i);
            }
        }

        // ─── 시간 ─────────────────────────────────────────────────────

        /// <summary>마지막 계산 뒤로 화면이 앞서 나간 정도(0~1틱). 물결을 매끄럽게 그리는 데 쓴다.</summary>
        public float Alpha => (float)(_accumulator / LakeSim.Dt);

        public void Tick(double dt)
        {
            if (Paused) return;
            _accumulator += Math.Min(dt, 0.25);
            while (_accumulator >= LakeSim.Dt)
            {
                _accumulator -= LakeSim.Dt;
                Step();
            }
        }

        void Gain(double v)
        {
            Run.echo += v;
            Run.echoTotal += v;
            Stats.echoTotal += v;
        }

        double _leftRate;
        double _rateWindow, _calmWindow;
        int _rateTicks;
        int _slowTicks;
        int _bestChainThisNight;
        double _handsOff;
        bool _selfRinging;

        public void Step()
        {
            const float dt = LakeSim.Dt;
            if (Perm.finished) { Afterglow(dt); return; }
            Run.seconds += dt;
            Stats.playSeconds += dt;
            if (_paramsDirty) Recalculate();
            _layoutTimer -= dt;
            if (_layoutDirty && _layoutTimer <= 0) RebuildLayout();

            UpdateFever(dt);
            UpdateSeason(dt);
            UpdateInstruments(dt);
            UpdateVisitor(dt);
            UpdateCallers(dt);

            P.LiveMult = Run.feverMult * (TailwindLeft > 0 ? 2.5 : 1);
            P.FeverActive = Run.feverLeft > 0;
            P.RechargeRate = P.FeverActive ? 1.5f : 1f;
            P.TapPay = AverageValue * TapMult * Sim.ChainMult * P.LiveMult * 2;

            UpdateScore(dt);
            Sim.Step();

            double earned = Sim.Earned;
            Sim.Earned = 0;
            if (earned > 0) Gain(earned);
            _rateWindow += earned;
            _calmWindow += earned / (P.LiveMult * P.RechargeRate);
            if (++_rateTicks >= 30)
            {
                double r = _rateWindow / (_rateTicks * dt), c = _calmWindow / (_rateTicks * dt);
                Run.rate = Run.rate <= 0 ? r : Run.rate + (r - Run.rate) * 0.22;
                Run.calm = Run.calm <= 0 ? c : Run.calm + (c - Run.calm) * 0.22;
                _rateWindow = _calmWindow = 0;
                _rateTicks = 0;
                Stats.bestRate = Math.Max(Stats.bestRate, Run.rate);
            }

            Run.growth += Sim.ToneResonances[(int)Tone.Gak];
            Sim.ToneResonances[(int)Tone.Gak] = 0;
            Stats.resonances += Sim.ResonancesThisTick;
            Stats.overlaps += Sim.OverlapsThisTick;
            if (Sim.Chain > _bestChainThisNight) _bestChainThisNight = Sim.Chain;
            if (Sim.Chain > Stats.bestChain)
            {
                int before = Decade(Stats.bestChain);
                Stats.bestChain = Sim.Chain;
                if (Decade(Stats.bestChain) > before) Events.Push(GameEventKind.ChainMilestone, value: Sim.Chain);
            }
            if (Sim.BestStreakThisTick > Stats.bestStreak)
            {
                Stats.bestStreak = Sim.BestStreakThisTick;
                Events.Push(GameEventKind.StreakRecord, Sim.BestStreakX, Sim.BestStreakY, Stats.bestStreak);
            }
            if (Sim.GhostRingsThisTick > 0)
                Events.Push(GameEventKind.GhostRing, Sim.GhostRingX, Sim.GhostRingY, Sim.GhostRingsThisTick);

            // 맥
            if (PulseUnlocked && Run.feverLeft <= 0)
            {
                double fill = (Sim.OverlapsThisTick + Sim.GhostRingsThisTick * 6.0) / (Math.Max(12, Sim.Count) * 42.0);
                fill *= 1 + 0.3 * StarLevel(StarId.Sil);
                FillPulse(fill);
            }

            // 목표물
            ref var stone = ref Sim.Targets[0];
            if (stone.Hits > 0)
            {
                DamageStone(stone.Damage, stone.Hits, stone.GoodHits);
                stone.Damage = 0;
                stone.Hits = stone.GoodHits = 0;
            }
            HealStone(dt);
            CollectSeasonTargets(dt);

            Run.breath = Math.Min(MaxBreath, Run.breath + dt / BreathSeconds);

            // 손을 뗀 채 이어지는 울림
            _handsOff += dt;
            if (Sim.Tick - Sim.LastAnyResTick > LakeSim.TickRate * 2) _handsOff = 0;
            if (_handsOff > Stats.longestHandsOff) Stats.longestHandsOff = _handsOff;
            // 처음 해냈을 때 한 번만 알린다
            if (!_selfRinging && _handsOff > 30)
            {
                _selfRinging = true;
                Events.Push(GameEventKind.SelfRinging);
            }

            if (++_slowTicks >= 30)
            {
                _slowTicks = 0;
                Stats.bestSaturation = Math.Max(Stats.bestSaturation, Sim.Saturation());
                if (GrowthDirty()) _paramsDirty = true;
                AutoBuy();
                CheckAchievements();
            }
        }

        // ─── 해가 뜬 뒤 ───────────────────────────────────────────────

        double _after;
        /// <summary>잉어가 헤엄치는 시각. 지새운 시간의 셈이 멎은 뒤에도 흐른다.</summary>
        public double KoiTime => Stats.playSeconds + _after;

        /// <summary>끝을 본 뒤의 하루. 해돋이에서 다음 해돋이까지다.</summary>
        public const float DaySeconds = 420;
        // 제야의 아침이 지나면 봄부터 다시 돈다
        static readonly int[] Year = { 3, 4, 0, 1, 2 };

        /// <summary>지금의 계절. 끝을 본 뒤에는 하루에 하나씩 지난다.</summary>
        public int SeasonNow => !Perm.finished || Perm.days == 0 ? Perm.act : Year[(Perm.days - 1) % Year.Length];

        /// <summary>
        /// 밤이 끝난 뒤. 셈은 멈추고 물결과 바람, 그리고 시간이 흐른다. 두드리고 악보를 울리고 길을 고칠 수 있으며,
        /// 못다 찾은 노래와 아직 돕지 못한 이가 있으면 계속 찾아온다.
        /// </summary>
        void Afterglow(float dt)
        {
            if (!Unwatched && (Perm.hour += dt / DaySeconds) >= 1)
            {
                Perm.hour -= 1;
                Perm.days++;
            }
            if (_paramsDirty) Recalculate();
            if (_layoutDirty) RebuildLayout();
            Run.feverLeft = 0;
            Run.feverMult = 1;
            P.LiveMult = 1;
            P.FeverActive = false;
            P.RechargeRate = 1;
            _windTimer -= dt;
            if (_windTimer <= 0 && Sim.Count > 0)
            {
                _windTimer = 1.4f;
                Gust();
            }
            _after += dt;
            // 이제는 숨이 모자라지 않는다
            Run.breath = MaxBreath;
            if (_rainLeft > 0) Rain(dt);
            // 부르지 않은 잉어는 물결 없이 조용히 헤엄친다
            if (_koiLeft > 0) Swim(dt);
            UpdateCallers(dt);
            UpdateScore(dt);
            Sim.Step();
            Sim.Earned = 0;
            for (int i = 0; i < LakeSim.MaxTargets; i++) Sim.Targets[i].Hits = Sim.Targets[i].GoodHits = 0;
        }

        double _growthSeen;

        bool GrowthDirty()
        {
            if (Run.lotus[(int)Tone.Gak] == 0) return false;
            if (Math.Abs(Run.growth - _growthSeen) < _growthSeen * 0.01) return false;
            _growthSeen = Run.growth;
            return true;
        }

        static int Decade(int v) => v <= 0 ? 0 : (int)Math.Floor(Math.Log10(v) * 2);

        void CheckAchievements()
        {
            var list = Content.Achievements;
            for (int i = 0; i < list.Length; i++)
            {
                if (Perm.achievements[i] || !list[i].Test(this)) continue;
                Perm.achievements[i] = true;
                _paramsDirty = true;
                Events.Push(GameEventKind.Achievement, index: i);
            }
        }

        // ─── 자리를 비운 동안 ─────────────────────────────────────────

        /// <summary>자리를 비운 동안 물결이 도는 가장 긴 시간(초).</summary>
        public double OfflineCap => (30 + 30 * StarLevel(StarId.Heo)) * 60;

        /// <summary>켜 둔 채로 자리를 비웠을 때 ApplyOffline에 앞서 부른다. 지금의 울림을 떠나던 때의 값으로 적는다.</summary>
        public void Leave() => _leftRate = Run.calm;

        /// <summary>돌아왔을 때 한 번 부른다. 지난 시간의 일부를 울림으로 돌려준다.</summary>
        public double ApplyOffline(double awaySeconds)
        {
            if (!(awaySeconds >= 60) || InFinale || _leftRate <= 0) return 0;
            double gain = _leftRate * Math.Min(awaySeconds, OfflineCap) * 0.35;
            _leftRate = 0; // 한 번 떠날 때 한 번만 받는다
            Gain(gain);
            Events.Push(GameEventKind.Offline, value: gain, index: (int)Math.Min(awaySeconds, int.MaxValue));
            return gain;
        }
    }
}
