using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 条件を満たすフレームだけメインカメラへかすめ角の影の補正パスを積む
    /// </summary>
    internal sealed class GrazingShadowFadeFeature : IDisposable
    {
        internal const string ShaderName = "Hidden/CRC3D3/FieldTweaks/GrazingShadowFade";

        /// <summary>実機確認用。パスを積んだ回数</summary>
        internal static int EnqueueCount;

        private readonly Settings _settings;
        private Material _material;
        private GrazingShadowFadePass _pass;
        private bool _shaderReady;
        private bool _subscribed;

        /// <summary>
        /// 補正機能を作る。shader が null なら何も積まず、ログも出さない。シェーダーの所有権は呼び出し元に残る
        /// </summary>
        public GrazingShadowFadeFeature(Settings settings, Shader shader)
        {
            _settings = settings;
            if (shader == null)
                return;
            _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            _pass = new GrazingShadowFadePass(_material);
            _shaderReady = true;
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
            _shaderReady = false;
            _pass = null;
            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
                _material = null;
            }
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera != Camera.main)
                return;
            var cameraData = camera.GetUniversalAdditionalCameraData();
            var castsShadows = SunCastsShadows() && PipelineRendersShadows(cameraData);
            if (!GrazingFadeGate.ShouldEnqueue(_settings.GrazingFadeEnabled.Value, _shaderReady, true, castsShadows))
                return;

            var renderer = cameraData != null ? cameraData.scriptableRenderer : null;
            if (renderer == null)
                return;

            _pass.Range = GrazingFadeRange.Resolve(_settings.GrazingFadeStart.Value, _settings.GrazingFadeEnd.Value);
            renderer.EnqueuePass(_pass);
            EnqueueCount++;
        }

        private static bool SunCastsShadows()
        {
            // URP のメインライトで判定する形は採らない。カリングの前なので、このフレームのメインライトはまだ決まっていない
            var sun = RenderSettings.sun;
            return sun != null && sun.isActiveAndEnabled && sun.shadows != LightShadows.None && sun.shadowStrength > 0f;
        }

        private static bool PipelineRendersShadows(UniversalAdditionalCameraData cameraData)
        {
            var asset = UniversalRenderPipeline.asset;
            return cameraData != null && cameraData.renderShadows &&
                asset != null && asset.supportsMainLightShadows && asset.shadowDistance > 0f;
        }
    }
}
