using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Maengnori
{
    /// <summary>검은 거울 같은 수면. 물 아래에서 올려다본 카메라로 비친 모습을 따로 그린다.</summary>
    public sealed class WaterView : MonoBehaviour
    {
        const int WaterLayer = 4; // Unity 기본 Water 레이어

        static readonly int IdReflect = Shader.PropertyToID("_ReflectTex"), IdPass = Shader.PropertyToID("_ReflectPass");
        static readonly int IdDeep = Shader.PropertyToID("_Deep"), IdShallow = Shader.PropertyToID("_Shallow");

        GameHost _host;
        Camera _main, _mirror;
        RenderTexture _rt;
        CommandBuffer _mips;
        Mesh _plane;
        Material _mat;
        MeshRenderer _renderer;

        public void Init(GameHost host, Camera main)
        {
            _host = host;
            _main = main;
            _mat = new Material(host.Art.water);
            _mips = new CommandBuffer { name = "Mirror Mips" };
            _plane = MeshKit.WaterPlane(420);
            var go = new GameObject("Water") { layer = WaterLayer };
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _plane;
            _renderer = go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _mat;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            var cam = new GameObject("Mirror Camera");
            cam.transform.SetParent(transform, false);
            _mirror = cam.AddComponent<Camera>();
            _mirror.enabled = true;
            _mirror.depth = main.depth - 10;
            _mirror.cullingMask = main.cullingMask & ~(1 << WaterLayer);
            _mirror.clearFlags = CameraClearFlags.SolidColor;
            _mirror.backgroundColor = Color.black;
            _mirror.allowMSAA = false;
            _mirror.useOcclusionCulling = false;
            var data = _mirror.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
            data.antialiasing = AntialiasingMode.None;
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            _mips?.Release();
        }

        void Begin(ScriptableRenderContext ctx, Camera cam)
        {
            bool mirror = cam == _mirror;
            Shader.SetGlobalFloat(IdPass, mirror ? 1 : 0);
            if (mirror) GL.invertCulling = true;
        }

        void End(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam != _mirror) return;
            GL.invertCulling = false;
            Shader.SetGlobalFloat(IdPass, 0);
            // 가까운 물에 비친 꽃을 번지게 하려고 작게 줄인 그림들을 만들어 둔다. 주 카메라보다 먼저 돈다
            _mips.Clear();
            _mips.GenerateMips(_rt);
            ctx.ExecuteCommandBuffer(_mips);
        }

        /// <summary>주 카메라가 자리를 잡은 뒤에 부른다.</summary>
        public void Draw(Color deep, Color shallow)
        {
            int w = Mathf.Max(64, _main.pixelWidth), h = Mathf.Max(64, _main.pixelHeight);
            float k = _host.Quality == 0 ? 0.35f : _host.Quality == 1 ? 0.5f : 0.75f;
            w = Mathf.RoundToInt(w * k);
            h = Mathf.RoundToInt(h * k);
            if (_rt == null || _rt.width != w || _rt.height != h)
            {
                _mirror.targetTexture = null;
                if (_rt != null) { _rt.Release(); Destroy(_rt); }
                _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
                    { name = "Mirror", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = true, autoGenerateMips = false };
                _rt.Create();
                _mirror.targetTexture = _rt;
                Shader.SetGlobalTexture(IdReflect, _rt);
            }
            var flip = Matrix4x4.Scale(new Vector3(1, -1, 1));
            Vector3 p = _main.transform.position;
            Vector3 f = _main.transform.forward, u = _main.transform.up;
            _mirror.transform.SetPositionAndRotation(new Vector3(p.x, -p.y, p.z), Quaternion.LookRotation(new Vector3(f.x, -f.y, f.z), new Vector3(-u.x, u.y, -u.z)));
            _mirror.fieldOfView = _main.fieldOfView;
            _mirror.nearClipPlane = _main.nearClipPlane;
            _mirror.farClipPlane = _main.farClipPlane;
            _mirror.worldToCameraMatrix = _main.worldToCameraMatrix * flip;
            _mirror.projectionMatrix = _main.projectionMatrix;
            _mat.SetColor(IdDeep, deep);
            _mat.SetColor(IdShallow, shallow);
        }
    }
}
