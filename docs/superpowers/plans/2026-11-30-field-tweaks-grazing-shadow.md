# FieldTweaks: かすめ角の影を弱める Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task (このワークスペースでは subagent-driven-development を使わない). Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `CRC3D3.MaterialTweaks` を `CRC3D3.FieldTweaks` に改名し、光とほぼ平行な面でメインライトの影を全影へ寄せる全画面パスを足す。

**Architecture:** URP の `RenderPipelineManager.beginCameraRendering` でメインカメラに `ScriptableRenderPass` を 1 枚積む。パスは不透明描画の後（`AfterRenderingSkybox + 1`）に全画面の三角形を乗算ブレンドで描く。シェーダーは Unity 2022.3.62f2 でバンドルにして同梱する。

**Tech Stack:** C# (netstandard2.1) / BepInEx 5 / URP 14（ゲーム同梱の DLL を参照）/ ShaderLab + CG / xUnit / PowerShell

**Spec:** `docs/superpowers/specs/2026-11-30-field-tweaks-grazing-shadow-design.md`

## Global Constraints

- git worktree を使わない。`main` で直接作業する。`git push`・リモート作成・GitHub Releases への公開をしない
- コードのコメントとログは日本語。関数の中のコメントは「却下した案は採らない。理由」の形だけ
- 機能を切ったフレーム・条件を満たさないフレームでは何も描かない
- かすめ角でない面の色を変えない（係数が 1 になること）
- ゲームの URP アセット・ライト・マテリアルを書き換えない
- 作業ツリーにある未コミットの変更（`README.md`・`textures/*.png`・`textures-revision/`・`tools/import_texture_revision.ps1`）をコミットに混ぜない。`git add` は必ずファイルを名指しする
- ビルド: `dotnet build -p:GameDir="D:\CRC 3D 3"`、テスト: `dotnet test tests/CRC3D3.FieldTweaks.Tests`
- 配備（`-p:Deploy=true`）はゲーム停止中だけ。実機確認は `crc3d3-devbridge:restart-verify` スキルで行い、ゲーム内でセーブしない
- 設定の既定値: `GrazingFadeEnabled = true`、`GrazingFadeEnd = 0.15`（範囲 0.02〜0.5）、`GrazingFadeStart = 0`

## Review Focus

- メインライトの影を受けるものが視界に無いフレーム（URP が空のシャドウマップを渡す）: 画面が変わらないこと → Task 5 の実機確認で、空だけを見上げた画面と屋内を入り切りで比べる
- シェーダーバンドルが無い・読めない: 例外を出さず、ログを 1 回出して影の機能だけ止まり、テクスチャの差し替えは動くこと → Task 3 の実装条件、Task 5 でバンドルを一時的に外して起動して確かめる
- 設定ファイルで `GrazingFadeStart >= GrazingFadeEnd` にされた: smoothstep が壊れないこと → Task 2 のテスト
- 夜（メインライトの影の強さが 0 か、ライトが切り替わる）: 何も描かないこと → Task 2 のテスト（強さ 0）、Task 5 で夜の画面を入り切りで比べる
- 解像度の変更・ウィンドウの大きさの変更: 深度と色の大きさがずれないこと → Task 5 で画面の大きさを変えて縞が消えたままかを見る

---

### Task 1: FieldTweaks へ改名

**Files:**
- Rename: フォルダ `D:\CRC 3D 3\work\CRC3D3.MaterialTweaks` → `D:\CRC 3D 3\work\CRC3D3.FieldTweaks`
- Rename: `CRC3D3.MaterialTweaks.csproj` → `CRC3D3.FieldTweaks.csproj`、`tests/CRC3D3.MaterialTweaks.Tests/` → `tests/CRC3D3.FieldTweaks.Tests/`（中の csproj も）
- Modify: `src/**/*.cs`・`tests/**/*.cs` の名前空間、csproj の `AssemblyName`・`Product`・`RootNamespace`、`src/MainWindow.cs` の `windowTitle`

