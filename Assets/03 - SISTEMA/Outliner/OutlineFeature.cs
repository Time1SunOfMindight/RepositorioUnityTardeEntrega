using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

// Adapted from the supplied MIT RenderGraph outline. Scene depth/normals keep
// contacting objects separate and preserve alpha clipping and vertex deformation.
public class OutlineFeature : ScriptableRendererFeature
{
    [Serializable] public class OutlineSettings
    {
        // Kept serialized for backwards compatibility with existing renderer assets.
        [HideInInspector] public LayerMask LayerMask = ~0;
        [HideInInspector] public Material SilhouetteMaterial;
        public Material OutlineMaterial;
    }
    public OutlineSettings settings = new OutlineSettings();
    class OutlinePass : ScriptableRenderPass
    {
        public Material material;
        class Data { public Material material; public TextureHandle source; }
        class GrassData { public RendererListHandle list; }
        static readonly int GrassMaskID = Shader.PropertyToID("_SableGrassMask");
        public OutlinePass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
        }
        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var resources = frame.Get<UniversalResourceData>();
            if (!material || resources.isActiveTargetBackBuffer) return;
            var source = resources.activeColorTexture;
            var maskDesc = graph.GetTextureDesc(source);
            maskDesc.name = "Sable Grass Exclusion"; maskDesc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8_UNorm;
            maskDesc.clearBuffer = true; maskDesc.clearColor = Color.clear;
            var grassMask = graph.CreateTexture(maskDesc);
            using(var maskBuilder = graph.AddRasterRenderPass<GrassData>("Sable / Visible Grass Mask", out var grassData))
            {
                var camera = frame.Get<UniversalCameraData>();
                var drawing = CreateDrawingSettings(new ShaderTagId("SableGrassMask"), frame.Get<UniversalRenderingData>(), camera, frame.Get<UniversalLightData>(), camera.defaultOpaqueSortFlags);
                var filtering = new FilteringSettings(RenderQueueRange.all);
                grassData.list = graph.CreateRendererList(new RendererListParams(frame.Get<UniversalRenderingData>().cullResults,drawing,filtering));
                maskBuilder.UseRendererList(grassData.list);
                maskBuilder.UseTexture(resources.cameraDepthTexture,AccessFlags.Read);
                maskBuilder.SetRenderAttachment(grassMask,0,AccessFlags.Write);
                maskBuilder.SetGlobalTextureAfterPass(grassMask,GrassMaskID);
                maskBuilder.SetRenderFunc((GrassData d,RasterGraphContext ctx)=>ctx.cmd.DrawRendererList(d.list));
            }
            var desc = graph.GetTextureDesc(source);
            desc.name = "Sable Outline Color";
            desc.clearBuffer = false;
            var destination = graph.CreateTexture(desc);
            using (var builder = graph.AddRasterRenderPass<Data>("Sable Outline / Depth Normal Edges", out var data))
            {
                data.material = material; data.source = source;
                builder.UseTexture(source, AccessFlags.Read);
                builder.UseTexture(grassMask, AccessFlags.Read);
                builder.UseTexture(resources.cameraDepthTexture, AccessFlags.Read);
                builder.UseTexture(resources.cameraNormalsTexture, AccessFlags.Read);
                builder.SetRenderAttachment(destination, 0, AccessFlags.Write);
                builder.SetRenderFunc((Data d, RasterGraphContext ctx) =>
                    Blitter.BlitTexture(ctx.cmd, d.source, new Vector4(1,1,0,0), d.material, 0));
            }
            resources.cameraColor = destination;
        }
    }
    OutlinePass pass;
    public override void Create() { pass = new OutlinePass(); }
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
    {
        var camera = data.cameraData.camera;
        if (!settings.OutlineMaterial || camera.cameraType == CameraType.Preview ||
            camera.cameraType == CameraType.Reflection || data.cameraData.renderType == CameraRenderType.Overlay) return;
        pass.material = settings.OutlineMaterial;
        renderer.EnqueuePass(pass);
    }
}

