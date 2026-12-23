using System;
using System.Collections.Generic;
using UnityEngine;
using Maengnori;
using Maengnori.Core;

/// <summary>화면 검증용. 원하는 단계의 상태를 만들어 곧바로 보여 준다.</summary>
public static class DebugState
{
    static SaveData Make(int act, int stones, int each, int nights, int stars)
    {
        var d = new SaveData();
        d.perm.act = act;
        d.perm.stones = stones;
        d.perm.nights = nights;
        d.perm.introSeen = true;
        d.perm.guide = 99;
        d.settings.effects = 2;
        d.stats.playSeconds = 600 * (act * 4 + stones + 1);
        int stage = Content.StageOf(act, stones);
        for (int t = 0; t < 5; t++) if (stage >= Content.Tones[t].Stage) d.run.lotus[t] = each;
        for (int i = 0; i < Content.Arts.Length; i++) if (stage >= Content.Arts[i].Stage) d.run.arts[i] = Math.Min(Content.Arts[i].Max, 2 + act * 2);
        for (int i = 0; i < 4; i++) if (stage >= Content.Instruments[i].Stage) d.run.instruments[i] = 2;
        var rng = new Rng((ulong)(act * 10 + stones + 3));
        for (int i = 0; i < Math.Min(nights, 20); i++)
        {
            float a = i * 2.4f, r = 0.35f + 0.55f * rng.NextFloat();
            d.perm.ghosts.Add(new GhostState { x = Mathf.Cos(a) * r, y = Mathf.Sin(a) * r, act = act, chain = 30 });
        }
        for (int i = 0; i < stars; i++) d.perm.stars[i] = 1;
        d.perm.afterglow = 500;
        d.perm.afterglowTotal = 1000;
        d.run.echo = Math.Pow(10, 4 + stage * 2.6);
        d.run.echoTotal = d.run.echo * 3;
        d.run.seconds = 60;
        d.run.rate = d.run.echo / 100;
        return d;
    }

    static void Go(int act, int stones, int each, int nights, PatternId pattern, int taps, float warm)
    {
        var h = GameHost.I;
        h.Replace(Make(act, stones, each, nights, nights));
        var g = h.Game;
        if (g.BrushUnlocked) g.ChoosePattern(pattern);
        g.Tick(0.3);
        g.Tick(0.3);
        if (!h.Started) h.Begin();
        h.Cam.Cut(Shot.Play, true);
        // 물결이 골고루 돌게 여러 자리를 두드린다
        int n = g.Sim.Count;
        for (int i = 0; i < taps; i++)
        {
            int j = n * i / Math.Max(1, taps);
            g.Tap(g.Sim.X[j], g.Sim.Y[j]);
            for (int k = 0; k < 4; k++) g.Tick(0.2);
        }
        for (float t = 0; t < warm; t += 0.2f) g.Tick(0.2);
    }

    public static string Crack()
    {
        Go(0, 2, 26, 1, PatternId.Embrace, 3, 2);
        var g = GameHost.I.Game;
        g.Perm.stoneHp = g.StoneMaxHp * 0.3;
        return "ok";
    }

    public static string Early() { Go(0, 0, 6, 0, PatternId.Scatter, 1, 0.4f); return "ok"; }
    public static string Act1() { Go(0, 2, 26, 1, PatternId.Embrace, 3, 6); return "ok"; }
    public static string Act2() { Go(1, 1, 60, 4, PatternId.BigRing, 5, 8); return "ok"; }
    public static string Act3() { Go(2, 2, 70, 8, PatternId.Rings, 8, 8); return "ok"; }
    public static string Act4() { Go(3, 3, 100, 12, PatternId.Spiral, 10, 10); return "ok"; }
    public static string Act5() { Go(4, 2, 150, 16, PatternId.Beads, 24, 10); return "ok"; }
    public static string Finale() { Go(5, 0, 170, 20, PatternId.Knot, 16, 10); return "ok"; }
}

/// <summary>가까이에서 찍기 위한 검증용 카메라.</summary>
public static class DebugCam
{
    static string Look(Vector3 from, Vector3 to, float fov, string path)
    {
        var h = GameHost.I;
        var go = new GameObject("dbg");
        var c = go.AddComponent<Camera>();
        c.CopyFrom(h.MainCamera);
        go.transform.position = from;
        go.transform.LookAt(to);
        c.fieldOfView = fov;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        var t = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        t.Apply();
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(go);
        UnityEngine.Object.DestroyImmediate(t);
        rt.Release();
        return "saved";
    }

    public static string Stone()
    {
        var p = GameHost.I.Stones.Position;
        return Look(p + new Vector3(1.6f, 2.0f, -4.6f), p + Vector3.up * 0.5f, 34, "Captures/stone.png");
    }

    public static string Hall() => Look(new Vector3(2.6f, 1.5f, -6.4f), new Vector3(0, 1.7f, 0), 40, "Captures/hall.png");
    public static string Flower()
    {
        var g = GameHost.I.Game;
        int best = 0;
        for (int i = 0; i < g.Sim.Count; i++) if (g.Sim.IsReady(i)) { best = i; break; }
        var p = new Vector3(g.Sim.X[best], 0.2f, g.Sim.Y[best]);
        return Look(p + new Vector3(0.6f, 1.3f, -2.6f), p, 40, "Captures/flower.png");
    }
}
