using System;
using System.Collections.Generic;
using Maengnori.Core;

namespace Maengnori.BalanceSim
{
    /// <summary>도안마다 물결이 얼마나 잘 도는지 비교한다.</summary>
    static class Lab
    {
        public static int Layouts()
        {
            foreach (var (act, lotus, breath) in new[] { (0, 30, 0), (0, 70, 4), (1, 120, 6), (2, 250, 9), (3, 500, 12), (4, 900, 14) })
            {
                Console.WriteLine($"\n{act + 1}막 · 연꽃 {lotus} · 숨결 {breath}");
                Console.WriteLine($"{"도안",-10}{"포화",6}{"손뗌",6}{"겹침",6}{"상생",6}{"최고",5}{"돌타격비",8}{"줄간격",7}{"차로",5}");
                var rows = new string[Content.PatternList.Length];
                System.Threading.Tasks.Parallel.For(0, rows.Length, pi =>
                {
                    var (id, _) = Content.PatternList[pi];
                    string name = id.ToString();
                    var d = new SaveData();
                    d.perm.act = act;
                    d.perm.stones = act == 0 ? 1 : 2;
                    d.run.echoTotal = 1;
                    d.run.seconds = 1;
                    int tones = act == 0 ? 1 : Math.Min(5, act + 2);
                    for (int t = 0; t < tones; t++) d.run.lotus[t] = lotus / tones;
                    d.run.arts[(int)ArtId.Breath] = breath;
                    d.run.arts[(int)ArtId.Wide] = Math.Min(10, breath / 2);
                    var g = new Game(d);
                    g.Perm.stoneHp = 1e300;
                    g.ChoosePattern(id);
                    Settle(g, 1);
                    // 사람처럼 1.2초마다 빈 곳을 두드려 물결을 채운다
                    for (int k = 0; k < 40; k++)
                    {
                        Bot.TapGap(g, k * 7 + 3);
                        Settle(g, 1.2);
                    }
                    long r0 = g.Sim.TotalResonances, o0 = g.Sim.TotalOverlaps;
                    double s0 = g.Sim.StreakSum, e0 = g.Run.echoTotal, h0 = g.Perm.stoneHp;
                    int best = 0;
                    double sat = 0;
                    double dmg = 0;
                    for (int i = 0; i < 40 * 60; i++)
                    {
                        if (i % 90 == 0) Bot.TapGap(g, i);
                        g.Step();
                        best = Math.Max(best, g.Sim.BestStreakThisTick);
                        sat += g.Sim.Saturation();
                    }
                    long r = g.Sim.TotalResonances - r0;
                    dmg = g.StonePowerRate / Math.Max(1e-9, g.Run.rate);
                    double ov = (g.Sim.TotalOverlaps - o0) / (double)Math.Max(1, r), st = (g.Sim.StreakSum - s0) / Math.Max(1, r);
                    Settle(g, 20);
                    double off = 0;
                    for (int i = 0; i < 20 * 60; i++) { g.Step(); off += g.Sim.Saturation(); }
                    rows[pi] = ($"{name,-10}{sat / 2400,6:P0}{off / 1200,6:P0}{ov,6:F2}{st,6:F2}{best,5}{dmg,8:P0}{g.Layout.WidestGap,7:F2}{g.Layout.Lanes,5}");
                });
                foreach (var r in rows) Console.WriteLine(r);
            }
            return 0;
        }

        static void Settle(Game g, double seconds)
        {
            for (int i = 0; i < seconds * 60; i++) g.Step();
        }
    }
}
