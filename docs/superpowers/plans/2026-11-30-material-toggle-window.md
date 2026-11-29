# マテリアル切り替えウィンドウ Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** CRC3D3.MaterialTweaks に、差し替え対象のマテリアルを 1 件ずつ有効・無効にできる IMGUI ウィンドウ（Alt+M で開閉）を足す。

**Architecture:** UI 基盤は `kidonaru/COM3D2.MTEUtils` をリポジトリ直下の git サブモジュール `MTEUtils` として取り込み、csproj から必要なファイルだけを明示リンクする。上流の `MTEUtils.cs` と `*Client.cs` は COM3D2 の API に依存するので、CRC 用の版（`CRC3D3.PostEffects.Plugin` の `src/MTEUtils/MTEUtils.cs`・`HostClients.cs` と同じ内容）を `src/MTEUtilsCrc/` に置いて代わりにコンパイルする。無効にしたマテリアル名は BepInEx の設定 1 項目に `|` 区切りで保存し、`TextureReplacer` が走査・復元でそれを見る。

**Tech Stack:** C# / netstandard2.1 / BepInEx 5 / Unity 2022.3 IMGUI / xunit（net9.0）

**Spec:** 設計書は無い。ユーザーの依頼「CRC3D3.PostEffects.Plugin を参考にウィンドウを表示して、有効なマテリアルを切り替えできるようにして」と、質問への回答（MTEUtils はサブモジュールで追加、開閉キーの既定は Alt+M）がすべて。

## Global Constraints

- 作業ディレクトリは `D:\CRC 3D 3\work\CRC3D3.MaterialTweaks`。git worktree を使わない。`main` で直接作業する
- 作業ツリーにある未コミットの変更（`README.md` の同梱テクスチャの節・`textures/*.png`・`textures-revision/`・`tools/import_texture_revision.ps1`）は別件。**ステージしない・書き戻さない**。`README.md` は今回の節だけを `git add -p` 相当で分けてコミットする
- コードのコメントとログは日本語。関数内コメントは「却下した案は採らない。採ると起きる問題」の形だけ
- サブモジュール内のファイルは変更しない。リンクするファイルは csproj に 1 件ずつ列挙する（glob にしない）
- `CRC3D3.PostEffects.Plugin` は読むだけ。変更しない
- `git push`・GitHub Releases への公開はしない
- 実機確認でセーブデータを上書きしない

## Review Focus

- ウィンドウを閉じる・プラグインが破棄されるとき、止めたカメラ入力・EventSystem・カーソルのロックが必ず元に戻ること
- マテリアルを無効にしたとき、他のプラグインやゲームが後から貼ったテクスチャを潰さないこと（今の `RestoreAll` と同じ条件で戻す）
- 設定ファイルに、もう存在しないマテリアル名や空の要素が入っていても壊れないこと（Task 2 のテストで押さえる）
- 開閉キーの設定値が読めない文字列のとき、開く手段が無くならないこと（既定の Alt+M に戻す）
- 読み込みに失敗した PNG が一覧から消えても、描画中の列挙が壊れないこと

---

### Task 1: MTEUtils サブモジュールとビルド構成

**Files:**
- Create: `.gitmodules`、`MTEUtils/`（サブモジュール）
- Create: `src/MTEUtilsCrc/MTEUtils.cs`、`src/MTEUtilsCrc/HostClients.cs`、`src/MTEUtilsCrc/README.md`
- Modify: `CRC3D3.MaterialTweaks.csproj`

- [ ] **Step 1:** `git submodule add -b master https://github.com/kidonaru/COM3D2.MTEUtils.git MTEUtils`。チェックアウトされたコミットが `0562d144056c84438c9e634b200870b9eaf938a8`（調査時点の master）以降であることを確かめる
- [ ] **Step 2:** `..\CRC3D3.PostEffects.Plugin\src\MTEUtils\MTEUtils.cs` と `HostClients.cs` を `src/MTEUtilsCrc/` へ複製する（名前空間は `COM3D2.MotionTimelineEditor` のまま。`MTEUtils.Game.cs` は使う箇所が無いので持ち込まない）。`src/MTEUtilsCrc/README.md` に、複製元・上流と違う点・サブモジュールとの関係を短く書く
- [ ] **Step 3:** csproj を直す
  - `GameDir` の検証を PostEffects と同じ `ValidateGameDir`（`BeforeTargets="BeforeBuild"`）にし、`ManagedDir` を定義する。`NoWarn` に `CS1701;CS1702;MSB3277` を足す
  - 参照を足す: `Assembly-CSharp`（`Publicize="true"`、`Private=false`）、`UnityEngine.UI`（`Private=false`）、`BepInEx.AssemblyPublicizer.MSBuild` `0.4.*`
  - サブモジュールから次を 1 件ずつ `<Compile Include="MTEUtils\X.cs" Link="MTEUtils\X.cs" />` でリンクする:
    `ColorExtensions` `ColorPickerWindow` `ComboBoxPopupWindow` `CurveData` `CurveEditorWindow` `DialogPopupWindow` `DockableWindowBase` `GUICache` `GUIComboBox` `GUIScale` `GUIView` `IGUIWindow` `IScreenScalableWindow` `ITabVisibleWindow` `KeyBind` `ManagerRegistry` `NaturalStringComparer` `ResizeCursor` `TabBarDrawer` `TabBarLayout` `TexturePickerWindow` `TooltipDrawer` `UIScaleSliderRow` `WindowManagerBase` `WindowResizeController`
  - ビルドして CS0246 が出たら、その型のファイル（`ReflectionFieldCopier` `TransformCache` など）を足す。逆に、外してもビルドが通るファイルは外さなくてよい（GUIView が参照する）
  - `src/**/*.cs` の glob は残す（`MTEUtils/` は `src` の外なので二重にならない）
