using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// ゲームのテクスチャの雲を隠し、メインカメラへレイマーチの雲を描くパスを積む
    /// </summary>
    internal sealed class CloudLayerFeature : IDisposable
    {
        internal const string ShaderName = "Hidden/CRC3D3/FieldTweaks/Clouds";
        internal const string AnimeShaderName = "Hidden/CRC3D3/FieldTweaks/AnimeClouds";

        /// <summary>実機確認用。パスを積んだ回数</summary>
        internal static int EnqueueCount;

        /// <summary>デバッグ用。雲を流す時間に足す秒数。設定には保存しない</summary>
        internal static float DebugTimeOffset;

        private static readonly int SunDirectionId = Shader.PropertyToID("_SunDirection");
        private static readonly int MoonDirectionId = Shader.PropertyToID("_MoonDirection");
        private static readonly int CloudTexId = Shader.PropertyToID("_CloudTex");
        private static readonly int CloudColorId = Shader.PropertyToID("_CloudColor");
        private static readonly int TopColorId = Shader.PropertyToID("_TopColor");
        private static readonly int EquatorColorId = Shader.PropertyToID("_EquatorColor");
        private static readonly int SunColorId = Shader.PropertyToID("_SunColor");
        private static readonly int MoonColorId = Shader.PropertyToID("_MoonColor");

        // 雲を照らす光源の高さ（向きの y）の下限
        private const float MinLightHeight = 0.03f;

        private readonly Settings _settings;
        private readonly Shader _shader;
        private readonly Shader _animeShader;
        private Material _material;
        private CloudLayerPass _pass;
        private GameCloudHider _hider;
        private CloudNoiseTextures _noise;
        private LateBeginCameraRendering _subscription;
        private bool _active;
        private Exception _renderError;

        /// <summary>
        /// 雲の機能を作る。shader か animeShader が null なら何もせず、ゲームの雲にも触らない。シェーダーの所有権は呼び出し元に残る
        /// </summary>
        public CloudLayerFeature(Settings settings, Shader shader, Shader animeShader)
        {
            _settings = settings;
            _shader = shader;
            _animeShader = animeShader;
            if (shader == null || animeShader == null)
                return;
            _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            _pass = new CloudLayerPass(_material, OnRenderError);
            _hider = new GameCloudHider();
            _noise = new CloudNoiseTextures();
            _subscription = new LateBeginCameraRendering(OnBeginCameraRendering);
        }

        /// <summary>
        /// 有効かどうかとスカイボックスに合わせて、ゲームの雲を隠すか戻す。毎フレーム Update から呼ぶ。
        /// 描画中に例外が出ていたか、ノイズのテクスチャを作れない環境なら例外を投げる。呼び出し側は Dispose して機能を止めること
        /// </summary>
        public void Tick()
        {
            if (_renderError != null)
                throw new InvalidOperationException("雲の描画で例外が出ました", _renderError);
            if (_material == null)
                return;

            var skybox = RenderSettings.skybox;
            if (!_settings.CloudsEnabled.Value || !HasCloud(skybox))
            {
                _active = false;
                _hider.Restore();
                return;
            }
            var shader = _settings.CloudsAnimeStyle.Value ? _animeShader : _shader;
            if (_material.shader != shader)
                _material.shader = shader;
            if (!_noise.Ensure(_material))
            {
                _active = false;
                throw new NotSupportedException("この環境では雲のノイズの 3D テクスチャを作れません");
            }
            _hider.Hide(skybox);
            _active = true;
        }

        /// <summary>
        /// 購読を外し、ゲームの雲を戻して、テクスチャとマテリアルを破棄する。複数回呼び出してよい
        /// </summary>
        public void Dispose()
        {
            _subscription?.Dispose();
            _subscription = null;
            _active = false;
            _pass = null;
            _hider?.Dispose();
            _hider = null;
            _noise?.Dispose();
            _noise = null;
            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
                _material = null;
            }
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            try
            {
                Enqueue(camera);
            }
            catch (Exception e)
            {
                // 例外を外へ出す形は採らない。描画のコールバックは Plugin.Update の try の外で走り、ゲームの雲を隠したまま雲が出なくなる
                OnRenderError(e);
            }
        }

        private void Enqueue(Camera camera)
        {
            if (!_active)
                return;
            if (camera != Camera.main || camera.clearFlags != CameraClearFlags.Skybox)
                return;
            var skybox = RenderSettings.skybox;
            // Tick の後にスカイボックスが替わったフレームで描く形は採らない。ゲームの雲とこちらの雲が重なって出る
            if (skybox == null || skybox != _hider.Target || !_noise.IsReady)
                return;

            var cameraData = camera.GetUniversalAdditionalCameraData();
            var renderer = cameraData != null ? cameraData.scriptableRenderer : null;
            if (renderer == null)
                return;

            var gameManager = GameMain.GameManager;
            var cycle = gameManager != null ? gameManager.dayNightCycle : null;
            var cloudyWeight = cycle != null ? cycle.cloudyWeight : 0f;

            var sun = (Vector3)Shader.GetGlobalVector(SunDirectionId);
            var light = CloudLight.Resolve(sun.y);
            var direction = light.IsSun ? sun : (Vector3)Shader.GetGlobalVector(MoonDirectionId);
            direction.y = Mathf.Max(direction.y, MinLightHeight);

            // 真上の色をそのまま渡す形は採らない。ゲームは曇りでも真上の色を晴れの青のまま残すので、灰色の空の下で雲の影だけが青緑になる
            var equatorColor = skybox.GetColor(EquatorColorId);
            var visibleTopColor = Color.Lerp(skybox.GetColor(TopColorId), equatorColor, cloudyWeight);

            _pass.Frame = new CloudLayerFrame
            {
                LightDirection = direction.normalized,
                LightStrength = light.Strength,
                IsSun = light.IsSun,
                LightColor = skybox.GetColor(light.IsSun ? SunColorId : MoonColorId),
                CloudColor = Desaturate(skybox.GetColor(CloudColorId),
                    CloudNightSaturation.Resolve(_settings.CloudsNightSaturation.Value, light)),
                VisibleTopColor = visibleTopColor,
                EquatorColor = equatorColor,
                Coverage = CloudCoverage.Resolve(_settings.CloudsCoverage.Value, cloudyWeight),
                Time = UnityEngine.Time.time + DebugTimeOffset,
            };
            renderer.EnqueuePass(_pass);
            EnqueueCount++;
        }

        private void OnRenderError(Exception error)
        {
            _active = false;
            if (_renderError == null)
                _renderError = error;
        }

        private static Color Desaturate(Color color, float saturation)
        {
            // 輝度を保つ灰色へ寄せる形は採らない。ゲームの夜の雲は輝度が夜空とほぼ同じで、彩度を下げると雲が空に溶けて見えなくなる
            var value = color.maxColorComponent;
            return Color.Lerp(new Color(value, value, value, color.a), color, saturation);
        }

        private static bool HasCloud(Material skybox)
        {
            return skybox != null && skybox.HasProperty(CloudTexId) && skybox.HasProperty(CloudColorId) &&
                skybox.HasProperty(TopColorId) && skybox.HasProperty(EquatorColorId) &&
                skybox.HasProperty(SunColorId) && skybox.HasProperty(MoonColorId);
        }
    }
}
