using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using Maengnori.UI;

namespace Maengnori
{
    /// <summary>
    /// 지금 보이는 호수를 글자 없이 다시 그려 탁본 한 장으로 뜬다. 종이의 여백과 이름, 낙관은 화면 밖의 판에 짜서 한 그림으로 모은다.
    /// 보이는 것과 파일로 남는 것이 같은 그림이다.
    /// </summary>
    public sealed class Printer : MonoBehaviour
    {
        /// <summary>종이의 크기(점). 그림은 두 배로 촘촘하다.</summary>
        public const int Wide = 1200, High = 800;
        const int Fine = 2, InkWide = 950, InkHigh = 720;

        static readonly int IdCrop = Shader.PropertyToID("_Crop"), IdSize = Shader.PropertyToID("_Size"), IdSeed = Shader.PropertyToID("_Seed");

        GameHost _host;
        RenderTexture _ink;
        PanelSettings _panel;
        GameObject _board;
        bool _want;
        Task<bool> _work;

        /// <summary>다 짠 종이 한 장.</summary>
        public RenderTexture Page { get; private set; }

        public void Init(GameHost host) => _host = host;

        /// <summary>이번 프레임에 그린 호수를 뜬다.</summary>
        /// <param name="season">붓으로 크게 적는 이름.</param>
        /// <param name="when">그 아래에 내려 적는 때.</param>
        public void Take(string season, string when)
        {
            Drop();
            Page = new RenderTexture(Wide * Fine, High * Fine, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Print Page" };
            _ink = new RenderTexture(InkWide * Fine, InkHigh * Fine, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Print Ink" };
            Page.Create();
            _ink.Create();
            _panel = Instantiate(_host.Art.panel);
            _panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            _panel.scale = Fine;
            _panel.targetTexture = Page;
            _panel.clearColor = true;
            _panel.colorClearValue = Palette.Leaf;
            // 화면 밖의 판이라 손이 닿지 않는다
            _panel.SetScreenToPanelSpaceFunction(_ => new Vector2(float.NaN, float.NaN));
            _board = new GameObject("Print Board");
            _board.transform.SetParent(transform, false);
            var doc = _board.AddComponent<UIDocument>();
            doc.panelSettings = _panel;
            var root = doc.rootVisualElement;
            root.styleSheets.Add(_host.Art.style);
            root.Add(new PrintPage(_ink, season, when));
            _want = true;
        }

        /// <summary>호수를 다 그려 놓은 뒤에 부른다.</summary>
        public void Shoot()
        {
            if (!_want) return;
            _want = false;
            var cam = _host.MainCamera;
            int h = InkHigh * Fine, w = Mathf.RoundToInt(h * cam.aspect);
            // 물에 비친 모습이 화면의 비율로 그려져 있으므로, 같은 비율로 그린 다음 가운데를 떠낸다
            var raw = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            var view = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear };
            var was = cam.targetTexture;
            // 호수를 성기게 그리는 설정이어도 종이에는 촘촘하게 뜬다
            var rp = UniversalRenderPipeline.asset;
            float scale = rp.renderScale;
            int samples = rp.msaaSampleCount;
            rp.renderScale = 1;
            rp.msaaSampleCount = 4;
            cam.targetTexture = raw;
            cam.Render();
            cam.targetTexture = was;
            rp.renderScale = scale;
            rp.msaaSampleCount = samples;
            Graphics.Blit(raw, view);
            view.GenerateMips();
            var mat = _host.Art.print;
            float share = Mathf.Min(1, InkWide * Fine / (float)w);
            mat.SetVector(IdCrop, new Vector4(share, 1, (1 - share) * 0.5f, 0));
            mat.SetVector(IdSize, new Vector4(InkWide * Fine, h, 0, 0));
            mat.SetFloat(IdSeed, UnityEngine.Random.value);
            Graphics.Blit(view, _ink, mat);
            RenderTexture.ReleaseTemporary(raw);
            view.Release();
            Destroy(view);
        }

        /// <summary>
        /// 한 장을 사진 폴더에 적는다. 적는 일은 뒤에서 하고 <see cref="Kept"/>로 알린다. 앞의 장을 아직 적고 있으면 받지 않는다.
        /// 웹에서는 브라우저가 내려받게 한다. 거기에는 뒤에서 일할 손이 없어 압축도 브라우저에 맡긴다.
        /// </summary>
        public bool Keep()
        {
            if (Page == null || _work != null) return false;
            var was = RenderTexture.active;
            RenderTexture.active = Page;
            var t = new Texture2D(Page.width, Page.height, Web.On ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, Page.width, Page.height), 0, 0, false);
            RenderTexture.active = was;
            byte[] raw = t.GetRawTextureData();
            var format = t.graphicsFormat;
            uint w = (uint)t.width, h = (uint)t.height;
            Destroy(t);
            string folder = Path.Combine(Folder, Words.Title), name = Words.Title + " " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + ".png";
            if (Web.On)
            {
                _work = Task.FromResult(Web.Give(name, raw, (int)w, (int)h));
                return true;
            }
            _work = Task.Run(() =>
            {
                try
                {
                    byte[] png = ImageConversion.EncodeArrayToPNG(raw, format, w, h);
                    Directory.CreateDirectory(folder);
                    File.WriteAllBytes(Path.Combine(folder, name), png);
                    return true;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("탁본을 적지 못했습니다: " + e.Message);
                    return false;
                }
            });
            return true;
        }

        /// <summary>에디터에서 시험하는 동안에는 사용자의 사진 폴더에 남기지 않는다.</summary>
        static string Folder =>
#if UNITY_EDITOR
            Path.GetFullPath("Captures");
#else
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
#endif

        /// <summary>적는 일이 끝났으면 한 번만 잘되었는지를 알린다.</summary>
        public bool Kept(out bool done)
        {
            done = false;
            if (_work == null || !_work.IsCompleted) return false;
            done = _work.Status == TaskStatus.RanToCompletion && _work.Result;
            _work = null;
            return true;
        }

        /// <summary>다 본 종이를 치운다.</summary>
        public void Drop()
        {
            _want = false;
            if (_board != null) Destroy(_board);
            if (_panel != null) Destroy(_panel);
            foreach (var t in new[] { Page, _ink })
            {
                if (t == null) continue;
                t.Release();
                Destroy(t);
            }
            _board = null;
            _panel = null;
            Page = _ink = null;
        }

        void OnDestroy() => Drop();
    }
}
