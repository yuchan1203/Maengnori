using System;
using System.Collections.Generic;

namespace Maengnori.Core
{
    public sealed partial class Game
    {
        // ─── 두드리기 ─────────────────────────────────────────────────

        float _tapX, _tapY;
        double _lastTapAt = -100;

        public bool CanTap => Koan != KoanId.NonAction && !ActClearPending;
        public float LastTapX => _tapX;
        public float LastTapY => _tapY;

        /// <summary>짧게 두드린다. 붓길 위라면 그은 방향으로만 흐른다.</summary>
        public bool Tap(float x, float y)
        {
            if (!CanTap || !InsideLake(x, y)) return false;
            _tapX = x;
            _tapY = y;
            _lastTapAt = Run.seconds;
            _handsOff = 0;
            _selfRinging = false;
            if (!Perm.finished) Stats.taps++;
            double pay = P.TapPay;
            int near = Layout.StrokeCount > 0 ? Sim.Nearest(x, y, TapRadius, onPathOnly: true) : -1;
            if (near >= 0)
            {
                Sim.EmitAlongPath(near, x, y, TapRadius, TapSpeed, RippleKind.Tap, pay, (float)TapMult);
                if (StarLevel(StarId.Ja) > 0) _secondPulseIn = P.Recharge[0] / P.RechargeRate + 0.35f;
                _secondX = x;
                _secondY = y;
            }
            else Sim.EmitAt(x, y, TapRadius, TapSpeed, RippleKind.Tap, pay, (float)TapMult);
            HitVisitor(x, y, TapRadius);
            TouchTargets(x, y, TapRadius, TargetTap);
            Reach(x, y, TapRadius, 1);
            Events.Push(GameEventKind.Tap, x, y, near >= 0 ? 1 : 0);
            return true;
        }

        float _secondPulseIn, _secondX, _secondY;

        bool InsideLake(float x, float y) => x * x + y * y <= (LakeRadius + 0.8f) * (LakeRadius + 0.8f);

        /// <summary>모아 친다. 넓게 퍼지고, 쉬는 연꽃까지 울리며, 달그림자를 끌어당긴다.</summary>
        public bool Heavy(float x, float y, float charge)
        {
            if (!CanTap || !HeavyUnlocked || Run.breath < 1 || !InsideLake(x, y)) return false;
            charge = Math.Max(0, Math.Min(1, charge));
            Run.breath -= 1;
            _tapX = x;
            _tapY = y;
            _lastTapAt = Run.seconds;
            _handsOff = 0;
            _selfRinging = false;
            if (!Perm.finished) Stats.heavies++;
            float power = (float)(TapMult * (2 + 3 * charge));
            double pay = AverageValue * TapMult * (12 + 28 * charge) * Sim.ChainMult * P.LiveMult;
            float radius = TapRadius * (1.5f + 1.3f * charge);
            Sim.EmitAt(x, y, radius, TapSpeed * 1.15f, RippleKind.Heavy, pay, power, piercing: true, keepsRest: true);
            _moonX = x;
            _moonY = y;
            _moonPull = 14;
            HitVisitor(x, y, radius);
            TouchTargets(x, y, radius, TargetHeavy * (1 + charge));
            Reach(x, y, radius, 1.5f + charge);
            Events.Push(GameEventKind.Heavy, x, y, charge);
            return true;
        }

        // ─── 맥놀이 ───────────────────────────────────────────────────

        public bool CanRelease => PulseUnlocked && Run.feverLeft <= 0 && Run.pulse >= 1;

        void FillPulse(double fill)
        {
            bool had = Run.pulse >= 1;
            Run.pulse = Math.Min(3, Run.pulse + fill);
            if (!had && Run.pulse >= 1) Events.Push(GameEventKind.FeverReady);
        }

        public double FeverMultAt(double pulse)
        {
            double m = 3 + 0.5 * 3 * StarLevel(StarId.Jeong);
            if (Koan == KoanId.OneBreath) m *= 3;
            return m * Math.Pow(Math.Max(1, pulse), 1.25);
        }

        public float FeverSeconds => 10f + 3f * StarLevel(StarId.Gwi);

