# Vambrace: Cold Soul 非公式日本語化パッチ（日本語フォント変更）

PC 版「Vambrace: Cold Soul」（GOG 版）のデータには公式の日本語訳が入っていますが、Options の Language に「日本語」が出てこないため選べません。
このパッチ（BepInEx 5 プラグイン）は次のことを行います。

- Language の選択肢に「日本語」を追加し、ゲーム内蔵の公式日本語訳を表示できるようにする
- 日本語の表示フォントを [BIZ UDPGothic](https://github.com/googlefonts/morisawa-biz-ud-gothic)（SIL OFL 1.1）にする

ゲーム本体のファイルは書き換えず、翻訳文やゲームのデータも同梱していません。

## 使い方

1. [Releases](../../releases) から `VambraceColdSoul_JP_Patch_vX.Y.Z.zip` をダウンロードする
2. zip の中身をすべてゲームフォルダ（`VambraceColdSoul.exe` がある場所）にコピーする
3. ゲームを起動し、OPTIONS → LANGUAGE で「日本語」を選ぶ（CHINESE の次にあります）

詳しくは zip 内の `日本語化パッチ_README.txt` を見てください。

## アンインストール

ゲームフォルダから `winhttp.dll` / `doorstop_config.ini` / `.doorstop_version` / `changelog.txt` / `BepInEx` フォルダを削除します。
先にゲーム内で言語を ENGLISH などに戻しておくと安心です。

## しくみ

- ゲームは SQLite の `IcenaireDB.db` から `LanguageData` テーブルを読んで言語一覧を作り、`*_Jpn` などのテーブルから文章を引きます。プラグインは Harmony で `DBManager.GetAllLanguageDatas` などに後処理を足し、日本語の行（`Jpn`）をメモリ上だけで追加します。
- ゲームの TextMeshPro は旧版（Unity 5.6 系）で、動的フォントには対応していません。そこで `src/SdfAtlasGen.cs` で BIZ UDPGothic から SDF アトラス（4096×4096、3,745 字）を事前に作っておき、実行時に `TMP_FontAsset` を組み立てます。
- 文字セットは、ゲームの日本語テキストで使われている全文字に、JIS 第1水準漢字・かな・記号・ASCII を加えたものです（`tools/make_charset.py`）。

## ビルド

Windows 標準の .NET Framework 付属 `csc.exe` を使うので、Visual Studio や .NET SDK は不要です（Python 3 は必要）。

```
py -3 src\build_atlas.py   # 文字セット作成 → SDF アトラス生成（ゲームのインストールが必要）
py -3 src\build_plugin.py  # VambraceJP.dll をビルド（ゲームの Managed DLL を参照）
py -3 tools\make_release.py [--install "ゲームフォルダ"]  # 配布用 zip 作成
```

## リリースの作り方

`dist/` には配布物一式（BepInEx、ビルド済みプラグイン、SDF フォント）が入っています。
`v` で始まるタグ（例: `v1.0.0`）を push すると、GitHub Actions（`.github/workflows/release.yml`）が `dist/` を zip にして Release に添付します。
手元の作業フォルダから公開用フォルダを更新するときは `py -3 tools\sync_github.py` を使います。

## ライセンス

- パッチのソースコード: MIT License（`LICENSE`）
- BIZ UDPGothic と、それから作った SDF アトラス: SIL Open Font License 1.1（`fonts/OFL.txt`）
- BepInEx: MIT License

本パッチは非公式のものです。開発元・販売元とは関係ありません。
