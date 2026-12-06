# CRC3D3.FieldTweaks

CRC 3D 3 のフィールドの見た目を直す BepInEx プラグインです。

- 広場と遊園地の地面を、アニメ調の高解像度テクスチャに差し替える
- 太陽の光とほぼ平行な壁に出る、影の縦縞を消す
- 島の海面に、波の陰影・空の映り込み・光の照り返し・白波を重ねる。遠くの海は地平の空の色へかすませ、海と空の境目をなじませる
- 朝夕の空と海が緑に濁らないよう、夕焼けの橙と昼の水色の間、夜の紺と夕焼けの黄色の間に色を足す
- 昼・夕方・夜の空の、真上と地平の色を変えられる。既定は、昼の地平がゲームより淡い水色、夜空がゲームより明るい紺で、夕方はゲームと同じ色。空を映す海の色も一緒に変わる。曇りの日の地平は灰色のまま残す
- 夜空に星を描く。暗くなりきってから現れ、雲の向こうと曇りの日には見えない。星は白のほかに青と橙へ色づき、色づきの強さを変えられる
- 空のテクスチャの雲を、厚みのある雲へ置き換える。雲は風で流れ、太陽や月の光で陰影が付く。雲の量を変えられ、曇りの日は雲が増える。夜の雲は彩度を下げて、青みを抑えられる
- フィールドのライトマップの色の彩度と明るさを、昼・夕方・夜（深夜を含む）で別々に調整する。夜は窓の灯りなどの暖色を変えず、青みがかった色だけの彩度を変える。夜の観覧車の青みも、夜用に焼かれたライトマップのテクスチャの彩度で抑える

## 導入と使い方

導入方法・使い方・設定は、ドキュメントサイトにまとめています。

- [FieldTweaks のページ](https://kidonaru.github.io/CRC3D3.Docs/plugins/field-tweaks)
- [BepInEx の導入](https://kidonaru.github.io/CRC3D3.Docs/guide/bepinex)（はじめて MOD を入れるときはここから）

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
- シェーダーのビルド: `powershell -File tools/build-shaders.ps1`。Unity 2022.3.62f2（ゲームと同じ版）をバッチモードで起動して、`unity/` のかすめ角の影の補正・海面の波（`CRC3D3/FieldTweaks/Sea`）・水平線のかすみ（`CRC3D3/FieldTweaks/SeaHaze`）・ライトマップの彩度調整（`Hidden/CRC3D3/FieldTweaks/LightmapSaturation`）・星（`Hidden/CRC3D3/FieldTweaks/Stars`）・雲（`Hidden/CRC3D3/FieldTweaks/Clouds`）のシェーダーを共有バンドル `crcfieldtweaks` にし、`assets/Shaders/` へ置く。Unity の場所は環境変数 `UNITY2022_EXE` で変えられる
- テクスチャの再生成: `python tools/gen_textures.py`（numpy と Pillow が要る）

### 同梱のテクスチャ

| ファイル | 対象 |
|---|---|
| `crc_SquarePark_001.png` | 広場の砂地 |
| `crc_SquarePark_002.png` | 広場と遊園地の芝 |
| `crc_SquarePark_003.png` `crc_SquarePark_004.png` | 広場の石・コンクリート |
| `crc_SquarePark_006.png` `crc_SquarePark_007.png` | 広場の白い面 |
| `crc_AmusementArea_Pathway.png` | 遊園地の灰色の通路 |

現在の画像は、`tools/gen_textures.py` で生成した元画像を built-in image_gen で調整したもの。アニメ調を保ち、砂粒・芝の葉・舗装と白い面の微細な質感を追加している。生成結果を2048×2048へリサイズして収録しており、解像度の変換によって新しい細部が増えるわけではない。

調整時のプロンプトと生成元ファイルは `textures-revision/manifest.json`、調整前の画像は `textures-revision/originals/` に保存する。生成元ファイルが残っている環境では `tools/import_texture_revision.ps1` で画像の取り込みとリサイズを再実行できる。`tools/gen_textures.py` の再実行は、現在の調整済み画像を元の手続き生成画像で上書きする。

## リリース

ゲームフォルダは環境変数 `GAME_DIR` か、リポジトリ直下の `.env` に `GAME_DIR=D:\CRC 3D 3` と書いて渡す。

1. `bump-version.bat <major|minor|patch>` でバージョンを上げる。下の変更履歴に `TODO` の見出しが入るので、内容を書いてコミットし、push する
2. `release.bat` でテスト・Release ビルドを行い、`output\` に配布用 zip を作る（中身の確認用。公開時は deploy.bat が作り直す）。zip はゲームフォルダ直下へそのまま展開できる形（`BepInEx\plugins\CRC3D3.FieldTweaks\…`）になる
3. `deploy.bat -DryRun` で公開前チェックと Release Note を確かめ、`deploy.bat` で GitHub Releases に公開する

## 変更履歴

### 2026/12/06 v0.2.0
- 空の色の変更に対応
  - 昼・夕方・夜の空の、真上と地平の色を変えられるようになりました
  - 空を映す海の色も一緒に変わります
  - 既定では昼の地平がゲームより淡い水色に、夜空がゲームより明るい紺になります
- 夜空に星を追加
  - 暗くなってから現れ、雲の向こうと曇りの日には見えません
  - 星の量・明るさ・色づき(青と橙)の強さを変えられます
- 空の雲を厚みのある雲に変更
  - 雲が風で流れて形を変え、太陽や月の光で陰影が付くようになりました
  - 雲の量を変えられます
  - 曇りの日は雲が増えます
  - 夜の雲の彩度を下げて、青みを抑えられるようになりました
- 水平線のかすみを追加
  - 遠くの海を地平の空の色へかすませ、海と空の境目をなじませるようになりました
  - 濃さを昼・朝夕・夜で分けて設定できます
  - 既定では夜だけに掛かります
- ライトマップの色調整を追加
  - フィールドのライトマップの彩度と明るさを、昼・夕方・夜で分けて調整できるようになりました
  - 夜は窓の灯りなどの暖色を保ち、青みがかった色だけの彩度を変えます
  - 夜の観覧車の青みも抑えられるようになりました
- 設定ウィンドウを改善
  - 設定を空/海/光と影/テクスチャのタブに分けました
  - 機能ごとに見出しを付け、OFFの機能の項目を灰色で表示するようになりました
  - ウィンドウの中身全体をスクロールできるようになりました
- ウィンドウ下部に時刻の固定と雲の時間を追加
  - 空と光の時刻を固定して、別の時刻の見え方を確かめられるようになりました
  - 雲を流す時間を進めて、雲の形や流れを確かめられるようになりました
  - どちらも設定には保存されません
- 日の出前と日の入り後に、空の真上が暗い黄緑に濁る問題を修正
- 夕焼けの時刻に海が緑に濁る問題を修正

### 2026/12/05 v0.1.1
- 海面の波の描画を軽くしました
  - 海面を重ねたときのGPUの負荷がおよそ半分になりました
  - 見た目は変わりません

### v0.1.0
- 初回リリース
