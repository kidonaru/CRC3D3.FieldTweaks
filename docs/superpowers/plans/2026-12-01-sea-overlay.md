# 島の海面に波を重ねる Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task (subagent-driven-development は使わない). Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 島の海のレンダラーへ重ね用のマテリアルを 1 枚足し、波の陰影・空の映り込み・光のきらめき・泡の網目を描く。

**Architecture:** 試作済みのシェーダー `CRC3D3/FieldTweaks/Sea` を既存のバンドル `crcfieldtweaks` に入れる。バンドルの読み込みを `ShaderBundle` へ切り出して 2 つの機能で共有し、新しい `SeaOverlayFeature` が海のレンダラーを探して `sharedMaterials` の末尾へ重ね用マテリアルを足す。ゲームのマテリアルとシェーダーには触れない。

**Tech Stack:** C#（netstandard2.1、BepInEx 5、URP 14 / Unity 2022.3.62f2）、ShaderLab（CG）、xunit。

**Spec:** `docs/superpowers/specs/2026-12-01-sea-overlay-design.md`

## Global Constraints

- 作業ブランチは `feat/sea-overlay`。git worktree は使わない
- コードのコメントとログは日本語。関数の中のコメントは「採らなかった案と、採ると起きる問題」だけを書く。宣言の `<summary>` は要約と契約だけ
- ビルド: `dotnet build -p:GameDir="D:\CRC 3D 3"`。テスト: `dotnet test tests/CRC3D3.FieldTweaks.Tests`
- シェーダーのビルド: `powershell -NoProfile -File tools/build-shaders.ps1`（`-ExecutionPolicy Bypass` は付けない）
- 配備（`-p:Deploy=true`）はゲーム停止中だけ。`deploy.bat`・`release.bat` は実行しない
- 海のマテリアル名は `crc_Island_Sea`、シェーダー名は `CRC3D3/FieldTweaks/Sea`、グローバル変数名は `_FieldTweaksSeaSky`、スカイボックスの色のプロパティ名は `_EquatorColor`
- 機能を切っているとき・シェーダーが無いときは、レンダラーへ何も残さず、グローバル変数も配らない
- 例外を `Plugin.Awake` / `Update` の外へ出さない（テクスチャの差し替えまで止まる）

## Review Focus

単体テストでは確かめられない条件。Task 5 の実機確認で 1 つずつ見る。

1. ワールドの読み直しで海のレンダラーが作り直される、またはマテリアルだけ先に読まれてレンダラーが後から出る → レンダラーが出てから `General.ScanInterval` 秒以内に重ねる
2. ゲームが海のレンダラーの `sharedMaterials` を入れ直して重ねが外れる → 次の確認で足し直す（2 枚重ねにはしない）。1 枚目が海のマテリアルでなくなっていたら、重ねを外して追うのをやめる
3. 重ねている最中に設定を切る / プラグインが破棄される → 自分の重ねだけが外れる（ゲームや他のプラグインが足したスロットは残す）。レンダラーが破棄済みでも例外を出さず、`Dispose` を 2 回呼んでもよい
4. バンドルが無い・読めない → ログを 1 回（`ShaderBundle.Load`）出して海と影の機能が止まり、テクスチャの差し替えは動く。バンドルは読めたがシェーダーが 1 つだけ無い・使えない → その機能だけ止まり、ログをその機能について 1 回出す
5. スカイボックスが無い・`_EquatorColor` を持たない → フォグの色を空の色に使う

---

### Task 1: シェーダーとバンドルを確定する

**Files:**
- Create（試作済み）: `unity/Assets/Shaders/Sea.shader`、`unity/Assets/Shaders/Sea.shader.meta`
- Modify: `assets/Shaders/crcfieldtweaks`

- [ ] **Step 1:** `powershell -NoProfile -File tools/build-shaders.ps1` を実行する。期待: `配置しました: ...\assets\Shaders\crcfieldtweaks`、シェーダーエラーなし
- [ ] **Step 2:** `git add unity/Assets/Shaders/Sea.shader unity/Assets/Shaders/Sea.shader.meta assets/Shaders/crcfieldtweaks docs/superpowers` してコミットする（`feat(sea): 海面へ重ねる波のシェーダーを追加`）

### Task 2: マテリアル配列の足し・外し（純粋な計算）

**Files:**
- Create: `src/Sea/MaterialSlots.cs`
- Create: `tests/CRC3D3.FieldTweaks.Tests/MaterialSlotsTests.cs`
- Modify: `tests/CRC3D3.FieldTweaks.Tests/CRC3D3.FieldTweaks.Tests.csproj`（`../../src/Sea/MaterialSlots.cs` を `Linked/Sea/MaterialSlots.cs` としてリンク）

