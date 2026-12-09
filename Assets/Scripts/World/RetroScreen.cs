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
        private Material material;
        private QuantizePass pass;

        public void Install()
        {
            var shader = Resources.Load<Shader>("Shaders/Retro");
            if (shader == null || GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset)
                throw new InvalidOperationException("The retro screen needs its shader and the URP asset.");

            material = CoreUtils.CreateEngineMaterial(shader);
            pass = new QuantizePass(material);
            RenderPipelineManager.beginCameraRendering += EnqueuePass;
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
                graph.AddBlitPass(parameters, "Retro display dither");
                resources.cameraColor = destination;
            }
        }
    }
}