- [ ] **Step 4:** `dotnet build -p:GameDir="D:\CRC 3D 3"` が警告 0・エラー 0 で通ること、`dotnet test tests/CRC3D3.MaterialTweaks.Tests` が全件通ることを確かめる
- [ ] **Step 5:** コミット（`.gitmodules` `MTEUtils` `src/MTEUtilsCrc` csproj）

### Task 2: 無効マテリアルの一覧（純粋ロジック）

**Files:**
- Create: `src/DisabledMaterialList.cs`
- Test: `tests/CRC3D3.MaterialTweaks.Tests/DisabledMaterialListTests.cs`
- Modify: `tests/CRC3D3.MaterialTweaks.Tests/CRC3D3.MaterialTweaks.Tests.csproj`（直リンクを 1 行足す）

**Interfaces（Produces）:**

```csharp
public static class DisabledMaterialList
{
    public const char Separator = '|';   // Windows のファイル名に使えない文字なので、マテリアル名（＝ファイル名）と衝突しない
    public static HashSet<string> Parse(string text);          // null・空は空集合。空の要素は捨てる。前後の空白は保つ。大文字小文字を区別（Ordinal）
    public static string Format(IEnumerable<string> names);    // Ordinal で並べて Separator でつなぐ（設定ファイルの差分を安定させる）
}
```

- [ ] **Step 1:** 失敗するテストを書く。テスト名は日本語（既存に合わせる）:
  - `null と空文字は空の一覧になる`
  - `区切り文字で分けて読む`（`"a|b"` → `{a, b}`）
  - `空の要素は捨てる`（`"a||b|"` → `{a, b}`）
  - `大文字と小文字を区別する`（`"A"` に `"a"` は含まれない）
  - `名前の順に並べて書き出す`（`{"b","a"}` → `"a|b"`）
  - `書き出したものを読むと元に戻る`
- [ ] **Step 2:** `dotnet test tests/CRC3D3.MaterialTweaks.Tests` で失敗を確かめる
- [ ] **Step 3:** 実装する
- [ ] **Step 4:** テストが通ることを確かめる
- [ ] **Step 5:** コミット

### Task 3: マテリアルごとの有効・無効を TextureReplacer に入れる

**Files:**
- Modify: `src/Settings.cs`、`src/TextureReplacer.cs`、`src/Plugin.cs`

**Interfaces（Produces）:**

```csharp
// Settings
public readonly ConfigEntry<string> DisabledMaterials;   // [General] DisabledMaterials、既定 ""
public readonly ConfigEntry<string> ToggleKey;            // [Window] ToggleKey、既定 "Alt+M"
public readonly ConfigEntry<float> UIScale;               // [Window] UIScale、既定 1、範囲 GUIScale.MinScale〜MaxScale（0.5〜3）
public readonly ConfigEntry<int> WindowX, WindowY;        // [Window] 既定 -1（未配置）
public readonly ConfigEntry<int> WindowWidth, WindowHeight; // [Window] 既定 320 / 400

// TextureReplacer
public IReadOnlyList<string> MaterialNames { get; }       // 差し替え対象の名前。NaturalStringComparer ではなく Ordinal で並べる。読み込み失敗で消えたら作り直す
public bool IsMaterialEnabled(string materialName);
public void SetMaterialEnabled(string materialName, bool enabled);  // 設定へ保存し、無効化ならその名前の適用分を元へ戻し、有効化なら RequestScan する
public void SetAllMaterialsEnabled(bool enabled);
public int GetAppliedCount(string materialName);          // 今その名前で差し替えているマテリアルの数
```

