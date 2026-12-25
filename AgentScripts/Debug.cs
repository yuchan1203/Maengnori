using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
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
        d.perm.guide = -1;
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
        h.Story.StopAll();
        while (h.Game.Events.TryPop(out _)) { }
        h.Ui.Close();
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

    /// <summary>찾아온 이를 가까이에서. 그림은 Captures/guest.png에 남는다.</summary>
    public static string Guest()
    {
        var g = GameHost.I.Game;
        var p = new Vector3(g.Guest.X, 0, g.Guest.Y);
        float s = g.BoatScale;
        return Look(p + new Vector3(0, 5.2f, -7.2f) * s, p + Vector3.up * 0.4f * s, 42, "Captures/guest.png");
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

/// <summary>창을 하나씩 열어 본다.</summary>
public static class DebugUi
{
    static Maengnori.UI.GameUi U => GameHost.I.Ui;
    public static string Still() { U.Close(); U.Open(U.Still); return "ok"; }
    public static string Sky() { U.Close(); U.Open(U.Sky); return "ok"; }
    public static string Feats() { U.Close(); U.Open(U.Feats); return "ok"; }
    public static string Settings() { U.Close(); U.Open(U.Settings); return "ok"; }
    public static string Ending() { U.Close(); U.Open(U.Ending); return "ok"; }
    public static string Brush() { U.Close(); GameHost.I.Input.ToggleBrush(); return "brush " + GameHost.I.Input.BrushOn; }
    /// <summary>모양 이름으로 찾은 요소에 손을 댄 것처럼 쪽지를 띄운다. n이 음수면 뗀다.</summary>
    public static string Hover(string cls, int n)
    {
        var all = U.Root.Query<VisualElement>(className: cls).ToList();
        if (n < 0) { foreach (var e in all) Send<PointerLeaveEvent>(e); return "off"; }
        if (n >= all.Count) return cls + " " + all.Count;
        Send<PointerEnterEvent>(all[n]);
        return cls + " " + n + " / " + all.Count;
    }

    public static void Send<T>(VisualElement to) where T : PointerEventBase<T>, new()
    {
        using (var e = PointerEventBase<T>.GetPooled())
        {
            e.target = to;
            to.SendEvent(e);
        }
    }

    public static string None() { U.Close(); GameHost.I.Input.EndBrush(); return "ok"; }
}

/// <summary>연출 장면을 일으킨다.</summary>
public static class DebugStory
{
    static Game G => GameHost.I.Game;

    static string Hit()
    {
        // 피해를 주는 규칙을 그대로 불러 돌을 한 번에 깬다
        typeof(Game).GetMethod("DamageStone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Invoke(G, new object[] { G.StoneMaxHp * 2, 1, 1 });
        return "stones " + G.Perm.stones + " pending " + G.ActClearPending;
    }

    public static string Break() => Hit();
    /// <summary>막의 마지막 돌을 깨 계절이 바뀌는 연출을 일으킨다.</summary>
    public static string Clear()
    {
        G.Perm.stones = 3;
        G.Perm.stoneHp = G.StoneMaxHp;
        G.MarkDirty();
        G.ChoosePattern(G.Pattern);
        GameHost.I.StartCoroutine(Later());
        return "ok";
    }

    static System.Collections.IEnumerator Later()
    {
        yield return new WaitForSecondsRealtime(0.5f);
        Hit();
    }
    public static string NextAct()
    {
        var u = GameHost.I.Ui;
        if (!u.AnyScreen) return "no screen";
        typeof(Maengnori.UI.StillScreen).GetMethod("Go", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(u.Still, null);
        return "ok";
    }
    public static string Bell()
    {
        G.Run.echo = G.BellCost * 1.01;
        return "rang " + G.RingBell() + " " + G.Perm.bell;
    }
    public static string LastBell()
    {
        G.Perm.bell = 32;
        G.Run.echo = G.BellCost * 1.01;
        return "rang " + G.RingBell() + " " + G.Perm.bell;
    }
    public static string Still() { GameHost.I.Story.PlayStill(3, 2, 1); return "ok"; }
    public static string Intro() { GameHost.I.Story.PlayIntro(); return "ok"; }
    public static string Skip() { GameHost.I.Story.Skip(); return "ok"; }
}

/// <summary>손으로 두드리는 일을 흉내 낸다.</summary>
public static class DebugPlay
{
    static Game G => GameHost.I.Game;

    static System.Collections.IEnumerator Taps(float seconds, float every, bool heavy)
    {
        var s = G.Sim;
        int k = 0;
        for (float t = 0; t < seconds; t += every)
        {
            int j = (k++ * 37) % Mathf.Max(1, s.Count);
            if (heavy && k % 6 == 0 && G.Run.breath >= 1) G.Heavy(s.X[j], s.Y[j], 1);
            else G.Tap(s.X[j], s.Y[j]);
            yield return new WaitForSecondsRealtime(every);
        }
    }

    public static string Tap() { GameHost.I.StartCoroutine(Taps(12, 0.45f, false)); return "ok"; }
    public static string Heavy() { GameHost.I.StartCoroutine(Taps(12, 0.45f, true)); return "ok"; }
    public static string Fever() { G.Run.pulse = 3; return "fever " + G.ReleasePulse(); }
}
