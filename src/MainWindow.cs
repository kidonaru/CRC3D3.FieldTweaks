using COM3D2.MotionTimelineEditor;
using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 差し替え対象のマテリアルを一覧し、全体とマテリアルごとの有効・無効を切り替えるウィンドウ
    /// </summary>
    internal sealed class MainWindow : DockableWindowBase
    {
        private const int WindowId = 815378;
        private const int MinContentWidth = 345;
        private const int MinContentHeight = 360;
        private const int InitialRightMargin = 30;
        private const int InitialTop = 100;

        private const float RowHeight = 20f;
        private const float AllButtonWidth = 75f;
        private const float AppliedCountWidth = 50f;
        private const float ScrollBarWidth = 20f;
        private const float GrazingFadeLabelWidth = 40f;
        private const float GrazingFadeEndStep = 0.01f;
        private const float SeaCausticLabelWidth = 60f;
        private const float SeaCausticStrengthStep = 0.01f;
        private const float SeaCausticDistanceStep = 10f;
        private const float SeaCausticScaleStep = 0.1f;
        private const float SeaNightGlowStep = 0.01f;
        private const float SeaCausticFocusStep = 0.05f;
        private const float SeaHazeLabelWidth = 80f;
        private const float SeaHazeStrengthStep = 0.01f;
        private const float SeaHazeAngleStep = 0.5f;
        private const float SkyLabelWidth = 50f;
        private const float SkyColorStrengthStep = 0.01f;
        private const float StarsStep = 0.01f;
        private const float CloudsLabelWidth = 60f;
        private const float CloudsStep = 0.01f;
        private const float LightmapLabelWidth = 80f;
        private const float LightmapStep = 0.01f;
        private const float TimeLabelWidth = 60f;
        private const float TimeStep = 0.05f;
        private const float TimeDragSensitivity = 0.01f;
        private const float HoursPerDay = 24f;
        private const float DebugDefaultTime = 12f;
        private const float CloudTimeMaxMinutes = 60f;
        private const float CloudTimeStep = 0.1f;
        private const float SecondsPerMinute = 60f;
        /// <summary>フッターのデバッグの行数（時刻の固定の切り替え、時刻、雲の時間）</summary>
        private const int FooterRows = 3;
        private const float FooterLineHeight = 1f;
        private const float SectionSpace = 6f;
        private const float TabSpace = 5f;
        private static readonly Color SectionColor = Color.white;
        private static GUIStyle _sectionStyle;

        /// <summary>並びは TabTitles と同じ</summary>
        private enum Tab
        {
            Sky,
            Sea,
            LightAndShadow,
            Texture,
            Movement,
        }

        private static readonly string[] TabTitles = { "空", "海", "光と影", "テクスチャ", "移動" };

        private readonly Plugin _plugin;
        private readonly Settings _settings;
        private readonly TextureReplacer _replacer;
        private readonly GUIView _rootView = new GUIView();
        private readonly GUIView _contentView = new GUIView();
        private RectInt? _unsavedPlacement;
        private Tab _selectedTab;
        private float _tabScroll;

        public MainWindow(Plugin plugin, Settings settings, TextureReplacer replacer)
        {
            _plugin = plugin;
            _settings = settings;
            _replacer = replacer;
        }

        protected override int windowId => WindowId;
        protected override string windowTitle => "FieldTweaks " + MyPluginInfo.PLUGIN_VERSION;
        // 倍率に関係なく同じ値にする形は採らない。窓の中身は倍率で割った大きさで描かれるので、倍率を上げるとボタンが窓からはみ出す
        protected override int minWidth => Mathf.CeilToInt(MinContentWidth * GUIScale.scale);
        protected override int minHeight => Mathf.CeilToInt(MinContentHeight * GUIScale.scale);

        public override void Init()
        {
            base.Init();
            InitView();
        }

        public override void Update()
        {
            base.Update();
            // リサイズのときの下限だけに任せる形は採らない。設定で倍率を上げたときに、窓が下限より小さいまま残る
            var rect = windowRect;
            if (rect.width < minWidth || rect.height < minHeight)
            {
                rect.width = Mathf.Max(rect.width, minWidth);
                rect.height = Mathf.Max(rect.height, minHeight);
                // 左上を動かさずに広げる形は採らない。画面の右寄せで開いた窓が、広がった分だけ画面の外へ出る
                rect.x = Mathf.Max(Mathf.Min(rect.x, Screen.width - rect.width), 0f);
                rect.y = Mathf.Max(Mathf.Min(rect.y, Screen.height - rect.height), 0f);
                windowRect = rect;
            }
            if (!Input.GetMouseButton(0))
                SavePlacement();
        }

        public override void OnLoad()
        {
            isShowWnd = true;
            base.OnLoad();
        }

        public override void OnScreenSizeChanged()
        {
            // 位置だけを画面内へ寄せる形は採らない。画面が窓より小さくなったときに、窓の端が画面の外に残る
            var rect = windowRect;
            rect.width = Mathf.Max(Mathf.Min(rect.width, Screen.width), minWidth);
            rect.height = Mathf.Max(Mathf.Min(rect.height, Screen.height), minHeight);
            windowRect = rect;

            base.OnScreenSizeChanged();
        }

        public override void Close()
        {
            base.Close();
            SavePlacement();

            // 無条件に false を入れる形は採らない。プラグインが閉じる途中でここへ来たときに、閉じる処理へもう一度入る
            if (_plugin.IsWindowShown)
                _plugin.IsWindowShown = false;
        }

        protected override void LoadPlacement(out int x, out int y, out int width, out int height)
        {
            width = Mathf.Min(_settings.WindowWidth.Value, Screen.width);
            height = Mathf.Min(_settings.WindowHeight.Value, Screen.height);
            x = _settings.WindowX.Value;
            y = _settings.WindowY.Value;

            // 基底に任せて中央へ出す形は採らない。開いた直後に、見たい地面がウィンドウで隠れる
            if (x < 0 || y < 0)
            {
                x = Mathf.Max(Screen.width - width - InitialRightMargin, 0);
                y = InitialTop;
            }
        }

        protected override void StorePlacement(int x, int y, int width, int height)
        {
            // ここで設定へ書く形は採らない。ドラッグ中は毎フレーム呼ばれ、そのたびに設定ファイルを書き出すことになる
            _unsavedPlacement = new RectInt(x, y, width, height);
        }

        protected override void OnSizeChanged(int width, int height)
        {
            InitView();
        }

        protected override void DrawContent()
        {
            _rootView.ResetLayout();
            var view = _contentView;
            view.ResetLayout();

            var tabRect = view.GetDrawRect(-1, TabBarDrawer.TAB_HEIGHT);
            // 右クリックを TabBarDrawer に渡す形は採らない。ドッキング用のタブメニューとして登録され、中身が無いまま閉じるだけになる
            if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                && tabRect.Contains(Event.current.mousePosition))
                Event.current.Use();
            TabBarDrawer.Draw(WindowId, TabTitles, (int)_selectedTab, new TabBarDrawer.Geometry
            {
                x = tabRect.x, y = tabRect.y, availableWidth = tabRect.width,
                headerHeight = tabRect.yMax
            }, ref _tabScroll, (index, _) => SelectTab((Tab)index), index => SelectTab((Tab)index));
            view.NextElement(tabRect);
            view.AddSpace(TabSpace);

            // タブの中身ごとにスクロールさせない形（窓の高さに収める形）は採らない。窓を小さくしたときに下の行が押せなくなる
            var footerHeight = FooterLineHeight + view.margin + (RowHeight + view.margin) * FooterRows;
            var scrollHeight = view.viewRect.height - view.currentPos.y - view.padding.y * 2 - footerHeight;
            view.BeginScrollView(-1, scrollHeight, GUIView.AutoScrollViewRect, false, true);
            switch (_selectedTab)
            {
                case Tab.Sky:
                    DrawSkyTab(view);
                    break;
                case Tab.Sea:
                    DrawSeaTab(view);
                    break;
                case Tab.LightAndShadow:
                    DrawLightAndShadowTab(view);
                    break;
                case Tab.Texture:
                    DrawTextureTab(view);
                    break;
                case Tab.Movement:
                    DrawMovementTab(view);
                    break;
            }

            // 無効のまま次のフレームへ持ち越す形は採らない。スクロールバーまで操作できなくなる
            view.SetEnabled(true);
            view.EndScrollView();

            // EndScrollView の後の位置から続けて描く形は採らない。ビューの原点が二重に足され、フッターが窓の下へはみ出す
            view.currentPos = new Vector2(0f, view.viewRect.height - view.padding.y * 2 - footerHeight);
            view.DrawHorizontalLine(Color.gray);
            DrawTimeDebug(view);
            view.SetEnabled(true);
            DrawCloudTimeDebug(view);
        }

        private void DrawMovementTab(GUIView view)
        {
            view.DrawToggle("屋外の見えない壁を通り抜ける", _settings.PassThroughWalls.Value, -1, RowHeight,
                value => _settings.PassThroughWalls.Value = value);
            view.DrawLabel("見える柵や壁の高さまでは衝突判定を残します。", -1, RowHeight);
            view.DrawLabel("主人公のみ。床のない場所では落下します。", -1, RowHeight, textColor: Color.yellow);
        }

        private void SelectTab(Tab tab)
        {
            if (tab == _selectedTab)
                return;
            _selectedTab = tab;
            // 前のタブのスクロール位置を引き継ぐ形は採らない。短いタブへ移ると、中身より下を見たまま何も表示されない
            _contentView.scrollPosition = Vector2.zero;
            GUI.FocusControl(null);
            GUIUtility.keyboardControl = 0;
            ColorPickerWindow.instance.Close();
        }

        private void DrawSkyTab(GUIView view)
        {
            DrawSection(view, "朝夕の空と海");
            view.DrawToggle("緑の濁りを消す", _settings.TwilightEnabled.Value, -1, RowHeight,
                value => _settings.TwilightEnabled.Value = value);

            DrawSection(view, "空の色");
            view.DrawToggle("空の色を変える", _settings.SkyColorEnabled.Value, -1, RowHeight,
                value => _settings.SkyColorEnabled.Value = value);
            view.SetEnabled(_settings.SkyColorEnabled.Value);
            DrawSkyColor(view, "昼の真上", "昼の空の真上の色", _settings.DaySkyTopColor, "昼の空の、真上の色");
            DrawSkyColor(view, "昼の地平", "昼の空の地平の色", _settings.DaySkyHorizonColor, "昼の空の、地平の色。地平より下の空にも使います。曇りの日の地平には効きません");
            DrawSkyColor(view, "夕方の真上", "夕方の空の真上の色", _settings.SunsetSkyTopColor, "朝焼けと夕焼けの空の、真上の色");
            DrawSkyColor(view, "夕方の地平", "夕方の空の地平の色", _settings.SunsetSkyHorizonColor, "朝焼けと夕焼けの空の、地平の色。地平より下の空にも使います。曇りの日の地平には効きません");
            DrawSkyColor(view, "夜の真上", "夜空の真上の色", _settings.NightSkyTopColor, "夜空の、真上の色");
            DrawSkyColor(view, "夜の地平", "夜空の地平の色", _settings.NightSkyHorizonColor, "夜空の、地平の色。地平より下の空にも使います");
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "強さ",
                labelWidth = SkyLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = 0f,
                max = Settings.SkyColorStrengthMax,
                snapStep = SkyColorStrengthStep,
                defaultValue = Settings.SkyColorStrengthDefault,
                value = _settings.SkyColorStrength.Value,
                onChanged = value => _settings.SkyColorStrength.Value = value,
                tooltip = "空の色の強さ。0 でゲームのまま、1 で上の色になります",
            });

            DrawSection(view, "星");
            view.DrawToggle("星を描く", _settings.StarsEnabled.Value, -1, RowHeight,
                value => _settings.StarsEnabled.Value = value);
            view.SetEnabled(_settings.StarsEnabled.Value);
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "明るさ",
                labelWidth = SkyLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = 0f,
                max = Settings.StarsBrightnessMax,
                snapStep = StarsStep,
                defaultValue = Settings.StarsBrightnessDefault,
                value = _settings.StarsBrightness.Value,
                onChanged = value => _settings.StarsBrightness.Value = value,
                tooltip = "星の明るさ。0 で消えます",
            });
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "量",
                labelWidth = SkyLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = 0f,
                max = Settings.StarsDensityMax,
                snapStep = StarsStep,
                defaultValue = Settings.StarsDensityDefault,
                value = _settings.StarsDensity.Value,
                onChanged = value => _settings.StarsDensity.Value = value,
                tooltip = "星の量。0 で消えます",
            });
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "色づき",
                labelWidth = SkyLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = 0f,
                max = Settings.StarsColorSpreadMax,
                snapStep = StarsStep,
                defaultValue = Settings.StarsColorSpreadDefault,
                value = _settings.StarsColorSpread.Value,
                onChanged = value => _settings.StarsColorSpread.Value = value,
                tooltip = "星の色づきの強さ。0 で白だけ、大きいほど青い星と橙の星がはっきりします",
            });

            DrawSection(view, "雲");
            view.DrawToggle("立体的な雲を描く", _settings.CloudsEnabled.Value, -1, RowHeight,
                value => _settings.CloudsEnabled.Value = value);
            view.SetEnabled(_settings.CloudsEnabled.Value);
            view.DrawToggle("アニメ調にする", _settings.CloudsAnimeStyle.Value, -1, RowHeight,
                value => _settings.CloudsAnimeStyle.Value = value,
                "雲の輪郭をくっきりさせ、陰影に段を付けます。切ると輪郭のやわらかい雲になります");
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "量",
                labelWidth = CloudsLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = 0f,
                max = Settings.CloudsCoverageMax,
                snapStep = CloudsStep,
                defaultValue = Settings.CloudsCoverageDefault,
                value = _settings.CloudsCoverage.Value,
                onChanged = value => _settings.CloudsCoverage.Value = value,
                tooltip = "雲の量。大きいほど空を覆います。曇りの日は、この値が小さくても雲が増えます",
            });
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "夜の彩度",
                labelWidth = CloudsLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = 0f,
                max = Settings.CloudsNightSaturationMax,
                snapStep = CloudsStep,
                defaultValue = Settings.CloudsNightSaturationDefault,
                value = _settings.CloudsNightSaturation.Value,
                onChanged = value => _settings.CloudsNightSaturation.Value = value,
                tooltip = "夜の雲の彩度。小さいほど青みが抜けて灰色に近づき、1 でゲームの雲の色のままになります",
            });
        }

        private void DrawLightAndShadowTab(GUIView view)
        {
            DrawSection(view, "影");
            view.DrawToggle("かすめ角の影を弱める", _settings.GrazingFadeEnabled.Value, -1, RowHeight,
                value => _settings.GrazingFadeEnabled.Value = value);
            view.SetEnabled(_settings.GrazingFadeEnabled.Value);
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "幅",
                labelWidth = GrazingFadeLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = Settings.GrazingFadeEndMin,
                max = Settings.GrazingFadeEndMax,
                snapStep = GrazingFadeEndStep,
                defaultValue = GrazingFadeRange.DefaultEnd,
                value = _settings.GrazingFadeEnd.Value,
                onChanged = value => _settings.GrazingFadeEnd.Value = value,
                tooltip = "面の法線と光の向きの内積がこの値より大きい面は変えません",
            });

            DrawSection(view, "ライトマップの色");
            view.DrawToggle("色を調整する", _settings.LightmapEnabled.Value, -1, RowHeight,
                value => _settings.LightmapEnabled.Value = value);
            view.SetEnabled(_settings.LightmapEnabled.Value);
            DrawLightmapTone(view, "昼", _settings.LightmapDaySaturation, _settings.LightmapDayBrightness,
                Settings.LightmapDaySaturationDefault, "昼のライトマップの色の彩度。1 でゲームのまま、0 で無彩色になります");
            DrawLightmapTone(view, "夕方", _settings.LightmapSunsetSaturation, _settings.LightmapSunsetBrightness,
                Settings.LightmapSunsetSaturationDefault, "夕方のライトマップの色の彩度。1 でゲームのまま、0 で無彩色になります");
            DrawLightmapTone(view, "夜", _settings.LightmapNightSaturation, _settings.LightmapNightBrightness,
                Settings.LightmapNightSaturationDefault,
                "夜と深夜のライトマップの青みがかった色の彩度。1 でゲームのまま、0 で無彩色になります。窓の灯りなどの暖色は変えません");
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "観覧車",
                labelWidth = LightmapLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = 0f,
                max = Settings.LightmapNightTextureSaturationMax,
                snapStep = LightmapStep,
                defaultValue = Settings.LightmapNightTextureSaturationDefault,
                value = _settings.LightmapNightTextureSaturation.Value,
                onChanged = value => _settings.LightmapNightTextureSaturation.Value = value,
                tooltip = "夜用に焼かれた観覧車のライトマップの彩度。1 でゲームのまま、0 で無彩色になります。対象のテクスチャは設定ファイルの NightTextures で増やせます",
            });
        }

        private void DrawSeaTab(GUIView view)
        {
            DrawSection(view, "海面");
            view.DrawToggle("波を重ねる", _settings.SeaEnabled.Value, -1, RowHeight,
                value => _settings.SeaEnabled.Value = value);
            view.SetEnabled(_settings.SeaEnabled.Value);
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "光の網目",
                labelWidth = SeaCausticLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = 0f,
                max = Settings.SeaCausticStrengthMax,
                snapStep = SeaCausticStrengthStep,
                defaultValue = Settings.SeaCausticStrengthDefault,
                value = _settings.SeaCausticStrength.Value,
                onChanged = value => _settings.SeaCausticStrength.Value = value,
                tooltip = "近くの海底に落ちる光の網目の明るさ。0 で消えます",
            });
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "距離",
                labelWidth = SeaCausticLabelWidth,
                width = -1,
                fieldType = FloatFieldType.Int,
                min = Settings.SeaCausticDistanceMin,
                max = Settings.SeaCausticDistanceMax,
                snapStep = SeaCausticDistanceStep,
                defaultValue = Settings.SeaCausticDistanceDefault,
                value = _settings.SeaCausticDistance.Value,
                onChanged = value => _settings.SeaCausticDistance.Value = value,
                tooltip = "光の網目が消える距離（m）",
            });
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "細かさ",
                labelWidth = SeaCausticLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = Settings.SeaCausticScaleMin,
                max = Settings.SeaCausticScaleMax,
                snapStep = SeaCausticScaleStep,
                defaultValue = Settings.SeaCausticScaleDefault,
                value = _settings.SeaCausticScale.Value,
                onChanged = value => _settings.SeaCausticScale.Value = value,
                tooltip = "大きいほど網目が小さくなります",
            });
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "集光",
                labelWidth = SeaCausticLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = Settings.SeaCausticFocusMin,
                max = Settings.SeaCausticFocusMax,
                snapStep = SeaCausticFocusStep,
                defaultValue = Settings.SeaCausticFocusDefault,
                value = _settings.SeaCausticFocus.Value,
                onChanged = value => _settings.SeaCausticFocus.Value = value,
                tooltip = "小さいとぼんやりした斑になり、大きいと線が増えて細くなります",
            });
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "夜の光",
                labelWidth = SeaCausticLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = 0f,
                max = Settings.SeaNightGlowMax,
                snapStep = SeaNightGlowStep,
                defaultValue = Settings.SeaNightGlowDefault,
                value = _settings.SeaNightGlow.Value,
                onChanged = value => _settings.SeaNightGlow.Value = value,
                tooltip = "夜の海に足す光の明るさ。0 で消えます",
            });
            DrawSeaHaze(view, "昼", _settings.SeaHazeDay, Settings.SeaHazeDayDefault,
                "昼の水平線のかすみの濃さ。遠くの海を地平の空の色へ寄せます。0 で消えます");
            DrawSeaHaze(view, "朝夕", _settings.SeaHazeTwilight, Settings.SeaHazeTwilightDefault,
                "朝焼けと夕焼けの水平線のかすみの濃さ。海と空の明るさが近いので、濃いと境目が消えます。0 で消えます");
            DrawSeaHaze(view, "夜", _settings.SeaHazeNight, Settings.SeaHazeNightDefault,
                "夜と深夜の水平線のかすみの濃さ。0 で消えます");
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "かすみの幅",
                labelWidth = SeaHazeLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = Settings.SeaHazeAngleMin,
                max = Settings.SeaHazeAngleMax,
                snapStep = SeaHazeAngleStep,
                defaultValue = Settings.SeaHazeAngleDefault,
                value = _settings.SeaHazeAngle.Value,
                onChanged = value => _settings.SeaHazeAngle.Value = value,
                tooltip = "水平線のかすみの幅（度）。海の見えている端から、この角度までかすませます",
            });
        }

        private static void DrawSeaHaze(GUIView view, string timeName,
            BepInEx.Configuration.ConfigEntry<float> strength, float strengthDefault, string tooltip)
        {
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = timeName + "のかすみ",
                labelWidth = SeaHazeLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = 0f,
                max = Settings.SeaHazeStrengthMax,
                snapStep = SeaHazeStrengthStep,
                defaultValue = strengthDefault,
                value = strength.Value,
                onChanged = value => strength.Value = value,
                tooltip = tooltip,
            });
        }

        private void DrawTextureTab(GUIView view)
        {
            DrawSection(view, "テクスチャの差し替え");
            view.BeginHorizontal();
            {
                const string enabledLabel = "差し替える";
                view.DrawToggle(enabledLabel, _settings.Enabled.Value, GUIView.CalcWidthCached(GUIView.gsToggle, enabledLabel), RowHeight,
                    value => _settings.Enabled.Value = value);
                view.SetEnabled(_settings.Enabled.Value);

                var buttonsX = view.viewRect.width - (AllButtonWidth + view.margin) * 2;
                view.currentPos.x = Mathf.Max(view.currentPos.x, buttonsX);
                if (view.DrawButton("すべてON", AllButtonWidth, RowHeight))
                    _replacer.SetAllMaterialsEnabled(true);
                if (view.DrawButton("すべてOFF", AllButtonWidth, RowHeight))
                    _replacer.SetAllMaterialsEnabled(false);
            }
            view.EndLayout();
            view.DrawHorizontalLine(Color.gray);

            var materialNames = _replacer.MaterialNames;
            if (materialNames.Count == 0)
                view.DrawLabel("Textures フォルダに PNG がありません", -1, RowHeight, textColor: Color.gray);
            foreach (var materialName in materialNames)
                DrawMaterialRow(view, materialName);
        }

        private static GUIStyle SectionStyle
        {
            get
            {
                if (_sectionStyle == null)
                    _sectionStyle = new GUIStyle(GUIView.gsLabel) { fontStyle = FontStyle.Bold };
                return _sectionStyle;
            }
        }

        private static void DrawSection(GUIView view, string title)
        {
            // 見出しの前で有効に戻さない形は採らない。直前の機能が無効のとき、次の機能のトグルまで押せなくなる
            view.SetEnabled(true);
            view.AddSpace(SectionSpace);
            view.DrawLabel(title, -1, RowHeight, SectionColor, SectionStyle);
            view.DrawHorizontalLine(SectionColor);
        }

        private static void DrawSkyColor(GUIView view, string label, string pickerTitle,
            BepInEx.Configuration.ConfigEntry<Color> entry, string tooltip)
        {
            // 行のラベルをそのまま同定に使う形は採らない。色の編集ウィンドウの見出しにも出るので、どの機能の色か分からなくなる
            var fieldCache = view.GetColorFieldCache(pickerTitle, false);
            view.DrawColor(fieldCache, entry.Value, (Color)entry.DefaultValue, color => entry.Value = color, label, tooltip);
        }

        private static void DrawLightmapTone(GUIView view, string timeName,
            BepInEx.Configuration.ConfigEntry<float> saturation, BepInEx.Configuration.ConfigEntry<float> brightness,
            float saturationDefault, string saturationTooltip)
        {
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = timeName + "の彩度",
                labelWidth = LightmapLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = 0f,
                max = Settings.LightmapSaturationMax,
                snapStep = LightmapStep,
                defaultValue = saturationDefault,
                value = saturation.Value,
                onChanged = value => saturation.Value = value,
                tooltip = saturationTooltip,
            });
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = timeName + "の明るさ",
                labelWidth = LightmapLabelWidth,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = 0f,
                max = Settings.LightmapBrightnessMax,
                snapStep = LightmapStep,
                defaultValue = Settings.LightmapBrightnessDefault,
                value = brightness.Value,
                onChanged = value => brightness.Value = value,
                tooltip = timeName + "のライトマップの明るさ。1 でゲームのままです",
            });
        }

        private static void DrawTimeDebug(GUIView view)
        {
            var gameManager = GameMain.GameManager;
            var cycle = gameManager != null ? gameManager.dayNightCycle : null;
            if (cycle == null)
            {
                view.DrawLabel("昼夜の切り替えがありません", -1, RowHeight, textColor: Color.gray);
                return;
            }

            // 固定の状態を設定に保存する形は採らない。次に起動したときも時刻が止まったままになり、ゲームの時計とずれる
            var isFixed = !cycle.isSynchroWithGameTime;
            view.DrawToggle("時刻を固定する", isFixed, -1, RowHeight,
                value => cycle.isSynchroWithGameTime = !value);
            view.SetEnabled(isFixed);
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "時刻",
                labelWidth = TimeLabelWidth,
                // 既定の感度（全幅を 200px）は採らない。1px で 0.12 時間動き、刻みの 0.05 時間を飛ばして朝夕の数分を合わせられない
                dragSensitivity = TimeDragSensitivity,
                width = -1,
                fieldType = FloatFieldType.F3,
                min = 0f,
                max = HoursPerDay,
                snapStep = TimeStep,
                defaultValue = DebugDefaultTime,
                value = cycle.nowTime,
                onChanged = value => cycle.nowTime = value,
                tooltip = "空と光の時刻（時）。17.5 で 17:30 です。固定を外すとゲームの時計に戻ります",
            });
        }

        private static void DrawCloudTimeDebug(GUIView view)
        {
            // 雲の流れる速さを上げる形は採らない。見たい雲の形まで待つことになり、行き過ぎたら戻せない
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = "雲の時間",
                labelWidth = TimeLabelWidth,
                width = -1,
                fieldType = FloatFieldType.Float,
                min = 0f,
                max = CloudTimeMaxMinutes,
                snapStep = CloudTimeStep,
                defaultValue = 0f,
                value = CloudLayerFeature.DebugTimeOffset / SecondsPerMinute,
                onChanged = value => CloudLayerFeature.DebugTimeOffset = value * SecondsPerMinute,
                tooltip = "雲を流す時間を進めます（分）。雲は風で流れながら形を変え、およそ 13 分で形が一巡します。0 でゲームの時間のままです",
            });
        }

        private void DrawMaterialRow(GUIView view, string materialName)
        {
            view.BeginHorizontal();
            {
                var countX = view.viewRect.width - ScrollBarWidth - AppliedCountWidth;
                view.DrawToggle(materialName, _replacer.IsMaterialEnabled(materialName), countX - view.margin * 2, RowHeight,
                    value => _replacer.SetMaterialEnabled(materialName, value));

                view.currentPos.x = countX;
                var appliedCount = _replacer.GetAppliedCount(materialName);
                if (appliedCount > 0)
                    view.DrawLabel(appliedCount + " 件", AppliedCountWidth, RowHeight);
                else
                    view.DrawLabel("-", AppliedCountWidth, RowHeight, textColor: Color.gray);
            }
            view.EndLayout();
        }

        private void InitView()
        {
            _rootView.Init(localWindowRect);
            _contentView.parent = _rootView;
            _contentView.Init(contentRect);
        }

        private void SavePlacement()
        {
            if (!_unsavedPlacement.HasValue)
                return;
            var placement = _unsavedPlacement.Value;
            _unsavedPlacement = null;
            _settings.SaveWindowPlacement(placement.x, placement.y, placement.width, placement.height);
        }
    }
}