- [ ] **Step 1:** `Settings` に上の項目を足す
- [ ] **Step 2:** `TextureReplacer` を直す
  - `Applied` に `materialName` を持たせ、`AllFilesApplied`・`GetAppliedCount` で `material.name` を読み直さない（毎回文字列を確保するため）
  - 無効な名前の集合を `DisabledMaterialList.Parse(_settings.DisabledMaterials.Value)` から作って持つ。`DisabledMaterials.SettingChanged`（設定ファイルを手で直して再読み込みした場合を含む）で作り直し、新しく無効になった名前を元へ戻し、`RequestScan` する。購読の解除口（`Dispose` か `Plugin.OnDestroy` から呼ぶメソッド）を用意する
  - `Scan` は無効な名前を飛ばす。`AllFilesApplied` は有効な名前だけを見る。有効な名前が 0 件なら `Tick` は何もしない
  - 名前単位の復元は `RestoreAll` と同じ条件（今貼られているのが自分の差し替え画像のときだけ戻す）。その名前の `_loaded` の画像も破棄する
  - `RestoreAll` と名前単位の復元で、戻す処理を 1 つの private メソッドに寄せる
- [ ] **Step 3:** `Plugin.OnDestroy` で購読を解除する
- [ ] **Step 4:** ビルドとテストが通ることを確かめる
- [ ] **Step 5:** コミット

### Task 4: ウィンドウ

**Files:**
- Create: `src/MainWindow.cs`、`src/WindowManager.cs`、`src/FieldCursorRule.cs`
- Test: `tests/CRC3D3.MaterialTweaks.Tests/FieldCursorRuleTests.cs`（＋ tests の csproj に直リンク 1 行）
- Modify: `src/Plugin.cs`

**方針（PostEffects と同じにする点）:**

- `Plugin`: `MTEUtils.logOutput` を BepInEx のロガーへ向ける。`GUIView.option = new GUIOptionBase()` 派生（`accentColor` はシアン）。`isWindowShown` を開閉キーで反転し、開いている間だけ `WindowManager` の `Update` / `OnGUI` を回す。シーン `SceneTitle` へ戻ったら閉じる。`OnDestroy` で閉じる（入力遮断を解く）。`Update`・`OnGUI` は try/catch で `MTEUtils.LogException` へ流す（IMGUI の例外でゲームが毎フレーム例外を出し続けないため）。**差し替え（`_replacer.Tick`）はウィンドウの開閉に関係なく動かし続ける**
- `ManagerRegistry` は使わない。マネージャーが `WindowManager` 1 つなので、`Plugin` から直接呼ぶ
- 開閉キー: `new KeyBind(settings.ToggleKey.Value)`。`ToString()` が空になる（読めない）値なら警告を出して `Alt+M` を使う。`ToggleKey.SettingChanged` で作り直す
- `WindowManager : WindowManagerBase`: PostEffects の `src/Manager/WindowManager.cs` と同じ入力遮断（カメラ入力・EventSystem・ウィンドウ外から始めたドラッグの扱い）とフィールドのカーソル解除。登録する窓は `MainWindow` → `ComboBoxPopupWindow.instance` → `DialogPopupWindow.instance` の順（使わない `ColorPickerWindow` などは登録しない）。`Update` の先頭で `GUIScale.scale = UIScaleClient.Resolve(settings.UIScale.Value)`
- `FieldCursorRule`: PostEffects の `src/Manager/FieldCursorRule.cs` と同じ判断を、名前空間 `CRC3D3.MaterialTweaks` で持つ。テストは 4 入力の組み合わせで「表示中・ロック中・移動中なら Unlock」「閉じた後、自分が外していて・ロックされておらず・移動中なら Relock」「自分が外していなければ None」「閉じた後に移動が止まっていれば None」を押さえる
- `MainWindow : DockableWindowBase`: `windowId` は他と重ならない固定値（`815378`）。タイトルは `MaterialTweaks <バージョン>`。最小 260×160。配置は `Settings` の `Window*` に保存・復元（初回は画面右寄せ、PostEffects と同じ式）。閉じるボタンは `Plugin` の表示状態を false にする（PostEffects の `Close` と同じ再入の避け方）

**ウィンドウの中身（上から）:**

1. 1 行目: トグル「有効」（`Settings.Enabled`）／ボタン「すべてON」「すべてOFF」（`SetAllMaterialsEnabled`）
2. 区切り線
3. スクロール領域: `MaterialNames` を 1 行ずつ。トグル（ラベル＝マテリアル名、`IsMaterialEnabled` / `SetMaterialEnabled`）と、右端に今の適用数（`GetAppliedCount`。0 なら灰色で「-」、1 以上なら「N 件」）。対象が 0 件なら「Textures フォルダに PNG がありません」と出す
4. 描画中に `SetMaterialEnabled` が一覧を書き換えても列挙が壊れないよう、`MaterialNames` は呼ぶたびに同じインスタンスを返し、作り直しは走査のとき（描画の外）だけにする