        /// <summary>모은 맥을 한꺼번에 터뜨린다.</summary>
        public bool ReleasePulse()
        {
            if (!CanRelease) return false;
            Run.feverMult = FeverMultAt(Run.pulse);
            Run.feverLeft = FeverSeconds;
            Run.pulse = 0;
            Stats.fevers++;
            Stats.bestFever = Math.Max(Stats.bestFever, Run.feverMult);
            Events.Push(GameEventKind.FeverStart, value: Run.feverMult);
            return true;
        }

        void UpdateFever(float dt)
        {
            if (_secondPulseIn > 0)
            {
                _secondPulseIn -= dt;
                if (_secondPulseIn <= 0)
                {
                    int near = Sim.Nearest(_secondX, _secondY, TapRadius, onPathOnly: true);
                    if (near >= 0) Sim.EmitAlongPath(near, _secondX, _secondY, TapRadius, TapSpeed, RippleKind.Tap, P.TapPay, (float)TapMult);
                }
            }
            if (Run.feverLeft <= 0) return;
            Run.feverLeft -= dt;
            if (Run.feverLeft > 0) return;
            Run.feverLeft = 0;
            Run.feverMult = 1;
            Events.Push(GameEventKind.FeverEnd);
        }

        // ─── 악기 ─────────────────────────────────────────────────────

        float _windTimer, _rainTimer, _rainLeft, _rainDrop, _drumTimer, _koiLeft, _koiTimer;
        bool _rainHeavy;

        public bool InstrumentsAwake => Koan != KoanId.OneBreath;
        /// <summary>끝을 본 뒤에는 맥을 쓰지 않고 마음껏 울린다.</summary>
        public bool CanPlay(int i) =>
            InstrumentUnlocked(i) && (Perm.finished || InstrumentsAwake && PulseUnlocked && Run.feverLeft <= 0 && Run.pulse >= Content.Instruments[i].PulseCost);

        double InstrumentScale(int i) => 1 + 0.5 * Run.instruments[i];
        public bool Raining => _rainLeft > 0;
        public int KoiCount => !InstrumentUnlocked((int)InstrumentId.WoodenFish) || !InstrumentsAwake ? 0
            : 2 + Math.Min(4, Run.instruments[2] / 3) + (_koiLeft > 0 ? 8 : 0);

        /// <summary>잉어의 자리는 시간의 함수라서 화면과 규칙이 같은 곳을 본다.</summary>
        public void KoiPosition(int i, double time, out float x, out float y, out float heading)
        {
            double p = i * 2.399, w = 0.16 + 0.02 * (i % 4);
            double a = time * w + p, b = time * w * (1.31 + 0.07 * (i % 3)) + p * 1.7;
            double r = LakeRadius * (0.62 + 0.18 * Math.Sin(time * 0.11 + p));
            x = (float)(Math.Cos(a) * r);
            y = (float)(Math.Sin(b) * r);
            double a2 = (time + 0.05) * w + p, b2 = (time + 0.05) * w * (1.31 + 0.07 * (i % 3)) + p * 1.7;
            double r2 = LakeRadius * (0.62 + 0.18 * Math.Sin((time + 0.05) * 0.11 + p));
            heading = (float)Math.Atan2(Math.Sin(b2) * r2 - y, Math.Cos(a2) * r2 - x);
        }

        void UpdateInstruments(float dt)
        {
            if (!InstrumentsAwake) return;

            // 풍경: 가장 오래 쉰 자리를 두드려 물결의 빈틈을 메운다
            if (InstrumentUnlocked(0) && Sim.Count > 0)
            {
                _windTimer -= dt;
                if (_windTimer <= 0)
                {
                    _windTimer = Math.Max(0.6f, 4.5f * (float)Math.Pow(0.88, Run.instruments[0]));
                    Gust();
                }
            }

            // 운판: 비
            if (InstrumentUnlocked(1) && Sim.Count > 0)
            {
                _rainTimer -= dt;
                if (_rainTimer <= 0)
                {
                    _rainTimer = 28;
                    if (_rainLeft <= 0) StartRain(6, false);
                }
                if (_rainLeft > 0) Rain(dt);
            }

            // 목어: 잉어
            if (InstrumentUnlocked(2) && Sim.Count > 0)
            {
                Swim(dt);
            }

            // 법고: 북
            if (InstrumentUnlocked(3) && Sim.Count > 0)
            {
                _drumTimer -= dt;
                if (_drumTimer <= 0)
                {
                    _drumTimer = 24;
                    Beat(1);
                }
            }
        }

