using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Maengnori.Core;

namespace Maengnori.BalanceSim
{
    /// <summary>봇으로 처음부터 엔딩까지 놀려 보고 걸린 시간을 잰다.</summary>
    static class Playthrough
    {
        /// <summary>침묵석이 깨져야 할 시각(분). 막마다 네 개, 마지막은 막의 끝이다.</summary>
        static readonly double[] Goal =
        {
            2.6, 6, 16, 30,
            41, 53, 67, 83,
            95, 108, 124, 143,
            155, 169, 185, 203,
            216, 231, 247, 263
        };

        sealed class Mark
        {
            public double Minutes, Total, Rate, Damage, Echo, Afterglow;
            public int Nights, Lotus, Chain, Streak;
            public float Saturation;
            public string Tones, Arts;
        }

        static Mark Snap(Game g, Bot b) => new Mark
        {
            Minutes = (g.Stats.playSeconds + b.Overhead) / 60, Total = g.Run.echoTotal, Rate = g.Run.rate,
            Damage = g.StonePowerRate, Echo = g.Run.echo, Afterglow = g.Perm.afterglowTotal,
            Nights = g.Perm.nights, Lotus = g.TotalLotus, Chain = g.Sim.Chain, Streak = g.Stats.bestStreak,
            Saturation = g.Sim.Saturation(), Tones = string.Join("/", g.Run.lotus), Arts = string.Join("/", g.Run.arts)
        };

        static string Row(string head, Mark m) =>
            $"{head,-8}{m.Minutes,7:F1}분 밤{m.Nights,3} 누적 {Num.Format(m.Total),12} 초당 {Num.Format(m.Rate),12} 돌/초 {Num.Format(m.Damage),12} 연쇄 {m.Chain,5} 단 {m.Streak,2} 포화 {m.Saturation,4:P0} 여운 {m.Afterglow,8:F0} 연꽃 {m.Tones} 기예 {m.Arts}";

        // ─── 끝까지 놀기 ──────────────────────────────────────────────

        sealed class Result
        {
            public Profile Profile;
            public readonly List<string> Lines = new List<string>();
            public readonly double[] StoneAt = new double[20];
            public double[] BellAt = new double[34];
            public double End = double.NaN;
            public int Nights;
            public double LongestWait;
            /// <summary>찾아온 이를 처음 도운 때와, 온 횟수·도운 횟수.</summary>
            public readonly double[] HelpedAt = new double[Content.Guests.Length];
            public readonly int[] Came = new int[Content.Guests.Length];
            public int Phrases;
            public int[] Helped;
        }

        static Result Play(Profile p, double limitMinutes, bool verbose)
        {
            var g = new Game();
            var bot = new Bot(g, p);
            var res = new Result { Profile = p };
            if (verbose) bot.Log = s => res.Lines.Add($"        {(g.Stats.playSeconds + bot.Overhead) / 60,7:F1}분 {s}");
            int stage = 0;
            double lastBuy = 0;
            while ((g.Stats.playSeconds + bot.Overhead) / 60 < limitMinutes && !g.Perm.finished)
            {
                bot.Step();
                g.Step();
                while (g.Events.TryPop(out var e))
                {
                    double now = (g.Stats.playSeconds + bot.Overhead) / 60;
                    switch (e.Kind)
                    {
                        case GameEventKind.StoneBroken:
                            res.StoneAt[g.Perm.act * 4 + e.Index] = now;
                            if (verbose) res.Lines.Add(Row($"돌 {g.Perm.act + 1}-{e.Index + 1}", Snap(g, bot)));
                            stage++;
                            break;
                        case GameEventKind.LotusBought:
                        case GameEventKind.ArtBought:
                        case GameEventKind.InstrumentBought:
                            res.LongestWait = Math.Max(res.LongestWait, g.Stats.playSeconds - lastBuy);
                            lastBuy = g.Stats.playSeconds;
                            break;
                        case GameEventKind.BellRung:
                            res.BellAt[e.Index] = now;
                            if (verbose && (e.Index % 4 == 1 || e.Index == 33)) res.Lines.Add(Row($"종 {e.Index}", Snap(g, bot)));
                            break;
                        case GameEventKind.Ending: res.End = now; break;
                        case GameEventKind.GuestCame: res.Came[e.Index]++; break;
                        case GameEventKind.GuestHelped when e.Index >= 0: res.HelpedAt[e.Index] = now; break;
                    }
                }
                if (g.ActClearPending)
                {
                    g.AdvanceAct();
                    bot.OnActStarted();
                    lastBuy = g.Stats.playSeconds;
                }
            }
            res.Nights = g.Perm.nights;
            res.Phrases = g.PhraseCount;
            res.Helped = g.Perm.guests;
            res.Lines.Add(Row("끝", Snap(g, bot)));
            var lit = new List<string>();
            for (int i = 0; i < Content.Stars.Length; i++) lit.Add($"{Content.Stars[i].Name} {g.Perm.stars[i]}/{Content.Stars[i].Max}");
            res.Lines.Add("        별 " + string.Join(", ", lit));
            return res;
        }

