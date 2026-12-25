using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using COM3D2.MotionTimelineEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CRC3D3.FieldTweaks
{
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        private const string TextureFolderName = "Textures";
        private const string TitleSceneName = "SceneTitle";
        private const string ShaderFolderName = "Shaders";
        private const string ShaderBundleName = "crcfieldtweaks";

        private sealed class GUIOption : GUIOptionBase
        {
            public override Color accentColor => Color.cyan;
        }

        internal static ManualLogSource Log;

        private Settings _settings;
        private readonly InvisibleWalls _invisibleWalls = new InvisibleWalls();
        private TextureReplacer _replacer;
        private ShaderBundle _shaderBundle;
        private GrazingShadowFadeFeature _grazingShadowFade;
        private SeaOverlayFeature _seaOverlay;
        private SkyGradientFeature _skyGradient;
        private StarFieldFeature _starField;
        private CloudLayerFeature _cloudLayer;
        private TwilightSeaTintFeature _twilightSea;
        private LightmapColorFeature _lightmapColor;
        private NightLightmapTextureFeature _nightLightmapTexture;
        private WindowManager _windowManager;
        private KeyBind _toggleKey;
        private bool _isWindowShown;

        /// <summary>
        /// ウィンドウの表示状態。テクスチャの差し替えは、この値に関わらず続く
        /// </summary>
        internal bool IsWindowShown
        {
            get => _isWindowShown;
            set
            {
                if (_isWindowShown == value || _windowManager == null)
                    return;
                _isWindowShown = value;

                if (value)
                {
                    _windowManager.OnLoad();
                    _windowManager.OnPluginEnable();
                }
                else
                {
                    _windowManager.OnPluginDisable();
                }
            }
        }

        private void Awake()
        {
            Log = Logger;
            MTEUtils.logOutput = WriteMteLog;
            _settings = new Settings(Config);
            _replacer = new TextureReplacer(_settings, FindTextureFiles());
            _toggleKey = ParseToggleKey(_settings.ToggleKey.Value);
            _settings.ToggleKey.SettingChanged += OnToggleKeyChanged;
            GameHotkeyGuard.Install(() => _toggleKey);
            SceneManager.sceneLoaded += OnSceneLoaded;
            _shaderBundle = ShaderBundle.Load(Path.Combine(Path.GetDirectoryName(Info.Location), ShaderFolderName, ShaderBundleName));
            _grazingShadowFade = CreateGrazingShadowFade();
            _seaOverlay = CreateSeaOverlay();
            _skyGradient = new SkyGradientFeature(_settings);
            _starField = CreateStarField();
            _cloudLayer = CreateCloudLayer();
            _twilightSea = new TwilightSeaTintFeature(_settings);
            _lightmapColor = new LightmapColorFeature(_settings);
            _nightLightmapTexture = CreateNightLightmapTexture();
            Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} を読み込みました");
        }

        private void Start()
        {
            try
            {
                GUIView.option = new GUIOption();
                var windowManager = new WindowManager(_settings, new MainWindow(this, _settings, _replacer));
                windowManager.Init();
                _windowManager = windowManager;
            }
            catch (Exception e)
            {
                // 例外をそのまま投げる形は採らない。ウィンドウを作れなくても、テクスチャの差し替えは動かせる
                Log.LogError($"ウィンドウを初期化できなかったため、ウィンドウなしで動かします: {e}");
            }
        }

        private void Update()
        {
            _replacer.Tick(Time.realtimeSinceStartup);
            var player = _settings.PassThroughWalls.Value ? CrcMove.Controller.PlayerMoveController.Instance : null;
            _invisibleWalls.Tick(player != null ? player.CharacterController : null);

            try
            {
                _seaOverlay?.Tick(Time.realtimeSinceStartup);
            }
            catch (Exception e)
            {
                Log.LogError($"海面の波で例外が出たため、海面の波を止めます: {e}");
                try
                {
                    _seaOverlay?.Dispose();
                }
                catch (Exception disposeError)
                {
                    Log.LogError($"海面の波を解放できませんでした: {disposeError}");
                }
                _seaOverlay = null;
            }

            try
            {
                _skyGradient?.Tick();
            }
            catch (Exception e)
            {
                Log.LogError($"空の色の書き換えで例外が出たため、書き換えを止めます: {e}");
                DisposeSkyGradient();
            }

            try
            {
                _cloudLayer?.Tick();
            }
            catch (Exception e)
            {
                Log.LogError($"雲で例外が出たため、雲を止めてゲームの雲へ戻します: {e}");
                DisposeCloudLayer();
            }

            try
            {
                _twilightSea?.Tick(Time.realtimeSinceStartup);
            }
            catch (Exception e)
            {
                Log.LogError($"朝夕の海の色の補正で例外が出たため、補正を止めます: {e}");
                DisposeTwilightSea();
            }

            try
            {
                _lightmapColor?.Tick(Time.realtimeSinceStartup);
            }
            catch (Exception e)
            {
                Log.LogError($"夜のライトマップの色の調整で例外が出たため、調整を止めます: {e}");
                DisposeLightmapColor();
            }

            try
            {
                _nightLightmapTexture?.Tick(Time.realtimeSinceStartup);
            }
            catch (Exception e)
            {
                Log.LogError($"夜のライトマップのテクスチャの彩度調整で例外が出たため、調整を止めます: {e}");
                DisposeNightLightmapTexture();
            }

            try
            {
                if (_toggleKey.GetKeyDown())
                    IsWindowShown = !IsWindowShown;
                if (IsWindowShown)
                    _windowManager.Update();
            }
            catch (Exception e)
            {
                CloseWindowOnError(e);
            }
        }

        private void OnGUI()
        {
            if (!IsWindowShown)
                return;
            try
            {
                _windowManager.OnGUI();
            }
            catch (Exception e)
            {
                CloseWindowOnError(e);
            }
        }

        private void OnDisable()
        {
            _invisibleWalls.Restore();
        }

        private void OnDestroy()
        {
            try
            {
                if (_settings != null)
                    _settings.ToggleKey.SettingChanged -= OnToggleKeyChanged;
            }
            catch (Exception e)
            {
                Log.LogError($"開閉キーの設定の購読を解除できませんでした: {e}");
            }
            try
            {
                GameHotkeyGuard.Uninstall();
            }
            catch (Exception e)
            {
                Log.LogError($"ゲームの入力の保護を解除できませんでした: {e}");
            }
            try
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
            }
            catch (Exception e)
            {
                Log.LogError($"シーン読み込みの購読を解除できませんでした: {e}");
            }
            try
            {
                _replacer?.StopWatchingSettings();
            }
            catch (Exception e)
            {
                Log.LogError($"テクスチャの設定の監視を停止できませんでした: {e}");
            }
            try
            {
                IsWindowShown = false;
            }
            catch (Exception e)
            {
                Log.LogError($"ウィンドウを閉じられませんでした: {e}");
            }
            try
            {
                _replacer?.RestoreAll();
            }
            catch (Exception e)
            {
                Log.LogError($"テクスチャを復元できませんでした: {e}");
            }
            try
            {
                _grazingShadowFade?.Dispose();
            }
            catch (Exception e)
            {
                Log.LogError($"かすめ角の影の補正を解放できませんでした: {e}");
            }
            _grazingShadowFade = null;
            try
            {
                _seaOverlay?.Dispose();
            }
            catch (Exception e)
            {
                Log.LogError($"海面の波を解放できませんでした: {e}");
            }
            _seaOverlay = null;
            DisposeSkyGradient();
            try
            {
                _starField?.Dispose();
            }
            catch (Exception e)
            {
                Log.LogError($"星を解放できませんでした: {e}");
            }
            _starField = null;
            DisposeCloudLayer();
            DisposeTwilightSea();
            DisposeLightmapColor();
            DisposeNightLightmapTexture();
            try
            {
                _shaderBundle?.Dispose();
            }
            catch (Exception e)
            {
                Log.LogError($"シェーダーバンドルを解放できませんでした: {e}");
            }
            _shaderBundle = null;
        }

        private Shader FindShaderOrLog(string shaderName, string featureLabel)
        {
            var shader = _shaderBundle.Find(shaderName);
            if (_shaderBundle.IsLoaded && shader == null)
                Log.LogError($"{featureLabel}のシェーダー {shaderName} が無いか使えないため、{featureLabel}を止めます");
            return shader;
        }

        private GrazingShadowFadeFeature CreateGrazingShadowFade()
        {
            try
            {
                return new GrazingShadowFadeFeature(_settings, FindShaderOrLog(GrazingShadowFadeFeature.ShaderName, "かすめ角の影の補正"));
            }
            catch (Exception e)
            {
                // 例外をそのまま投げる形は採らない。Awake が途中で止まり、テクスチャの差し替えまで動かなくなる
                Log.LogError($"かすめ角の影の補正を初期化できなかったため、補正なしで動かします: {e}");
                return null;
            }
        }

        private SeaOverlayFeature CreateSeaOverlay()
        {
            try
            {
                return new SeaOverlayFeature(_settings,
                    FindShaderOrLog(SeaOverlayFeature.ShaderName, "海面の波"),
                    FindShaderOrLog(SeaOverlayFeature.HazeShaderName, "水平線のかすみ"));
            }
            catch (Exception e)
            {
                Log.LogError($"海面の波を初期化できなかったため、海面の波なしで動かします: {e}");
                return null;
            }
        }

        private StarFieldFeature CreateStarField()
        {
            try
            {
                return new StarFieldFeature(_settings, FindShaderOrLog(StarFieldFeature.ShaderName, "星"));
            }
            catch (Exception e)
            {
                Log.LogError($"星を初期化できなかったため、星なしで動かします: {e}");
                return null;
            }
        }

        private CloudLayerFeature CreateCloudLayer()
        {
            try
            {
                return new CloudLayerFeature(_settings,
                    FindShaderOrLog(CloudLayerFeature.ShaderName, "雲"),
                    FindShaderOrLog(CloudLayerFeature.AnimeShaderName, "雲"));
            }
            catch (Exception e)
            {
                Log.LogError($"雲を初期化できなかったため、ゲームの雲のまま動かします: {e}");
                return null;
            }
        }

        private NightLightmapTextureFeature CreateNightLightmapTexture()
        {
            try
            {
                return new NightLightmapTextureFeature(_settings, FindShaderOrLog(NightLightmapTextureFeature.ShaderName, "夜のライトマップのテクスチャの彩度調整"));
            }
            catch (Exception e)
            {
                Log.LogError($"夜のライトマップのテクスチャの彩度調整を初期化できなかったため、調整なしで動かします: {e}");
                return null;
            }
        }

        private void DisposeSkyGradient()
        {
            try
            {
                _skyGradient?.Dispose();
            }
            catch (Exception e)
            {
                Log.LogError($"空の色の書き換えを解放できませんでした: {e}");
            }
            _skyGradient = null;
        }

        private void DisposeCloudLayer()
        {
            try
            {
                _cloudLayer?.Dispose();
            }
            catch (Exception e)
            {
                Log.LogError($"雲を解放できませんでした: {e}");
            }
            _cloudLayer = null;
        }

        private void DisposeTwilightSea()
        {
            try
            {
                _twilightSea?.Dispose();
            }
            catch (Exception e)
            {
                Log.LogError($"朝夕の海の色の補正を解放できませんでした: {e}");
            }
            _twilightSea = null;
        }

        private void DisposeLightmapColor()
        {
            try
            {
                _lightmapColor?.Dispose();
            }
            catch (Exception e)
            {
                Log.LogError($"夜のライトマップの色の調整を解放できませんでした: {e}");
            }
            _lightmapColor = null;
        }

        private void DisposeNightLightmapTexture()
        {
            try
            {
                _nightLightmapTexture?.Dispose();
            }
            catch (Exception e)
            {
                Log.LogError($"夜のライトマップのテクスチャの彩度調整を解放できませんでした: {e}");
            }
            _nightLightmapTexture = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _invisibleWalls.Restore();
            _replacer.RequestScan();
            _seaOverlay?.RequestScan();
            _twilightSea?.RequestScan();
            _lightmapColor?.RequestScan();
            _nightLightmapTexture?.RequestScan();

            try
            {
                if (scene.name == TitleSceneName)
                    IsWindowShown = false;
                _windowManager?.OnChangedSceneLevel(scene, mode);
            }
            catch (Exception e)
            {
                CloseWindowOnError(e);
            }
        }

        private void OnToggleKeyChanged(object sender, EventArgs e)
        {
            _toggleKey = ParseToggleKey(_settings.ToggleKey.Value);
        }

        private static KeyBind ParseToggleKey(string text)
        {
            var keyBind = new KeyBind(text ?? "");
            if (IsUsableToggleKeyCode(keyBind.keyCode))
                return keyBind;

            Log.LogWarning($"ウィンドウを開閉するキーの設定を読めないため、{Settings.DefaultToggleKey} を使います: \"{text}\"");
            return new KeyBind(Settings.DefaultToggleKey);
        }

        private static bool IsUsableToggleKeyCode(KeyCode keyCode)
        {
            switch (keyCode)
            {
                // 修飾キーだけの指定は通さない。KeyBind は、通常キーが無いと押している間ずっと「押された」と答え、修飾キーを通常キーにすると自分自身の修飾の判定に弾かれて押せない
                case KeyCode.None:
                case KeyCode.LeftAlt:
                case KeyCode.RightAlt:
                case KeyCode.AltGr:
                case KeyCode.LeftControl:
                case KeyCode.RightControl:
                case KeyCode.LeftShift:
                case KeyCode.RightShift:
                case KeyCode.LeftCommand:
                case KeyCode.RightCommand:
                case KeyCode.LeftWindows:
                case KeyCode.RightWindows:
                    return false;
                default:
                    return Enum.IsDefined(typeof(KeyCode), keyCode);
            }
        }

        private void CloseWindowOnError(Exception error)
        {
            Log.LogError($"ウィンドウの処理で例外が出たため、ウィンドウを閉じます: {error}");
            try
            {
                // 開いたままにする形は採らない。同じ例外が毎フレーム出続け、止めたゲーム側の入力も戻らない
                IsWindowShown = false;
            }
            catch (Exception e)
            {
                Log.LogError(e);
            }
        }

        private Dictionary<string, string> FindTextureFiles()
        {
            var folder = Path.Combine(Path.GetDirectoryName(Info.Location), TextureFolderName);
            try
            {
                if (!Directory.Exists(folder))
                {
                    Log.LogWarning($"差し替え用のテクスチャのフォルダがありません: {folder}");
                    return new Dictionary<string, string>();
                }
                var files = TextureFileIndex.Build(Directory.GetFiles(folder));
                Log.LogInfo($"差し替え用のテクスチャを {files.Count} 件見つけました: {folder}");
                return files;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // 例外をそのまま投げる形は採らない。Awake が途中で止まり、Update と OnDestroy が未初期化のまま呼ばれて毎フレーム例外を出す
                Log.LogError($"差し替え用のテクスチャのフォルダを読めなかったため、差し替えを行いません: {folder} ({e.Message})");
                return new Dictionary<string, string>();
            }
        }

        private static void WriteMteLog(MTEUtils.LogLevel level, string message, Exception e)
        {
            switch (level)
            {
                case MTEUtils.LogLevel.Exception:
                    Log.LogError(e);
                    break;
                case MTEUtils.LogLevel.Error:
                    Log.LogError(message);
                    break;
                case MTEUtils.LogLevel.Warning:
                    Log.LogWarning(message);
                    break;
                default:
                    Log.LogInfo(message);
                    break;
            }
        }
    }
}