        /// <summary>잉어들이 돌아가며 물결을 남긴다.</summary>
        void Swim(float dt)
        {
            if (_koiLeft > 0) _koiLeft -= dt;
            _koiTimer -= dt;
            if (_koiTimer > 0) return;
            int n = Math.Max(1, KoiCount);
            _koiTimer = 0.9f / n;
            _koiNext = (_koiNext + 1) % n;
            KoiPosition(_koiNext, KoiTime, out float x, out float y, out _);
            Sim.EmitAt(x, y, 1.35f, 2.6f, RippleKind.Koi, AverageValue * InstrumentScale(2) * P.LiveMult,
                (float)Math.Min(1e30, InstrumentScale(2)), piercing: true, keepsRest: true);
        }

        void Rain(float dt)
        {
            _rainLeft -= dt;
            if (Sim.Count == 0) return;
            _rainDrop -= dt;
            while (_rainDrop <= 0)
            {
                _rainDrop += (_rainHeavy ? 0.06f : 0.13f) / (1 + 0.04f * Run.instruments[1]);
                int j = _rng.Range(Sim.Count);
                float x = Sim.X[j] + _rng.Range(-0.5f, 0.5f), y = Sim.Y[j] + _rng.Range(-0.5f, 0.5f);
                Sim.EmitAt(x, y, 1.3f, 2.6f, RippleKind.Rain, AverageValue * InstrumentScale(1) * P.LiveMult,
                    (float)Math.Min(1e30, InstrumentScale(1)), piercing: true, keepsRest: true);
            }
        }

        int _koiNext;

        void Gust()
        {
            int best = -1, bestRest = -1;
            for (int k = 0; k < 14; k++)
            {
                int j = _rng.Range(Sim.Count);
                int rest = Sim.Tick - Sim.ReadyTick[j];
                if (rest > bestRest && rest >= 0) { bestRest = rest; best = j; }
            }
            if (best >= 0) GustAt(best);
        }

        void GustAt(int j)
        {
            float x = Sim.X[j], y = Sim.Y[j];
            Sim.EmitAlongPath(j, x, y, TapRadius, TapSpeed, RippleKind.Wind, AverageValue * P.LiveMult, 1f);
            Events.Push(GameEventKind.WindGust, x, y);
        }

        readonly List<int> _gusts = new List<int>();

        /// <summary>길마다 물결을 더 띄운다. 오래 쉰 자리를 고르되, 방금 띄운 자리 곁은 피해 서로 지우지 않게 한다.</summary>
        void GustEveryPath()
        {
            int strokes = Sim.StrokeCount;
            if (strokes == 0)
            {
                for (int k = 0; k < 6; k++) Gust();
                return;
            }
            int each = strokes <= 6 ? 3 : strokes <= 14 ? 2 : 1;
            for (int s = 0; s < strokes; s++)
            {
                _gusts.Clear();
                for (int k = 0; k < each; k++)
                {
                    int best = -1;
                    float score = -1;
                    for (int j = 0; j < Sim.Count; j++)
                    {
                        if (Sim.StrokeOf[j] != s || !Sim.IsReady(j)) continue;
                        bool near = false;
                        foreach (int g in _gusts) near |= Math.Abs(Sim.AlongDelta(s, Sim.AlongOf[g], Sim.AlongOf[j])) < TapRadius * 3;
                        if (near) continue;
                        float v = Math.Min(600, Sim.Tick - Sim.ReadyTick[j]) * _rng.Range(0.5f, 1f);
                        if (v > score) { score = v; best = j; }
                    }
                    if (best < 0) break;
                    _gusts.Add(best);
                    GustAt(best);
                }
            }
        }

        void StartRain(float seconds, bool heavy)
        {
            _rainLeft = seconds;
            _rainHeavy = heavy;
            _rainDrop = 0;
            Events.Push(GameEventKind.RainStart, value: seconds, index: heavy ? 1 : 0);
        }

        void Beat(double power)
        {
            double s = InstrumentScale(3) * power;
            Sim.EmitAt(0, 0, LakeRadius * 1.05f, 6.5f, RippleKind.Drum, AverageValue * s * 6 * P.LiveMult,
                (float)Math.Min(1e30, s), piercing: true, keepsRest: true);
            Events.Push(GameEventKind.DrumBeat, value: power);
        }