        public static int Run(string[] args)
        {
            var watch = Stopwatch.StartNew();
            bool verbose = args.Contains("-v");
            var profiles = args.Contains("all") ? Profile.All
                : Profile.All.Where(p => args.Contains(p.Name)).DefaultIfEmpty(Profile.Average).ToArray();
            var results = new Result[profiles.Length];
            Parallel.For(0, profiles.Length, i => results[i] = Play(profiles[i], 620, verbose || profiles.Length == 1));

            foreach (var r in results.Where(r => verbose || results.Length == 1))
            {
                Console.WriteLine($"\n━━ {r.Profile.Name} ━━");
                foreach (var l in r.Lines) Console.WriteLine(l);
            }
            Console.WriteLine($"\n{"버릇",-10}{"1막",7}{"2막",7}{"3막",7}{"4막",7}{"5막",7}{"엔딩",8}{"밤",5}{"첫 돌",7}{"가장 긴 기다림",10}");
            foreach (var r in results)
            {
                string At(int i) => r.StoneAt[i] > 0 ? r.StoneAt[i].ToString("F0") : "-";
                Console.WriteLine($"{r.Profile.Name,-10}{At(3),7}{At(7),7}{At(11),7}{At(15),7}{At(19),7}{(double.IsNaN(r.End) ? "-" : r.End.ToString("F0")),8}{r.Nights,5}{r.StoneAt[0],7:F1}{r.LongestWait,10:F0}초");
            }
            Console.WriteLine($"\n{"찾아온 이",-10}{"마디",6}   처음 도운 때(분), 온 횟수, 도운 횟수");
            foreach (var r in results)
                Console.WriteLine($"{r.Profile.Name,-10}{r.Phrases,6}   " + string.Join("  ", Enumerable.Range(0, Content.Guests.Length).Select(i => $"{(GuestId)i} {r.HelpedAt[i]:F0}/{r.Came[i]}/{r.Helped[i]}")));
            Console.WriteLine($"\n계산 {watch.Elapsed.TotalSeconds:F1}초");
            return 0;
        }

        /// <summary>
        /// 둘러보기에 쓸 저장을 만든다. 끝까지 놀아 본 기록에서 마지막 종을 치기 직전과, 끝을 본 뒤의 한낮을 떠 둔다.
        /// 억지로 꾸민 값이 아니라 네 시간 가까이 논 자취라 업적과 여운꽃, 길이 모두 제자리에 있다.
        /// </summary>
        public static int Sample(string[] args)
        {
            string folder = args.Length > 1 ? args[1] : "Tools/Samples";
            System.IO.Directory.CreateDirectory(folder);
            var g = new Game();
            var bot = new Bot(g, Profile.Average);
            bool last = false;
            while (!g.Perm.finished)
            {
                // 마지막 종은 사람이 치게 남긴다
                if (!last && g.InFinale && g.Perm.bell == Content.BellCount - 1 && g.CanRingBell)
                {
                    last = true;
                    Write(folder, "finale", g.Data, p => { p.phrases = (1 << Score.Phrases.Length) - 1; p.scoreOld = p.scoreOn = true; });
                }
                bot.Step();
                g.Step();
                while (g.Events.TryPop(out _)) { }
                if (!g.ActClearPending) continue;
                g.AdvanceAct();
                bot.OnActStarted();
            }
            // 봄날 한낮에서 시작한다. 두 마디를 비워 두어 조각배도 온다
            Write(folder, "after", g.Data, p => { p.hour = 0.33f; p.days = 1; p.phrases = (1 << Score.Phrases.Length) - 1 & ~(1 << 4 | 1 << 8); p.scoreOld = p.scoreOn = true; });
            // 해가 막 진 봄밤. 노래는 다 이었고 아직 만나지 못한 넷이 차례로 온다
            Write(folder, "visits", g.Data, p => { p.hour = 0.53f; p.days = 1; p.phrases = (1 << Score.Phrases.Length) - 1; p.scoreOld = p.scoreOn = true; p.guests = new int[Content.Guests.Length]; });
            Console.WriteLine($"{g.Stats.playSeconds / 60:F0}분 논 저장을 {folder}에 두었다");
            return 0;
        }

