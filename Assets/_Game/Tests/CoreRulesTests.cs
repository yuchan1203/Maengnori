using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;
using Maengnori.UI;

namespace Maengnori.Tests
{
    /// <summary>화면 없이 규칙만 돌려 약속한 대로 움직이는지 본다.</summary>
    public sealed class CoreRulesTests
    {
        static void Run(Game g, double seconds)
        {
            for (int i = 0; i < (int)(seconds * LakeSim.TickRate); i++) g.Step();
        }

        static List<GameEvent> Drain(Game g)
        {
            var all = new List<GameEvent>();
            while (g.Events.TryPop(out var e)) all.Add(e);
            return all;
        }

        /// <summary>act막 stones번째 돌 앞까지 온 저장.</summary>
        static SaveData At(int act, int stones, int each = 30, PatternId pattern = PatternId.BigRing, int nights = 3)
        {
            var d = new SaveData();
            d.perm.act = act;
            d.perm.stones = stones;
            d.perm.nights = nights;
            d.perm.pattern = (int)pattern;
            d.run.seconds = 1;
            d.run.echoTotal = 1;
            for (int t = 0; t < 5; t++)
                if (Content.StageOf(act, stones) >= Content.Tones[t].Stage) d.run.lotus[t] = each;
            return d;
        }

        [Test]
        public void 처음에는_여섯_송이로_시작한다()
        {
            var g = new Game();
            Assert.AreEqual(6, g.TotalLotus);
            Assert.AreEqual(6, g.Sim.Count);
            Assert.IsFalse(g.BrushUnlocked);
            Assert.IsTrue(g.StoneActive);
        }

        [Test]
        public void 연꽃_곁을_두드리면_울림이_쌓인다()
        {
            var g = new Game();
            Assert.IsTrue(g.Tap(g.Sim.X[0], g.Sim.Y[0]));
            Run(g, 2);
            Assert.Greater(g.Run.echo, 0);
            Assert.Greater(g.Stats.resonances, 0);
        }

        [Test]
        public void 호수_밖은_두드려지지_않는다()
        {
            var g = new Game();
            Assert.IsFalse(g.Tap(g.LakeRadius + 3, 0));
        }

        [Test]
        public void 값을_치러야_연꽃이_는다()
        {
            var g = new Game();
            Assert.IsFalse(g.BuyLotus(0));
            double cost = g.LotusCost(0);
            g.Run.echo = cost * 1.5;
            Assert.IsTrue(g.BuyLotus(0));
            Assert.AreEqual(7, g.Run.lotus[0]);
            Assert.AreEqual(cost * 0.5, g.Run.echo, cost * 1e-9);
            Assert.Greater(g.LotusCost(0), cost);
            Assert.IsFalse(g.BuyLotus(1), "아직 잠긴 음은 살 수 없다");
        }

        [Test]
        public void 한꺼번에_살_수_있는_수는_가진_울림을_넘지_않는다()
        {
            var g = new Game();
            g.Run.echo = g.LotusCostTotal(0, 13) * 1.0001;
            Assert.AreEqual(13, g.MaxAffordableLotus(0, g.Run.echo));
            Assert.IsTrue(g.BuyLotus(0, 13));
            Assert.GreaterOrEqual(g.Run.echo, 0);
        }

        [Test]
        public void 닫힌_길의_물결은_손을_떼도_계속_돈다()
        {
            var g = new Game(At(0, 1, 60, PatternId.BigRing));
            Run(g, 45);
            double before = g.Stats.resonances;
            Run(g, 30);
            Assert.Greater(g.Stats.resonances - before, 60, "불러온 호수가 스스로 깨어나 돌아야 한다");
        }

        [Test]
        public void 길은_침묵석을_비켜_이어진다()
        {
            foreach (int stone in new[] { 0, 1, 2, 3 })
            for (int act = 0; act < Content.SeasonActs; act++)
            {
                var d = At(act, stone, 80, PatternId.BigRing);
                if (Content.StageOf(act, stone) < 1) continue;
                var g = new Game(d);
                Run(g, 0.5);
                var s = g.StonePosition(stone);
                Assert.AreEqual(1, g.Layout.Paths.Count);
                var path = g.Layout.Paths[0];
                Assert.IsTrue(path.closed);
                for (int i = 0; i < path.Count; i++)
                {
                    float dx = path.x[i] - s.x, dy = path.y[i] - s.y;
                    Assert.GreaterOrEqual(Mathf.Sqrt(dx * dx + dy * dy), g.StoneRadius + 0.44f, act + "막 " + stone);
                    int j = (i + 1) % path.Count;
                    float ex = path.x[i] - path.x[j], ey = path.y[i] - path.y[j];
                    Assert.Less(Mathf.Sqrt(ex * ex + ey * ey), 0.6f, "마디가 끊기지 않는다");
                }
                // 길 위에 이웃한 연꽃 사이가 물결 반경보다 넓은 곳이 없어야 한다
                var along = new List<float>();
                for (int i = 0; i < g.Sim.Count; i++) if (g.Sim.StrokeOf[i] == 0) along.Add(g.Sim.AlongOf[i]);
                along.Sort();
                for (int i = 1; i < along.Count; i++) Assert.Less(along[i] - along[i - 1], g.P.Radius[0], act + "막 " + stone);
                Assert.AreEqual(0, g.LotusShort);
            }
        }

        [Test]
        public void 연꽃이_모자라면_몇_송이가_더_필요한지_안다()
        {
            var g = new Game(At(0, 1, 12, PatternId.BigRing));
            Run(g, 0.5);
            int need = g.LotusShort;
            Assert.Greater(need, 0);
            g.Run.echo = 1e30;
            Assert.IsTrue(g.BuyLotus(0, need));
            Run(g, 1);
            Assert.AreEqual(0, g.LotusShort);
        }

        [Test]
        public void 길_위를_두드리면_그은_방향으로만_흐른다()
        {
            var g = new Game(At(0, 1, 60, PatternId.BigRing));
            Run(g, 120);
            // 물결이 모두 가라앉은 새 호수에서 한 번만 두드린다
            var sim = new LakeSim(g.P);
            var rng = new Rng(5);
            var layout = new LotusLayout();
            layout.Build(g.Perm.strokes, 60, g.LakeRadius, g.P.InnerRadius, new List<Obstacle>(), ref rng);
            layout.AssignTones(new[] { 60, 0, 0, 0, 0 }, true, ref rng);
            sim.ApplyLayout(layout, new float[1], new float[1], 0, true);
            int near = sim.Nearest(sim.X[0], sim.Y[0], 1);
            float start = sim.AlongOf[near], length = sim.StrokeLength[0];
            sim.EmitAlongPath(near, sim.X[near], sim.Y[near], 1.8f, 3.2f, RippleKind.Tap, 1, 1);
            for (int i = 0; i < 90; i++) sim.Step();
            int ahead = 0, behind = 0;
            for (int i = 0; i < sim.Count; i++)
            {
                if (sim.LastResTick[i] < 0) continue;
                float d = sim.AlongOf[i] - start;
                if (d > length * 0.5f) d -= length;
                if (d < -length * 0.5f) d += length;
                if (d > 1.0f) ahead++;
                if (d < -1.0f) behind++;
            }
            Assert.Greater(ahead, 5);
            Assert.AreEqual(0, behind);
        }

        [Test]
        public void 상생은_낳는_차례에서만_쌓인다()
        {
            for (int t = 0; t < 5; t++)
            {
                var d = At(3, 2, 40);
                d.perm.act = 3;
                var g = new Game(d);
                Assert.IsTrue(g.LoopClosed);
            }
            var one = new Game(At(0, 1, 60));
            for (int t = 1; t < 5; t++) one.Run.lotus[t] = 0;
            one.MarkDirty();
            Run(one, 20);
            Assert.AreEqual(0, one.Sim.BestStreakThisTick, "한 가지 음만으로는 상생이 생기지 않는다");
        }

        [Test]
        public void 고요에_들면_밤은_비고_남을_것은_남는다()
        {
            var d = At(1, 2, 40);
            d.perm.stars[0] = 2;
            d.run.echoTotal = 1e24;
            d.run.echo = 1e20;
            d.run.arts[0] = 5;
            var g = new Game(d);
            double gain = g.AfterglowGain;
            Assert.Greater(gain, 0);
            Assert.IsTrue(g.Still(3, 2));
            Assert.AreEqual(gain, g.Perm.afterglow, 1e-6);
            Assert.AreEqual(0, g.Run.echo);
            Assert.AreEqual(0, g.Run.arts[0]);
            Assert.AreEqual(2, g.Perm.stones, "깨진 침묵석은 남는다");
            Assert.AreEqual(2, g.Perm.stars[0]);
            Assert.AreEqual(1, g.Perm.ghosts.Count);
            Assert.AreEqual(4, g.Perm.nights);
            Assert.AreEqual(0, g.AfterglowGain, "같은 울림으로 여운을 두 번 얻지 못한다");
        }

        [Test]
        public void 새_밤의_초당_울림은_지난_밤에_물들지_않는다()
        {
            var d = At(1, 2, 80, PatternId.Rings);
            d.run.arts[0] = 30;
            d.run.echoTotal = 1e24;
            var g = new Game(d);
            Run(g, 20.2);
            double before = g.Run.rate;
            Assert.Greater(before, 0);
            Assert.IsTrue(g.Still(3, 2));
            Run(g, 1);
            Assert.Less(g.Run.rate, before * 1e-3);
        }

        [Test]
        public void 막을_마친_뒤_꺼진_저장은_그_자리에서_이어진다()
        {
            var d = At(0, Content.StonesPerAct, 40);
            var g = new Game(d);
            Assert.IsTrue(g.ActClearPending);
            Assert.IsFalse(g.StoneActive);
            g.AdvanceAct();
            Assert.AreEqual(1, g.Perm.act);
            Assert.AreEqual(0, g.Perm.stones);
            Assert.IsTrue(g.StoneActive);
            Assert.AreEqual(g.StoneMaxHp, g.Perm.stoneHp);
        }