        public bool PlayInstrument(int i)
        {
            if (!CanPlay(i)) return false;
            if (!Perm.finished) Run.pulse -= Content.Instruments[i].PulseCost;
            switch ((InstrumentId)i)
            {
                case InstrumentId.WindBell: GustEveryPath(); break;
                case InstrumentId.CloudGong: StartRain(8, true); break;
                case InstrumentId.WoodenFish:
                    _koiLeft = 14;
                    Events.Push(GameEventKind.KoiCalled);
                    break;
                case InstrumentId.Drum: Beat(3); break;
            }
            return true;
        }

        // ─── 계절의 규칙 ──────────────────────────────────────────────

        float _moonX, _moonY, _moonPull, _lightningTimer, _silenceTimer;

        void UpdateSeason(float dt)
        {
            if (P.ZoneActive)
            {
                // 달그림자는 천천히 떠돌다가, 모아 친 자리로 끌려온다
                float tx, ty, speed;
                if (_moonPull > 0)
                {
                    _moonPull -= dt;
                    tx = _moonX;
                    ty = _moonY;
                    speed = 2.4f;
                }
                else
                {
                    double a = Run.seconds * 0.075;
                    tx = (float)(Math.Cos(a) * LakeRadius * 0.6);
                    ty = (float)(Math.Sin(a * 1.3) * LakeRadius * 0.6);
                    speed = 0.7f;
                }
                float dx = tx - P.ZoneX, dy = ty - P.ZoneY;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                float step = Math.Min(d, speed * dt);
                if (d > 1e-4f)
                {
                    P.ZoneX += dx / d * step;
                    P.ZoneY += dy / d * step;
                }
            }

            // 얼음꽃(겨울)과 새싹(봄)
            if (Perm.act == 2 || Perm.act == 3)
            {
                Run.nextTargetIn -= dt;
                int most = Perm.act == 2 ? 4 : 6;
                if (Run.nextTargetIn <= 0 && Run.targetsSpawned < most && Run.targets.Count < 3 && TotalLotus >= 20)
                {
                    // 마땅한 자리를 못 찾았으면 몫을 쓰지 않고 잠시 뒤 다시 찾는다
                    bool grew = SpawnSeasonTarget();
                    Run.nextTargetIn = !grew ? 5 : Perm.act == 2 ? 55 : 45;
                    if (grew) Run.targetsSpawned++;
                }
            }

            // 벼락(여름)
            if (Perm.act == 4 || InFinale)
            {
                _lightningTimer -= dt;
                if (_lightningTimer <= 0 && Sim.Count > 0)
                {
                    _lightningTimer = 16;
                    float x = _tapX, y = _tapY;
                    if (Run.seconds - _lastTapAt > 25)
                    {
                        int j = _rng.Range(Sim.Count);
                        x = Sim.X[j];
                        y = Sim.Y[j];
                    }
                    Sim.EmitAt(x, y, LakeRadius * 0.34f, 7f, RippleKind.Lightning, AverageValue * 60 * Sim.ChainMult * P.LiveMult, 8f,
                        piercing: true, keepsRest: true, streak: (byte)Math.Min(4, P.StreakCap));
                    Events.Push(GameEventKind.Lightning, x, y);
                }
            }

            // 침묵파
            if (StoneActive && Perm.stones >= 2)
            {
                _silenceTimer -= dt;
                if (_silenceTimer <= 0)
                {
                    _silenceTimer = Perm.stones == 2 ? 20 : 16;
                    var s = StonePosition(Perm.stones);
                    float r = (Perm.stones == 2 ? 3.1f : 3.9f) * (0.75f + LakeRadius / 34f);
                    Sim.EmitAt(s.x, s.y, r, 3f, RippleKind.Silence);
                    Events.Push(GameEventKind.SilenceWave, s.x, s.y, r);
                }
            }
        }

