/// <summary>
/// 에디터에서 처음부터 해돋이까지 스스로 플레이한다. 규칙만 도는 시뮬레이터와 달리 화면, 이야기, 저장을 모두 거친다.
/// Tools/BalanceSim/Bot.cs와 합쳐 한 파일로 만들어 돌린다(AgentScripts/autoplay.sh).
/// </summary>
public static class AutoPlay
{
    static Maengnori.BalanceSim.Bot _bot;
    static EditorApplication.CallbackFunction _tick;
    static int _steps, _lastStage = -1, _lastBell = -1, _frames, _reloads;
    static double _nextReload, _started, _skipAt, _stuckSince;
    static string _stuckKey;
    static readonly string LogPath = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Captures", "autoplay.log");

    static void Log(string s) => File.AppendAllText(LogPath, s + "\n");

    public static string Begin(int stepsPerFrame, int profile, bool fresh)
    {
        if (!EditorApplication.isPlaying) return "플레이 중이 아니다";
        // Captures는 저장소에 없어 새로 받은 곳에는 폴더부터 만든다
        Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
        File.WriteAllText(LogPath, "");
        var h = GameHost.I;
        if (fresh)
        {
            h.Replace(new SaveData());
            h.Game.Perm.introSeen = false;
        }
        h.Game.Data.settings.master = 0;
        _steps = stepsPerFrame;
        Bind(profile);
        _nextReload = h.Game.Stats.playSeconds + 900;
        _started = EditorApplication.timeSinceStartup;
        _tick = Tick;
        EditorApplication.update += _tick;
        return "시작";
    }

    static int _profile;
    static void Bind(int profile)
    {
        _profile = profile;
        _bot = new Maengnori.BalanceSim.Bot(GameHost.I.Game, Maengnori.BalanceSim.Profile.All[profile]) { Log = Log };
    }

    /// <summary>봇이 고요를 고르면 규칙을 바로 부르지 않고 화면의 연출을 거친다.</summary>
    public static bool Still(float x, float y, int koan)
    {
        GameHost.I.Story.PlayStill(x, y, koan);
        return true;
    }

    static string Clock(double s) => $"{(int)(s / 3600)}:{(int)(s / 60) % 60:00}:{(int)s % 60:00}";

    static void End(string why)
    {
        EditorApplication.update -= _tick;
        Log($"끝: {why} · 실제 {EditorApplication.timeSinceStartup - _started:F0}초 · 프레임 {_frames} · 불러오기 {_reloads}번");
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || GameHost.I == null) { End("플레이가 멈췄다"); return; }
        try { Advance(); }
        catch (Exception e) { Log("예외: " + e); End("예외"); }
    }

    static void Advance()
    {
        _frames++;
        var h = GameHost.I;
        var g = h.Game;
        double now = EditorApplication.timeSinceStartup;

        // 같은 자리에 오래 머물면 막힌 것이다. 끝맺음은 원래 길다
        string key = $"{g.Stage}/{g.Perm.bell}/{g.Perm.nights}/{h.Story.Busy}/{h.Ui.AnyScreen}/{(int)(g.Stats.playSeconds / 60)}";
        if (key != _stuckKey) { _stuckKey = key; _stuckSince = now; }
        else if (now - _stuckSince > (g.Perm.finished ? 240 : 40)) { Log($"막힘: {key} {Clock(g.Stats.playSeconds)}"); End("막힘"); return; }

        if (!h.Started) { h.Begin(); return; }

        if (h.Ui.AnyScreen)
        {
            var ending = h.Ui.Ending;
            if (g.Perm.finished && ending.resolvedStyle.display != UnityEngine.UIElements.DisplayStyle.None)
            {
                Log($"끝맺음 카드 {Clock(g.Stats.playSeconds)} 밤 {g.Perm.nights}");
                End("해돋이");
                return;
            }
            if (!h.Ui.Still.Dismissable)
                typeof(Maengnori.UI.StillScreen).GetMethod("Go", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(h.Ui.Still, null);
            else h.Ui.Dismiss();
            return;
        }
        if (h.Story.Busy)
        {
            // 끝맺음은 넘기지 않고 본다
            if (!g.Perm.finished && now > _skipAt) { h.Story.Skip(); _skipAt = now + 0.35; }
            return;
        }
        if (g.Stage != _lastStage || g.Perm.bell != _lastBell)
        {
            _lastStage = g.Stage;
            _lastBell = g.Perm.bell;
            Log($"{Clock(g.Stats.playSeconds)} {g.Perm.act + 1}막 돌 {g.Perm.stones} 종 {g.Perm.bell} 밤 {g.Perm.nights} 연꽃 {g.TotalLotus} 초당 {Num.Format(g.Run.rate)} 길 {g.Pattern}");
        }
        if (g.Stats.playSeconds > _nextReload && !g.ActClearPending)
        {
            // 껐다 켠 것처럼 저장을 다시 불러온다
            _nextReload = g.Stats.playSeconds + 900;
            double echo = g.Run.echo, after = g.Perm.afterglow;
            int lotus = g.TotalLotus, stage = g.Stage;
            h.Save();
            h.Replace(SaveSystem.Load());
            g = h.Game;
            Bind(_profile);
            _reloads++;
            if (g.TotalLotus != lotus || g.Stage != stage || Math.Abs(g.Run.echo - echo) > echo * 1e-9 || Math.Abs(g.Perm.afterglow - after) > 1e-6)
                Log($"불러오기 어긋남: 연꽃 {lotus}->{g.TotalLotus} 자리 {stage}->{g.Stage} 울림 {echo}->{g.Run.echo}");
        }
        for (int i = 0; i < _steps; i++)
        {
            if (g.ActClearPending || g.Perm.finished || h.Story.Busy) break;
            int stage = g.Stage;
            g.Step();
            _bot.Step();
            if (g.Stage != stage) break;
        }
    }
}