        [Test]
        public void 마지막_종이_밤을_끝낸다()
        {
            var g = new Game(At(5, 0, 60));
            Drain(g);
            for (int i = 0; i < Content.BellCount; i++)
            {
                Assert.IsFalse(g.CanRingBell);
                g.Run.echo = g.BellCost;
                Assert.IsTrue(g.RingBell());
            }
            Assert.IsTrue(g.Perm.finished);
            Assert.IsTrue(Drain(g).Exists(e => e.Kind == GameEventKind.Ending));
            double time = g.Stats.playSeconds, echo = g.Run.echo;
            Run(g, 10);
            Assert.AreEqual(time, g.Stats.playSeconds, "밤이 끝나면 시간은 더 흐르지 않는다");
            Assert.AreEqual(echo, g.Run.echo);
        }

        [Test]
        public void 자리를_비운_몫은_한도와_비율을_지킨다()
        {
            var d = At(0, 2, 40);
            d.run.calm = 1000;
            var g = new Game(d);
            Assert.AreEqual(0, g.ApplyOffline(30));
            Assert.AreEqual(0, g.ApplyOffline(double.NaN));
            Assert.AreEqual(1000 * 600 * 0.35, g.ApplyOffline(600), 1);
            d = At(0, 2, 40);
            d.run.calm = 1000;
            Assert.AreEqual(1000 * 1800 * 0.35, new Game(d).ApplyOffline(1e7), 1);
        }

        [Test]
        public void 자리를_비운_몫은_떠나던_때의_울림으로_셈한다()
        {
            var d = At(0, 2, 40);
            d.run.calm = 1e9;
            var g = new Game(d);
            // 타이틀 화면에서 호수가 다시 깨어나는 동안 초당 울림은 크게 달라진다
            Run(g, 20);
            Assert.Less(g.Run.calm, 1e8);
            Assert.AreEqual(1e9 * 600 * 0.35, g.ApplyOffline(600), 1);
        }

        [Test]
        public void 맥놀이_중에_꺼도_자리를_비운_몫은_부풀지_않는다()
        {
            var d = At(1, 2, 80, PatternId.Rings);
            d.run.arts[(int)ArtId.Overlap] = 1;
            var g = new Game(d);
            Run(g, 30);
            double calm = g.Run.calm;
            g.Run.pulse = 3;
            Assert.IsTrue(g.ReleasePulse());
            Run(g, 6);
            Assert.Greater(g.Run.rate, calm * 5, "맥놀이가 벌이를 크게 키운다");
            Assert.Less(g.Run.calm, calm * 3, "평소의 벌이에는 배율이 섞이지 않는다");
        }

        [Test]
        public void 불러온_호수는_떠나던_때만큼_다시_운다()
        {
            foreach (var id in new[] { PatternId.BigRing, PatternId.Embrace, PatternId.Rings, PatternId.Petals })
            {
                var g = new Game(At(2, 1, 90, id));
                g.ChoosePattern(id);
                var rng = new Rng(3);
                for (int i = 0; i < 60; i++)
                {
                    int j = rng.Range(g.Sim.Count);
                    g.Tap(g.Sim.X[j], g.Sim.Y[j]);
                    Run(g, 0.7);
                }
                Run(g, 30);
                long from = g.Sim.TotalResonances;
                Run(g, 20);
                double before = g.Sim.TotalResonances - from;

                var h = new Game(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(g.Data)));
                Run(h, 20);
                from = h.Sim.TotalResonances;
                Run(h, 20);
                double after = h.Sim.TotalResonances - from;
                Assert.Greater(after, before * 0.6, id + " 떠날 때 " + before + ", 돌아와서 " + after);
            }
        }

        [Test]
        public void 여운이_남지_않는_고요는_여운꽃도_남기지_않는다()
        {
            var g = new Game(At(1, 1, 40));
            g.Perm.afterglowTotal = 1000;
            Assert.AreEqual(0, g.AfterglowGain);
            for (int i = 0; i < 30; i++) Assert.IsTrue(g.Still(2 + i * 0.2f, 1));
            Assert.AreEqual(0, g.Perm.ghosts.Count);
            Assert.AreEqual(0, g.Perm.afterglow);
        }

