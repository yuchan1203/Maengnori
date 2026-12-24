using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class ProjectSetup
{
    public static string Run()
    {
        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        var so = new SerializedObject(rp);
        so.FindProperty("m_MSAA").intValue = 4;
        so.FindProperty("m_RequireDepthTexture").boolValue = false;
        so.FindProperty("m_RequireOpaqueTexture").boolValue = false;
        so.FindProperty("m_MainLightShadowsSupported").boolValue = false;
        so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false;
        so.FindProperty("m_GPUResidentDrawerMode").intValue = 0;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(rp);
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset"))
            if (o is ScriptableRendererFeature f) { f.SetActive(false); EditorUtility.SetDirty(f); }

        PlayerSettings.companyName = "Maengnori";
        PlayerSettings.productName = "맥놀이";
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SplashScreen.showUnityLogo = PlayerSettings.SplashScreen.showUnityLogo;
        AssetDatabase.SaveAssets();
        return "ok msaa=" + rp.msaaSampleCount;
    }

    /// <summary>실행 파일의 이름표. 아이콘, 버전, 한 번에 하나만 실행, 시작 로고 끄기.</summary>
    public static string Player()
    {
        const string path = "Assets/_Game/Art/Icon/icon.png";
        AssetDatabase.ImportAsset(path);
        var im = (TextureImporter)AssetImporter.GetAtPath(path);
        im.textureType = TextureImporterType.Default;
        im.alphaIsTransparency = true;
        im.mipmapEnabled = false;
        im.npotScale = TextureImporterNPOTScale.None;
        im.textureCompression = TextureImporterCompression.Uncompressed;
        im.maxTextureSize = 1024;
        im.SaveAndReimport();
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var target = UnityEditor.Build.NamedBuildTarget.Standalone;
        var icons = new Texture2D[PlayerSettings.GetIconSizes(target, IconKind.Any).Length];
        for (int i = 0; i < icons.Length; i++) icons[i] = icon;
        PlayerSettings.SetIcons(target, icons, IconKind.Any);
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.forceSingleInstance = true;
        PlayerSettings.SplashScreen.show = false;
        AssetDatabase.SaveAssets();
        return "아이콘 " + icons.Length + "칸 버전 " + PlayerSettings.bundleVersion + " 로고 " + PlayerSettings.SplashScreen.show;
    }

    /// <summary>
    /// 웹 빌드의 설정. 어느 서버에 올려도 돌아야 하므로 압축을 놀이 쪽에서 풀고,
    /// 새로 올렸을 때 브라우저에 남은 옛 파일과 섞이지 않게 파일 이름을 내용에서 짓는다.
    /// </summary>
    public static string Web()
    {
        PlayerSettings.WebGL.template = "PROJECT:Maengnori";
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.nameFilesAsHashes = true;
        PlayerSettings.WebGL.wasm2023 = true;
        // 받는 크기를 줄이려고 쓰지 않는 코드를 더 걷어 낸다
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
        AssetDatabase.SaveAssets();
        return PlayerSettings.WebGL.template + " 압축 " + PlayerSettings.WebGL.compressionFormat;
    }
}