- [ ] **Step 1:** フォルダを `mv` で改名し、以後はそこで作業する。`bin/`・`obj/` を消す
- [ ] **Step 2:** `git mv` で csproj とテストのフォルダ・csproj を改名する
- [ ] **Step 3:** `src/`・`tests/`・両 csproj の `MaterialTweaks` を `FieldTweaks` に置き換える（`README.md` と `docs/superpowers/plans/2026-11-30-material-toggle-window.md` は触らない）。ウィンドウの題名は `"FieldTweaks " + MyPluginInfo.PLUGIN_VERSION`
- [ ] **Step 4:** ビルドとテストを通す。テストは改名前と同じ件数が通ること（改名前に件数を控える）
- [ ] **Step 5:** `grep -r MaterialTweaks src tests *.csproj` が 0 件であること
- [ ] **Step 6:** 改名したファイルだけを名指しでステージし、commit スキルでコミットする（`refactor: プラグインを FieldTweaks に改名`）

### Task 2: 設定と、描くかどうかの判定

**Files:**
- Create: `src/Shadow/GrazingFadeRange.cs`、`src/Shadow/GrazingFadeGate.cs`
- Modify: `src/Settings.cs`、`tests/CRC3D3.FieldTweaks.Tests/CRC3D3.FieldTweaks.Tests.csproj`（2 ファイルをリンク）
- Test: `tests/CRC3D3.FieldTweaks.Tests/GrazingFadeRangeTests.cs`、`GrazingFadeGateTests.cs`

**Interfaces:**
- Produces:
  - `public readonly struct GrazingFadeRange { public readonly float Start; public readonly float End; public const float MinWidth = 0.01f; public static GrazingFadeRange Resolve(float start, float end); }`
    `Start` を [-1, 1 - MinWidth] に丸め、`End` を [Start + MinWidth, 1] に丸める。NaN・±Infinity は、その側だけ既定値（`DefaultStart`・`DefaultEnd`）に置き換えてから丸める。戻り値は必ず有限で `Start < End`
  - `public static class GrazingFadeGate { public static bool ShouldEnqueue(bool enabled, bool shaderReady, bool isMainCamera, bool sunCastsShadows); public static bool ShouldDraw(int mainLightIndex, bool supportsMainLightShadows, bool lightCastsShadows, float shadowStrength); }`
  - `Settings`: `ConfigEntry<bool> GrazingFadeEnabled`（セクション `Shadow`）、`ConfigEntry<float> GrazingFadeEnd`（`AcceptableValueRange(0.02f, 0.5f)`）、`ConfigEntry<float> GrazingFadeStart`（`AcceptableValueRange(-1f, 0.4f)`）

- [ ] **Step 1: 失敗するテストを書く**