        [Test]
        public void 새_밤을_거듭_불러와도_연꽃이_불어나지_않는다()
        {
            var d = At(3, 1, 40);
            d.perm.stars[(int)StarId.GakHorn] = 3;
            d.perm.stars[(int)StarId.Cheonchu] = 2;
            var g = new Game(d);
            Assert.IsTrue(g.Still(3, 2));
            int first = g.TotalLotus;
            Assert.AreEqual(23 + 30 * g.UnlockedTones, first);
            for (int i = 0; i < 5; i++) g = new Game(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(g.Data)));
            Assert.AreEqual(first, g.TotalLotus);
        }

        [Test]
        public void 화두는_지난_여운의_7할을_울리면_깨닫고_제야에는_따라오지_않는다()
        {
            var d = At(3, 1, 40);
            d.run.koan = (int)KoanId.Dissonance;
            d.perm.afterglowTotal = 50000;
            var g = new Game(d);
            g.Run.echoTotal = g.EnlightenAt * 0.9;
            Assert.IsFalse(g.WillEnlighten);
            g.Run.echoTotal = g.EnlightenAt * 1.1;
            Assert.IsTrue(g.WillEnlighten);
            Assert.AreEqual(0, g.AfterglowGain, "지난 최고에 못 미쳐도 된다");
            Assert.IsTrue(g.Still(3, 2));
            Assert.IsTrue(g.Perm.enlightened[(int)KoanId.Dissonance]);

            var last = new Game(At(4, Content.StonesPerAct, 40));
            last.AdvanceAct((int)KoanId.Dissonance);
            Assert.IsTrue(last.InFinale);
            Assert.AreEqual(KoanId.None, last.Koan);
        }

        [Test]
        public void 큰_수에서도_최대로_심기가_어긋나지_않는다()
        {
            var g = new Game(At(4, 1, 200));
            var rng = new Rng(9);
            for (int k = 0; k < 200; k++)
            {
                int t = rng.Range(5), want = 1 + rng.Range(12);
                g.Run.echo = g.LotusCostTotal(t, want);
                int n = g.MaxAffordableLotus(t, g.Run.echo);
                Assert.AreEqual(want, n);
                Assert.IsTrue(g.BuyLotus(t, n));
                g.Run.lotus[t] -= n;
            }
        }

        [Test]
        public void 저장은_JSON을_오가도_같다()
        {
            var g = new Game(At(2, 1, 50, PatternId.Petals));
            g.Run.echo = 1.234e33;
            g.Perm.ghosts.Add(new GhostState { x = 0.3f, y = -0.2f, act = 1, total = 5e20, chain = 12 });
            g.Perm.stars[7] = 3;
            g.Perm.achievements[5] = true;
            g.Data.settings.uiScale = 2;
            Run(g, 5);
            var back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(g.Data));
            Assert.AreEqual(1, back.run.echo / g.Run.echo, 1e-12);
            Assert.AreEqual(1, back.perm.stoneHp / g.Perm.stoneHp, 1e-12);
            Assert.AreEqual(1, back.perm.ghosts.Count);
            Assert.AreEqual(12, back.perm.ghosts[0].chain);
            Assert.IsTrue(back.perm.achievements[5]);
            Assert.AreEqual(2, back.settings.uiScale);
            var h = new Game(back);
            Assert.AreEqual(g.TotalLotus, h.TotalLotus);
            Assert.AreEqual(g.Layout.StrokeCount, h.Layout.StrokeCount);
            Assert.AreEqual(g.StarLevel((StarId)7), h.StarLevel((StarId)7));
            Assert.AreEqual(g.GlobalMult, h.GlobalMult, g.GlobalMult * 1e-9);
        }

        [Test]
        public void 모든_도안이_모든_막에서_자리를_찾는다()
        {
            for (int act = 0; act <= Content.FinaleAct; act++)
            foreach (PatternId id in new[] { PatternId.Scatter, PatternId.BigRing, PatternId.Embrace, PatternId.Rings, PatternId.Petals, PatternId.Spiral, PatternId.Knot, PatternId.Beads })
            {
                var g = new Game(At(act, act < Content.SeasonActs ? 1 : 0, 60, id));
                g.ChoosePattern(id);
                Run(g, 1);
                Assert.GreaterOrEqual(g.Sim.Count, g.TotalLotus * 0.98, act + "막 " + id);
                for (int i = 0; i < g.Sim.Count; i++)
                {
                    float r = Mathf.Sqrt(g.Sim.X[i] * g.Sim.X[i] + g.Sim.Y[i] * g.Sim.Y[i]);
                    Assert.LessOrEqual(r, g.LakeRadius + 0.4f, act + "막 " + id);
                    Assert.IsFalse(float.IsNaN(r));
                }
            }
        }

        /// <summary>겨울 호수에 얼음꽃이 하나 필 때까지 돌린다.</summary>
        static Game WithTarget()
        {
            var g = new Game(At(2, 1, 150));
            for (int i = 0; i < 90 && g.Run.targets.Count == 0; i++) Run(g, 1);
            Assert.AreEqual(1, g.Run.targets.Count);
            Drain(g);
            return g;
        }

        [Test]
        public void 얼음꽃은_저절로는_천천히_녹는다()
        {
            var g = WithTarget();
            var first = g.Run.targets[0];
            Run(g, 40);
            Assert.IsTrue(g.Run.targets.Contains(first), "연꽃이 많아도 40초 안에는 저절로 끝나지 않는다");
            Run(g, 80);
            Assert.IsFalse(g.Run.targets.Contains(first), "가만히 두어도 언젠가는 녹는다");
        }

        [Test]
        public void 얼음꽃_곁을_두드리면_빨리_녹아_여운꽃이_된다()
        {
            var g = WithTarget();
            var t = g.Run.targets[0];
            int had = g.Run.specials.Count;
            for (int i = 0; i < 24; i++)
            {
                Assert.IsTrue(g.Tap(t.x * g.LakeRadius, t.y * g.LakeRadius));
                Run(g, 0.5);
            }
            Assert.IsFalse(g.Run.targets.Contains(t), "1초에 두 번씩 열두 초면 넉넉하다");
            Assert.AreEqual(had + 1, g.Run.specials.Count);
        }

        [Test]
        public void 멀리서_두드리면_얼음꽃에_닿지_않는다()
        {
            var g = WithTarget();
            Assert.IsTrue(g.Tap(-g.Run.targets[0].x * g.LakeRadius, -g.Run.targets[0].y * g.LakeRadius));
            foreach (var e in Drain(g)) Assert.AreNotEqual(GameEventKind.TargetProgress, e.Kind);
        }

        [Test]
        public void 범위를_벗어난_저장도_이어_갈_수_있다()
        {
            var d = At(2, 1);
            d.perm.act = 9;
            d.perm.stones = -3;
            d.perm.bell = 99;
            d.run.koan = 12;
            d.run.echo = double.NaN;
            d.run.pulse = double.PositiveInfinity;
            d.run.targets.Add(null);
            d.run.targets.Add(new SeasonTargetState { x = 0.4f, y = 0.2f });
            for (int i = 0; i < 12; i++) d.run.targets.Add(new SeasonTargetState { x = 0.4f, y = 0.05f * i, need = 100 });
            var g = new Game(d);
            Assert.AreEqual(0, g.Run.koan);
            Assert.AreEqual(0, g.Run.echo);
            Assert.LessOrEqual(g.Run.pulse, 3);
            Assert.Less(g.Run.targets.Count, LakeSim.MaxTargets);
            Assert.IsTrue(g.InFinale);
            g.Tap(0.4f * g.LakeRadius, 0.2f * g.LakeRadius);
            Run(g, 5);
            Assert.IsFalse(double.IsNaN(g.Run.echo));
            foreach (var e in Drain(g)) Assert.IsFalse(double.IsNaN(e.Value), e.Kind.ToString());

            var low = At(0, 0);
            low.perm.act = -1;
            low.run.koan = -1;
            Run(new Game(low), 1);
        }

        [Test]
        public void 새_밤의_첫_타종은_지난_밤의_배율로_받지_않는다()
        {
            var d = At(1, 1, 200);
            d.run.pulse = 3;
            d.run.arts[(int)ArtId.Overlap] = 5;
            d.run.arts[(int)ArtId.Clear] = 20;
            var g = new Game(d);
            Assert.IsTrue(g.ReleasePulse());
            Run(g, 3);
            double before = g.P.TapPay;
            Assert.IsTrue(g.Still(3, 3));
            Assert.Less(g.P.TapPay, before / 1000, "지난 밤에 익힌 기예와 맥놀이가 풀렸다");
            Assert.AreEqual(1, g.P.LiveMult);
            Assert.IsFalse(g.P.FeverActive);
        }

        [Test]
        public void 자리를_비운_몫은_한_번만_받는다()
        {
            var d = At(1, 0);
            d.run.calm = 1000;
            var g = new Game(d);
            Assert.Greater(g.ApplyOffline(600), 0);
            Assert.AreEqual(0, g.ApplyOffline(600));
        }

        [Test]
        public void 켜_둔_채_비운_자리도_그때마다_한_번씩_받는다()
        {
            var d = At(1, 0);
            d.run.calm = 1000;
            var g = new Game(d);
            Assert.Greater(g.ApplyOffline(600), 0);
            Run(g, 30);
            double calm = g.Run.calm;
            Assert.Greater(calm, 0);
            for (int i = 0; i < 2; i++)
            {
                g.Leave();
                Assert.AreEqual(calm * 600 * 0.35, g.ApplyOffline(600), calm);
                Assert.AreEqual(0, g.ApplyOffline(600));
            }
        }

        [Test]
        public void 깨진_저장은_앞_저장본으로_이어지고_그것을_덮지_않는다()
        {
            string name = SaveSystem.FileName, dir = Application.persistentDataPath;
            SaveSystem.FileName = "unittest.json";
            string main = System.IO.Path.Combine(dir, "unittest.json"), back = main + ".bak";
            try
            {
                SaveSystem.Delete();
                Assert.IsNull(SaveSystem.Load());
                var d = At(1, 2);
                d.run.echo = 11;
                Assert.IsTrue(SaveSystem.Save(d));
                d.run.echo = 22;
                Assert.IsTrue(SaveSystem.Save(d));
                Assert.AreEqual(22, SaveSystem.Load().run.echo);

                foreach (string broken in new[] { "{}", "", "{\"version\":1,\"run\":{\"ec" })
                {
                    System.IO.File.WriteAllText(main, broken);
                    var kept = SaveSystem.Load();
                    Assert.IsNotNull(kept, broken);
                    Assert.AreEqual(11, kept.run.echo, "앞 저장본을 읽는다");
                    kept.run.echo = 33;
                    Assert.IsTrue(SaveSystem.Save(kept));
                    Assert.AreEqual(33, SaveSystem.Load().run.echo);
                    System.IO.File.Delete(main);
                    Assert.AreEqual(11, SaveSystem.Load().run.echo, "깨진 파일이 앞 저장본을 밀어내지 않았다");
                }
            }
            finally
            {
                SaveSystem.Delete();
                SaveSystem.FileName = name;
            }
            Assert.IsFalse(System.IO.File.Exists(main) || System.IO.File.Exists(back) || System.IO.File.Exists(main + ".tmp"));
        }

        [Test]
        public void 짧은_고리는_짧다고_알린다()
        {
            var g = new Game(At(0, 2, 40));
            float r = g.P.WaveSpeed * g.P.Recharge[0] / (2 * Mathf.PI * g.LakeRadius);
            g.SetStrokes(new List<Stroke> { Stroke.Circle(0.5f, 0, r * 0.9f) });
            Assert.IsTrue(g.LoopTooShort);
            g.SetStrokes(new List<Stroke> { Stroke.Circle(0.4f, 0, r * 1.2f) });
            Assert.IsFalse(g.LoopTooShort);
            g.ChoosePattern(PatternId.BigRing);
            Assert.IsFalse(g.LoopTooShort, "도안은 언제나 돌 만큼 크다");
        }

        [Test]
        public void 하지_않은_안내도_뒤의_안내에_자리를_내준다()
        {
            var d = At(0, 2);
            d.stats.taps = d.stats.resonances = 500;
            d.stats.lotusBought = 60;
            d.run.lotus[1] = 0;
            d.run.echo = 1e9;
            d.run.arts[(int)ArtId.Clear] = 2;
            d.run.arts[(int)ArtId.Overlap] = 4;
            var g = new Game(d);
            var guide = new GuideLine();
            HashSet<int> Watch(float seconds)
            {
                var seen = new HashSet<int>();
                for (float t = 0; t < seconds; t += 0.1f)
                {
                    guide.Tick(0.1f, g, false);
                    if (guide.Shown >= 0) seen.Add(guide.Shown);
                }
                return seen;
            }
            const int path = 5, sang = 6, fever = 7;
            Assert.AreEqual(path, Watch(20).Single());
            Assert.IsTrue(Watch(60).Contains(sang), "앞의 안내를 하지 않아도 다음 것이 나온다");
            g.Run.pulse = 3;
            Assert.IsTrue(Watch(3).Contains(fever), "때가 온 일은 먼저 알린다");
            Assert.IsTrue(Watch(300).Contains(path), "물러난 안내는 나중에 다시 나온다");
        }

        [Test]
        public void 큰_수는_만_단위로_끊어_적는다()
        {
            Assert.AreEqual("9,999", Num.Format(9999));
            Assert.AreEqual("99,999", Num.Format(99999.9), "십만까지는 다 적는다");
            Assert.AreEqual("10만", Num.Format(100000));
            Assert.AreEqual("12.35만", Num.Format(123456));
            Assert.AreEqual("1.23억", Num.Format(1.234e8));
            Assert.AreEqual("9,999만", Num.Format(9.9990e7));
            Assert.AreEqual("1억", Num.Format(9.99999e7));
            Assert.AreEqual("5무량대수", Num.Format(5e68));
            Assert.AreEqual("0", Num.Format(double.NaN));
            Assert.AreEqual("10억", Num.Format(9.99996e8));
            Assert.AreEqual("100억", Num.Format(9.99996e9));
            Assert.AreEqual("1,000억", Num.Format(9.99996e10));
            Assert.AreEqual("99,999", Num.Live(99999));
            Assert.AreEqual("10.00만", Num.Live(100000), "오르는 수는 폭이 출렁이지 않게 늘 네 자리다");
            Assert.AreEqual("1.000억", Num.Live(9.99999e7));
            Assert.AreEqual("1.234억", Num.Live(1.234e8));
            Assert.AreEqual("123.4억", Num.Live(1.234e10));
            Assert.AreEqual("999,900무량대수", Num.Format(9.999e73));
            Assert.AreEqual("1.00×10^75", Num.Format(9.999e74));
            Num.Scientific = true;
            Assert.AreEqual("1.00e61", Num.Format(9.999e60));
            Num.Scientific = false;
            Assert.AreEqual("30:00", Num.Time(1800));
            Assert.AreEqual("1:30:00", Num.Time(5400));
            Assert.AreEqual("1:05", Num.Time(65));
            Assert.AreEqual("0:00", Num.Time(double.NaN));
            Assert.AreEqual("0:01", Num.Wait(0.2), "다 되기 전에는 0이 뜨지 않는다");
            Assert.AreEqual("59:00", Num.Wait(3540));
            Assert.AreEqual("", Num.Wait(3601), "한 시간을 넘기는 기다림은 세지 않는다");
            Assert.AreEqual("120:00:00", Num.Time(432000), "지새운 시간은 길어도 그대로 센다");
            Assert.AreEqual("×3", Num.Mult(3));
            Assert.AreEqual("×1.15", Num.Mult(1.15));
            Assert.AreEqual("×12.5", Num.Mult(12.5));
            Assert.AreEqual("×3.00", Num.LiveMult(3));
            Assert.AreEqual("+25%", Num.Faster(0.8));
        }

        // ─── 악보와 조각배 ────────────────────────────────────────────

        /// <summary>조각배가 와서 한 마디를 부르고 귀를 기울일 때까지 돌린다. 다른 이가 먼저 다녀갈 수도 있다.</summary>
        static bool Hear(Game g, double most = 900)
        {
            for (double t = 0; t < most && g.Boat.Phase != BoatPhase.Listening; t += 0.25) Run(g, 0.25);
            return g.Boat.Phase == BoatPhase.Listening;
        }

        static void Blossom(Game g, int tone, out float x, out float y)
        {
            g.BlossomPosition(g.BlossomOf(tone), out x, out y);
        }

        static bool Answer(Game g, int tone)
        {
            Blossom(g, tone, out float x, out float y);
            return g.TouchBoat(x, y);
        }

        [Test]
        public void 옛_노래는_마디를_모두_되찾으면_빈틈없이_이어진다()
        {
            var found = new int[Score.Halves];
            int[] codes = new int[Score.MostNotes], at = new int[Score.MostNotes];
            int stage = Game.ScoreStage;
            foreach (var p in Score.Phrases)
            {
                Assert.GreaterOrEqual(p.Stage, stage, "부르는 차례대로 열린다");
                stage = p.Stage;
                int n = Score.Notes(p, codes, at);
                Assert.Greater(n, 2);
                for (int i = 0; i < n; i++) Assert.LessOrEqual(Content.Tones[Score.ToneOf(codes[i])].Stage, p.Stage, "아직 잠든 음을 부르지 않는다");
                foreach (var (from, to) in p.Fills) for (int h = from; h < to; h++) found[h]++;
            }
            for (int h = 0; h < Score.Halves; h++)
            {
                Assert.LessOrEqual(found[h], 1, "같은 자리를 두 번 되찾지 않는다: " + h);
                if (Score.Song[h] != 0) Assert.AreEqual(1, found[h], "되찾을 길이 없는 음이 있다: " + h);
            }
            var g = new Game(At(5, 0));
            g.Perm.phrases = (1 << Score.Phrases.Length) - 1;
            g.Perm.scoreOld = true;
            Assert.IsTrue(g.SongWhole);
            for (int h = 0; h < Score.Halves; h++) Assert.AreEqual(Score.Song[h], g.ScoreCode(h));
        }

        [Test]
        public void 조각배는_깨어나지_않은_음이_든_마디를_부르지_않는다()
        {
            // 앞 계절인데 뒤 계절의 마디까지 켜진 저장. 받아 줄 꽃이 없는 마디를 부르려다 멎은 적이 있다
            var g = new Game(At(1, 1));
            g.Perm.phrases = (1 << Score.Phrases.Length) - 1;
            for (int visit = 0; visit < 3; visit++)
            {
                Assert.IsTrue(Hear(g, 900));
                Assert.LessOrEqual(Score.Phrases[g.Boat.Phrase].Stage, g.Stage);
                for (double t = 0; t < 200 && g.BoatHere; t += 0.25) Run(g, 0.25);
            }
            g.Perm.phrases = 1 << (Score.Phrases.Length - 1);
            Assert.AreEqual(0, g.NextPhrase, "되찾지 못한 앞의 마디부터 부른다");
            Assert.AreEqual(0, g.BlossomOf((int)Tone.Chi), "없는 꽃을 찾아도 멎지 않는다");
        }

        [Test]
        public void 악보에는_깨어난_음만_적고_적힌_줄만_돌아간다()
        {
            Assert.IsFalse(new Game(At(1, 0)).ScoreUnlocked);
            var g = new Game(At(1, 1));
            Assert.IsTrue(g.ScoreUnlocked);
            Assert.AreEqual(1, g.ScoreColumns);
            Assert.AreEqual(-1, g.ScoreHalf, "빈 악보는 울리지 않는다");
            Assert.IsFalse(g.WriteScore(0, Score.Note((int)Tone.U, 1)), "아직 잠긴 음은 적을 수 없다");
            Assert.IsFalse(g.WriteScore(Score.Rows, Score.Note(0, 1)), "아직 열리지 않은 줄에는 적을 수 없다");
            Assert.IsTrue(g.WriteScore(3, Score.Note(0, 1)));
            Assert.IsFalse(g.WriteScore(3, Score.Note(0, 1)), "같은 음을 다시 적어도 달라지지 않는다");
            Run(g, 0.1);
            Assert.AreEqual(0, g.ScoreHalf);
            Drain(g);
            Run(g, Score.CellSeconds * Score.Rows * 2);
            Assert.AreEqual(2, Drain(g).Count(e => e.Kind == GameEventKind.ScoreNote), "한 줄을 돌 때마다 한 번 울린다");
            g.Perm.scoreOn = false;
            Run(g, 1);
            Assert.AreEqual(-1, g.ScoreHalf);

            // 옛 노래를 듣다가 내 가락으로 갈아 펴면 빈 줄을 다 지나지 않고 곧바로 적힌 줄로 온다
            var old = new Game(At(1, 2));
            old.WriteScore(0, Score.Note(0, 1));
            old.Perm.phrases = 1 << 1;
            old.Perm.scoreOld = true;
            for (int i = 0; i < 200 && old.ScoreHalf < Score.RowHalves; i++) Run(old, 0.1);
            Assert.GreaterOrEqual(old.ScoreHalf, Score.RowHalves);
            old.Perm.scoreOld = false;
            Run(old, Score.HalfSeconds * 1.5);
            Assert.Less(old.ScoreHalf, Score.RowHalves);

            // 가운데 줄이 비면 건너뛴다
            var h = new Game(At(3, 1));
            Assert.AreEqual(3, h.ScoreColumns);
            h.WriteScore(0, Score.Note(0, 1));
            h.WriteScore(2 * Score.Rows, Score.Note(1, 1));
            bool middle = false, last = false;
            for (int i = 0; i < 2 * Score.Rows * Score.CellSeconds / 0.1; i++)
            {
                Run(h, 0.1);
                middle |= h.ScoreHalf / Score.RowHalves == 1 && h.ScoreHalf >= 0;
                last |= h.ScoreHalf / Score.RowHalves == 2;
            }
            Assert.IsFalse(middle);
            Assert.IsTrue(last);
        }

        [Test]
        public void 적은_음은_손으로_두드린_것으로_세지_않는다()
        {
            var g = new Game(At(1, 1));
            for (int i = 0; i < Score.Rows; i++) g.WriteScore(i, Score.Note(i % 2, i % 3));
            Run(g, 20);
            Assert.AreEqual(0, g.Stats.taps);
            Assert.Greater(g.Stats.resonances, 0, "그래도 꽃은 울린다");
        }

        [Test]
        public void 부르는_가락을_차례로_받으면_마디가_돌아온다()
        {
            var g = new Game(At(1, 1));
            Assert.IsTrue(Hear(g), "조각배가 와야 한다");
            Assert.AreEqual(0, g.Boat.Phrase);
            Drain(g);
            double taps = g.Stats.taps, echo = g.Run.echo, mult = g.GlobalMult;
            for (int k = 0; k < g.PhraseNotes; k++)
            {
                Assert.AreEqual(k, g.Boat.Step);
                Assert.IsTrue(Answer(g, Score.ToneOf(g.PhraseCode(k))));
            }
            Assert.AreEqual(BoatPhase.Thanks, g.Boat.Phase);
            Assert.AreEqual(1, g.PhraseCount);
            Assert.AreEqual(taps, g.Stats.taps, "꽃을 누른 것은 물을 두드린 것이 아니다");
            Assert.Greater(g.Run.echo, echo);
            Assert.AreEqual(1, Drain(g).Count(e => e.Kind == GameEventKind.PhraseFound && e.Index == 0));
            Run(g, 0.1);
            Assert.Greater(g.GlobalMult, mult, "되찾은 마디만큼 모든 울림이 커진다");
            Run(g, Game.BoatThanks + Game.BoatLeaves + 0.5);
            Assert.IsFalse(g.BoatHere);
            // 다음 마디는 아직 때가 아니라서, 이미 아는 마디를 다시 부르러 온다
            Assert.AreEqual(-1, g.NextPhrase);
            Assert.IsTrue(Hear(g, 460));
            Assert.IsTrue(g.Boat.Known);
            for (int k = 0; k < g.PhraseNotes; k++) Answer(g, Score.ToneOf(g.PhraseCode(k)));
            Assert.AreEqual(1, g.PhraseCount);
        }

        [Test]
        public void 틀려도_잃지_않고_다시_불러_준다()
        {
            var g = new Game(At(1, 1));
            Assert.IsTrue(Hear(g));
            int right = Score.ToneOf(g.PhraseCode(0));
            Assert.IsTrue(Answer(g, right));
            double echo = g.Run.echo;
            int next = Score.ToneOf(g.PhraseCode(1));
            Assert.IsTrue(Answer(g, 1 - next));
            Assert.AreEqual(BoatPhase.Singing, g.Boat.Phase);
            Assert.AreEqual(0, g.PhraseCount);
            Assert.GreaterOrEqual(g.Run.echo, echo);
            // 한 번 들은 가락은 다시 부르는 도중에도 받을 수 있다
            for (int k = 0; k < g.PhraseNotes; k++) Assert.IsTrue(Answer(g, Score.ToneOf(g.PhraseCode(k))));
            Assert.AreEqual(1, g.PhraseCount);
        }

        [Test]
        public void 대꾸가_없으면_호수가_다시_울리고_배는_떠난다()
        {
            var g = new Game(At(1, 1));
            g.WriteScore(0, Score.Note(0, 1));
            Assert.IsTrue(Hear(g));
            Assert.IsTrue(g.BoatHushes);
            Assert.AreEqual(-1, g.ScoreHalf, "부르고 받는 동안에는 악보가 쉰다");
            Run(g, 12);
            Assert.IsTrue(g.BoatSings);
            Assert.IsFalse(g.BoatHushes);
            Assert.GreaterOrEqual(g.ScoreHalf, 0);
            Run(g, 80);
            Assert.AreNotEqual(BoatPhase.Listening, g.Boat.Phase);
            Assert.AreEqual(0, g.PhraseCount);
        }

        [Test]
        public void 호수를_보지_않는_동안에는_조각배가_기다린다()
        {
            var g = new Game(At(1, 1)) { Unwatched = true };
            Run(g, 200);
            Assert.IsFalse(g.BoatHere);
            g.Unwatched = false;
            Assert.IsTrue(Hear(g));
            g.Unwatched = true;
            Run(g, 60);
            Assert.AreEqual(BoatPhase.Singing, g.Boat.Phase, "창을 열어 둔 사이에 떠나지 않는다");
            g.Unwatched = false;
            Assert.IsTrue(Hear(g, 20));
        }

        [Test]
        public void 조각배는_돌과_누각을_비켜_댄다()
        {
            for (int act = 1; act <= 5; act++)
            for (int stone = act == 1 ? 1 : 0; stone < (act == 5 ? 1 : 4); stone++)
            {
                var g = new Game(At(act, stone, 60));
                Assert.IsTrue(Hear(g), act + "막 " + stone);
                for (int k = 0; k < g.BlossomCount; k++)
                {
                    g.BlossomPosition(k, out float x, out float y);
                    Assert.Less(Math.Sqrt(x * x + y * y), g.LakeRadius, "꽃은 물 위에 뜬다");
                    if (act == 5) continue;
                    var s = g.StonePosition(g.Perm.stones);
                    Assert.Greater(Math.Sqrt((x - s.x) * (x - s.x) + (y - s.y) * (y - s.y)), g.StoneRadius, "꽃이 돌에 파묻히지 않는다");
                }
            }
        }

        [Test]
        public void 악보가_없던_저장과_깨진_악보도_연다()
        {
            var d = JsonUtility.FromJson<SaveData>("{\"perm\":{\"act\":1,\"stones\":1}}");
            var g = new Game(d);
            Assert.AreEqual(Score.Cells, g.Perm.score.Length);
            Assert.IsTrue(g.Perm.scoreOn);
            Assert.AreEqual(0, g.PhraseCount);
            d = At(1, 1);
            d.perm.score = new[] { 999, -4, Score.Note(0, 1) };
            d.perm.phrases = -1;
            g = new Game(d);
            Assert.AreEqual(Score.Cells, g.Perm.score.Length);
            Assert.AreEqual(0, g.Perm.score[0]);
            Assert.AreEqual(0, g.Perm.score[1]);
            Assert.AreEqual(Score.Note(0, 1), g.Perm.score[2]);
            Assert.AreEqual(Score.Phrases.Length, g.PhraseCount);
        }

        // ─── 찾아오는 이 ──────────────────────────────────────────────

        /// <summary>그 사람을 불러 놀이가 시작될 때까지 돌린다.</summary>
        static Game Welcome(GuestId who, SaveData d)
        {
            var g = new Game(d);
            Run(g, 0.1);
            Assert.IsTrue(g.Summon(who), who + "이 댈 자리가 있어야 한다");
            Run(g, Content.Guests[(int)who].Comes + 0.1);
            Assert.IsTrue(g.Playing(who));
            Drain(g);
            return g;
        }

        static SaveData Season(GuestId who) => At(Content.Guests[(int)who].Stage / 4, Content.Guests[(int)who].Stage % 4);

        /// <summary>사람이 하듯 놀이를 끝까지 한다. 걸린 시간을 돌려준다.</summary>
        static double Help(Game g)
        {
            double t = 0;
            bool answered = false;
            for (; t < 90 && g.Guest.Phase == GuestPhase.Playing; t += 0.05)
            {
                switch (g.Guest.Who)
                {
                    case GuestId.Sweeper:
                        // 오른쪽 끝에서 가운데로 지그재그로 문지른다
                        float k = (float)Math.Min(1, t / 6), x = g.Guest.X + g.PathHalf * (1 - k), y = g.Guest.Y + g.PathWide * 0.7f * (float)Math.Sin(k * 40);
                        if (t == 0) Assert.IsTrue(g.TouchGuest(x, y));
                        else g.DragGuest(x, y);
                        break;
                    case GuestId.Planter:
                        if (g.PatAge < g.PatBeat * 0.5f) answered = false;
                        if (!answered && g.PatAge >= g.PatBeat) { answered = true; Assert.IsTrue(g.TouchGuest(g.Guest.X, g.Guest.Y - 1)); }
                        break;
                    case GuestId.Writer:
                        if ((int)(t * 20 + 0.5) % 16 == 0) Assert.IsTrue(g.Tap(g.LetterX, g.LetterY - g.BoatScale * 0.8f));
                        break;
                    default:
                        for (int i = 0; i < Game.LostThings && g.Dog.Act == Game.DogAct.Sit; i++)
                        {
                            if (g.LostFound(i)) continue;
                            g.LostAt(i, out float lx, out float ly);
                            Assert.IsTrue(g.Tap(lx + 0.5f, ly));
                            Assert.AreEqual(Game.DogAct.Out, g.Dog.Act);
                        }
                        break;
                }
                Run(g, 0.05);
            }
            return t;
        }

        [Test]
        public void 찾아온_이의_놀이를_해내면_이름과_울림이_달라진다([Values] GuestId who)
        {
            var g = Welcome(who, Season(who));
            var def = Content.Guests[(int)who];
            Assert.AreEqual(Content.BellLines[def.Line], g.BellLine(def.Line));
            double mult = g.GlobalMult, echo = g.Run.echo;
            double took = Help(g);
            Assert.AreEqual(GuestPhase.Thanks, g.Guest.Phase, "끝까지 해낼 수 있어야 한다");
            Assert.Less(took, 45, "한 번 놀아 주는 데 오래 걸리지 않는다");
            Assert.IsTrue(g.Helped(who));
            Assert.AreEqual(1, g.GuestCount);
            Assert.AreEqual(def.Helped, g.BellLine(def.Line));
            Assert.Greater(g.Run.echo, echo);
            Assert.AreEqual(1, Drain(g).Count(e => e.Kind == GameEventKind.GuestHelped && e.Index == (int)who));
            Run(g, 0.1);
            Assert.Greater(g.GlobalMult, mult, "도운 만큼 모든 울림이 커진다");
            Run(g, def.Thanks + def.Leaves + 0.5);
            Assert.IsFalse(g.GuestHere);
            // 다시 와도 같은 몫을 거듭 얻지는 않는다
            Assert.IsTrue(g.Summon(who));
            Assert.IsTrue(g.Guest.Known);
            Run(g, def.Comes + 0.1);
            Help(g);
            Assert.AreEqual(2, g.Perm.guests[(int)who]);
            Assert.AreEqual(1, g.GuestCount);
        }

        [Test]
        public void 찾아온_이는_어느_돌_앞에서도_자리를_찾는다([Values] GuestId who)
        {
            for (int stage = Content.Guests[(int)who].Stage; stage <= 20; stage++)
            {
                var g = new Game(At(stage / 4, stage % 4, 60));
                Run(g, 0.1);
                for (int again = 0; again < 6; again++)
                {
                    Assert.IsTrue(g.Summon(who), stage + "단계에 댈 자리가 없다");
                    float s = g.BoatScale;
                    var spots = new List<Vector2>();
                    if (who == GuestId.Sweeper) for (int k = -4; k <= 4; k++) spots.Add(new Vector2(g.Guest.X + g.PathHalf * k / 4, g.Guest.Y));
                    if (who == GuestId.Planter) for (int k = 0; k < 8; k++) spots.Add(new Vector2(g.Guest.X, g.Guest.Y) + new Vector2(Mathf.Cos(k * 0.785f), Mathf.Sin(k * 0.785f)) * g.RimRadius);
                    if (who == GuestId.Writer) for (int k = -4; k <= 4; k++) spots.Add(new Vector2(g.Guest.X, g.Guest.Y + g.LaneHalf * k / 4));
                    if (who == GuestId.Dog) for (int i = 0; i < Game.LostThings; i++) { g.LostAt(i, out float x, out float y); spots.Add(new Vector2(x, y)); }
                    foreach (var at in spots)
                    {
                        Assert.Less(at.magnitude, g.LakeRadius, "놀이는 물 위에서 벌어진다");
                        Assert.Greater(at.magnitude, g.P.InnerRadius, "누각에 파묻히지 않는다");
                        if (!g.StoneActive) continue;
                        var stone = g.StonePosition(g.Perm.stones);
                        Assert.Greater((at - new Vector2(stone.x, stone.y)).magnitude, g.StoneRadius, "돌에 파묻히지 않는다");
                    }
                }
            }
        }

        [Test]
        public void 때가_되면_한_사람씩_찾아온다()
        {
            // 노래를 다 이은 겨울. 처음 올 이는 눈을 쓸던 벗뿐이다
            var d = Season(GuestId.Sweeper);
            d.perm.phrases = (1 << Score.Phrases.Length) - 1;
            var early = new Game(At(2, 0));
            early.Perm.phrases = d.perm.phrases;
            for (double t = 0; t < 400; t += 1) { Run(early, 1); Assert.IsFalse(early.GuestHere, "아직 때가 아니다"); }
            var g = new Game(d);
            for (double t = 0; t < 60 && !g.GuestHere; t += 0.5) Run(g, 0.5);
            Assert.AreEqual(GuestId.Sweeper, g.Guest.Who);
            Assert.IsTrue(g.GuestHere);
            // 모른 체하면 떠났다가 나중에 다시 온다. 그동안 다른 이와 겹치지 않는다
            double away = 0;
            for (double t = 0; t < 120 && g.GuestHere; t += 0.5) { Run(g, 0.5); Assert.IsFalse(g.BoatHere); }
            Assert.IsFalse(g.GuestHere);
            Assert.AreEqual(0, g.GuestCount);
            for (; away < 260 && !g.GuestHere; away += 0.5) { Run(g, 0.5); Assert.IsFalse(g.GuestHere && g.BoatHere); }
            Assert.IsTrue(g.GuestHere, "다시 온다");
            Assert.Greater(away, 100, "곧바로 다시 오지는 않는다");
        }

        [Test]
        public void 호수를_보지_않는_동안에는_찾아온_이도_기다린다([Values] GuestId who)
        {
            var g = Welcome(who, Season(who));
            g.Unwatched = true;
            Run(g, 200);
            Assert.IsTrue(g.Playing(who), "창을 열어 둔 사이에 떠나지 않는다");
            g.Unwatched = false;
            Help(g);
            Assert.IsTrue(g.Helped(who));
        }

        [Test]
        public void 마구_두드려서는_산벚이_자라지_않는다()
        {
            var g = Welcome(GuestId.Planter, Season(GuestId.Planter));
            double taps = g.Stats.taps;
            for (int i = 0; i < 300; i++)
            {
                g.TouchGuest(g.Guest.X, g.Guest.Y);
                Run(g, 0.05);
            }
            Assert.IsTrue(g.Playing(GuestId.Planter));
            Assert.AreEqual(0, g.Guest.Step);
            Assert.AreEqual(taps, g.Stats.taps, "섬을 누른 것은 물을 두드린 것이 아니다");
            Assert.IsTrue(g.Hushed);
            Help(g);
            Assert.IsTrue(g.Helped(GuestId.Planter), "놓친 뒤에도 이어서 키울 수 있다");
        }

        [Test]
        public void 휘어진_눈길_위를_문질러야_쓸린다()
        {
            var g = Welcome(GuestId.Sweeper, Season(GuestId.Sweeper));
            for (int c = 0; c < Game.SnowColumns; c++)
            for (int r = 0; r < Game.SnowRows; r++)
            {
                g.SnowAt(c, r, out float sx, out float sy);
                Assert.IsTrue(g.OnPath(sx, sy), "눈은 모두 손이 닿는 자리에 있다");
            }
            float x = g.Guest.X + g.PathHalf * 0.6f, off = g.PathWide + 0.6f * g.BoatScale;
            Assert.AreNotEqual(g.PathY(g.Guest.X - g.PathHalf), g.PathY(x), "길은 곧지 않다");
            Assert.IsFalse(g.TouchGuest(x, g.PathY(x) + off), "길 밖은 물이다");
            Assert.IsFalse(g.TouchGuest(x, g.PathY(x) - off));
            Assert.IsTrue(g.TouchGuest(x, g.PathY(x)));
        }

        [Test]
        public void 철_따라_돋는_것은_찾아온_이를_비켜_돋는다([Values(GuestId.Sweeper, GuestId.Planter)] GuestId who)
        {
            var g = Welcome(who, Season(who));
            int grew = 0;
            for (int i = 0; i < 200; i++)
            {
                g.Run.targets.Clear();
                g.Run.targetsSpawned = 0;
                g.Run.nextTargetIn = 0;
                Run(g, 0.05);
                if (g.Run.targets.Count == 0) continue;
                grew++;
                float x = g.Run.targets[0].x * g.LakeRadius, y = g.Run.targets[0].y * g.LakeRadius;
                if (who == GuestId.Sweeper) Assert.IsFalse(g.OnPath(x, y));
                else Assert.Greater(new Vector2(x - g.Guest.X, y - g.Guest.Y).magnitude, g.RimRadius);
            }
            Assert.Greater(grew, 150, "비킬 자리는 넉넉하다");
        }

        [Test]
        public void 편지는_두드린_쪽에서_멀어지고_물길을_벗어나지_않는다()
        {
            var g = Welcome(GuestId.Writer, Season(GuestId.Writer));
            float from = g.LetterY;
            Run(g, 10);
            Assert.AreEqual(from, g.LetterY, 0.01f, "가만두면 떠내려가지 않는다");
            Assert.IsFalse(g.TouchGuest(g.LetterX, g.LetterY), "물을 두드려서 민다");
            g.Tap(g.LetterX, g.LetterY - g.BoatScale);
            Run(g, 3);
            Assert.Greater(g.LetterY, from + 0.5f * g.BoatScale);
            for (int i = 0; i < 10; i++)
            {
                g.Tap(g.LetterX - g.BoatScale, g.LetterY);
                Run(g, 0.4);
                Assert.Less(Math.Abs(g.LetterX - g.Guest.X), g.LaneWide);
            }
            float at = g.LetterY;
            g.Tap(g.LetterX, g.LetterY + g.BoatScale);
            Run(g, 3);
            Assert.Less(g.LetterY, at);
            Assert.GreaterOrEqual(g.LetterY, from - 0.01f);
        }

        [Test]
        public void 개는_던진_곳까지_갔다가_돌아온다()
        {
            var g = Welcome(GuestId.Dog, Season(GuestId.Dog));
            g.DogHome(out float hx, out float hy);
            // 누각 뒤로 던져도 돌아서 간다
            foreach (var to in new[] { new Vector2(0, g.LakeRadius * 0.9f), new Vector2(g.StonePosition(g.Perm.stones).x, g.StonePosition(g.Perm.stones).y), new Vector2(g.LakeRadius + 0.7f, 0) })
            {
                Assert.IsTrue(g.Tap(to.x, to.y));
                Assert.AreEqual(Game.DogAct.Out, g.Dog.Act);
                double t = 0;
                for (; t < 25 && g.Dog.Act != Game.DogAct.Sit; t += 0.1)
                {
                    Run(g, 0.1);
                    Assert.Greater(Math.Sqrt(g.Dog.X * g.Dog.X + g.Dog.Y * g.Dog.Y), g.P.InnerRadius, "누각을 뚫고 가지 않는다");
                }
                Assert.Less(t, 16);
                Assert.AreEqual(hx, g.Dog.X, 0.01f);
                Assert.AreEqual(hy, g.Dog.Y, 0.01f);
            }
        }

        [Test]
        public void 무위의_밤에도_편지와_개에게는_손이_닿는다()
        {
            var d = Season(GuestId.Writer);
            d.run.koan = (int)KoanId.NonAction;
            var g = Welcome(GuestId.Writer, d);
            float from = g.LetterY;
            Assert.IsFalse(g.Tap(g.LetterX, g.LetterY - 1));
            Assert.IsTrue(g.Nudge(g.LetterX, g.LetterY - 1));
            Run(g, 2);
            Assert.Greater(g.LetterY, from + 0.5f);
            d = Season(GuestId.Dog);
            d.run.koan = (int)KoanId.NonAction;
            g = Welcome(GuestId.Dog, d);
            Assert.IsTrue(g.Nudge(-g.LakeRadius * 0.6f, 0));
            Assert.AreEqual(Game.DogAct.Out, g.Dog.Act);
        }

        [Test]
        public void 끝을_본_뒤에도_못_만난_이가_모두_찾아온다()
        {
            var g = new Game(After((1 << Score.Phrases.Length) - 1));
            double echo = g.Run.echo;
            for (double t = 0; t < 900 && g.GuestCount < 4; t += 0.05)
            {
                Run(g, 0.05);
                if (g.Guest.Phase == GuestPhase.Playing) t += Help(g);
            }
            Assert.AreEqual(4, g.GuestCount);
            Assert.AreEqual(echo, g.Run.echo, "해가 뜬 뒤에는 셈이 멈춰 있다");
        }

        [Test]
        public void 찾아온_이가_없던_저장도_연다()
        {
            var g = new Game(JsonUtility.FromJson<SaveData>("{\"perm\":{\"act\":2,\"stones\":1}}"));
            Assert.AreEqual(Content.Guests.Length, g.Perm.guests.Length);
            Assert.AreEqual(0, g.GuestCount);
            var d = At(2, 1);
            d.perm.guests = new[] { -3, 1000 };
            g = new Game(d);
            Assert.AreEqual(Content.Guests.Length, g.Perm.guests.Length);
            Assert.AreEqual(0, g.Perm.guests[0]);
            Assert.AreEqual(99, g.Perm.guests[1]);
            Assert.AreEqual(1, g.GuestCount);
        }

        // ─── 끝을 본 뒤 ───────────────────────────────────────────────

        static SaveData After(int phrases = 0)
        {
            var d = At(5, 0);
            d.perm.finished = true;
            d.perm.bell = Content.BellCount;
            d.perm.phrases = phrases;
            return d;
        }

        [Test]
        public void 끝을_본_뒤에는_하루가_흐르고_셈은_멈춘다()
        {
            var g = new Game(After());
            Assert.AreEqual(5, g.SeasonNow, "첫날은 제야의 아침이다");
            double echo = g.Run.echo, taps = g.Stats.taps, rings = g.Stats.resonances, played = g.Stats.playSeconds;
            Assert.IsTrue(g.Tap(g.Sim.X[0], g.Sim.Y[0]));
            Run(g, 42);
            Assert.AreEqual(42 / Game.DaySeconds, g.Perm.hour, 0.002f);
            Assert.AreEqual(echo, g.Run.echo);
            Assert.AreEqual(taps, g.Stats.taps);
            Assert.AreEqual(rings, g.Stats.resonances);
            Assert.AreEqual(played, g.Stats.playSeconds, "지새운 시간은 해가 뜰 때까지다");
            Assert.Greater(g.Sim.TotalResonances, 0, "그래도 꽃은 울린다");
            int[] year = { 3, 4, 0, 1, 2, 3 };
            for (int day = 1; day <= year.Length; day++)
            {
                g.Perm.hour = 0.999f;
                Run(g, 1);
                Assert.AreEqual(day, g.Perm.days);
                Assert.AreEqual(year[day - 1], g.SeasonNow, day + "일째");
            }
            g.Unwatched = true;
            float hour = g.Perm.hour;
            Run(g, 10);
            Assert.AreEqual(hour, g.Perm.hour, "보지 않는 동안에는 해도 멈춘다");
        }

        [Test]
        public void 끝을_본_뒤에도_못다_찾은_마디를_이을_수_있다()
        {
            int all = (1 << Score.Phrases.Length) - 1;
            var g = new Game(After(all & ~(1 << 3)));
            Assert.AreEqual(Content.BellLines[Content.Singer], g.BellLine(Content.Singer));
            Assert.IsTrue(Hear(g));
            Assert.AreEqual(3, g.Boat.Phrase);
            double echo = g.Run.echo;
            for (int k = 0; k < g.PhraseNotes; k++) Assert.IsTrue(Answer(g, Score.ToneOf(g.PhraseCode(k))));
            Assert.IsTrue(g.SongWhole);
            Assert.AreEqual(echo, g.Run.echo);
            Assert.AreEqual(Content.SingerDone, g.BellLine(Content.Singer), "노래를 이어 주면 부르는 이름이 달라진다");
            for (int i = 0; i < Content.BellCount; i++) if (i != Content.Singer) Assert.AreEqual(Content.BellLines[i], g.BellLine(i));
        }

        [Test]
        public void 끝을_본_뒤에는_악기를_마음껏_울린다()
        {
            var g = new Game(After());
            Run(g, 0.1);
            for (int round = 0; round < 3; round++)
            {
                for (int i = 0; i < 4; i++) Assert.IsTrue(g.PlayInstrument(i), Content.Instruments[i].Name);
                Run(g, 0.1);
            }
            Assert.IsTrue(g.Raining);
            Run(g, 20);
            Assert.IsFalse(g.Raining, "부른 비는 그친다");
            bool Koi()
            {
                bool any = false;
                for (int i = 0; i < g.Sim.NoteCount; i++) any |= g.Sim.Notes[i].Source == RippleKind.Koi;
                g.Sim.NoteCount = 0;
                return any;
            }
            Koi();
            bool koi = false;
            for (int i = 0; i < 25; i++) { Run(g, 0.2); koi |= Koi(); }
            Assert.IsFalse(koi, "부르지 않은 잉어는 조용하다");
            Assert.IsTrue(g.PlayInstrument((int)InstrumentId.WoodenFish));
            for (int i = 0; i < 50 && !koi; i++) { Run(g, 0.2); koi |= Koi(); }
            Assert.IsTrue(koi, "목어를 치면 잉어 떼가 물결을 내며 지난다");
        }

        [Test]
        public void 마지막_종이_울리면_손님과_달무리도_물러난다()
        {
            var d = At(Content.FinaleAct, 0);
            d.perm.bell = Content.BellCount - 1;
            d.run.echo = 1e100;
            for (int i = 0; i < 64; i++) d.perm.achievements[i] = true;
            var g = new Game(d);
            Run(g, 0.1);
            Assert.IsTrue(g.P.ZoneActive);
            g.Visitor = new Game.VisitorInfo { Active = true, X = 1, Y = 1, Kind = VisitorKind.Tailwind };
            Assert.IsTrue(g.RingBell());
            Assert.IsTrue(g.Perm.finished);
            Run(g, 0.1);
            Assert.IsFalse(g.Visitor.Active, "셈이 멎은 호수에 얼어붙어 남지 않는다");
            Assert.IsFalse(g.P.ZoneActive);
            Assert.IsTrue(g.Tap(1, 1));
            Assert.AreEqual(0, g.TailwindLeft);
            Assert.AreEqual(0, g.Stats.visitors);
        }

        [Test]
        public void 어긋난_때는_바로잡는다()
        {
            foreach (float bad in new[] { float.NaN, -1, 1, 7, float.PositiveInfinity })
            {
                var d = After();
                d.perm.hour = bad;
                d.perm.days = -4;
                var g = new Game(d);
                Assert.AreEqual(0, g.Perm.hour);
                Assert.AreEqual(0, g.Perm.days);
            }
        }

        [Test]
        public void 둘러보기_저장이_열린다()
        {
            var end = new Game(JsonUtility.FromJson<SaveData>(System.IO.File.ReadAllText("Tools/Samples/finale.json")));
            Assert.IsTrue(end.CanRingBell);
            Assert.IsTrue(end.SongWhole);
            Assert.IsTrue(end.RingBell());
            Assert.IsTrue(end.Perm.finished);
            var after = new Game(JsonUtility.FromJson<SaveData>(System.IO.File.ReadAllText("Tools/Samples/after.json")));
            Assert.IsTrue(after.Perm.finished);
            Assert.Greater(after.TotalLotus, 1000);
            Assert.Greater(after.NextPhrase, 0, "조각배가 부를 마디가 남아 있다");
        }

        [Test]
        public void 글자료의_수가_맞다()
        {
            Assert.AreEqual(33, Content.BellLines.Length);
            Assert.AreEqual(Enum.GetValues(typeof(GuestId)).Length, Content.Guests.Length);
            Assert.AreEqual("눈을 쓸던 벗에게.", Content.BellLines[Content.Guests[(int)GuestId.Sweeper].Line]);
            Assert.AreEqual("함께 늙은 개에게.", Content.BellLines[Content.Guests[(int)GuestId.Dog].Line]);
            Assert.AreEqual(33, Content.BellCount);
            Assert.AreEqual(35, Content.Stars.Length);
            Assert.AreEqual(42, Content.Achievements.Length, "저장된 업적의 번호가 밀리면 안 된다");
            for (int a = 0; a < Content.SeasonActs; a++)
            {
                Assert.AreEqual(Content.StonesPerAct, Content.Acts[a].StoneHp.Length);
                Assert.AreEqual(Content.StonesPerAct, Content.Acts[a].Stones.Length);
                Assert.AreEqual(Content.StonesPerAct, Content.Acts[a].Epitaph.Length);
                for (int i = 1; i < Content.StonesPerAct; i++)
                    Assert.Greater(Content.Acts[a].StoneHp[i], Content.Acts[a].StoneHp[i - 1]);
            }
        }

        [Test]
        public void 손님이_있는_동안_고요에_들면_물러나고_숨죽임도_풀린다()
        {
            var g = Welcome(GuestId.Planter, Season(GuestId.Planter));
            float gx = g.Guest.X, gy = g.Guest.Y;
            Assert.IsTrue(g.Hushed);
            Assert.IsFalse(g.ScorePlaying);

            Assert.IsTrue(g.Still(3, 2));
            Assert.IsFalse(g.GuestHere);
            Assert.AreEqual(GuestPhase.Away, g.Guest.Phase);
            Assert.IsFalse(g.Hushed);
            Assert.IsTrue(g.ScorePlaying);
            Assert.IsFalse(g.TouchGuest(gx, gy));
            Assert.IsFalse(g.Helped(GuestId.Planter));
            Assert.AreEqual(0, g.GuestCount);
        }

        [Test]
        public void 막이_넘어갈_때는_손님이_멈추고_새_막에서는_물러난다()
        {
            var d = Season(GuestId.Writer);
            d.perm.stones = Content.StonesPerAct - 1;
            var g = Welcome(GuestId.Writer, d);
            g.Perm.stoneHp = 1e-6;
            var st = g.StonePosition(g.Perm.stones);
            Assert.IsTrue(g.Tap(st.x, st.y));
            Run(g, 0.2);
            Assert.IsTrue(g.ActClearPending);

            Assert.IsFalse(g.Nudge(g.LetterX, g.LetterY - g.BoatScale), "막이 넘어가는 동안에는 손님을 건드릴 수 없다");
            float age = g.Guest.Age, idle = g.Guest.Idle;
            Run(g, 5);
            Assert.AreEqual(age, g.Guest.Age, "막이 넘어가는 동안에는 손님의 시간도 멈춘다");
            Assert.AreEqual(idle, g.Guest.Idle);

            g.AdvanceAct();
            Assert.AreEqual(Content.FinaleAct, g.Perm.act);
            Assert.IsFalse(g.GuestHere);
            Assert.AreEqual(GuestPhase.Away, g.Guest.Phase);
            Assert.IsFalse(g.Nudge(g.LetterX, g.LetterY - g.BoatScale));
            Assert.IsFalse(g.Helped(GuestId.Writer));
            Assert.AreEqual(0, g.GuestCount);
        }

        [Test]
        public void 손님이_있는_동안_저장하고_불러오면_진행은_비고_도운_기록만_남는다()
        {
            var g = Welcome(GuestId.Planter, Season(GuestId.Planter));
            var def = Content.Guests[(int)GuestId.Planter];
            for (int i = 0; i < 80 && (g.PatAge < 0 || g.PatAge < g.PatBeat); i++) Run(g, 0.05);
            Assert.IsTrue(g.TouchGuest(g.Guest.X, g.Guest.Y));
            Assert.AreEqual(1, g.Guest.Step);
            float gx = g.Guest.X, gy = g.Guest.Y;

            var mid = new Game(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(g.Data)));
            Assert.IsFalse(mid.GuestHere);
            Assert.AreEqual(GuestPhase.Away, mid.Guest.Phase);
            Assert.IsFalse(mid.Hushed);
            Assert.IsTrue(mid.ScorePlaying);
            Assert.IsFalse(mid.Helped(GuestId.Planter));
            Assert.AreEqual(0, mid.GuestCount);
            Assert.IsFalse(mid.TouchGuest(gx, gy));

            Help(g);
            Assert.AreEqual(GuestPhase.Thanks, g.Guest.Phase);
            var after = new Game(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(g.Data)));
            Assert.IsFalse(after.GuestHere);
            Assert.IsTrue(after.Helped(GuestId.Planter));
            Assert.AreEqual(1, after.Perm.guests[(int)GuestId.Planter]);
            Assert.AreEqual(1, after.GuestCount);
            Assert.AreEqual(def.Helped, after.BellLine(def.Line));
            Assert.IsTrue(after.Summon(GuestId.Planter));
            Assert.IsTrue(after.Guest.Known);
        }

        [Test]
        public void 다시_도울_때의_보상은_처음과_기준이_다르고_표지도_음수가_된다()
        {
            var g = Welcome(GuestId.Sweeper, Season(GuestId.Sweeper));
            var def = Content.Guests[(int)GuestId.Sweeper];
            Run(g, 10.5);
            Assert.AreEqual(1, g.Swept);
            Drain(g);

            double echo1 = g.Run.echo;
            double want1 = Math.Max(g.Run.rate * 90, g.AverageValue * 120);
            for (int c = Game.SnowColumns / 2; c < Game.SnowColumns; c++)
            for (int r = 0; r < Game.SnowRows; r++)
            {
                g.SnowAt(c, r, out float sx, out float sy);
                if (c == Game.SnowColumns / 2 && r == 0) Assert.IsTrue(g.TouchGuest(sx, sy));
                else g.DragGuest(sx, sy);
            }
            Assert.AreEqual(GuestPhase.Thanks, g.Guest.Phase);
            var ev1 = Drain(g).Single(e => e.Kind == GameEventKind.GuestHelped);
            Assert.AreEqual((int)GuestId.Sweeper, ev1.Index);
            Assert.AreEqual(want1, ev1.Value, want1 * 1e-9);
            Assert.AreEqual(want1, g.Run.echo - echo1, want1 * 1e-9);

            Assert.IsTrue(g.Summon(GuestId.Sweeper));
            Assert.IsTrue(g.Guest.Known);
            Run(g, def.Comes + 0.1 + 10.5);
            Assert.AreEqual(1, g.Swept);
            Drain(g);

            double echo2 = g.Run.echo;
            double want2 = Math.Max(g.Run.rate * 45, g.AverageValue * 60);
            for (int c = Game.SnowColumns / 2; c < Game.SnowColumns; c++)
            for (int r = 0; r < Game.SnowRows; r++)
            {
                g.SnowAt(c, r, out float sx, out float sy);
                if (c == Game.SnowColumns / 2 && r == 0) Assert.IsTrue(g.TouchGuest(sx, sy));
                else g.DragGuest(sx, sy);
            }
            Assert.AreEqual(GuestPhase.Thanks, g.Guest.Phase);
            var ev2 = Drain(g).Single(e => e.Kind == GameEventKind.GuestHelped);
            Assert.AreEqual(-1 - (int)GuestId.Sweeper, ev2.Index);
            Assert.AreEqual(want2, ev2.Value, want2 * 1e-9);
            Assert.AreEqual(want2, g.Run.echo - echo2, want2 * 1e-9);
        }

        [Test]
        public void 손을_대지_않으면_숨죽임이_먼저_풀리고_끝내_떠난다()
        {
            var g = Welcome(GuestId.Planter, Season(GuestId.Planter));
            var def = Content.Guests[(int)GuestId.Planter];
            Assert.IsTrue(g.Hushed);
            Assert.IsFalse(g.ScorePlaying);

            Run(g, 13.5);
            Assert.IsTrue(g.Playing(GuestId.Planter));
            Assert.IsTrue(g.Hushed);
            Assert.IsFalse(g.ScorePlaying);

            Run(g, 1.0);
            Assert.IsTrue(g.Playing(GuestId.Planter));
            Assert.IsFalse(g.Hushed, "오래 손을 대지 않으면 악보가 다시 울린다");
            Assert.IsTrue(g.ScorePlaying);

            Run(g, 55);
            Assert.IsTrue(g.Playing(GuestId.Planter));
            Assert.IsTrue(g.TouchGuest(g.Guest.X, g.Guest.Y));
            Assert.IsTrue(g.Guest.Met);
            Assert.AreEqual(0, g.Guest.Idle, 0.001f);
            Assert.IsTrue(g.Hushed, "다시 손을 대면 기다림을 처음부터 센다");

            Drain(g);
            Run(g, 74);
            Assert.IsTrue(g.Playing(GuestId.Planter));
            Run(g, 2);
            Assert.AreEqual(GuestPhase.Leaving, g.Guest.Phase);
            Assert.AreEqual(1, Drain(g).Count(e => e.Kind == GameEventKind.GuestLeft && e.Index == (int)GuestId.Planter));
            Assert.IsFalse(g.Helped(GuestId.Planter));
            Assert.AreEqual(0, g.GuestCount);

            Run(g, def.Leaves + 0.5);
            Assert.IsFalse(g.GuestHere);
        }

        [Test]
        public void 조각배와_손님은_겹치지_않고_다음_돌도_비켜_선다()
        {
            var g = new Game(At(2, 1, 60));
            Assert.IsTrue(Hear(g));
            Assert.IsTrue(g.BoatHere);
            Assert.IsFalse(g.GuestHere);
            Assert.IsFalse(g.TouchGuest(g.Boat.X, g.Boat.Y));

            float bs = g.BoatScale, bWide = (g.BlossomCount - 1) * 0.775f * bs + 0.95f * bs, bMinR = g.StoneRadius + 0.5f;
            foreach (int k in new[] { g.Perm.stones, g.Perm.stones + 1 })
            {
                var st = g.StonePosition(k);
                float dx = st.x - Math.Max(g.Boat.X - bWide, Math.Min(g.Boat.X + bWide, st.x));
                float dy = st.y - Math.Max(g.Boat.Y - 2.6f * bs, Math.Min(g.Boat.Y + 0.9f * bs, st.y));
                Assert.GreaterOrEqual(dx * dx + dy * dy, bMinR * bMinR, "조각배가 " + k + "번째 돌과 겹친다");
            }

            // 조각배를 기다리는 동안 돋은 얼음꽃이 긴 눈길의 자리를 막을 수 있다
            g.Run.targets.Clear();
            Assert.IsTrue(g.Summon(GuestId.Sweeper));
            Assert.IsFalse(g.BoatHere);
            Assert.AreEqual(BoatPhase.Away, g.Boat.Phase);
            Assert.IsFalse(g.BoatHushes);
            Assert.IsTrue(g.GuestHere);
            Assert.IsFalse(g.TouchBoat(g.Guest.X, g.Guest.Y));

            foreach (var who in new[] { GuestId.Sweeper, GuestId.Planter, GuestId.Writer })
            {
                var h = new Game(Season(who));
                Run(h, 0.1);
                float s = h.BoatScale, minR = h.StoneRadius + 0.5f;
                var next = h.StonePosition(h.Perm.stones + 1);
                int sat = 0;
                for (int i = 0; i < 10; i++)
                {
                    if (!h.Summon(who)) continue;
                    sat++;
                    float wide = who == GuestId.Sweeper ? h.PathHalf + 0.5f * s : who == GuestId.Planter ? h.RimRadius + 0.2f * s : h.LaneWide + 0.2f * s;
                    float low = who == GuestId.Sweeper ? h.PathWide + 0.4f * s : who == GuestId.Planter ? h.RimRadius + 0.2f * s : h.LaneHalf;
                    float high = who == GuestId.Sweeper ? h.PathWide + 1.1f * s : who == GuestId.Planter ? h.RimRadius + 0.2f * s : h.LaneHalf;
                    float dx = next.x - Math.Max(h.Guest.X - wide, Math.Min(h.Guest.X + wide, next.x));
                    float dy = next.y - Math.Max(h.Guest.Y - low, Math.Min(h.Guest.Y + high, next.y));
                    Assert.GreaterOrEqual(dx * dx + dy * dy, minR * minR, who + "의 자리가 다음 돌과 겹친다");
                }
                Assert.Greater(sat, 6, who + "이 다음 돌을 비켜 앉을 자리가 있어야 한다");
            }
        }

        [Test]
        public void 막을_마친_뒤에는_끌던_손도_눈을_쓸지_못한다()
        {
            var d = Season(GuestId.Sweeper);
            d.perm.stones = Content.StonesPerAct - 1;
            var g = Welcome(GuestId.Sweeper, d);
            g.SnowAt(Game.SnowColumns - 1, 2, out float x, out float y);
            Assert.IsTrue(g.TouchGuest(x, y));
            g.Perm.stoneHp = 1e-6;
            var st = g.StonePosition(g.Perm.stones);
            Assert.IsTrue(g.Tap(st.x, st.y));
            Run(g, 0.2);
            Assert.IsTrue(g.ActClearPending);
            for (int c = Game.SnowColumns - 1; c >= 0; c--)
            for (int r = 0; r < Game.SnowRows; r++)
            {
                g.SnowAt(c, r, out x, out y);
                g.DragGuest(x, y);
            }
            Assert.IsFalse(g.Helped(GuestId.Sweeper), "비석이 뜬 뒤에 도운 것으로 치면 고맙다는 말도 없이 지나간다");
        }

        [Test]
        public void 해가_뜬_뒤에_처음_만난_이에게도_안내가_나온다()
        {
            var d = Season(GuestId.Dog);
            d.perm.finished = true;
            var g = Welcome(GuestId.Dog, d);
            var guide = new GuideLine();
            var seen = new HashSet<int>();
            for (float t = 0; t < 6; t += 0.1f)
            {
                guide.Tick(0.1f, g, false);
                if (guide.Shown >= 0) seen.Add(guide.Shown);
            }
            Assert.AreEqual(GuideLine.Callers + 1 + (int)GuestId.Dog, seen.Single(), "끝을 본 호수에서는 찾아온 이를 맞는 법만 가르친다");
        }

        [Test]
        public void 다른_창을_보는_동안에는_와서_기다린다()
        {
            var g = Welcome(GuestId.Planter, Season(GuestId.Planter));
            g.Elsewhere = true;
            float idle = g.Guest.Idle;
            Run(g, 300);
            Assert.IsTrue(g.Playing(GuestId.Planter), "돌아올 때까지 떠나지 않는다");
            Assert.AreEqual(idle, g.Guest.Idle);
            Assert.IsFalse(g.Hushed, "기다리는 동안 호수가 숨을 죽이고 있지 않는다");
            g.Elsewhere = false;
            Run(g, 1);
            Assert.Greater(g.Guest.Idle, idle);

            var b = new Game(At(2, 1, 60)) { Elsewhere = true };
            for (int i = 0; i < 12000 && b.Boat.Phase != BoatPhase.Listening; i++)
            {
                if (b.GuestHere) b.Guest = default;
                Run(b, 0.1);
            }
            Assert.AreEqual(BoatPhase.Listening, b.Boat.Phase, "보지 않아도 와서 한 번은 부른다");
            Run(b, 120);
            Assert.AreEqual(BoatPhase.Listening, b.Boat.Phase, "대꾸가 없어도 거듭 부르거나 떠나지 않는다");
            Assert.IsFalse(b.BoatHushes);
            b.Elsewhere = false;
            Run(b, 10);
            Assert.AreEqual(BoatPhase.Singing, b.Boat.Phase, "돌아오면 다시 불러 준다");
        }

        [Test]
        public void 머무는_동안_새_음이_깨어나도_띄운_꽃은_그대로다()
        {
            var g = new Game(At(2, 1, 60));
            Assert.IsTrue(Hear(g));
            int n = g.BlossomCount;
            var tones = Enumerable.Range(0, n).Select(g.BlossomTone).ToArray();
            g.BlossomPosition(n - 1, out float x, out float y);
            g.Perm.stones = 2;
            Assert.Greater(g.UnlockedTones, n);
            Assert.AreEqual(n, g.BlossomCount);
            CollectionAssert.AreEqual(tones, Enumerable.Range(0, n).Select(g.BlossomTone).ToArray());
            g.BlossomPosition(n - 1, out float nx, out float ny);
            Assert.AreEqual(x, nx);
            Assert.AreEqual(y, ny);
            g.Boat = default;
            Assert.AreEqual(g.UnlockedTones, g.BlossomCount, "다음에 올 때는 새 음의 꽃도 띄운다");
        }
    }
}