        bool SpawnSeasonTarget()
        {
            for (int tries = 0; tries < 24; tries++)
            {
                float r = (float)Math.Sqrt(_rng.NextFloat()) * 0.55f + 0.32f;
                double a = _rng.NextFloat() * Math.PI * 2;
                float x = (float)Math.Cos(a) * r, y = (float)Math.Sin(a) * r;
                bool clear = !InTheWay(x * LakeRadius, y * LakeRadius);
                foreach (var g in Perm.ghosts) if (Near(g.x, g.y, x, y, 0.13f)) clear = false;
                foreach (var g in Run.specials) if (Near(g.x, g.y, x, y, 0.13f)) clear = false;
                foreach (var t in Run.targets) if (Near(t.x, t.y, x, y, 0.2f)) clear = false;
                if (StoneActive)
                {
                    var s = StonePosition(Perm.stones);
                    if (Near(s.x / LakeRadius, s.y / LakeRadius, x, y, 0.22f)) clear = false;
                }
                if (!clear) continue;
                int kind = Perm.act == 2 ? 0 : 1;
                Run.targets.Add(new SeasonTargetState
                {
                    x = x, y = y, kind = kind,
                    need = 100
                });
                _layoutDirty = true;
                Events.Push(GameEventKind.TargetSpawned, x * LakeRadius, y * LakeRadius, index: kind);
                return true;
            }
            return false;
        }

        static bool Near(float ax, float ay, float bx, float by, float d)
        {
            float dx = ax - bx, dy = ay - by;
            return dx * dx + dy * dy < d * d;
        }

        // 연꽃이 아무리 많아도 저절로는 이보다 빨리 끝나지 않는다. 나머지는 곁을 두드리는 손의 몫이다
        const float TargetSeconds = 45, TargetHit = 0.004f, TargetTap = 0.04f, TargetHeavy = 0.16f;

        /// <summary>곁을 두드리면 얼음꽃은 더 빨리 녹고 새싹은 더 빨리 자란다.</summary>
        void TouchTargets(float x, float y, float radius, float share)
        {
            foreach (var s in Run.targets)
            {
                float dx = s.x * LakeRadius - x, dy = s.y * LakeRadius - y, r = radius + 0.4f;
                if (dx * dx + dy * dy > r * r) continue;
                s.got += s.need * share;
                Events.Push(GameEventKind.TargetProgress, s.x * LakeRadius, s.y * LakeRadius, Math.Min(1, s.got / s.need), s.kind);
            }
        }

        void CollectSeasonTargets(float dt)
        {
            bool done = false;
            for (int i = Run.targets.Count - 1; i >= 0; i--)
            {
                ref var t = ref Sim.Targets[i + 1];
                var s = Run.targets[i];
                s.room = Math.Min(s.room + s.need * dt / TargetSeconds, s.need * 0.02f);
                if (t.Active && t.Hits > 0)
                {
                    float add = Math.Min(t.GoodHits * s.need * TargetHit, s.room);
                    s.room -= add;
                    s.got += add;
                    t.Hits = t.GoodHits = 0;
                    t.Damage = 0;
                }
                if (s.got < s.need) continue;
                Run.targets.RemoveAt(i);
                Run.specials.Add(new GhostState { x = s.x, y = s.y, act = Perm.act });
                _paramsDirty = true;
                done = true;
                Events.Push(GameEventKind.TargetDone, s.x * LakeRadius, s.y * LakeRadius, index: s.kind);
            }
            if (!done) return;
            // 순번이 당겨졌으니 다음 틱에 바로 다시 짠다. 미루면 다 자란 자리의 물결이 다른 새싹에 쌓인다
            _layoutDirty = true;
            _layoutTimer = 0;
            for (int k = 1; k < LakeSim.MaxTargets; k++) Sim.Targets[k] = default;
        }

        // ─── 손님 ─────────────────────────────────────────────────────

        public struct VisitorInfo
        {
            public bool Active;
            public VisitorKind Kind;
            public float Age, Life;
            public float X, Y;
            public float Ax, Ay, Bx, By, Cx, Cy;
        }

        public VisitorInfo Visitor;
        /// <summary>순풍이 부는 시간.</summary>
        public const float TailwindSeconds = 20;
        public float TailwindLeft { get; private set; }
        float _visitorTimer;