- [ ] **Step 1:** `FieldCursorRuleTests` を書き、失敗を確かめる
- [ ] **Step 2:** `FieldCursorRule` を実装し、テストが通ることを確かめる
- [ ] **Step 3:** `WindowManager`・`MainWindow` を書き、`Plugin` へつなぐ
- [ ] **Step 4:** ビルド（警告 0）とテストが通ることを確かめる
- [ ] **Step 5:** 実機確認（`crc3d3-devbridge:restart-verify`）。ゲームを終了 → `dotnet build -p:GameDir="D:\CRC 3D 3" -p:Deploy=true` → 起動 → 最新のセーブをロードし、次を見る
  - Alt+M 相当（`eval_csharp` で `Plugin` の表示状態を切り替える）でウィンドウが出て、`list_imgui_windows`・`screenshot` で一覧が見える
  - 1 件を無効にすると、そのマテリアルの `_MainTex` が元のテクスチャへ戻り、他は差し替わったまま。有効に戻すと数秒で差し替わる
  - 「有効」を外すと全部戻る。`BepInEx\config\CRC3D3.MaterialTweaks.cfg` の `DisabledMaterials` に保存される
  - ウィンドウを閉じた後、カメラ操作とゲーム UI が効く。BepInEx のログに例外が無い
- [ ] **Step 6:** コミット

### Task 5: README

**Files:**
- Modify: `README.md`

- [ ] **Step 1:** 「使い方」（Alt+M でウィンドウ、行のチェックで有効・無効）、設定表（`General.DisabledMaterials`、`Window.*`）、開発の節（`git clone --recursive` か `git submodule update --init`、ビルドに `GameDir` が要るようになったこと）を足す。同梱テクスチャの節にある未コミットの変更には触れない
- [ ] **Step 2:** 今回の変更だけをステージしてコミット

---

## plan-review の反映（2026-11-30、codex-review / gpt-6.1-sol）

上の各 Task に優先する。自己申告は「軽微な修正後に承認」、取り込み後の 🔴 は 0 件。却下した指摘は無い。

1. **開閉キーの検証（Task 4）**: `ToString()` が空かどうかだけで決めない。`keyCode == KeyCode.None`（修飾キーだけ・`Alt+`・`Alt+None`）と、`Enum.IsDefined(typeof(KeyCode), keyCode)` が false の値（未定義の数値）も読めない値として扱い、警告を出して `Alt+M` を使う。修飾キーだけの設定は、押している間ずっと `GetKeyDown` が true になり毎フレーム開閉するので許さない
2. **カーソル解除の後始末（Task 4）**: `clickToRotate` を戻すかどうかと、カーソルを掛け直すかどうかを分ける。自分が外していたなら、閉じるときに `clickToRotate` は必ず保存値へ戻す（外したときと同じカメラ実体が生きている場合だけ）。カーソルの掛け直しだけを `FieldCursorRule` に従わせる。カメラ入力の遮断も、止めたカメラ実体を覚えておき、戻す相手はそのカメラだけにする（表示中にカメラが入れ替わっても、新しいカメラを勝手に有効にしない）
3. **UI の例外（Task 4）**: `Update`（ウィンドウ側）と `OnGUI` で例外が出たら、ログに出したうえでウィンドウを閉じる（入力遮断も解ける）。次に開閉キーを押せばまた開ける。`_replacer.Tick` はウィンドウの処理より前に、別の try の外で呼び、UI の失敗に巻き込まない
4. **設定変更の反映（Task 3）**: `DisabledMaterials.SettingChanged` と `Enabled.SettingChanged` のハンドラでは Unity のオブジェクトに触らず、印を立てるだけにする。復元と画像の破棄は次の `Tick`（メインスレッド）で行う。ウィンドウからの切り替えも同じ経路（設定値を書く → 次の Tick で反映）に寄せる。`OnDestroy` は直接 `RestoreAll` する
5. **サブモジュールのコミット（Task 1）**: 採るのは調査した `0562d144056c84438c9e634b200870b9eaf938a8` に固定する。master がそれより進んでいたら、そのコミットをチェックアウトしてから gitlink を記録する
6. **`HostClients.cs` の冒頭コメント（Task 1）**: 経緯の説明は `src/MTEUtilsCrc/README.md` へ移し、ファイルには宣言の `<summary>` だけを残す
7. **実機確認の追加（Task 4 Step 5）**: 実際のキー入力（Alt+M）での開閉と長押しで反転し続けないこと／全 OFF からの再有効化／`DisabledMaterials` を保存して再起動した後も無効のままであること／ウィンドウ表示中にタイトルへ戻る・閉じた後の入力復帰。実機で再現しにくいもの（他者が貼ったテクスチャの保護、wrap の違う同名マテリアル、PNG の読み込み失敗）は `eval_csharp` で状況を作って確かめ、作れなければ未確認として報告する
