using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 不透明描画の後に全画面の三角形を 1 回描き、かすめ角の面の色へ影の補正係数を掛ける URP のパス
    /// </summary>
    internal sealed class GrazingShadowFadePass : ScriptableRenderPass
    {
        private const string ProfilerTag = "FieldTweaks.GrazingShadowFade";

        private static readonly int InvViewProjId = Shader.PropertyToID("_FieldTweaksInvViewProj");
        private static readonly int CameraPosId = Shader.PropertyToID("_FieldTweaksCameraPos");
        private static readonly int ScreenSizeId = Shader.PropertyToID("_FieldTweaksScreenSize");
        private static readonly int FadeRangeId = Shader.PropertyToID("_FieldTweaksFadeRange");
        private static readonly int CharacterMaskId = Shader.PropertyToID("_FieldTweaksCharacterMask");
        private static readonly int CascadeCountId = Shader.PropertyToID("_FieldTweaksCascadeCount");

        private const int CorrectionPassIndex = 0;
        private const int CharacterMaskPassIndex = 1;

        // 輪郭・影・深度のパスを含める形は採らない。輪郭の分だけマスクが太り、同じ物を複数回描く
        private static readonly List<ShaderTagId> CharacterTags = new List<ShaderTagId> { new ShaderTagId("UniversalForward") };

        private static readonly int CharacterLayerMask = ToLayerMask("Charactor", 6) | ToLayerMask("Face", 10);

        /// <summary>実機確認用。補正を描いた回数</summary>
        internal static int DrawCount;

        private readonly Material _material;

        /// <summary>シェーダーへ渡す内積の範囲。積む直前に設定する</summary>
        public GrazingFadeRange Range { get; set; }

        /// <summary>
        /// material は呼び出し側が持ち、破棄も呼び出し側が行う
        /// </summary>
        public GrazingShadowFadePass(Material material)
        {
            _material = material;
            // スカイボックスと同じイベント値は採らない。同値のパスとの描画順が積んだ順に依存する
            renderPassEvent = RenderPassEvent.AfterRenderingSkybox + 1;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            var lightData = renderingData.lightData;
            var index = lightData.mainLightIndex;
            if (index < 0 || index >= lightData.visibleLights.Length)
                return;
            var light = lightData.visibleLights[index].light;
            if (light == null)
                return;
            if (!GrazingFadeGate.ShouldDraw(index, renderingData.shadowData.supportsMainLightShadows,
                    light.shadows != LightShadows.None, light.shadowStrength))
                return;
            // 空のシャドウマップでの補正は採らない。URP は影を落とす物が無いと強さ 1・距離フェード (1, 0) の値を渡し、カメラの近くの面を暗くする
            if (!renderingData.cullResults.GetShadowCasterBounds(index, out _))
                return;

            var cameraData = renderingData.cameraData;
            var camera = cameraData.camera;
            var flipped = cameraData.IsCameraProjectionMatrixFlipped();
            var gpuProjection = GL.GetGPUProjectionMatrix(camera.projectionMatrix, flipped);
            var descriptor = cameraData.cameraTargetDescriptor;
            var range = Range;

            var cmd = CommandBufferPool.Get(ProfilerTag);
            try
            {
                cmd.SetGlobalMatrix(InvViewProjId, (gpuProjection * camera.worldToCameraMatrix).inverse);
                cmd.SetGlobalVector(CameraPosId, camera.transform.position);
                cmd.SetGlobalVector(ScreenSizeId, new Vector4(descriptor.width, descriptor.height, 0f, 0f));
                cmd.SetGlobalVector(FadeRangeId, new Vector4(range.Start, range.End, 0f, 0f));
                cmd.SetGlobalFloat(CascadeCountId, renderingData.shadowData.mainLightShadowCascadesCount);

                cmd.GetTemporaryRT(CharacterMaskId, descriptor.width, descriptor.height, 0, FilterMode.Point, MaskFormat());
                cmd.SetRenderTarget(CharacterMaskId);
                cmd.ClearRenderTarget(false, true, Color.black);
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();

                var drawingSettings = CreateDrawingSettings(CharacterTags, ref renderingData, SortingCriteria.CommonOpaque);
                drawingSettings.overrideMaterial = _material;
                drawingSettings.overrideMaterialPassIndex = CharacterMaskPassIndex;
                var filteringSettings = new FilteringSettings(RenderQueueRange.all, CharacterLayerMask);
                context.DrawRenderers(renderingData.cullResults, ref drawingSettings, ref filteringSettings);

                // 描画先を戻さない形は採らない。URP は自分の記録と同じ描画先なら再設定を省くため、補正と後続の描画がマスクへ向かう
                var renderer = cameraData.renderer;
                cmd.SetRenderTarget(renderer.cameraColorTargetHandle, renderer.cameraDepthTargetHandle);
                cmd.SetGlobalTexture(CharacterMaskId, CharacterMaskId);
                cmd.DrawProcedural(Matrix4x4.identity, _material, CorrectionPassIndex, MeshTopology.Triangles, 3);
                cmd.ReleaseTemporaryRT(CharacterMaskId);
                context.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                CommandBufferPool.Release(cmd);
            }
            DrawCount++;
        }

        private static RenderTextureFormat MaskFormat()
            => SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8) ? RenderTextureFormat.R8 : RenderTextureFormat.ARGB32;

        private static int ToLayerMask(string layerName, int fallbackLayer)
        {
            var layer = LayerMask.NameToLayer(layerName);
            return 1 << (layer >= 0 ? layer : fallbackLayer);
        }
    }
}