```csharp
// GrazingFadeRangeTests
[Fact] public void 既定値はそのまま通る() { var r = GrazingFadeRange.Resolve(0f, 0.15f); Assert.Equal(0f, r.Start); Assert.Equal(0.15f, r.End); }
[Fact] public void 終了が開始以下なら最小幅だけ離す() { var r = GrazingFadeRange.Resolve(0.3f, 0.1f); Assert.Equal(0.3f, r.Start); Assert.Equal(0.31f, r.End, 4); }
[Fact] public void 開始と終了が同じでも幅を持つ() { var r = GrazingFadeRange.Resolve(0f, 0f); Assert.True(r.End - r.Start >= GrazingFadeRange.MinWidth - 1e-6f); }
[Fact] public void 範囲外の値は内積の範囲へ丸める() { var r = GrazingFadeRange.Resolve(-5f, 5f); Assert.Equal(-1f, r.Start); Assert.Equal(1f, r.End); }
[Fact] public void NaNは既定の範囲にする() { var r = GrazingFadeRange.Resolve(float.NaN, float.NaN); Assert.Equal(0f, r.Start); Assert.Equal(0.15f, r.End); }
[Fact] public void 片方だけNaNならその側だけ既定値にする() { var r = GrazingFadeRange.Resolve(float.NaN, 0.3f); Assert.Equal(0f, r.Start); Assert.Equal(0.3f, r.End); }
[Theory] [InlineData(float.PositiveInfinity, float.NegativeInfinity)] [InlineData(float.NegativeInfinity, float.PositiveInfinity)] [InlineData(0.4f, 0.02f)] [InlineData(1f, 1f)] [InlineData(-1f, -1f)]
public void どんな値でも有限で開始が終了より小さい(float start, float end) { var r = GrazingFadeRange.Resolve(start, end); Assert.True(float.IsFinite(r.Start) && float.IsFinite(r.End)); Assert.True(r.End - r.Start >= GrazingFadeRange.MinWidth - 1e-6f); Assert.InRange(r.Start, -1f, 1f); Assert.InRange(r.End, -1f, 1f); }

// GrazingFadeGateTests
[Fact] public void 有効でシェーダーがありメインカメラで太陽に影があれば積む() => Assert.True(GrazingFadeGate.ShouldEnqueue(true, true, true, true));
[Theory] [InlineData(false, true, true, true)] [InlineData(true, false, true, true)] [InlineData(true, true, false, true)] [InlineData(true, true, true, false)]
public void どれかが欠けたら積まない(bool enabled, bool shaderReady, bool isMainCamera, bool sunCastsShadows) => Assert.False(GrazingFadeGate.ShouldEnqueue(enabled, shaderReady, isMainCamera, sunCastsShadows));
[Fact] public void 影のあるメインライトなら描く() => Assert.True(GrazingFadeGate.ShouldDraw(0, true, true, 0.2f));
[Theory] [InlineData(-1, true, true, 0.2f)] [InlineData(0, false, true, 0.2f)] [InlineData(0, true, false, 0.2f)] [InlineData(0, true, true, 0f)]
public void メインライトの影が無ければ描かない(int index, bool supports, bool casts, float strength) => Assert.False(GrazingFadeGate.ShouldDraw(index, supports, casts, strength));
```

- [ ] **Step 2:** テストを走らせ、型が無くて失敗することを見る
- [ ] **Step 3:** 2 つの型と設定を実装する（どちらも Unity に依存しない。`DefaultStart = 0f`・`DefaultEnd = 0.15f` を `GrazingFadeRange` の定数にし、`Settings` の既定値もそれを使う）
- [ ] **Step 4:** テストが通ることを見る

### Task 3: シェーダーとバンドルのビルド

**Files:**
- Create: `unity/Assets/Shaders/GrazingShadowFade.shader`、`unity/Assets/Editor/BuildBundles.cs`、`unity/Packages/manifest.json`、`unity/ProjectSettings/*`、`tools/build-shaders.ps1`、`assets/Shaders/crcfieldtweaks`
- Modify: `.gitignore`（`unity/Library/` ほか、PostEffects と同じ行）

**Interfaces:**
- Produces: バンドル `crcfieldtweaks` の中のシェーダー `Hidden/CRC3D3/FieldTweaks/GrazingShadowFade`（パス 0 = 補正）。C# から渡す値: `_FieldTweaksInvViewProj`（Matrix）、`_FieldTweaksCameraPos`（Vector）、`_FieldTweaksScreenSize`（xy = 幅・高さ）、`_FieldTweaksFadeRange`（x = Start、y = End）。URP が置くグローバル（`_CameraDepthTexture`・`_MainLightShadowmapTexture`・`_MainLightWorldToShadow`・`_CascadeShadowSplitSpheres0〜3`・`_CascadeShadowSplitSphereRadii`・`_MainLightShadowParams`・`_MainLightShadowOffset0/1`・`_MainLightPosition`）はそのまま読む

- [ ] **Step 1:** 試作のシェーダー（scratchpad の `unity-spike/Assets/Shaders/GrazingShadowFade.shader`）を元に書く。変える点: シェーダー名、値の名前（`_Spike*` → `_FieldTweaks*`）、確認用のパス 1 を消す、試作という文言を消す。式は設計書の「補正の式」のとおり。ただし `F(a)` が 0.0001 未満のとき（影の強さ 1 の全影）は割らずに係数 1 を返す
- [ ] **Step 2:** `unity/` の `ProjectSettings`・`Packages`・`BuildBundles.cs`・`tools/build-shaders.ps1` を `..\CRC3D3.PostEffects.Plugin` から写し、バンドル名を `crcfieldtweaks`、コピー先を `assets\Shaders` に変える
- [ ] **Step 3:** `powershell -File tools/build-shaders.ps1` を走らせる。期待: 終了コード 0、`assets/Shaders/crcfieldtweaks` ができ、`unity/build.log` に `Shader error in` が無い

