using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Fortuna.Game.Retro
{
    /// <summary>
    /// Полноэкранный ретро-проход (шейдер Fortuna/InscryptionRetro) по картинке камеры.
    /// Только вид: правил и состояния не касается. Рисуется до Screen Space - Overlay UI, поэтому интерфейс остаётся чётким.
    /// </summary>
    public sealed class RetroRendererFeature : ScriptableRendererFeature
    {
        [Tooltip("Материал на шейдере Fortuna/InscryptionRetro. Параметры — прямо в нём, меняются в Play Mode.")]
        public Material Material;
        [Tooltip("Когда вставлять проход. После постобработки — стандартный выбор.")]
        public RenderPassEvent Event = RenderPassEvent.AfterRenderingPostProcessing;

        private RetroPass _pass;

        public override void Create()
        {
            _pass = new RetroPass { renderPassEvent = Event };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (Material == null || _pass == null) return;
            var type = renderingData.cameraData.cameraType;
            if (type == CameraType.Preview || type == CameraType.Reflection) return;
            _pass.renderPassEvent = Event;
            _pass.Material = Material;
            renderer.EnqueuePass(_pass);
        }

        private sealed class RetroPass : ScriptableRenderPass
        {
            public Material Material;

            public RetroPass()
            {
                profilingSampler = new ProfilingSampler("Inscryption Retro");
                requiresIntermediateTexture = true; // читаем картинку камеры, поэтому она не должна рисоваться прямо в бэкбуфер
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;

                var source = resources.activeColorTexture;
                var description = renderGraph.GetTextureDesc(source);
                description.name = "_InscryptionRetroColor";
                description.clearBuffer = false;
                description.msaaSamples = MSAASamples.None;
                var destination = renderGraph.CreateTexture(description);

                renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, destination, Material, 0), "Inscryption Retro");
                resources.cameraColor = destination;
            }
        }
    }
}
