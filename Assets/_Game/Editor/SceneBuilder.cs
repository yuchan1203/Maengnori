using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;

namespace Maengnori.EditorTools
{
    /// <summary>재질과 후처리, 씬을 코드로 만든다. 여러 번 불러도 같은 결과가 된다.</summary>
    public static class SceneBuilder
    {
        const string Root = "Assets/_Game/";
        const string ScenePath = Root + "Scenes/Main.unity";
        const string LibraryPath = Root + "Art/ArtLibrary.asset";
        const string ProfilePath = Root + "Art/NightVolume.asset";

        [MenuItem("맥놀이/씬 다시 만들기")]
        public static void Build()
        {
            var art = BuildLibrary();
            var profile = BuildProfile();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Ink;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 700;
            cam.fieldOfView = 34;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            camGo.transform.position = new Vector3(0, 14, -20);
            camGo.transform.rotation = Quaternion.Euler(36, 0, 0);
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;
            data.dithering = true;
            data.renderShadows = false;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();

            var vol = new GameObject("Night Volume").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;

            var host = new GameObject("Maengnori").AddComponent<GameHost>();
            host.Art = art;
            host.MainCamera = cam;
            host.Volume = vol;

            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Palette.Navy;
            RenderSettings.reflectionIntensity = 0;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("씬을 만들었습니다: " + ScenePath);
        }

        static Material Mat(string shader, string name)
        {
            string path = Root + "Art/Materials/" + name + ".mat";
            var s = Shader.Find("Maengnori/" + shader);
            if (s == null) throw new System.Exception("셰이더가 없습니다: " + shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = s;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static ArtLibrary BuildLibrary()
        {
            Directory.CreateDirectory(Root + "Art/Materials");
            var a = AssetDatabase.LoadAssetAtPath<ArtLibrary>(LibraryPath);
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<ArtLibrary>();
                AssetDatabase.CreateAsset(a, LibraryPath);
            }
            a.lotus = Mat("Lotus", "Lotus");
            a.pad = Mat("LotusPad", "LotusPad");
            a.ring = Mat("SurfaceRing", "SurfaceRing");
            a.decal = Mat("SurfaceDecal", "SurfaceDecal");
            a.path = Mat("SurfacePath", "SurfacePath");
            a.glow = Mat("GlowSplat", "GlowSplat");
            a.water = Mat("Water", "Water");
            a.water.SetFloat("_Mirror", 0.52f);
            a.sky = Mat("Sky", "Sky");
            a.mountainNear = Mat("Mountain", "MountainNear");
            a.mountainMid = Mat("Mountain", "MountainMid");
            a.mountainFar = Mat("Mountain", "MountainFar");
            a.mountainNear.SetFloat("_Far", 0.10f);
            a.mountainMid.SetFloat("_Far", 0.55f);
            a.mountainFar.SetFloat("_Far", 1f);
            a.mountainFar.renderQueue = 2890;
            a.mountainMid.renderQueue = 2895;
            a.mountainNear.renderQueue = 2900;
            a.islet = Mat("Mountain", "Islet");
            a.islet.SetFloat("_Far", 0f);
            a.islet.SetFloat("_Low", 0.42f);
            a.islet.SetFloat("_Tree", 0.12f);
            a.islet.SetFloat("_Foot", 0.55f);
            a.islet.SetFloat("_Rim", 0.25f);
            a.islet.SetFloat("_ZW", 0f);
            a.islet.renderQueue = 2960;
            a.mountainNear.SetFloat("_Tree", 0.75f);
            a.mountainMid.SetFloat("_Tree", 0.9f);
            a.mountainFar.SetFloat("_Tree", 0.8f);
            a.solid = Mat("Solid", "Solid");
            a.stone = Mat("Stone", "Stone");
            a.creature = Mat("Creature", "Creature");
            a.lantern = Mat("Lantern", "Lantern");
            a.ambience = Mat("Ambience", "Ambience");
            a.mote = Mat("Mote", "Mote");
            EditorUtility.SetDirty(a);
            AssetDatabase.SaveAssets();
            return a;
        }

        static T Override<T>(VolumeProfile p) where T : VolumeComponent
        {
            if (!p.TryGet(out T c))
            {
                c = p.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, p);
            }
            c.active = true;
            return c;
        }

        static VolumeProfile BuildProfile()
        {
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(p, ProfilePath);
            }
            var tone = Override<Tonemapping>(p);
            tone.mode.Override(TonemappingMode.Neutral);
            var bloom = Override<Bloom>(p);
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(0.9f);
            bloom.scatter.Override(0.66f);
            bloom.clamp.Override(14f);
            bloom.tint.Override(new Color(1f, 0.96f, 0.90f));
            bloom.highQualityFiltering.Override(true);
            var color = Override<ColorAdjustments>(p);
            color.postExposure.Override(0.18f);
            color.contrast.Override(10f);
            color.saturation.Override(6f);
            var white = Override<WhiteBalance>(p);
            white.temperature.Override(0f);
            white.tint.Override(0f);
            var vig = Override<Vignette>(p);
            vig.color.Override(Palette.Ink * 0.5f);
            vig.intensity.Override(0.30f);
            vig.smoothness.Override(0.55f);
            var chroma = Override<ChromaticAberration>(p);
            chroma.intensity.Override(0f);
            var grain = Override<FilmGrain>(p);
            grain.type.Override(FilmGrainLookup.Thin2);
            grain.intensity.Override(0.16f);
            grain.response.Override(0.75f);
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        /// <summary>셰이더가 실제로 컴파일되는지 묻는다. 콘솔에는 그릴 때까지 오류가 나오지 않는다.</summary>
        public static string ShaderReport()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var guid in AssetDatabase.FindAssets("t:Shader", new[] { Root + "Art/Shaders" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var s = AssetDatabase.LoadAssetAtPath<Shader>(path);
                var m = ShaderUtil.GetShaderMessages(s);
                sb.Append(Path.GetFileName(path)).Append(": ").Append(m.Length).Append('\n');
                foreach (var x in m) sb.Append("  ").Append(x.severity).Append(' ').Append(x.line).Append(": ").Append(x.message).Append(' ').Append(x.messageDetails).Append('\n');
            }
            return sb.ToString();
        }
    }
}