### Task 4: 描画パスとプラグインへの組み込み

**Files:**
- Create: `src/Shadow/GrazingShadowFadePass.cs`、`src/Shadow/GrazingShadowFadeFeature.cs`
- Modify: `CRC3D3.FieldTweaks.csproj`（URP の参照、配備に `assets\Shaders\*` → `Shaders\`）、`src/Plugin.cs`

**Interfaces:**
- Consumes: Task 2 の `GrazingFadeRange`・`GrazingFadeGate`・`Settings`、Task 3 のシェーダーと値の名前
- Produces:
  - `internal sealed class GrazingShadowFadePass : ScriptableRenderPass { public GrazingShadowFadePass(Material material); public GrazingFadeRange Range { get; set; } }`
    `renderPassEvent = RenderPassEvent.AfterRenderingSkybox + 1`、`ConfigureInput(ScriptableRenderPassInput.Depth)`
  - `internal sealed class GrazingShadowFadeFeature : IDisposable { public GrazingShadowFadeFeature(Settings settings, string shaderBundlePath); public void Dispose(); }`
    コンストラクタでバンドルを読み、`beginCameraRendering` を購読する。`Dispose` で購読を外し、マテリアルを破棄し、バンドルを `Unload(true)` する

- [ ] **Step 1:** csproj に `Unity.RenderPipelines.Universal.Runtime`・`Unity.RenderPipelines.Core.Runtime` の参照（`$(ManagedDir)`、`Private=false`）を足し、Deploy ターゲットに `assets\Shaders\*` → `$(GameDir)\BepInEx\plugins\$(AssemblyName)\Shaders` を足す
- [ ] **Step 2:** `GrazingShadowFadePass.Execute` を書く。`lightData.mainLightIndex` が 0 未満か `visibleLights` の範囲外、または `visibleLights[index].light` が null なら、ライトの値を読む前に何も描かずに戻る。続けて `GrazingFadeGate.ShouldDraw(lightData.mainLightIndex, shadowData.supportsMainLightShadows, light.shadows != None, light.shadowStrength)` が false なら何も描かない。true なら次を置いて `cmd.DrawProcedural(Matrix4x4.identity, material, 0, MeshTopology.Triangles, 3)`:

```csharp
var flipped = renderingData.cameraData.IsCameraProjectionMatrixFlipped();
var gpuProjection = GL.GetGPUProjectionMatrix(camera.projectionMatrix, flipped);
// _FieldTweaksInvViewProj = (gpuProjection * camera.worldToCameraMatrix).inverse
// _FieldTweaksScreenSize = cameraTargetDescriptor の幅・高さ
```

- [ ] **Step 3:** `GrazingShadowFadeFeature` を書く。バンドルやシェーダーを読めなかったら `Plugin.Log.LogError` を 1 回出し、以後 `shaderReady = false` として何も積まない（例外を外へ出さない）。`OnBeginCameraRendering` は `GrazingFadeGate.ShouldEnqueue(settings.GrazingFadeEnabled.Value, shaderReady, camera == Camera.main, sunCastsShadows)` が true のときだけ（`sunCastsShadows` は `RenderSettings.sun` が null でなく、`isActiveAndEnabled` で、`shadows != LightShadows.None` で、`shadowStrength > 0` のとき true。カリング前なので URP のメインライトはまだ決まっておらず、太陽で先に判定する。URP が別のライトをメインに選んだ場合は Step 2 の判定で描かない）、`GrazingFadeRange.Resolve` の結果をパスへ入れて `EnqueuePass` する
- [ ] **Step 4:** `Plugin.Awake` で `Path.Combine(プラグインのフォルダ, "Shaders", "crcfieldtweaks")` を渡して作り、`OnDestroy` で `Dispose` する。作るところは try で囲み、失敗してもテクスチャの差し替えは動かす
- [ ] **Step 5:** ビルドとテストを通す

### Task 5: ウィンドウ・実機確認・README

**Files:**
- Modify: `src/MainWindow.cs`、`README.md`

- [ ] **Step 1:** `DrawContent` の先頭（「有効」の行より上）に、チェック「かすめ角の影を弱める」（`GrazingFadeEnabled`）と、スライダー「幅」（`GrazingFadeEnd`、0.02〜0.5、既定 0.15）を足し、横線で区切る。`MinContentHeight` を足した行の分だけ増やす
- [ ] **Step 2:** ビルドとテストを通す
- [ ] **Step 3:** `crc3d3-devbridge:restart-verify` スキルでゲームを止める。`BepInEx\config\CRC3D3.MaterialTweaks.cfg` を `CRC3D3.FieldTweaks.cfg` へ写し、`BepInEx\plugins\CRC3D3.MaterialTweaks\` を消してから、`-p:Deploy=true` で配備して起動し、最も新しいセーブをロードする
- [ ] **Step 4: 縞の確認**: 撮る間はゲームのメニューを開いたままにして時刻と動きを止め、ウィンドウを閉じ、カメラを動かさない。先に切の画面を 2 回撮り、2 枚の差の最大値（撮影の揺らぎ）を控える。時刻 12:30 ごろ、カメラ位置 (23.6, 0.7, -111.3)・向き (0.72, -0.03, 0.70) で、`GrazingFadeEnabled` を入・切にして `capture` で撮る。壁の領域（1600×900 で x 520〜1050、y 300〜520）について、行ごとに横方向の隣の画素との差の絶対値を平均する。期待: 入のときの値が、切のときの 1/3 以下
- [ ] **Step 5: 変えていないことの確認**: 同じ 2 枚で、地面の領域（x 400〜1500、y 650〜880）の画素の差が、Step 4 で控えた揺らぎ + 2/255 以下。左上の時計の UI（深度に入る）の領域も入り切りで比べ、目に見える差があれば報告する
- [ ] **Step 6: Review Focus の確認**: 空を見上げた画面・影を落とす物が視界に無く地面だけが映る画面・屋内・夜・画面の大きさを変えた後で、入り切りの画面を比べる。夜と、`MainDirectionalLight` の影を REPL で一時的に切った状態では、パスが積まれていないこと（パスの実行回数を数える内部カウンタを REPL から読む）も見る。入り切りそれぞれで `1 / Time.smoothDeltaTime` を 5 秒ほど平均し、負荷の差を報告する。バンドルを一時的に別名にして起動し、ログが 1 回出てテクスチャの差し替えが動くことを見て、戻す
- [ ] **Step 7: キャラクターの確認**: キャラクターを近くで映し、入り切りで比べる。目に見える差が出たら、ここで止めてユーザーに報告する
- [ ] **Step 8:** `README.md` の名前を FieldTweaks に改め、影の機能・設定・`Shaders` フォルダ・シェーダーのビルド手順を書き足す（README は未コミットの変更と重なるので、コミットせずに残して報告する）
- [ ] **Step 9:** code-review スキルで、Task 1 を始める前のコミットからの全変更（改名を含む）をレビューし、指摘を直してから、名指しでステージして commit スキルでコミットする（`feat(shadow): かすめ角の面でメインライトの影を弱める`）

## レビュー却下メモ

- 改名のコミットをコードレビューの後へ回す — 部分的に見送り。改名と機能追加は同じファイルを触るので、後から 2 つのコミットに分けられない。改名は先にローカルでコミットし（未公開のリポジトリ）、最終のコードレビューの範囲に改名の差分を含める形にした
- UI の「幅」より実効の End が大きくなる場合の説明 — 見送り。`GrazingFadeStart` は設定ファイルだけの項目で、既定の 0 なら起きない
- GPU 負荷の許容基準を決める — 部分的に見送り。計測して報告するところまでにし、基準は実測を見てユーザーと決める
