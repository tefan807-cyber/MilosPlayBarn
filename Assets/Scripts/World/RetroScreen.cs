using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace PlayBarn
{
    public sealed class RetroScreen : MonoBehaviour
    {
        private const float InternalHeight = 240;
        private UniversalRenderPipelineAsset pipeline;
        private float originalScale;
        private UpscalingFilterSelection originalFilter;
        private int windowHeight;
        private Material material;
        private QuantizePass pass;

        public void Install()
        {
            var shader = Resources.Load<Shader>("Shaders/Retro");
            if (shader == null || GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset urp)
                throw new InvalidOperationException("The retro screen needs its shader and the URP asset.");

            pipeline = urp;
            originalScale = pipeline.renderScale;
            originalFilter = pipeline.upscalingFilter;
            pipeline.upscalingFilter = UpscalingFilterSelection.Point;
            Update();

            material = CoreUtils.CreateEngineMaterial(shader);
            pass = new QuantizePass(material);
            RenderPipelineManager.beginCameraRendering += EnqueuePass;
        }

        private void Update()
        {
            if (pipeline == null || windowHeight == Screen.height)
                return;

            windowHeight = Screen.height;
            // URP truncates the scaled target dimensions to whole pixels.
            pipeline.renderScale = Mathf.Min(1, (InternalHeight + 0.001f) / Mathf.Max(1, windowHeight));
        }

        private void EnqueuePass(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType == CameraType.Game &&
                camera.TryGetComponent(out UniversalAdditionalCameraData data) && data.renderPostProcessing)
                data.scriptableRenderer.EnqueuePass(pass);
        }

        private void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= EnqueuePass;
            CoreUtils.Destroy(material);
            if (pipeline != null)
            {
                pipeline.renderScale = originalScale;
                pipeline.upscalingFilter = originalFilter;
            }
        }

        private sealed class QuantizePass : ScriptableRenderPass
        {
            private readonly Material material;

            public QuantizePass(Material material)
            {
                this.material = material;
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                TextureHandle source = resources.activeColorTexture;
                TextureDesc descriptor = graph.GetTextureDesc(source);
                descriptor.name = "Retro color";
                descriptor.clearBuffer = false;
                descriptor.filterMode = FilterMode.Point;
                TextureHandle destination = graph.CreateTexture(descriptor);
                var parameters = new RenderGraphUtils.BlitMaterialParameters(source, destination, material, 0);
                graph.AddBlitPass(parameters, "Five-bit color and Bayer dither");
                // URP's final post pass upscales this texture with the asset's point filter.
                resources.cameraColor = destination;
            }
        }
    }
}
