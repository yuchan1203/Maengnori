using UnityEditor;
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
}
