using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// スカイボックスの直後に全画面の三角形を 1 回描き、空の画素へ星を加算する URP のパス
    /// </summary>
    internal sealed class StarFieldPass : ScriptableRenderPass
    {
        private const string ProfilerTag = "FieldTweaks.Stars";

        // かすめ角の影のパスの _FieldTweaksInvViewProj は使い回さない。あのパスが積まれないフレームには古い値が残る
        private static readonly int ClipToWorldId = Shader.PropertyToID("_FieldTweaksStarsClipToWorld");
        private static readonly int WorldToCelestialId = Shader.PropertyToID("_FieldTweaksStarsWorldToCelestial");
        private static readonly int MoonDirId = Shader.PropertyToID("_FieldTweaksStarsMoonDir");
        private static readonly int PixelAngleId = Shader.PropertyToID("_FieldTweaksStarsPixelAngle");
        private static readonly int VisibilityId = Shader.PropertyToID("_FieldTweaksStarsVisibility");
        private static readonly int DensityId = Shader.PropertyToID("_FieldTweaksStarsDensity");
        private static readonly int ColorSpreadId = Shader.PropertyToID("_FieldTweaksStarsColorSpread");
        private static readonly int CloudTexId = Shader.PropertyToID("_FieldTweaksStarsCloudTex");
        private static readonly int CloudScaleOffsetId = Shader.PropertyToID("_FieldTweaksStarsCloudST");
        private static readonly int CloudRangeId = Shader.PropertyToID("_FieldTweaksStarsCloudRange");
        private static readonly int ClipZId = Shader.PropertyToID("_FieldTweaksStarsClipZ");

        // 実機で測ったスカイボックスの深度は、リバース Z で 5e-7 + 1.2e-3 * near / far。星はその数倍だけ手前に描く
        private const float SkyDepthFloor = 2e-6f;
        private const float SkyDepthNearFarScale = 0.01f;

        /// <summary>実機確認用。星を描いた回数</summary>
        internal static int DrawCount;

        private readonly Material _material;

        /// <summary>シェーダーへ渡す 1 フレームぶんの値。積む直前に設定する</summary>
        public StarFieldFrame Frame { get; set; }

        /// <summary>
        /// material は呼び出し側が持ち、破棄も呼び出し側が行う
        /// </summary>
        public StarFieldPass(Material material)
        {
            _material = material;
            // かすめ角の影のパスと同じイベント値は採らない。同値のパスとの描画順が積んだ順に依存する
            renderPassEvent = RenderPassEvent.AfterRenderingSkybox + 2;
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            var cameraData = renderingData.cameraData;
            var camera = cameraData.camera;
            var gpuProjection = GL.GetGPUProjectionMatrix(camera.projectionMatrix, cameraData.IsCameraProjectionMatrixFlipped());
            var viewRotation = camera.worldToCameraMatrix;
            viewRotation.SetColumn(3, new Vector4(0f, 0f, 0f, 1f));
            var height = cameraData.cameraTargetDescriptor.height;
            var pixelAngle = 2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(height, 1);
            var frame = Frame;

            var cmd = CommandBufferPool.Get(ProfilerTag);
            try
            {
                cmd.SetGlobalMatrix(ClipToWorldId, (gpuProjection * viewRotation).inverse);
                cmd.SetGlobalMatrix(WorldToCelestialId, Matrix4x4.Rotate(frame.WorldToCelestial));
                cmd.SetGlobalVector(MoonDirId, frame.MoonDirection.normalized);
                cmd.SetGlobalFloat(PixelAngleId, pixelAngle);
                cmd.SetGlobalFloat(VisibilityId, frame.Visibility);
                cmd.SetGlobalFloat(DensityId, frame.Density);
                cmd.SetGlobalFloat(ColorSpreadId, frame.ColorSpread);
                cmd.SetGlobalTexture(CloudTexId, frame.CloudTexture);
                cmd.SetGlobalVector(CloudScaleOffsetId, frame.CloudScaleOffset);
                cmd.SetGlobalVector(CloudRangeId, new Vector4(
                    frame.CloudAlphaRange.x, frame.CloudAlphaRange.y, frame.CloudHeightRange.x, frame.CloudHeightRange.y));
                cmd.SetGlobalFloat(ClipZId, StarClipZ(camera));
                cmd.DrawProcedural(Matrix4x4.identity, _material, 0, MeshTopology.Triangles, 3);
                context.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                CommandBufferPool.Release(cmd);
            }
            DrawCount++;
        }

        private static float StarClipZ(Camera camera)
        {
            // 遠方面ちょうどの深度は採らない。ゲームのスカイボックスは深度を書き、Unity はそれを遠方面よりわずかに手前へ描くので、星がすべて深度テストで落ちる
            var bias = SkyDepthFloor + SkyDepthNearFarScale * camera.nearClipPlane / Mathf.Max(camera.farClipPlane, camera.nearClipPlane);
            return SystemInfo.usesReversedZBuffer ? bias : 1f - bias;
        }
    }
}