**Interfaces:**
- Produces（`namespace CRC3D3.FieldTweaks`、`public static class MaterialSlots`）:
  - `static bool Contains<T>(T[] slots, T item) where T : class` — 参照の一致で探す。`slots` が null なら false
  - `static T[] Append<T>(T[] slots, T item) where T : class` — すでに含むなら `slots` と同じインスタンスを返す。含まないなら末尾に足した新しい配列。`slots` が null なら `item` だけの配列
  - `static T[] Remove<T>(T[] slots, T item) where T : class` — 含まないなら `slots` と同じインスタンスを返す。含むなら、一致する要素をすべて除いた新しい配列（順序は保つ）。`slots` が null なら空の配列

比較は `ReferenceEquals` で行う（`UnityEngine.Object` の `==` は破棄済みを null 扱いするので、破棄済みの要素を取り違えないため。テストは Unity を参照しないので `string` や `object` で書く）。

- [ ] **Step 1: 失敗するテストを書く**

```csharp
public class MaterialSlotsTests
{
    private static readonly object Sea = new object();
    private static readonly object Overlay = new object();

    [Fact] public void 含まなければ末尾に足す()
        => Assert.Equal(new[] { Sea, Overlay }, MaterialSlots.Append(new[] { Sea }, Overlay));

    [Fact] public void すでに含むなら同じ配列を返す()
    {
        var slots = new[] { Sea, Overlay };
        Assert.Same(slots, MaterialSlots.Append(slots, Overlay));
    }

    [Fact] public void nullへ足すと1件の配列になる()
        => Assert.Equal(new[] { Overlay }, MaterialSlots.Append(null, Overlay));

    [Fact] public void 外すと残りの順序を保つ()
        => Assert.Equal(new[] { Sea }, MaterialSlots.Remove(new[] { Sea, Overlay }, Overlay));

    [Fact] public void 重複していてもすべて外す()
        => Assert.Equal(new[] { Sea }, MaterialSlots.Remove(new[] { Overlay, Sea, Overlay }, Overlay));

    [Fact] public void 含まなければ同じ配列を返す()
    {
        var slots = new[] { Sea };
        Assert.Same(slots, MaterialSlots.Remove(slots, Overlay));
    }

    [Fact] public void nullから外すと空の配列になる()
        => Assert.Empty(MaterialSlots.Remove<object>(null, Overlay));

    [Fact] public void 等価でも別インスタンスなら含まない()
        => Assert.False(MaterialSlots.Contains(new[] { new string('a', 3) }, new string('a', 3)));

    [Fact] public void nullの配列は何も含まない()
        => Assert.False(MaterialSlots.Contains<object>(null, Overlay));
}
```

- [ ] **Step 2:** `dotnet test tests/CRC3D3.FieldTweaks.Tests` → コンパイルエラー（`MaterialSlots` が無い）で失敗することを確かめる
- [ ] **Step 3:** `src/Sea/MaterialSlots.cs` を実装する
- [ ] **Step 4:** `dotnet test tests/CRC3D3.FieldTweaks.Tests` → 全件成功
- [ ] **Step 5:** コミット（`feat(sea): マテリアル配列の足し・外しを追加`）

### Task 3: バンドルの読み込みを共有にする

**Files:**
- Create: `src/ShaderBundle.cs`
- Modify: `src/Shadow/GrazingShadowFadeFeature.cs`、`src/Plugin.cs`

**Interfaces:**
- Produces（`internal sealed class ShaderBundle : IDisposable`）:
  - `static ShaderBundle Load(string path)` — 例外を出さない。ファイルが無い・読めない・例外のときは `Plugin.Log.LogError` を 1 回出し、何も持たないインスタンスを返す（null は返さない）
  - `bool IsLoaded { get; }` — バンドルを読めていれば true
  - `Shader Find(string shaderName)` — 名前が一致し `isSupported` のシェーダーを返す。無ければ null（ログは出さない）
  - `void Dispose()` — `AssetBundle.Unload(true)`。2 回呼んでもよい
- Changes: `GrazingShadowFadeFeature(Settings settings, Shader shader)` — `shader` が null なら、ログを出さずに何も積まない状態で作る。バンドルは持たず、`Dispose` はマテリアルと購読だけを片付ける。`ShaderName` 定数は `internal const` にして `Plugin` から引く
- ログの出し方: シェーダーが無いことのログは `Plugin` が出す。`Plugin` に `Shader FindShaderOrLog(string shaderName, string featureLabel)` を置き、`_shaderBundle.IsLoaded` なのに `Find` が null のときだけ `「{featureLabel}のシェーダー {shaderName} が無いか使えないため、{featureLabel}を止めます」` を出す（バンドルごと読めないときは `Load` のログ 1 回で足りる）

