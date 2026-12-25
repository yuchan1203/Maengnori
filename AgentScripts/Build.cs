using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

/// <summary>
/// 실행 파일을 만든다. 놀이를 끈 에디터에서 돌린다. 30초쯤 걸린다.
/// unity command "script run" --file AgentScripts/Build.cs --entry Build.Real --project-path .
/// </summary>
public static class Build
{
    static string Make(string to, BuildTarget target = BuildTarget.StandaloneWindows64)
    {
        var s = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/_Game/Scenes/Main.unity" }, locationPathName = to, target = target }).summary;
        return s.result + " 오류 " + s.totalErrors + " " + s.totalTime.TotalSeconds.ToString("0") + "초 " + to;
    }

    /// <summary>놀 때 쓰는 실행 파일. 실제 기록(maengnori.json)을 읽고 쓴다.</summary>
    public static string Real() => Make("Builds/Windows/맥놀이.exe") + Samples("Builds/Windows");

    /// <summary>
    /// 끝까지 논 저장으로 여는 바로가기를 곁에 둔다. 누를 때마다 사본을 만들어 -save로 넘기므로 실제 기록과 견본은 그대로다.
    /// 저장은 BalanceSim의 sample로 만든다.
    /// </summary>
    static string Samples(string folder)
    {
        string to = Path.Combine(folder, "둘러보기");
        Directory.CreateDirectory(to);
        foreach (string f in Directory.GetFiles("Tools/Samples")) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
        return ", 둘러보기 " + Directory.GetFiles(to).Length + "개";
    }

    /// <summary>확인용 실행 파일. 저장 폴더가 제품 이름으로 갈리므로 이름을 바꿔 만들면 실제 기록을 건드리지 않는다.</summary>
    public static string Check()
    {
        string was = PlayerSettings.productName;
        try
        {
            PlayerSettings.productName = "MaengnoriCheck";
            return Make("Builds/Check/check.exe") + Samples("Builds/Check");
        }
        finally
        {
            PlayerSettings.productName = was;
            AssetDatabase.SaveAssets();
        }
    }

    /// <summary>
    /// 웹에 올릴 파일. Builds/Web에 남고, 그것을 묶은 압축 파일과 여는 바로가기가 곁에 생긴다.
    /// 오래 걸리므로 부른 쪽을 먼저 돌려보내고 짓는다. 그동안 에디터가 멎고, 끝나면 Builds/web.txt에 결과가 적힌다.
    /// </summary>
    public static string Web()
    {
        const string to = "Builds/Web", note = "Builds/web.txt";
        File.Delete(note);
        EditorApplication.delayCall += () =>
        {
            string said;
            var was = UnityEditor.WebGL.UserBuildSettings.codeOptimization;
            try
            {
                // 파일 이름이 내용에 따라 달라지므로, 비우지 않으면 지난 것이 쌓인다
                if (Directory.Exists(to)) Directory.Delete(to, true);
                // 한 프레임의 셈은 4ms쯤이다. 빠르기보다 받는 크기를 줄인다
                UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.DiskSize;
                said = Make(to, BuildTarget.WebGL);
                if (File.Exists(to + "/index.html")) said += " " + Pack();
            }
            catch (Exception e)
            {
                said = e.ToString();
            }
            // 저장소에 남지 않는 이 컴퓨터의 설정이라 되돌리고, 웹에 머문 에디터도 데려온다
            UnityEditor.WebGL.UserBuildSettings.codeOptimization = was;
            EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone, BuildTarget.StandaloneWindows64);
            said += " 활성 " + EditorUserBuildSettings.activeBuildTarget;
            File.WriteAllText(note, said);
        };
        return "짓기 시작한다. 끝나면 " + note + "에 적힌다";
    }

    /// <summary>itch.io에 올릴 압축 파일과, 이 컴퓨터에서 바로 열어 보는 바로가기를 Builds에 둔다. index.html이 압축 파일의 맨 바깥에 있어야 한다.</summary>
    public static string Pack()
    {
        const string from = "Builds/Web", to = "Builds/maengnori-web.zip";
        File.Delete(to);
        // 이 스크립트에서는 압축하는 라이브러리를 부를 수 없다. 윈도우에 들어 있는 tar가 zip도 만든다
        string what = string.Join(" ", Array.ConvertAll(Directory.GetFileSystemEntries(from), Path.GetFileName));
        var way = new System.Diagnostics.ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "tar.exe"), "-a -cf " + to + " -C " + from + " " + what) { UseShellExecute = false, CreateNoWindow = true };
        using (var tar = System.Diagnostics.Process.Start(way)) tar.WaitForExit();
        foreach (string f in Directory.GetFiles("Tools/Web")) File.Copy(f, Path.Combine("Builds", Path.GetFileName(f)), true);
        return to + " " + (new FileInfo(to).Length / 1048576f).ToString("0.0") + "MB";
    }
}
