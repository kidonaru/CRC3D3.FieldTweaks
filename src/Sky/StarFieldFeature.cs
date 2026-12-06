using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 夜のフレームだけ、メインカメラへ星を描くパスを積む
    /// </summary>
    internal sealed class StarFieldFeature : IDisposable
    {
        internal const string ShaderName = "Hidden/CRC3D3/FieldTweaks/Stars";

        /// <summary>実機確認用。パスを積んだ回数</summary>
        internal static int EnqueueCount;

        private static readonly int MoonDirectionId = Shader.PropertyToID("_MoonDirection");
        private static readonly int CloudTexId = Shader.PropertyToID("_CloudTex");
        private static readonly int CloudStartAlphaId = Shader.PropertyToID("_CloudStartAlpha");
        private static readonly int CloudStartAlphaThresholdId = Shader.PropertyToID("_CloudStartAlphaThreshold");
        private static readonly int CloudStartHeightId = Shader.PropertyToID("_CloudStartHeight");
        private static readonly int CloudStartHeightThresholdId = Shader.PropertyToID("_CloudStartHeightThreshold");

        // テクスチャのアルファ (0〜1) が届かない範囲。雲の濃さが必ず 0 になる
        private static readonly Vector2 NoCloudAlphaRange = new Vector2(2f, 3f);

        private readonly Settings _settings;
        private Material _material;
        private StarFieldPass _pass;
        private bool _subscribed;

        /// <summary>
        /// 星の機能を作る。shader が null なら何も積まず、ログも出さない。シェーダーの所有権は呼び出し元に残る
        /// </summary>
        public StarFieldFeature(Settings settings, Shader shader)
        {
            _settings = settings;
            if (shader == null)
                return;
            _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            _pass = new StarFieldPass(_material);
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            _subscribed = true;
        }

        /// <summary>
        /// 購読を外し、マテリアルを破棄する。複数回呼び出してよい
        /// </summary>
        public void Dispose()
        {
            if (_subscribed)
            {
                RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
                _subscribed = false;
            }
            _pass = null;
            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
                _material = null;
            }
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            var density = _settings.StarsDensity.Value;
            if (!_settings.StarsEnabled.Value || density <= 0f)
                return;
            if (camera != Camera.main || camera.clearFlags != CameraClearFlags.Skybox)
                return;
            var gameManager = GameMain.GameManager;
            var cycle = gameManager != null ? gameManager.dayNightCycle : null;
            if (cycle == null)
                return;
            var visibility = StarVisibility.Resolve(cycle.blendWeightNight + cycle.blendWeightMidnight, cycle.cloudyWeight,
                _settings.StarsBrightness.Value);
            if (visibility <= 0f)
                return;

            var cameraData = camera.GetUniversalAdditionalCameraData();
            var renderer = cameraData != null ? cameraData.scriptableRenderer : null;
            if (renderer == null)
                return;

            var sky = Quaternion.Euler(0f, cycle._DirectionalLightBaseAngleYaw, 0f) *
                Quaternion.AngleAxis(360f * cycle.GetNowTimePercent(), Vector3.right);
            var frame = new StarFieldFrame
            {
                Visibility = visibility,
                Density = density,
                ColorSpread = _settings.StarsColorSpread.Value,
                WorldToCelestial = Quaternion.Inverse(sky),
                MoonDirection = Shader.GetGlobalVector(MoonDirectionId),
            };
            FillCloud(ref frame, RenderSettings.skybox);
            _pass.Frame = frame;
            renderer.EnqueuePass(_pass);
            EnqueueCount++;
        }

        private static void FillCloud(ref StarFieldFrame frame, Material skybox)
        {
            var texture = HasCloud(skybox) ? skybox.GetTexture(CloudTexId) : null;
            if (texture == null)
            {
                // シェーダーに雲なしの分岐を足す形は採らない。分岐やキーワードが増え、雲ありの描画と別の経路を確かめることになる
                frame.CloudTexture = Texture2D.whiteTexture;
                frame.CloudScaleOffset = new Vector4(1f, 1f, 0f, 0f);
                frame.CloudAlphaRange = NoCloudAlphaRange;
                frame.CloudHeightRange = new Vector2(0f, 1f);
                return;
            }

            var scale = skybox.GetTextureScale(CloudTexId);
            var offset = skybox.GetTextureOffset(CloudTexId);
            var alphaStart = skybox.GetFloat(CloudStartAlphaId);
            var heightStart = skybox.GetFloat(CloudStartHeightId);
            frame.CloudTexture = texture;
            frame.CloudScaleOffset = new Vector4(scale.x, scale.y, offset.x, offset.y);
            frame.CloudAlphaRange = new Vector2(alphaStart, alphaStart + skybox.GetFloat(CloudStartAlphaThresholdId));
            frame.CloudHeightRange = new Vector2(heightStart, heightStart + skybox.GetFloat(CloudStartHeightThresholdId));
        }

        private static bool HasCloud(Material skybox)
        {
            return skybox != null && skybox.HasProperty(CloudTexId) &&
                skybox.HasProperty(CloudStartAlphaId) && skybox.HasProperty(CloudStartAlphaThresholdId) &&
                skybox.HasProperty(CloudStartHeightId) && skybox.HasProperty(CloudStartHeightThresholdId);
        }
    }
}