- [ ] **Step 1:** `ShaderBundle` を作り、`GrazingShadowFadeFeature` の `TryLoadShader` / `FindShader` / `_bundle` をそこへ移す
- [ ] **Step 2:** `Plugin` を直す。`Awake` で `_shaderBundle = ShaderBundle.Load(パス)` を 1 回行い、`CreateGrazingShadowFade` は `FindShaderOrLog(GrazingShadowFadeFeature.ShaderName, "かすめ角の影の補正")` を渡す。`OnDestroy` は機能を破棄した後に `_shaderBundle.Dispose()` を呼ぶ（マテリアルより先にシェーダーを解放しない）。`OnDestroy` の後始末は 1 つずつ try/catch で囲み（既存の `_replacer.RestoreAll()` も）、1 つが例外を出しても残りの復元と解放まで進むようにする
- [ ] **Step 3:** `dotnet build -p:GameDir="D:\CRC 3D 3"` → 警告・エラーなし。`dotnet test tests/CRC3D3.FieldTweaks.Tests` → 全件成功
- [ ] **Step 4:** コミット（`refactor: シェーダーバンドルの読み込みを機能から切り出す`）

### Task 4: 海の重ね描きの機能

**Files:**
- Create: `src/Sea/SeaOverlayFeature.cs`
- Modify: `src/Settings.cs`、`src/Plugin.cs`、`src/MainWindow.cs`、`README.md`

**Interfaces:**
- Consumes: `MaterialSlots`（Task 2）、`ShaderBundle.Find`（Task 3）、既存の `ScanSchedule`
- Produces:
  - `Settings.SeaEnabled`: `ConfigEntry<bool>`、`config.Bind("Sea", "Enabled", true, "島の海面に、波の陰影・空の映り込み・光のきらめき・泡の網目を重ねます。")`
  - `internal sealed class SeaOverlayFeature : IDisposable`
    - `internal const string ShaderName = "CRC3D3/FieldTweaks/Sea"`
    - `SeaOverlayFeature(Settings settings, Shader shader)` — `shader` が null なら、ログを出さずに何もしない状態で作る（ログは Task 3 の `Plugin.FindShaderOrLog` が出す）
    - `void Tick(float now)` — 毎フレーム呼ぶ。now は経過秒
    - `void RequestScan()` — 次の `Tick` で、間隔を待たずに探させる
    - `int AppliedCount { get; }` — いま重ねている、破棄されていないレンダラーの数（実機確認用）
    - `void Dispose()` — 生きているレンダラーから自分の重ねだけを外し、重ね用マテリアルを破棄する。2 回呼んでもよい

**`Tick` の振る舞い（この順）:**

1. シェーダーが無ければ何もしない
2. `Settings.SeaEnabled` が false なら、重ねていれば全部外して終わる（グローバル変数は配らない）
3. `ScanSchedule.TryBeginCheck(now, ScanInterval)` が通ったら「確認」をする（下記）
4. 重ねているレンダラーが 1 個以上あれば、`Shader.SetGlobalVector("_FieldTweaksSeaSky", ...)` を配る。rgb は `RenderSettings.skybox` が `_EquatorColor` を持てばその色、無ければ `RenderSettings.fogColor`。a は `RenderSettings.fog ? 1 : 0`

**確認:**

- 追っているレンダラーを 1 つずつ見る。破棄済みなら忘れる。1 枚目のマテリアルが海（名前 `crc_Island_Sea`）でなくなっていたら、重ねを外して忘れる。重ねが外れていたら足し直す
- その結果、追っているレンダラーが 0 個なら「探す」。1 個以上あるあいだは探さない（海は 1 枚で、5 万個のレンダラーの走査は 16 ms かかるので、定期の探し直しはしない。`ScanSchedule.ShouldScan` と `RescanInterval` は使わない）

**探す:**

- `Resources.FindObjectsOfTypeAll<Material>()` から名前が `crc_Island_Sea` のマテリアルをすべて集める（同名が複数あってもよい）。0 個なら終わる（0.9 ms。海が読まれていない間はここで止まる）
- 1 個以上あれば `Object.FindObjectsOfType<MeshRenderer>(true)` で、`sharedMaterial` が集めたどれかと参照で一致するレンダラーをすべて追う対象にして重ねる（名前の文字列は比べない。5 万個ぶんの文字列を確保することになる）
- 見つからなかったときの追加の待ちは置かない。マテリアルが読まれていてレンダラーが無い状態は読み込み途中だけなので、次の確認（`ScanInterval` 秒後、または `RequestScan` の直後）でまた探す

