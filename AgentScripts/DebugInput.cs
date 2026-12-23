using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori;
using Maengnori.Core;

/// <summary>입력을 흉내 낼 때 누를 자리를 화면 좌표(왼쪽 아래가 0)로 알려 준다.</summary>
public static class DebugInput
{
    static VisualElement Root => Object.FindFirstObjectByType<UIDocument>().rootVisualElement;

    static string At(VisualElement e)
    {
        var r = Root.panel.visualTree.layout;
        var c = e.worldBound.center;
        return $"{c.x / r.width * Screen.width:F0} {Screen.height - c.y / r.height * Screen.height:F0}";
    }

    static bool Seen(VisualElement e)
    {
        if (e.worldBound.width < 1 || e.worldBound.height < 1) return false;
        for (var p = e; p != null; p = p.parent)
            if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.opacity < 0.05f || p.resolvedStyle.visibility == Visibility.Hidden) return false;
        return true;
    }

    /// <summary>보이는 글자 모두와 그 자리.</summary>
    public static string Texts()
    {
        var sb = new StringBuilder($"screen {Screen.width}x{Screen.height}\n");
        Root.Query<TextElement>().ForEach(t =>
        {
            if (!string.IsNullOrWhiteSpace(t.text) && Seen(t)) sb.AppendLine($"{At(t)} | {t.text.Replace("\n", "/")}");
        });
        return sb.ToString();
    }

    /// <summary>가장 앞의 연꽃 다섯 송이와 침묵석, 호수 중심의 자리.</summary>
    public static string Lake()
    {
        var h = GameHost.I;
        var sb = new StringBuilder($"screen {Screen.width}x{Screen.height} echo {h.Game.Run.echo:F1} lotus {h.Game.TotalLotus} shot {h.Cam.Current} brush {h.Cam.Plan}\n");
        for (int i = 0; i < Mathf.Min(6, h.Game.Sim.Count); i++)
        {
            var p = h.Cam.LakeToScreen(new Vector3(h.Game.Sim.X[i], 0, h.Game.Sim.Y[i]));
            sb.AppendLine($"lotus{i} {p.x:F0} {p.y:F0}");
        }
        if (h.Game.StoneActive)
        {
            var s = h.Game.StonePosition(h.Game.Perm.stones);
            var p = h.Cam.LakeToScreen(new Vector3(s.x, 0, s.y));
            sb.AppendLine($"stone {p.x:F0} {p.y:F0}");
        }
        for (int k = 0; k < 24; k++)
        {
            float a = k * Mathf.PI * 2 / 24, r = h.Game.LakeRadius * 0.62f;
            var p = h.Cam.LakeToScreen(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
            sb.Append($"ring{k} {p.x:F0} {p.y:F0}; ");
        }
        return sb.ToString();
    }

    public static string State()
    {
        var g = GameHost.I.Game;
        return $"echo {g.Run.echo:F1} total {g.Run.echoTotal:F1} rate {g.Run.rate:F2} taps {g.Stats.taps} heavies {g.Stats.heavies} lotus {string.Join(",", g.Run.lotus)} arts {string.Join(",", g.Run.arts)} act {g.Perm.act} stones {g.Perm.stones} guide {g.Perm.guide} pattern {g.Perm.pattern} strokes {g.Perm.strokes.Count} nights {g.Perm.nights} afterglow {g.Perm.afterglow:F1} fever {g.Run.feverLeft:F1} pulse {g.Run.pulse:F2} intro {g.Perm.introSeen} play {g.Stats.playSeconds:F1}";
    }
}
