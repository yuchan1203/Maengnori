using System.Collections;
using System.IO;
using UnityEngine;
using Maengnori;
using Maengnori.Core;

public static class Strip
{
    static IEnumerator Take(string name, float[] at, System.Action act, Vector3 look, int half)
    {
        yield return new WaitForEndOfFrame();
        act();
        float t0 = Time.unscaledTime;
        for (int i = 0; i < at.Length; i++)
        {
            while (Time.unscaledTime - t0 < at[i]) yield return null;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            Vector2 p = GameHost.I.Cam.LakeToScreen(look);
            int w = half * 2, h = half * 2;
            int x = Mathf.Clamp((int)p.x - half, 0, tex.width - w), y = Mathf.Clamp((int)p.y - half, 0, tex.height - h);
            var c = new Texture2D(w, h, TextureFormat.RGB24, false);
            c.SetPixels(tex.GetPixels(x, y, w, h));
            c.Apply();
            File.WriteAllBytes("Captures/strip_" + name + i + ".png", c.EncodeToPNG());
            Object.Destroy(tex); Object.Destroy(c);
        }
        Debug.Log("strip " + name);
    }

    static readonly float[] Times = { 0.02f, 0.14f, 0.3f, 0.55f, 0.95f };

    public static string Tap()
    {
        var g = GameHost.I.Game;
        var p = new Vector3(g.Sim.X[2], 0, g.Sim.Y[2]);
        GameHost.I.StartCoroutine(Take("tap", Times, () => g.Tap(p.x, p.z), p, 240));
        return "ok";
    }

    public static string Heavy()
    {
        var g = GameHost.I.Game;
        var p = new Vector3(0.45f * g.LakeRadius, 0, -0.35f * g.LakeRadius);
        GameHost.I.StartCoroutine(Take("heavy", Times, () => g.Heavy(p.x, p.z, 1), p, 330));
        return "ok";
    }

    public static string Ice()
    {
        var g = GameHost.I.Game;
        g.Run.targets.Clear();
        g.Run.targets.Add(new SeasonTargetState { x = 0.35f, y = -0.45f, need = 100, got = 88, kind = 0 });
        var p = new Vector3(0.35f * g.LakeRadius, 0, -0.45f * g.LakeRadius);
        GameHost.I.StartCoroutine(Take("ice", Times, () => { for (int i = 0; i < 4; i++) g.Tap(p.x, p.z); }, p, 240));
        return "ok";
    }
}
