using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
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
            a.print = Mat("Print", "Print");
            a.print.SetTexture("_Noise", a.rub.GetTexture("_Noise"));
            a.print.SetTexture("_Ground", a.rubbing);
            a.panel = BuildPanel();
            a.audio = BuildAudio();
            a.style = AssetDatabase.LoadAssetAtPath<StyleSheet>(Root + "Art/UI/Maengnori.uss");
            EditorUtility.SetDirty(a);
            AssetDatabase.SaveAssets();
            return a;
        }

        // ─── 소리 ─────────────────────────────────────────────────────

        static AudioClip Clip(string name)
        {
            foreach (var ext in new[] { ".wav", ".ogg" })
            {
                string path = Root + "Audio/" + name + ext;
                if (!File.Exists(path)) continue;
                var im = (AudioImporter)AssetImporter.GetAtPath(path);
                bool loop = ext == ".ogg";
                var s = im.defaultSampleSettings;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.72f;
                // 긴 소리는 윈도우에서만 눌러 담은 채로 튼다. 웹은 따로 정할 수 없어 기본값을 따르는데,
                // 눌러 담은 채 되풀이하면 브라우저에 따라 이음매가 벌어진다. 그 대신 받을 것이 적게 더 세게 누른다
                var win = s;
                if (loop) s.quality = 0.5f;
                win.loadType = name == "dawn" || name == "title" ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
                if (!s.Equals(im.defaultSampleSettings) || loop && !win.Equals(im.GetOverrideSampleSettings("Standalone")))
                {
                    im.defaultSampleSettings = s;
                    if (loop) im.SetOverrideSampleSettings("Standalone", win);
                    im.loadInBackground = loop;
                    im.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            Debug.LogError("소리가 없습니다: " + name + ". Tools/AudioForge의 forge.py와 eleven.py를 먼저 돌리세요.");
            return null;
        }

        static AudioClip[] Clips(string prefix, params string[] names) => System.Array.ConvertAll(names, n => Clip(prefix + n));

        static AudioBank BuildAudio()
        {
            string path = Root + "Audio/AudioBank.asset";
            var b = AssetDatabase.LoadAssetAtPath<AudioBank>(path);
            if (b == null)
            {
                b = ScriptableObject.CreateInstance<AudioBank>();
                AssetDatabase.CreateAsset(b, path);
            }
            b.gung = Clips("gung_", "3", "4", "5");
            b.sang = Clips("sang_", "4", "5", "6");
            b.u = Clips("u_", "3", "4", "5");
            b.gak = Clips("gak_", "3", "4", "5");
            b.chi = Clips("chi_", "3", "4", "5");
            b.ghost = Clips("ghost_", "4", "5");
            b.tap = Clip("tap");
            b.heavy = Clip("heavy");
            b.charge = Clip("charge");
            b.stoneHit = Clip("stone_hit");
            b.stoneDull = Clips("stone_dull_", "1", "2", "3");
            b.stoneBreak = Clip("stone_break");
            b.stoneRise = Clip("stone_rise");
            b.feverStart = Clip("fever_start");
            b.bigBell = Clip("big_bell");
            b.windBell = Clip("wind_bell");
            b.cloudGong = Clip("cloud_gong");
            b.woodenFish = Clip("wooden_fish");
            b.koi = Clip("koi");
            b.drum = Clip("drum");
            b.thunder = Clips("thunder_", "1", "2", "3");
            b.silence = Clip("silence");
            b.still = Clip("still");
            b.starLit = Clip("star_lit");
            b.visitorCatch = Clip("visitor_catch");
            b.targetDone = Clip("target_done");
            b.enlightened = Clip("enlightened");
            b.visitors = Clips("visitor_", "crane", "moth", "swallow");
            b.targets = Clips("", "frost_spawn", "sprout_spawn");
            b.frostTouch = Clips("frost_touch_", "1", "2");
            b.sproutTouch = Clips("sprout_touch_", "1", "2");
            b.brush = Clips("brush_", "1", "2", "3");
            b.inkDab = Clips("ink_dab_", "1", "2", "3");
            b.brushUp = Clip("brush_up");
            b.brushDown = Clip("brush_down");
            b.loopClose = Clip("loop_close");
            b.scrollOpen = Clip("scroll_open");
            b.scrollClose = Clip("scroll_close");
            b.seasons = Clips("season_", "autumn", "winter", "spring", "summer", "last_night");
            b.pavilionRise = Clip("pavilion_rise");
            b.bellReady = Clip("bell_ready");
            b.song = Clips("song_", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14", "15");
            b.flute = Clips("flute_", "2", "1", "3", "4", "5", "6");
            b.boat = Clip("boat");
            b.page = Clip("page");
            b.peel = Clip("peel");
            b.broom = Clips("broom_", "1", "2", "3");
            b.earth = Clips("earth_", "1", "2");
            b.lap = Clips("lap_", "1", "2", "3");
            b.splash = Clips("splash_", "1", "2");
            b.collar = Clip("collar");
            b.plant = Clips("plant_", "1", "2", "3");
            b.uiHover = Clip("ui_hover");
            b.uiClick = Clip("ui_click");
            b.uiBuy = Clip("ui_buy");
            b.uiDeny = Clip("ui_deny");
            b.uiOpen = Clip("ui_open");
            b.uiClose = Clip("ui_close");
            b.achievement = Clip("achievement");
            b.unlock = Clip("unlock");
            string[] seasons = { "late_summer", "autumn", "winter", "spring", "summer", "last_night" };
            b.ambience = Clips("amb_", seasons);
            b.pads = Clips("pad_", seasons);
            b.title = Clip("title");
            b.feverLoop = Clip("fever_loop");
            b.rainLoop = Clip("rain_loop");
            b.dawn = Clip("dawn");
            b.morning = Clip("amb_dawn");
            EditorUtility.SetDirty(b);
            return b;
        }

        static PanelSettings BuildPanel()
        {
            string path = Root + "Art/UI/MaengnoriPanel.asset";
            var p = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(p, path);
            }
            p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Root + "Art/UI/Maengnori.tss");
            p.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            p.referenceResolution = new Vector2Int(1920, 1080);
            p.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            p.match = 0.5f;
            // 한글을 글자마다 끊지 않고 낱말에서 줄을 바꾼다
            string textPath = Root + "Art/UI/MaengnoriText.asset";
            var text = AssetDatabase.LoadAssetAtPath<PanelTextSettings>(textPath);
            if (text == null)
            {
                text = ScriptableObject.CreateInstance<PanelTextSettings>();
                AssetDatabase.CreateAsset(text, textPath);
            }
            text.lineBreakingRules ??= new UnityEngine.TextCore.Text.UnicodeLineBreakingRules();
            text.lineBreakingRules.useModernHangulLineBreakingRules = true;
            EditorUtility.SetDirty(text);
            p.textSettings = text;
            EditorUtility.SetDirty(p);
            return p;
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