重ねる・外すは `renderer.sharedMaterials = MaterialSlots.Append/Remove(renderer.sharedMaterials, _overlay)` で行い、戻り値が同じインスタンスなら代入しない。重ね用マテリアルは `new Material(shader) { name = "FieldTweaksSeaOverlay", hideFlags = HideFlags.HideAndDontSave }` を 1 個だけ作って使い回す。

- [ ] **Step 1:** `Settings.SeaEnabled` を足し、`SeaOverlayFeature` を実装する。`Settings` の `ScanInterval` の説明を「差し替えていないテクスチャや、重ねていない海が残っているときに探す間隔（秒）」の趣旨へ直す（`RescanInterval` はテクスチャ専用のままなので変えない）
- [ ] **Step 2:** `Plugin` へつなぐ。`Awake` で `GrazingShadowFade` と同じ形（try/catch、失敗したら null）で作る。`Update` で `_replacer.Tick` の後に `Tick` を呼び、例外が出たらログを出して機能を破棄し null にする（毎フレーム同じ例外を出し続けない）。`OnSceneLoaded` で `RequestScan()`。`OnDestroy` で `_shaderBundle.Dispose()` より前に破棄する
- [ ] **Step 3:** `MainWindow.DrawContent` の「幅」スライダーの直後、区切り線の前にトグル `"海面に波を重ねる"`（`_settings.SeaEnabled`）を足す。`MinContentHeight` を行 1 つ分（`RowHeight` + 余白）増やす
- [ ] **Step 4:** `README.md` を直す。冒頭の機能の一覧（「次の 3 つ」）、導入の `Shaders` の注記（無いと影と海の機能が止まる）、「使い方」のトグル、新しい節「海面の波」（やること・対象は島の海だけ・頂点は動かさない）、設定の表の `Sea.Enabled` と `General.ScanInterval` の説明（海にも効く）、開発のシェーダーの説明
- [ ] **Step 5:** `dotnet build -p:GameDir="D:\CRC 3D 3"` → 警告・エラーなし。`dotnet test tests/CRC3D3.FieldTweaks.Tests` → 全件成功
- [ ] **Step 6:** コミット（`feat(sea): 島の海面に波を重ねる`）

### Task 5: 実機確認

crc3d3-devbridge:restart-verify スキルの手順で、ゲームを止めて `dotnet build -p:GameDir="D:\CRC 3D 3" -p:Deploy=true` で配備し、起動してセーブを読む。

- [ ] 海のレンダラーの `sharedMaterials` が 2 枚で、2 枚目が `FieldTweaksSeaOverlay`。ログに例外が無い
- [ ] 昼・夕方・夜で、調査用カメラから撮って見た目を確かめる（Review Focus 5: 夜も破綻しない）
- [ ] `Sea.Enabled` を false にする → マテリアルが 1 枚へ戻る。true に戻す → 2 枚になる（Review Focus 3）
- [ ] `sharedMaterials` を 1 枚へ手で戻す → `ScanInterval` 秒以内に 2 枚へ戻る（Review Focus 2）
- [ ] 機能が追っているレンダラーの一覧をリフレクションで空にする → `ScanInterval` 秒以内に探し直して `AppliedCount` が 1 に戻り、マテリアルは 2 枚のまま（Review Focus 1 の探す経路）
- [ ] ダミーのマテリアルを 3 枚目に足してから `Sea.Enabled` を false にする → 自分の重ねだけが外れ、ダミーは残る。確かめたらダミーを外す（Review Focus 3）
- [ ] 海が画面の大半を占める視点で、有効・無効のフレーム時間を比べて記録する
- [ ] かすめ角の影の `GrazingShadowFadeFeature.EnqueueCount` が増え続けている（バンドルの切り出しで壊していない）
- [ ] 調査で変えたゲームの状態（時刻の同期、調査用カメラ）を元へ戻す

## レビュー却下メモ

- バンドル欠落・シェーダー欠落・スカイボックス欠落・プラグイン破棄を実機で 1 つずつ再現する受入項目 — 未確認のまま見送り。再現にはゲームの再起動を何度も挟むか、遊んでいる最中のゲームの描画設定を壊す必要がある。該当するコードは数行の分岐なので、コードレビューで確かめる
- 走査の待ちと明示要求の組み合わせを純粋な時刻判定として単体テストする — 追加の待ちそのものをやめたので不要。確認の間隔は既存の `ScanSchedule`（テスト済み）だけで決まる
