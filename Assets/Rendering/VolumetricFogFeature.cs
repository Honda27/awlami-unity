// VolumetricFogFeature.cs — يشغّل الـVolumetricFog.shader كـScriptableRendererFeature
// في URP 2022.3: بيمسك نسخة من الصورة قبل الـpost-processing، يمشي الضباب عليها،
// ويرجّعها. عدد الخطوات قابل للضبط من الـInspector عشان تكلفة الفريم تتحكم فيها.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class VolumetricFogFeature : ScriptableRendererFeature
{
    [System.Serializable]
    public class Settings
    {
        public Color color = new Color(0.78f, 0.72f, 0.60f, 1f);
        public float density = 0.030f;
        public float heightFalloff = 0.35f;
        public float fogBaseY = 0f;
        public float maxDistance = 90f;
        [Range(4, 48)] public int steps = 16;
        public RenderPassEvent when = RenderPassEvent.BeforeRenderingPostProcessing;
    }

    public Settings settings = new Settings();
    Material mat;
    FogPass pass;

    public override void Create()
    {
        var sh = Shader.Find("Awlamy/VolumetricFog");
        if (sh == null) { Debug.Log("VFX_FOG missing_shader"); return; }
        mat = CoreUtils.CreateEngineMaterial(sh);
        pass = new FogPass(mat, settings) { renderPassEvent = settings.when };
        Debug.Log("VFX_FOG created steps=" + settings.steps + " density=" + settings.density.ToString("0.000"));
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
    {
        if (mat == null || pass == null) return;
        if (data.cameraData.cameraType != CameraType.Game && data.cameraData.cameraType != CameraType.SceneView) return;
        renderer.EnqueuePass(pass);
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(mat);
    }

    class FogPass : ScriptableRenderPass
    {
        readonly Material mat;
        readonly Settings s;
        RTHandle tmp;

        public FogPass(Material m, Settings st) { mat = m; s = st; ConfigureInput(ScriptableRenderPassInput.Depth); }

        public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData data)
        {
            var desc = data.cameraData.cameraTargetDescriptor;
            desc.depthBufferBits = 0;
            RenderingUtils.ReAllocateIfNeeded(ref tmp, desc, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_VolumetricFogTmp");
        }

        public override void Execute(ScriptableRenderContext ctx, ref RenderingData data)
        {
            var cam = data.cameraData.camera;
            var src = data.cameraData.renderer.cameraColorTargetHandle;
            if (mat == null || src == null || tmp == null) return;

            mat.SetColor("_FogColor", s.color);
            mat.SetFloat("_Density", s.density);
            mat.SetFloat("_HeightFalloff", s.heightFalloff);
            mat.SetFloat("_FogBase", s.fogBaseY);
            mat.SetFloat("_MaxDistance", s.maxDistance);
            mat.SetInt("_Steps", s.steps);
            var vp = cam.projectionMatrix * cam.worldToCameraMatrix;
            mat.SetMatrix("_InvViewProj", vp.inverse);

            var cmd = CommandBufferPool.Get("AwlamyVolumetricFog");
            Blitter.BlitCameraTexture(cmd, src, tmp, mat, 0);
            Blitter.BlitCameraTexture(cmd, tmp, src);
            ctx.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }
}
