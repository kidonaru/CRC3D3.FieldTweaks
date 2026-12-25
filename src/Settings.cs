using BepInEx.Configuration;
using COM3D2.MotionTimelineEditor;
using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    internal sealed class Settings
    {
        public const string DefaultToggleKey = "Alt+F";
        public const float GrazingFadeEndMin = 0.02f;
        public const float GrazingFadeEndMax = 0.5f;
        public const float SeaCausticStrengthDefault = 0.1f;
        public const float SeaCausticStrengthMax = 1f;
        public const float SeaCausticDistanceDefault = 60f;
        public const float SeaCausticDistanceMin = 10f;
        public const float SeaCausticDistanceMax = 300f;
        public const float SeaNightGlowDefault = 0.5f;
        public const float SeaNightGlowMax = 1f;
        public const float SeaCausticScaleDefault = 3f;
        public const float SeaCausticScaleMin = 0.5f;
        public const float SeaCausticScaleMax = 10f;
        public const float SeaCausticFocusDefault = 0.8f;
        public const float SeaCausticFocusMin = 0.1f;
        public const float SeaCausticFocusMax = 2f;
        public const float SeaHazeDayDefault = 0f;
        public const float SeaHazeTwilightDefault = 0f;
        public const float SeaHazeNightDefault = 0.9f;
        public const float SeaHazeStrengthMax = 1f;
        public const float SeaHazeAngleDefault = 4f;
        public const float SeaHazeAngleMin = 0.5f;
        public const float SeaHazeAngleMax = 15f;
        public const float SkyColorStrengthDefault = 1f;
        public const float SkyColorStrengthMax = 1f;
        public const float StarsBrightnessDefault = 1f;
        public const float StarsBrightnessMax = 2f;
        public const float StarsDensityDefault = 0.5f;
        public const float StarsDensityMax = 1f;
        public const float StarsColorSpreadDefault = 0.8f;
        public const float StarsColorSpreadMax = 1f;
        public const float CloudsCoverageDefault = 0.37f;
        public const float CloudsCoverageMax = 1f;
        public const float CloudsNightSaturationDefault = 0.4f;
        public const float CloudsNightSaturationMax = 1f;
        public const float LightmapDaySaturationDefault = 1f;
        public const float LightmapSunsetSaturationDefault = 0.3f;
        public const float LightmapNightSaturationDefault = 0.3f;
        public const float LightmapSaturationMax = 2f;
        public const float LightmapBrightnessDefault = 1f;
        public const float LightmapBrightnessMax = 2f;
        public const float LightmapNightTextureSaturationDefault = 0.4f;
        public const float LightmapNightTextureSaturationMax = 2f;
        public const string LightmapNightTexturesDefault = "crc_Ferriswheel_lit_night";
        /// <summary>ゲームの晴れの空のグラデーションの、昼のキー（日が低い方）の真上の色</summary>
        public static readonly Color DaySkyTopColorDefault = new Color(0f, 0.58f, 0.75f);
        /// <summary>昼の空の地平の既定の色。ゲームの色（0.04, 0.90, 0.95）より淡い水色</summary>
        public static readonly Color DaySkyHorizonColorDefault = new Color(0.698f, 0.867f, 1f);
        /// <summary>ゲームの晴れの空のグラデーションの、夕方のキーの真上の色</summary>
        public static readonly Color SunsetSkyTopColorDefault = new Color(1f, 0.83f, 0.43f);
        /// <summary>ゲームの晴れの空のグラデーションの、夕方のキーの地平の色</summary>
        public static readonly Color SunsetSkyHorizonColorDefault = new Color(1f, 0.53f, 0.16f);
        /// <summary>夜空の真上の既定の色。ゲームの色（0.01, 0.01, 0.04）より明るい紺</summary>
        public static readonly Color NightSkyTopColorDefault = new Color(0.024f, 0.055f, 0.169f);
        /// <summary>夜空の地平の既定の色。ゲームの色（0.07, 0.07, 0.10）より青みのある紺</summary>
        public static readonly Color NightSkyHorizonColorDefault = new Color(0.149f, 0.212f, 0.349f);

        public readonly ConfigEntry<bool> Enabled;
        public readonly ConfigEntry<string> DisabledMaterials;
        public readonly ConfigEntry<float> ScanInterval;
        public readonly ConfigEntry<float> RescanInterval;
        public readonly ConfigEntry<int> AnisoLevel;
        public readonly ConfigEntry<bool> Compress;
        public readonly ConfigEntry<string> ToggleKey;
        public readonly ConfigEntry<float> UIScale;
        public readonly ConfigEntry<int> WindowX;
        public readonly ConfigEntry<int> WindowY;
        public readonly ConfigEntry<int> WindowWidth;
        public readonly ConfigEntry<int> WindowHeight;
        public readonly ConfigEntry<bool> GrazingFadeEnabled;
        public readonly ConfigEntry<float> GrazingFadeEnd;
        public readonly ConfigEntry<float> GrazingFadeStart;
        public readonly ConfigEntry<bool> SeaEnabled;
        public readonly ConfigEntry<float> SeaCausticStrength;
        public readonly ConfigEntry<float> SeaCausticDistance;
        public readonly ConfigEntry<float> SeaNightGlow;
        public readonly ConfigEntry<float> SeaCausticScale;
        public readonly ConfigEntry<float> SeaCausticFocus;
        public readonly ConfigEntry<float> SeaHazeDay;
        public readonly ConfigEntry<float> SeaHazeTwilight;
        public readonly ConfigEntry<float> SeaHazeNight;
        public readonly ConfigEntry<float> SeaHazeAngle;
        public readonly ConfigEntry<bool> TwilightEnabled;
        public readonly ConfigEntry<Color> TwilightSkyTopColor;
        public readonly ConfigEntry<Color> TwilightSkyHorizonColor;
        public readonly ConfigEntry<Color> TwilightDuskSkyColor;
        public readonly ConfigEntry<Color> TwilightSeaColor;
        public readonly ConfigEntry<bool> SkyColorEnabled;
        public readonly ConfigEntry<float> SkyColorStrength;
        public readonly ConfigEntry<Color> DaySkyTopColor;
        public readonly ConfigEntry<Color> DaySkyHorizonColor;
        public readonly ConfigEntry<Color> SunsetSkyTopColor;
        public readonly ConfigEntry<Color> SunsetSkyHorizonColor;
        public readonly ConfigEntry<Color> NightSkyTopColor;
        public readonly ConfigEntry<Color> NightSkyHorizonColor;
        public readonly ConfigEntry<bool> StarsEnabled;
        public readonly ConfigEntry<float> StarsBrightness;
        public readonly ConfigEntry<float> StarsDensity;
        public readonly ConfigEntry<float> StarsColorSpread;
        public readonly ConfigEntry<bool> CloudsEnabled;
        public readonly ConfigEntry<bool> CloudsAnimeStyle;
        public readonly ConfigEntry<float> CloudsCoverage;
        public readonly ConfigEntry<float> CloudsNightSaturation;
        public readonly ConfigEntry<bool> LightmapEnabled;
        public readonly ConfigEntry<float> LightmapDaySaturation;
        public readonly ConfigEntry<float> LightmapDayBrightness;
        public readonly ConfigEntry<float> LightmapSunsetSaturation;
        public readonly ConfigEntry<float> LightmapSunsetBrightness;
        public readonly ConfigEntry<float> LightmapNightSaturation;
        public readonly ConfigEntry<float> LightmapNightBrightness;
        public readonly ConfigEntry<float> LightmapNightTextureSaturation;
        public readonly ConfigEntry<string> LightmapNightTextures;

        public readonly ConfigEntry<bool> PassThroughWalls;

        private readonly ConfigFile _config;

        public Settings(ConfigFile config)
        {
            PassThroughWalls = config.Bind("Movement", "PassThroughWalls", true,
                "主人公だけが屋外の見えない壁を通り抜けられます。見える柵や壁の高さまでは衝突判定を残します。床のない場所では落下します。");
            Enabled = config.Bind("General", "Enabled", true, "テクスチャの差し替えを有効にします。無効にすると元のテクスチャへ戻します。");
            DisabledMaterials = config.Bind("General", "DisabledMaterials", "",
                $"差し替えを止めるマテリアル名。複数あるときは {DisabledMaterialList.Separator} で区切ります。ウィンドウのチェックを外すとここに入ります。");
            ScanInterval = config.Bind("General", "ScanInterval", 3f,
                new ConfigDescription("差し替えていないテクスチャや、重ねていない海が残っているときに探す間隔（秒）。", new AcceptableValueRange<float>(0.5f, 60f)));
            RescanInterval = config.Bind("General", "RescanInterval", 30f,
                new ConfigDescription("すべて差し替え済みのときに、後から読み込まれた同名のマテリアルを探し直す間隔（秒）。", new AcceptableValueRange<float>(5f, 600f)));
            AnisoLevel = config.Bind("Texture", "AnisoLevel", 16,
                new ConfigDescription("差し替えたテクスチャの異方性フィルタの強さ。大きいほど斜めから見た地面がぼやけにくい。次に読み込むテクスチャから効きます。",
                    new AcceptableValueRange<int>(1, 16)));
            Compress = config.Bind("Texture", "Compress", true,
                "差し替えたテクスチャを圧縮してビデオメモリを節約します。次に読み込むテクスチャから効きます。");
            ToggleKey = config.Bind("Window", "ToggleKey", DefaultToggleKey,
                "ウィンドウを開閉するキー。Ctrl・Shift・Alt と Unity の KeyCode 名を + でつなぎます（例: Alt+F、Ctrl+Shift+F5）。読めない値や修飾キーだけの値は既定のキーになります。");
            UIScale = config.Bind("Window", "UIScale", 1f,
                new ConfigDescription("ウィンドウの表示倍率。", new AcceptableValueRange<float>(GUIScale.MinScale, GUIScale.MaxScale)));
            WindowX = config.Bind("Window", "X", -1, "ウィンドウの位置（左）。負の値なら画面の右寄せで開きます。");
            WindowY = config.Bind("Window", "Y", -1, "ウィンドウの位置（上）。負の値なら画面の右寄せで開きます。");
            WindowWidth = config.Bind("Window", "Width", 345, "ウィンドウの幅。");
            WindowHeight = config.Bind("Window", "Height", 400, "ウィンドウの高さ。");
            GrazingFadeEnabled = config.Bind("Shadow", "GrazingFadeEnabled", true,
                "光とほぼ平行な面で、メインライトの影を全影へ寄せて縞を消します。");
            GrazingFadeEnd = config.Bind("Shadow", "GrazingFadeEnd", GrazingFadeRange.DefaultEnd,
                new ConfigDescription("面の法線と光の向きの内積がこの値より大きい面は変えません（0.15 は約 9°）。",
                    new AcceptableValueRange<float>(GrazingFadeEndMin, GrazingFadeEndMax)));
            GrazingFadeStart = config.Bind("Shadow", "GrazingFadeStart", GrazingFadeRange.DefaultStart,
                new ConfigDescription("面の法線と光の向きの内積がこの値以下の面は全影にします。GrazingFadeEnd 以上にすると、GrazingFadeEnd は自動で少し上へずらします。",
                    new AcceptableValueRange<float>(-1f, 0.4f)));
            SeaEnabled = config.Bind("Sea", "Enabled", true,
                "島の海面に、波の陰影・空の映り込み・光の照り返し・白波・海底の光の網目を重ねます。");
            SeaCausticStrength = config.Bind("Sea", "CausticStrength", SeaCausticStrengthDefault,
                new ConfigDescription("近くの海底に落ちる光の網目の明るさ。0 で消えます。",
                    new AcceptableValueRange<float>(0f, SeaCausticStrengthMax)));
            SeaCausticDistance = config.Bind("Sea", "CausticDistance", SeaCausticDistanceDefault,
                new ConfigDescription("光の網目が消える距離（m）。カメラから離れるほど薄くなります。",
                    new AcceptableValueRange<float>(SeaCausticDistanceMin, SeaCausticDistanceMax)));
            SeaNightGlow = config.Bind("Sea", "NightGlow", SeaNightGlowDefault,
                new ConfigDescription("夜の海に足す光の明るさ。波の映り込みと、所々で光る波頭・光の網目に効きます。0 で消えます。",
                    new AcceptableValueRange<float>(0f, SeaNightGlowMax)));
            SeaCausticScale = config.Bind("Sea", "CausticScale", SeaCausticScaleDefault,
                new ConfigDescription("光の網目の細かさ。大きいほど網目が小さくなります。",
                    new AcceptableValueRange<float>(SeaCausticScaleMin, SeaCausticScaleMax)));
            SeaCausticFocus = config.Bind("Sea", "CausticFocus", SeaCausticFocusDefault,
                new ConfigDescription("光を集める強さ。小さいとぼんやりした斑になり、大きいと線が増えて細くなります。",
                    new AcceptableValueRange<float>(SeaCausticFocusMin, SeaCausticFocusMax)));
            SeaHazeDay = config.Bind("Sea", "HazeDay", SeaHazeDayDefault,
                new ConfigDescription("昼の水平線のかすみの濃さ。遠くの海を地平の空の色へ寄せ、海と空の境目をなじませます。0 で消えます。",
                    new AcceptableValueRange<float>(0f, SeaHazeStrengthMax)));
            SeaHazeTwilight = config.Bind("Sea", "HazeTwilight", SeaHazeTwilightDefault,
                new ConfigDescription("朝焼けと夕焼けの水平線のかすみの濃さ。海と空の明るさが近いので、濃いと境目が消えます。0 で消えます。",
                    new AcceptableValueRange<float>(0f, SeaHazeStrengthMax)));
            SeaHazeNight = config.Bind("Sea", "HazeNight", SeaHazeNightDefault,
                new ConfigDescription("夜と深夜の水平線のかすみの濃さ。0 で消えます。",
                    new AcceptableValueRange<float>(0f, SeaHazeStrengthMax)));
            SeaHazeAngle = config.Bind("Sea", "HazeAngle", SeaHazeAngleDefault,
                new ConfigDescription("水平線のかすみの幅（度）。海の見えている端から、見下ろす向きにこの角度までかすませます。",
                    new AcceptableValueRange<float>(SeaHazeAngleMin, SeaHazeAngleMax)));
            TwilightEnabled = config.Bind("Twilight", "Enabled", true,
                "朝夕の空と海が緑に濁らないよう、夕焼けの橙と昼の水色の間、夜の紺と夕焼けの黄色の間に色を足します。");
            TwilightSkyTopColor = config.Bind("Twilight", "SkyTopColor", new Color(0.55f, 0.62f, 0.85f),
                "朝夕の空の、真上の色。");
            TwilightSkyHorizonColor = config.Bind("Twilight", "SkyHorizonColor", new Color(0.95f, 0.80f, 0.70f),
                "朝夕の空の、地平の色。");
            TwilightDuskSkyColor = config.Bind("Twilight", "DuskSkyColor", new Color(0.30f, 0.22f, 0.45f),
                "日の出前・日の入り後の空の色。夜の紺と夕焼けの黄色の間で、空が暗い黄緑に濁るところへ足します。");
            TwilightSeaColor = config.Bind("Twilight", "SeaColor", new Color(0.3f, 0.5f, 1f),
                "朝夕の海の昼側の色味。昼と夕方が混ざるほど、海の昼の色味をこの色へ寄せます。");
            SkyColorEnabled = config.Bind("SkyColor", "Enabled", true,
                "昼・夕方・夜の空の色を変えます。空を映す海の色も変わります。無効にするとゲームの空の色へ戻します。");
            SkyColorStrength = config.Bind("SkyColor", "Strength", SkyColorStrengthDefault,
                new ConfigDescription("空の色の強さ。0 でゲームのまま、1 で設定の色になります。",
                    new AcceptableValueRange<float>(0f, SkyColorStrengthMax)));
            DaySkyTopColor = config.Bind("DaySky", "TopColor", DaySkyTopColorDefault,
                "昼の空の、真上の色。");
            DaySkyHorizonColor = config.Bind("DaySky", "HorizonColor", DaySkyHorizonColorDefault,
                "昼の空の、地平の色。地平より下の空にも使います。曇りの日の地平には効きません。");
            SunsetSkyTopColor = config.Bind("SunsetSky", "TopColor", SunsetSkyTopColorDefault,
                "朝焼けと夕焼けの空の、真上の色。");
            SunsetSkyHorizonColor = config.Bind("SunsetSky", "HorizonColor", SunsetSkyHorizonColorDefault,
                "朝焼けと夕焼けの空の、地平の色。地平より下の空にも使います。曇りの日の地平には効きません。");
            NightSkyTopColor = config.Bind("NightSky", "TopColor", NightSkyTopColorDefault,
                "夜空の、真上の色。");
            NightSkyHorizonColor = config.Bind("NightSky", "HorizonColor", NightSkyHorizonColorDefault,
                "夜空の、地平の色。地平より下の空にも使います。");
            StarsEnabled = config.Bind("Stars", "Enabled", true,
                "夜空に星を描きます。暗くなりきってから現れ、雲の向こうと曇りの日には見えません。");
            StarsBrightness = config.Bind("Stars", "Brightness", StarsBrightnessDefault,
                new ConfigDescription("星の明るさ。0 で消えます。",
                    new AcceptableValueRange<float>(0f, StarsBrightnessMax)));
            StarsDensity = config.Bind("Stars", "Density", StarsDensityDefault,
                new ConfigDescription("星の量。0 で消えます。",
                    new AcceptableValueRange<float>(0f, StarsDensityMax)));
            StarsColorSpread = config.Bind("Stars", "ColorSpread", StarsColorSpreadDefault,
                new ConfigDescription("星の色づきの強さ。0 で白だけ、大きいほど青い星と橙の星がはっきりします。",
                    new AcceptableValueRange<float>(0f, StarsColorSpreadMax)));
            CloudsEnabled = config.Bind("Clouds", "Enabled", true,
                "空の雲を、立体的に描く雲へ置き換えます。無効にするとゲームの雲へ戻します。");
            CloudsAnimeStyle = config.Bind("Clouds", "AnimeStyle", true,
                "雲をアニメ調にし、輪郭をくっきりさせて陰影に段を付けます。無効にすると輪郭のやわらかい雲になります。");
            CloudsCoverage = config.Bind("Clouds", "Coverage", CloudsCoverageDefault,
                new ConfigDescription("雲の量。大きいほど空を覆います。曇りの日は、この値が小さくても雲が増えます。",
                    new AcceptableValueRange<float>(0f, CloudsCoverageMax)));
            CloudsNightSaturation = config.Bind("Clouds", "NightSaturation", CloudsNightSaturationDefault,
                new ConfigDescription("夜の雲の彩度。小さいほど青みが抜けて灰色に近づき、1 でゲームの雲の色のままになります。",
                    new AcceptableValueRange<float>(0f, CloudsNightSaturationMax)));
            LightmapEnabled = config.Bind("Lightmap", "Enabled", true,
                "昼・夕方・夜のライトマップの色を調整します。無効にすると元の色へ戻します。");
            LightmapDaySaturation = config.Bind("Lightmap", "DaySaturation", LightmapDaySaturationDefault,
                new ConfigDescription("昼のライトマップの色の彩度。1 でゲームのまま、0 で無彩色になります。",
                    new AcceptableValueRange<float>(0f, LightmapSaturationMax)));
            LightmapDayBrightness = config.Bind("Lightmap", "DayBrightness", LightmapBrightnessDefault,
                new ConfigDescription("昼のライトマップの明るさ。1 でゲームのままです。",
                    new AcceptableValueRange<float>(0f, LightmapBrightnessMax)));
            LightmapSunsetSaturation = config.Bind("Lightmap", "SunsetSaturation", LightmapSunsetSaturationDefault,
                new ConfigDescription("夕方のライトマップの色の彩度。1 でゲームのまま、0 で無彩色になります。",
                    new AcceptableValueRange<float>(0f, LightmapSaturationMax)));
            LightmapSunsetBrightness = config.Bind("Lightmap", "SunsetBrightness", LightmapBrightnessDefault,
                new ConfigDescription("夕方のライトマップの明るさ。1 でゲームのままです。",
                    new AcceptableValueRange<float>(0f, LightmapBrightnessMax)));
            LightmapNightSaturation = config.Bind("Lightmap", "NightSaturation", LightmapNightSaturationDefault,
                new ConfigDescription("夜と深夜のライトマップの青みがかった色の彩度。1 でゲームのまま、0 で無彩色になります。窓の灯りなどの暖色は変えません。",
                    new AcceptableValueRange<float>(0f, LightmapSaturationMax)));
            LightmapNightBrightness = config.Bind("Lightmap", "NightBrightness", LightmapBrightnessDefault,
                new ConfigDescription("夜と深夜のライトマップの明るさ。1 でゲームのままです。",
                    new AcceptableValueRange<float>(0f, LightmapBrightnessMax)));
            LightmapNightTextureSaturation = config.Bind("Lightmap", "NightTextureSaturation", LightmapNightTextureSaturationDefault,
                new ConfigDescription("夜用に焼かれたライトマップのテクスチャ（既定では観覧車）の彩度。1 でゲームのまま、0 で無彩色になります。",
                    new AcceptableValueRange<float>(0f, LightmapNightTextureSaturationMax)));
            LightmapNightTextures = config.Bind("Lightmap", "NightTextures", LightmapNightTexturesDefault,
                $"彩度を変えるライトマップのテクスチャ名。複数あるときは {DisabledMaterialList.Separator} で区切ります。");
            _config = config;
        }

        /// <summary>
        /// ウィンドウの位置と大きさを、設定ファイルへ 1 回の書き出しで保存する
        /// </summary>
        public void SaveWindowPlacement(int x, int y, int width, int height)
        {
            var saveOnConfigSet = _config.SaveOnConfigSet;
            _config.SaveOnConfigSet = false;
            try
            {
                WindowX.Value = x;
                WindowY.Value = y;
                WindowWidth.Value = width;
                WindowHeight.Value = height;
            }
            finally
            {
                _config.SaveOnConfigSet = saveOnConfigSet;
            }
            _config.Save();
        }
    }
}