        static void Write(string folder, string name, SaveData d, Action<PermState> touch)
        {
            var json = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            var copy = System.Text.Json.JsonSerializer.Deserialize<SaveData>(System.Text.Json.JsonSerializer.Serialize(d, json), json);
            copy.perm.introSeen = true;
            // 찾아온 이의 놀이를 알려 주는 손만 남긴다
            copy.perm.guide = (1 << 15) - 1;
            copy.run.targets.Clear();
            // 자리를 비운 몫을 셈하지 않게 앞날에 적은 것으로 해 둔다
            copy.savedAtUnix = 4102444800;
            touch(copy.perm);
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, name + ".json"), System.Text.Json.JsonSerializer.Serialize(copy, json));
        }

        /// <summary>첫 밤을 몇 초 간격으로 들여다본다. 벌이가 무엇에서 나오는지 본다.</summary>
        public static int Trace(string[] args)
        {
            double minutes = args.Length > 1 ? double.Parse(args[1]) : 12, every = args.Length > 2 ? double.Parse(args[2]) : 20;
            double Opt(string key, double or)
            {
                foreach (var a in args) if (a.StartsWith(key + "=")) return double.Parse(a.Substring(key.Length + 1));
                return or;
            }
            var g = new Game();
            var av = Profile.Average;
            var bot = new Bot(g, new Profile
            {
                Name = av.Name, TapsPerSecond = av.TapsPerSecond, Active = av.Active, BuyEvery = av.BuyEvery, Heavy = av.Heavy,
                Fever = av.Fever, Visitor = av.Visitor, SmartPattern = true, Seed = (int)Opt("seed", 11)
            });
            double from = Opt("from", 0) * 60;
            double next = every, tap = 0, total = 0;
            long rings = 0;
            double streaks = 0;
            Console.WriteLine($"{"시각",6}{"누적",10}{"초당",10}{"두드림",6}{"울림/초",8}{"연쇄배",6}{"송이값",9}{"포화",6}{"연꽃",5} 기예");
            bool forced = args.Contains("force");
            while (g.Stats.playSeconds < minutes * 60)
            {
                if (forced && g.StoneActive) bot.HoldStill = (g.Stats.playSeconds + bot.Overhead) / 60 >= Goal[Math.Min(19, g.Stage)] - 4.5;
                bot.Step();
                if (forced && g.StoneActive)
                    g.Perm.stoneHp = (g.Stats.playSeconds + bot.Overhead) / 60 >= Goal[Math.Min(19, g.Stage)] ? 1e-9 : 1e300;
                g.Step();
                while (g.Events.TryPop(out var e))
                {
                    if (e.Kind == GameEventKind.StoneBroken) Console.WriteLine($"   ── 돌 {e.Index + 1} 깨짐 {g.Stats.playSeconds / 60:F1}분");
                    if (e.Kind == GameEventKind.Still)
                    {
                        Console.WriteLine($"   ── 고요 +{e.Value:F0}  {g.Stats.playSeconds / 60:F1}분  별 {string.Join("", g.Perm.stars)}");
                        total = 0;
                    }
                }
                if (g.ActClearPending) { g.AdvanceAct(); bot.OnActStarted(); total = 0; }
                if (g.Stats.playSeconds < next) continue;
                next += every;
                if (g.Stats.playSeconds < from) continue;
                Console.WriteLine($"{g.Stats.playSeconds / 60,6:F1}{Num.Format(g.Run.echoTotal),10}{Num.Format(g.Run.rate),10}{(g.Sim.TapEarned - tap) / Math.Max(1, g.Run.echoTotal - total),6:P0}{(g.Sim.TotalResonances - rings) / every,8:F1}{g.Sim.ChainMult,6:F2}{Num.Format(g.P.Value[0]),9}{g.Sim.Saturation(),6:P0}{g.TotalLotus,5} {string.Join("/", g.Run.arts)}  맥 {g.Run.pulse:F1} 배 {g.P.LiveMult:G3} 값 {string.Join("/", System.Linq.Enumerable.Select(g.P.Value, v => v.ToString("0e0")))} 자람 {g.GrowthMult:G3} 화두 {g.Run.koan} 악기 {string.Join("/", g.Run.instruments)} 단평균 {(g.Sim.StreakSum - streaks) / Math.Max(1, g.Sim.TotalResonances - rings):F1}");
                streaks = g.Sim.StreakSum;
                tap = g.Sim.TapEarned;
                total = g.Run.echoTotal;
                rings = g.Sim.TotalResonances;
            }
            return 0;
        }

        // ─── 침묵석의 단단함 정하기 ───────────────────────────────────

        /// <summary>
        /// 정해 둔 시각에 돌을 억지로 깨며 놀려 보고, 그때까지 돌에 쌓인 힘을 단단함으로 삼는다.
        /// </summary>
        public static int Calibrate(string[] args)
        {
            var watch = Stopwatch.StartNew();
            int games = args.Length > 1 && int.TryParse(args[1], out int gn) ? gn : 4;
            int acts = args.Length > 2 && int.TryParse(args[2], out int an) ? an : 5;
            var seeds = Enumerable.Range(11, games).ToArray();
            var damage = new double[seeds.Length][];
            var logs = new List<string>[seeds.Length];
            Parallel.For(0, seeds.Length, s =>
            {
                var a = Profile.Average;
                var p = new Profile
                {
                    Name = a.Name, TapsPerSecond = a.TapsPerSecond, Active = a.Active, BuyEvery = a.BuyEvery,
                    Heavy = a.Heavy, Fever = a.Fever, Visitor = a.Visitor, SmartPattern = true, Seed = seeds[s]
                };
                damage[s] = CalibrateOnce(p, acts * 4, logs[s] = new List<string>());
            });
            foreach (var l in logs[0]) Console.WriteLine(l);

            Console.WriteLine($"\n침묵석의 단단함({games}판의 중앙값)");
            var hp = new double[20];
            for (int i = 0; i < 20; i++)
                {
                var sorted = damage.Select(d => Math.Log10(Math.Max(1, d[i]))).OrderBy(v => v).ToArray();
                hp[i] = Math.Pow(10, (sorted[(games - 1) / 2] + sorted[games / 2]) / 2);
            }
            for (int act = 0; act < acts; act++)
                Console.WriteLine($"StoneHp = new double[] {{ {string.Join(", ", hp.Skip(act * 4).Take(4).Select(Nice))} }},");
            Console.WriteLine("\n판마다(log10)");
            foreach (var d in damage)
                Console.WriteLine(string.Join(" ", d.Take(acts * 4).Select(v => $"{Math.Log10(Math.Max(1, v)),5:F1}")));
            if (acts == 5)
            {
                Console.WriteLine("\n제야의 종 값(log10). 판마다, 1·5·9…33번째");
                foreach (var d in damage)
                    Console.WriteLine(string.Join(" ", Enumerable.Range(0, 9).Select(k => $"{Math.Log10(Math.Max(1, d[20 + k * 4])),5:F1}")));
                double sx = 0, sy = 0, sxx = 0, sxy = 0;
                for (int n = 0; n < Content.BellCount; n++)
                {
                    double y = damage.Average(d => Math.Log10(Math.Max(1, d[20 + n])));
                    sx += n; sy += y; sxx += n * n; sxy += n * y;
                }
                int c = Content.BellCount;
                double slope = (c * sxy - sx * sy) / (c * sxx - sx * sx), at = (sy - slope * sx) / c;
                Console.WriteLine($"BellBase = {Math.Pow(10, at):0.0e0}, BellStep = {Math.Pow(10, slope):F2}");
            }
            Console.WriteLine($"\n계산 {watch.Elapsed.TotalSeconds:F1}초");
            return 0;
        }

        /// <summary>
        /// 실제 규칙 그대로 여러 판을 놀려 보고, 돌이 깨진 시각이 목표에 모이도록 단단함을 조금씩 고친다.
        /// </summary>
        public static int Tune(string[] args)
        {
            var watch = Stopwatch.StartNew();
            int rounds = args.Length > 1 ? int.Parse(args[1]) : 4, games = args.Length > 2 ? int.Parse(args[2]) : 6;
            var hp = new double[20];
            for (int i = 0; i < 20; i++) hp[i] = Math.Log10(Content.Acts[i / 4].StoneHp[i % 4]);
            foreach (var arg in args)
                if (arg.StartsWith("hp=")) hp = arg.Substring(3).Split(',').Select(double.Parse).ToArray();
            for (int round = 0; ; round++)
            {
                for (int i = 0; i < 20; i++) Content.Acts[i / 4].StoneHp[i % 4] = Math.Pow(10, hp[i]);
                var res = new Result[games];
                Parallel.For(0, games, s =>
                {
                    var a = Profile.Average;
                    res[s] = Play(new Profile
                    {
                        Name = a.Name, TapsPerSecond = a.TapsPerSecond, Active = a.Active, BuyEvery = a.BuyEvery, Heavy = a.Heavy,
                        Fever = a.Fever, Visitor = a.Visitor, SmartPattern = true, Seed = 101 + s
                    }, 420, false);
                });
                double At(int i) => i < 0 ? 0 : res.Select(r => r.StoneAt[i] > 0 ? r.StoneAt[i] : 420).OrderBy(v => v).Skip((games - 1) / 2).Take(2 - games % 2).Average();
                Console.WriteLine($"{round}: " + string.Join(" ", Enumerable.Range(0, 20).Select(i => $"{At(i):F0}")) +
                    $"  끝 {string.Join(" ", res.Select(r => r.End.ToString("F0")))}  ({watch.Elapsed.TotalSeconds:F0}초)");
                if (round == rounds) break;
                for (int i = 0; i < 20; i++)
                {
                    double want = Goal[i] - (i > 0 ? Goal[i - 1] : 0), got = At(i) - At(i - 1);
                    double rate = Math.Clamp((hp[i] - (i > 0 ? hp[i - 1] : 2)) / want, 0.06, 0.35);
                    hp[i] += Math.Clamp((want - got) * rate * 0.7, -2.5, 2.5);
                }
                for (int i = 1; i < 20; i++) hp[i] = Math.Max(hp[i], hp[i - 1] + 0.5);
            }
            for (int act = 0; act < 5; act++)
                Console.WriteLine($"StoneHp = new double[] {{ {string.Join(", ", hp.Skip(act * 4).Take(4).Select(v => Nice(Math.Pow(10, v))))} }},");
            return 0;
        }

        static string Nice(double v)
        {
            int e = (int)Math.Floor(Math.Log10(v));
            double m = Math.Round(v / Math.Pow(10, e), 1);
            return e < 4 ? Math.Round(v).ToString("0") : m.ToString("0.#") + "e" + e;
        }

        static double[] CalibrateOnce(Profile p, int stones, List<string> log)
        {
            var g = new Game();
            var bot = new Bot(g, p) { Log = s => { } };
            var hp = new double[20 + Content.BellCount];
            const double Big = 1e300;
            for (int i = 0; i < stones; i++)
            {
                g.Perm.stoneHp = Big;
                double dealt = 0;
                while (true)
                {
                    double now = (g.Stats.playSeconds + bot.Overhead) / 60;
                    if (now >= Goal[i]) break;
                    bot.HoldStill = now >= Goal[i] - 4.5;
                    bot.Step();
                    g.Perm.stoneHp = Big;
                    g.Step();
                    dealt += g.StonePowerRate * LakeSim.Dt;
                    while (g.Events.TryPop(out _)) { }
                }
                hp[i] = dealt;
                log.Add(Row($"돌 {i / 4 + 1}-{i % 4 + 1}", Snap(g, bot)));
                g.Perm.stoneHp = 0;
                // 다음 울림이 닿는 순간 깨진다
                int guard = 0;
                int stage = g.Stage;
                while (g.Stage == stage && !g.ActClearPending && guard++ < 60 * 90)
                {
                    bot.Step();
                    if (g.Perm.stoneHp > 0) g.Perm.stoneHp = 1e-9;
                    g.Step();
                }
                if (g.ActClearPending)
                {
                    g.AdvanceAct();
                    bot.OnActStarted();
                }
            }
            if (stones < 20) return hp;

            // 제야: 정해 둔 간격으로 종을 치면서 그때 손에 쥔 울림을 적는다
            double at = 60;
            double start = g.Stats.playSeconds;
            bot.ManualBell = true;
            for (int n = 0; n < Content.BellCount; n++)
            {
                while (g.Stats.playSeconds - start < at)
                {
                    bot.Step();
                    g.Step();
                    while (g.Events.TryPop(out _)) { }
                }
                hp[20 + n] = g.Run.echo * 0.85;
                g.Run.echo = g.BellCost;
                g.RingBell();
                g.Run.echo = hp[20 + n] * 0.17;
                at += 40 - 0.7 * n;
            }
            return hp;
        }
    }
}
