using UnityEditor;
using UnityEditor.Build.Reporting;

/// <summary>
/// 실행 파일을 만든다. 놀이를 끈 에디터에서 돌린다. 30초쯤 걸린다.
/// unity command "script run" --file AgentScripts/Build.cs --entry Build.Real --project-path .
/// </summary>
public static class Build
{
    static string Make(string to)
    {
        var s = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/_Game/Scenes/Main.unity" }, locationPathName = to, target = BuildTarget.StandaloneWindows64 }).summary;
        return s.result + " 오류 " + s.totalErrors + " " + s.totalTime.TotalSeconds.ToString("0") + "초 " + to;
    }

    /// <summary>놀 때 쓰는 실행 파일. 실제 기록(maengnori.json)을 읽고 쓴다.</summary>
    public static string Real() => Make("Builds/Windows/맥놀이.exe");

    /// <summary>확인용 실행 파일. 저장 폴더가 제품 이름으로 갈리므로 이름을 바꿔 만들면 실제 기록을 건드리지 않는다.</summary>
    public static string Check()
    {
        string was = PlayerSettings.productName;
        try
        {
            PlayerSettings.productName = "MaengnoriCheck";
            return Make("Builds/Check/check.exe");
        }
        finally
        {
            PlayerSettings.productName = was;
            AssetDatabase.SaveAssets();
        }
    }
}
