# CRC3D3.FieldTweaks

CRC 3D 3 のフィールドの見た目を直す BepInEx プラグイン。次の 3 つの機能を持つ。

- マテリアルのメインテクスチャを、フォルダに置いた PNG に差し替える。広場と遊園地の地面をアニメ調の高解像度テクスチャにする画像を同梱している
- 太陽の光とほぼ平行な壁に出る影の縦縞を消す（かすめ角の影を弱める）
- 島の海面に、波の陰影・空の映り込み・光の照り返し・白波を重ねる

## 導入

1. BepInEx 5 を導入し、`BepInEx\config\BepInEx.cfg` の `[Chainloader] HideManagerGameObject = true` を設定する（CRC は起動中に BepInEx の管理オブジェクトを破棄するため）
2. `BepInEx\plugins\CRC3D3.FieldTweaks\` に `CRC3D3.FieldTweaks.dll` と `Textures`・`Shaders` フォルダを置く。`Shaders` が無いと影と海面の波の機能が止まる（テクスチャの差し替えは動く）
3. 旧名の `CRC3D3.MaterialTweaks` を入れていた場合は、`BepInEx\plugins\CRC3D3.MaterialTweaks\` を消す。設定を引き継ぐなら `BepInEx\config\CRC3D3.MaterialTweaks.cfg` を `CRC3D3.FieldTweaks.cfg` に改名する

## 使い方

- `Alt+F` でウィンドウを開閉する（キーは設定の `Window.ToggleKey` で変えられる）。このキーを押したときは、同じキーのゲームの操作は働かない
- 上部の「かすめ角の影を弱める」で影の機能を入れ切りし、「幅」で効かせる面の範囲を変える（下の「かすめ角の影」を参照）
- 「海面に波を重ねる」で、島の海面の波を入れ切りする
- 「有効」のチェックで、差し替え全体を入れ切りする
- 一覧の行のチェックで、マテリアルごとに差し替えを入れ切りする。外すとその場で元のテクスチャへ戻り、設定に保存される。右端の数字は、今その名前で差し替えているマテリアルの数
- 「すべてON」「すべてOFF」で、一覧のマテリアルをまとめて切り替える

## 差し替えの決まり

- `Textures\<マテリアル名>.png` を置くと、その名前のマテリアルの `_MainTex` が差し替わる。名前は大文字と小文字を区別する
- 同じ名前のマテリアルが複数あれば、すべて差し替える
- 繰り返し方（wrap）は元のテクスチャに縦横それぞれ合わせる。色味・ライトマップ・影はマテリアルの設定のまま乗る
- 圧縮を使うときは、縦横が 4 の倍数の画像にする（そうでない画像は圧縮せずに読む）
- 複数の部品を 1 枚にまとめたテクスチャ（アトラス）のマテリアルには向かない

## かすめ角の影

太陽とほぼ平行な面は、壁の上端が落とす影の輪郭に面全体が乗り、縦縞が出る。不透明描画の後に全画面で 1 回描き、光とほぼ平行な面（と光に背を向けた面）の影を滑らかに全影へ寄せて縞を消す。

- 面の法線と光の向きの内積が「幅」（`Shadow.GrazingFadeEnd`）より大きい面は変えない。既定の 0.15 は約 9°
- キャラクター（レイヤー `Charactor`・`Face`）は補正しない
- 影を落とすライト（昼は太陽、夜は月）があるときだけ動く。屋内用のライトの影と、半透明の物体は対象外
- 光に浅く向いた壁は、切ったときより少し暗くなる

## 海面の波

島の海面に、波の陰影・空の映り込み・太陽と月の照り返し・波頭の白波・近くの海底に落ちる光の網目を重ねる。時間帯による海の色・影・フォグはゲームの描画を残す。切ると重ねた分だけを外し、元の海へ戻る。

- 対象は島の海（マテリアル名 `crc_Island_Sea`）だけ。湖・プール・風呂などは変えない
- 頂点は動かさず、波の見た目だけを重ねる。波打ち際の泡や水の透けは加えない
- 光の網目は「光の網目」（`Sea.CausticStrength`）で明るさ、「距離」（`Sea.CausticDistance`）で消える距離、「細かさ」（`Sea.CausticScale`）で網目の大きさ、「集光」（`Sea.CausticFocus`）で線の多さと細さを変えられる。明るさを 0 にすると出ない
- 夜は海の暗さを残したまま、波にうっすら青い映り込みを足し、所々の斑の中だけ波頭と光の網目を青く光らせる。「夜の光」（`Sea.NightGlow`）で明るさを変えられ、0 にすると出ない
- ほかの見た目はシェーダーの既定値で固定

## 同梱のテクスチャ

| ファイル | 対象 |
|---|---|
| `crc_SquarePark_001.png` | 広場の砂地 |
| `crc_SquarePark_002.png` | 広場と遊園地の芝 |
| `crc_SquarePark_003.png` `crc_SquarePark_004.png` | 広場の石・コンクリート |
| `crc_SquarePark_006.png` `crc_SquarePark_007.png` | 広場の白い面 |
| `crc_AmusementArea_Pathway.png` | 遊園地の灰色の通路 |

現在の画像は、`tools/gen_textures.py` で生成した元画像を built-in image_gen で調整したもの。アニメ調を保ち、砂粒・芝の葉・舗装と白い面の微細な質感を追加している。生成結果を2048×2048へリサイズして収録しており、解像度の変換によって新しい細部が増えるわけではない。

調整時のプロンプトと生成元ファイルは `textures-revision/manifest.json`、調整前の画像は `textures-revision/originals/` に保存する。生成元ファイルが残っている環境では `tools/import_texture_revision.ps1` で画像の取り込みとリサイズを再実行できる。`tools/gen_textures.py` の再実行は、現在の調整済み画像を元の手続き生成画像で上書きする。

## 設定

`BepInEx\config\CRC3D3.FieldTweaks.cfg`

| 項目 | 既定 | 内容 |
|---|---|---|
| `General.Enabled` | `true` | 差し替えの有効・無効。無効にすると元のテクスチャへ戻す |
| `General.DisabledMaterials` | 空 | 差し替えを止めるマテリアル名。複数あるときは `\|` で区切る。ウィンドウのチェックを外すとここに入る |
| `General.ScanInterval` | `3` | 差し替えていないテクスチャや、重ねていない海が残っているときに探す間隔（秒）。追跡中の海の重ねの確認にも使う |
| `General.RescanInterval` | `30` | すべて差し替え済みのときに、後から読み込まれた同名のマテリアルを探し直す間隔（秒） |
| `Texture.AnisoLevel` | `16` | 異方性フィルタの強さ |
| `Texture.Compress` | `true` | 差し替えたテクスチャを圧縮する |
| `Window.ToggleKey` | `Alt+F` | ウィンドウを開閉するキー。`Ctrl`・`Shift`・`Alt` と Unity の KeyCode 名を `+` でつなぐ。読めない値や修飾キーだけの値は `Alt+F` になる |
| `Window.UIScale` | `1` | ウィンドウの表示倍率（0.5〜3） |
| `Window.X` `Window.Y` `Window.Width` `Window.Height` | | ウィンドウの位置と大きさ。動かすと保存される |
| `Shadow.GrazingFadeEnabled` | `true` | かすめ角の影を弱める機能の有効・無効 |
| `Shadow.GrazingFadeEnd` | `0.15` | 法線と光の向きの内積がこの値より大きい面は変えない（0.02〜0.5） |
| `Shadow.GrazingFadeStart` | `0` | 内積がこの値以下の面は全影にする（-1〜0.4）。`GrazingFadeEnd` 以上にすると、`GrazingFadeEnd` を自動で少し上へずらす |
| `Sea.Enabled` | `true` | 島の海面に波の陰影・空の映り込み・光の照り返し・白波・海底の光の網目を重ねる |
| `Sea.CausticStrength` | `0.1` | 近くの海底に落ちる光の網目の明るさ（0〜1）。0 で消える |
| `Sea.CausticDistance` | `60` | 光の網目が消える距離（10〜300 m） |
| `Sea.NightGlow` | `0.5` | 夜の海に足す光の明るさ（0〜1）。0 で消える |
| `Sea.CausticScale` | `3` | 光の網目の細かさ（0.5〜10）。大きいほど網目が小さい |
| `Sea.CausticFocus` | `0.8` | 光を集める強さ（0.1〜2）。小さいとぼんやりした斑、大きいと線が増えて細くなる |

## 規約

### MOD規約

※MODはKISSサポート対象外です。
※MODを利用するに当たり、問題が発生してもKISSは一切の責任を負いかねます。
※「カスタムメイド3D2」か「カスタムオーダーメイド3D2」か「CR EditSystem」（KCES以降を含む）か「カスタムロマンスシティ3D3」を購入されている方のみが利用できます。
※「カスタムメイド3D2」か「カスタムオーダーメイド3D2」か「CR EditSystem」（KCES以降を含む）か「カスタムロマンスシティ3D3」上で表示する目的以外の利用は禁止します。
※これらの事項は https://kisskiss.tv/kiss/diary.php?no=558 を優先します。

## 開発

- 取得: UI 基盤の [MTEUtils](https://github.com/kidonaru/COM3D2.MTEUtils) をサブモジュールにしているので、`git clone --recursive` で取るか、取った後に `git submodule update --init` を実行する。CRC 用に差し替えているファイルは `src/MTEUtilsCrc/README.md` を参照
- ビルド: `dotnet build -p:GameDir="D:\CRC 3D 3"`（ゲーム本体の DLL を参照するので、`GameDir` か環境変数 `GAME_DIR` が要る）
- テスト: `dotnet test tests/CRC3D3.FieldTweaks.Tests`
- 配備: `dotnet build -p:GameDir="D:\CRC 3D 3" -p:Deploy=true`（DLL・`textures\*.png`・`assets\Shaders\*` を `BepInEx\plugins\CRC3D3.FieldTweaks\` へコピーする。ゲームの起動中は DLL がロックされていて失敗する）
- シェーダーのビルド: `powershell -File tools/build-shaders.ps1`。Unity 2022.3.62f2（ゲームと同じ版）をバッチモードで起動して、`unity/` のかすめ角の影の補正と海面の波（`CRC3D3/FieldTweaks/Sea`）のシェーダーを共有バンドル `crcfieldtweaks` にし、`assets/Shaders/` へ置く。Unity の場所は環境変数 `UNITY2022_EXE` で変えられる
- テクスチャの再生成: `python tools/gen_textures.py`（numpy と Pillow が要る）

## リリース

ゲームフォルダは環境変数 `GAME_DIR` か、リポジトリ直下の `.env` に `GAME_DIR=D:\CRC 3D 3` と書いて渡す。

1. `bump-version.bat <major|minor|patch>` でバージョンを上げる。下の変更履歴に `TODO` の見出しが入るので、内容を書いてコミットし、push する
2. `release.bat` でテスト・Release ビルドを行い、`output\` に配布用 zip を作る（中身の確認用。公開時は deploy.bat が作り直す）。zip はゲームフォルダ直下へそのまま展開できる形（`BepInEx\plugins\CRC3D3.FieldTweaks\…`）になる
3. `deploy.bat -DryRun` で公開前チェックと Release Note を確かめ、`deploy.bat` で GitHub Releases に公開する

## 変更履歴

### v0.1.0
- 初回リリース