        void UpdateVisitor(float dt)
        {
            if (TailwindLeft > 0) TailwindLeft -= dt;
            if (!Visitor.Active)
            {
                if (Perm.act == 0 && Perm.stones == 0 && Perm.nights == 0) return;
                _visitorTimer -= dt;
                if (_visitorTimer > 0) return;
                _visitorTimer = _rng.Range(50f, 80f) * (float)Math.Pow(0.82, StarLevel(StarId.Sim));
                double a = _rng.NextFloat() * Math.PI * 2, b = a + Math.PI * _rng.Range(0.7f, 1.3f);
                float r = LakeRadius * 0.92f, m = LakeRadius * 0.45f;
                double c = _rng.NextFloat() * Math.PI * 2;
                float roll = _rng.NextFloat();
                Visitor = new VisitorInfo
                {
                    Active = true,
                    Kind = roll < 0.5f ? VisitorKind.Bounty : roll < 0.75f && PulseUnlocked ? VisitorKind.Pulse : VisitorKind.Tailwind,
                    Life = 16,
                    Ax = (float)Math.Cos(a) * r, Ay = (float)Math.Sin(a) * r,
                    Bx = (float)Math.Cos(b) * r, By = (float)Math.Sin(b) * r,
                    Cx = (float)Math.Cos(c) * m, Cy = (float)Math.Sin(c) * m
                };
                Visitor.X = Visitor.Ax;
                Visitor.Y = Visitor.Ay;
                Events.Push(GameEventKind.VisitorSpawned, Visitor.X, Visitor.Y, index: (int)Visitor.Kind);
                return;
            }
            Visitor.Age += dt;
            float t = Visitor.Age / Visitor.Life;
            if (t >= 1)
            {
                Visitor.Active = false;
                Events.Push(GameEventKind.VisitorLeft, Visitor.X, Visitor.Y);
                return;
            }
            float u = 1 - t;
            Visitor.X = u * u * Visitor.Ax + 2 * u * t * Visitor.Cx + t * t * Visitor.Bx;
            Visitor.Y = u * u * Visitor.Ay + 2 * u * t * Visitor.Cy + t * t * Visitor.By;
        }

        void HitVisitor(float x, float y, float radius)
        {
            if (!Visitor.Active) return;
            float dx = Visitor.X - x, dy = Visitor.Y - y;
            float r = radius + 0.5f;
            if (dx * dx + dy * dy > r * r) return;
            Visitor.Active = false;
            Stats.visitors++;
            double value = 0;
            switch (Visitor.Kind)
            {
                case VisitorKind.Bounty:
                    value = Math.Max(Run.rate * 40, AverageValue * 60);
                    Gain(value);
                    break;
                case VisitorKind.Pulse:
                    value = 0.6;
                    FillPulse(0.6);
                    break;
                case VisitorKind.Tailwind:
                    value = TailwindSeconds;
                    TailwindLeft = TailwindSeconds;
                    break;
            }
            Events.Push(GameEventKind.VisitorCaught, Visitor.X, Visitor.Y, value, (int)Visitor.Kind);
        }

        // ─── 제야 ─────────────────────────────────────────────────────

        public const double BellMult = 1.4;
        const double BellBase = 1.6e61, BellStep = 2.2;

        public double BellCost => BellBase * Math.Pow(BellStep, Perm.bell);
        public bool CanRingBell => InFinale && Perm.bell < Content.BellCount && Run.echo >= BellCost;

        /// <summary>종소리 하나가 남기는 여운. 고요에 들 수 없는 제야에도 별자리를 마저 켤 수 있게 한다.</summary>
        public double BellAfterglow(int bell) => Math.Floor((700 + 70 * bell) * GainMult);

        /// <summary>범종을 친다. 서른세 번째에 밤이 끝난다.</summary>
        public bool RingBell()
        {
            if (!CanRingBell) return false;
            Run.echo -= BellCost;
            Perm.bell++;
            double glow = BellAfterglow(Perm.bell);
            Perm.afterglow += glow;
            _paramsDirty = true;
            Recalculate();
            Sim.EmitAt(0, 0, LakeRadius * 1.1f, 8f, RippleKind.Bell, 0, 20f, piercing: true, keepsRest: true,
                streak: (byte)Math.Min(P.StreakCap, 5));
            Events.Push(GameEventKind.BellRung, value: glow, index: Perm.bell);
            if (Perm.bell >= Content.BellCount)
            {
                Perm.finished = true;
                // 셈이 멎으므로, 지나가던 손님과 달무리를 호수에 남겨 두지 않는다
                Visitor.Active = false;
                TailwindLeft = 0;
                SendCallersAway(20);
                _paramsDirty = true;
                CheckAchievements();
                Events.Push(GameEventKind.Ending);
            }
            return true;
        }
    }
}
