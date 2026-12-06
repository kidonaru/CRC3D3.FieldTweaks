using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 星の直後に、雲を縦横半分の解像度の一時 RT へ描き、空の画素へ重ねる URP のパス
    /// </summary>
    internal sealed class CloudLayerPass : ScriptableRenderPass
    {
        private const string ProfilerTag = "FieldTweaks.Clouds";
        private const int MarchPass = 0;
        private const int CompositePass = 1;
        private const int Downsample = 2;

        private static readonly int LowTexId = Shader.PropertyToID("_FieldTweaksCloudsLowTex");
        private static readonly int ClipToWorldId = Shader.PropertyToID("_FieldTweaksCloudsClipToWorld");
        private static readonly int ClipZId = Shader.PropertyToID("_FieldTweaksCloudsClipZ");
        private static readonly int LightDirId = Shader.PropertyToID("_FieldTweaksCloudsLightDir");
        private static readonly int LightColorId = Shader.PropertyToID("_FieldTweaksCloudsLightColor");
        private static readonly int CloudColorId = Shader.PropertyToID("_FieldTweaksCloudsCloudColor");
        private static readonly int TopColorId = Shader.PropertyToID("_FieldTweaksCloudsTopColor");
        private static readonly int EquatorColorId = Shader.PropertyToID("_FieldTweaksCloudsEquatorColor");
        private static readonly int CoverageId = Shader.PropertyToID("_FieldTweaksCloudsCoverage");
        private static readonly int TimeId = Shader.PropertyToID("_FieldTweaksCloudsTime");

        /// <summary>実機確認用。雲を描いた回数</summary>
        internal static int DrawCount;

        /// <summary>実機確認用。1 フレームに雲を描いて重ねる回数。GPU の負荷を重ね描きの差で測るときだけ 1 より大きくする</summary>
        internal static int MeasureRepeat = 1;

        private readonly Material _material;
        private readonly Action<Exception> _onError;

        /// <summary>シェーダーへ渡す 1 フレームぶんの値。積む直前に設定する</summary>
        public CloudLayerFrame Frame { get; set; }

        /// <summary>
        /// material は呼び出し側が持ち、破棄も呼び出し側が行う。描画中の例外は外へ出さず onError へ渡す
        /// </summary>
        public CloudLayerPass(Material material, Action<Exception> onError)
        {
            _material = material;
            _onError = onError;
            // 星と同じイベント値は採らない。同値のパスとの描画順が積んだ順に依存し、雲の上に星が出ることがある
            renderPassEvent = RenderPassEvent.AfterRenderingSkybox + 3;
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            try
            {
                Draw(context, ref renderingData.cameraData);
            }
            catch (Exception e)
            {
                _onError(e);
            }
        }

        private void Draw(ScriptableRenderContext context, ref CameraData cameraData)
        {
            var camera = cameraData.camera;
            var gpuProjection = GL.GetGPUProjectionMatrix(camera.projectionMatrix, cameraData.IsCameraProjectionMatrixFlipped());
            var viewRotation = camera.worldToCameraMatrix;
            viewRotation.SetColumn(3, new Vector4(0f, 0f, 0f, 1f));
            var desc = cameraData.cameraTargetDescriptor;
            var width = Mathf.Max(desc.width / Downsample, 1);
            var height = Mathf.Max(desc.height / Downsample, 1);
            var renderer = cameraData.renderer;
            var frame = Frame;
            var lightColor = frame.LightColor;
            lightColor.a = frame.IsSun ? 1f : 0f;

            var cmd = CommandBufferPool.Get(ProfilerTag);
            try
            {
                cmd.SetGlobalMatrix(ClipToWorldId, (gpuProjection * viewRotation).inverse);
                cmd.SetGlobalFloat(ClipZId, SkyDepth.ClipZ(camera));
                cmd.SetGlobalVector(LightDirId, new Vector4(
                    frame.LightDirection.x, frame.LightDirection.y, frame.LightDirection.z, frame.LightStrength));
                cmd.SetGlobalColor(LightColorId, lightColor);
                cmd.SetGlobalColor(CloudColorId, frame.CloudColor);
                cmd.SetGlobalColor(TopColorId, frame.TopColor);
                cmd.SetGlobalColor(EquatorColorId, frame.EquatorColor);
                cmd.SetGlobalFloat(CoverageId, frame.Coverage);
                cmd.SetGlobalFloat(TimeId, frame.Time);
                for (var i = 0; i < MeasureRepeat; i++)
                {
                    cmd.GetTemporaryRT(LowTexId, width, height, 0, FilterMode.Bilinear, RenderTextureFormat.ARGBHalf);
                    cmd.SetRenderTarget(new RenderTargetIdentifier(LowTexId));
                    cmd.ClearRenderTarget(false, true, Color.clear);
                    cmd.DrawProcedural(Matrix4x4.identity, _material, MarchPass, MeshTopology.Triangles, 3);
                    cmd.SetRenderTarget(renderer.cameraColorTargetHandle, renderer.cameraDepthTargetHandle);
                    cmd.DrawProcedural(Matrix4x4.identity, _material, CompositePass, MeshTopology.Triangles, 3);
                    cmd.ReleaseTemporaryRT(LowTexId);
                }
                context.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                CommandBufferPool.Release(cmd);
            }
            DrawCount++;
        }
    }
}
