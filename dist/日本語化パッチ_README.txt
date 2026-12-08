Vambrace: Cold Soul 非公式日本語化パッチ（日本語フォント変更）v1.0.0
======================================================================

■ これは何？
  Vambrace: Cold Soul のデータには公式の日本語訳が入っていますが、Options の Language に
  「日本語」が出てこないため選べません。このパッチは
    - Language の選択肢に「日本語」を追加し、ゲーム内蔵の公式日本語訳を表示できるようにします
    - 日本語の表示フォントを BIZ UDPGothic（モリサワ / SIL OFL 1.1）にします
  ゲーム本体のファイル（データベース等）は一切書き換えません。翻訳文も同梱していません。

■ 対応
  PC 版「Vambrace: Cold Soul」（GOG 版、Unity 2017.4 / 32bit）で動作確認しています。

■ インストール
  1. この zip の中身（BepInEx フォルダ、winhttp.dll、doorstop_config.ini など）を
     すべてゲームフォルダ（VambraceColdSoul.exe がある場所）にコピーします。
       例: D:\GOG Galaxy\Games\Vambrace Cold Soul\
  2. ゲームを起動し、OPTIONS → LANGUAGE で左右キーを押して「日本語」を選びます
     （CHINESE の次、ENGLISH の前にあります）。
     ※ Windows の表示言語が日本語の場合、初回起動時（まだ言語を選んでいないとき）は
       自動で日本語になります。
     ※ 初回起動時は BepInEx の準備で起動が少し遅くなります。

■ アンインストール
  1. （任意）ゲーム内で Language を ENGLISH など別の言語に戻しておきます。
  2. ゲームフォルダから以下を削除します。
       winhttp.dll / doorstop_config.ini / .doorstop_version / changelog.txt / BepInEx フォルダ
  日本語のまま削除した場合も起動はできますが、文字がゲーム標準フォントで表示されて
  読めない状態になるので、そのときは Options で言語を選び直してください。

■ 設定（BepInEx\config\jp.ilovering.vambracejp.cfg、初回起動後に作られます）
  AutoSelectOnJapaneseOS  Windows が日本語なら初回起動時に日本語を既定にする（既定 true）
  AddAsFallback           ゲームの全フォントに BIZ UDPGothic をフォールバック登録して、
                          日本語フォント指定が漏れた箇所の □ 化を防ぐ（既定 true）

■ 既知の制限
  - 画像として描かれた文字（タイトルロゴ等）は英語のままです。
  - 公式日本語訳の内容・未訳部分はゲームのデータそのままです（パッチでは手を加えていません）。
  - フォントは事前に作った SDF アトラス（ゲームの日本語テキストで使う全文字 + JIS 第1水準漢字 +
    かな・記号など 3,745 字）です。これに無い文字はゲーム標準フォントで表示されます。

■ トラブル時
  - BepInEx\LogOutput.log に「パッチを適用しました（5 箇所）」「日本語フォントを作成しました」と
    出ていれば正常に読み込まれています。
  - 「日本語」が出ない場合は winhttp.dll がゲームフォルダ直下にあるか確認してください。

■ 使用ソフト・ライセンス
  - BepInEx 5.4.23.6 (MIT License) https://github.com/BepInEx/BepInEx
    ライセンス全文: BepInEx\BepInEx_LICENSE.txt
  - BIZ UDPGothic (SIL Open Font License 1.1) Copyright 2022 The BIZ UDGothic Project Authors
    https://github.com/googlefonts/morisawa-biz-ud-gothic
    ライセンス全文: BepInEx\plugins\VambraceJP\BIZUDPGothic_OFL.txt
    （BepInEx\plugins\VambraceJP\BIZUDPGothic-Regular.sdf.bytes はこのフォントから作った
      SDF アトラスで、OFL に従って配布しています）
  - パッチ本体（VambraceJP.dll）: MIT License
  - 本パッチは非公式のものです。開発元・販売元とは関係ありません。
    本パッチの使用により生じた問題について作者は責任を負いません。

■ 更新履歴
  v1.0.0  初版
