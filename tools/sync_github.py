#!/usr/bin/env python3
# -*- coding: utf-8 -*-
r"""GitHub 公開用フォルダ (..\github) に、公開してよいファイルだけをコピーします。
ゲームのファイルや文章（DB・訳文・文字セット）は含めません。
先に src\build_plugin.py と tools\make_release.py を実行して、配布用フォルダを最新にしてください。
"""
import os, shutil

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "github")

COPY = [
    ("README.md", "README.md"),
    ("LICENSE", "LICENSE"),
    ("src/VambraceJP.cs", "src/VambraceJP.cs"),
    ("src/SdfAtlasGen.cs", "src/SdfAtlasGen.cs"),
    ("src/build_plugin.py", "src/build_plugin.py"),
    ("src/build_atlas.py", "src/build_atlas.py"),
    ("tools/make_charset.py", "tools/make_charset.py"),
    ("tools/make_release.py", "tools/make_release.py"),
    ("tools/sync_github.py", "tools/sync_github.py"),
    ("fonts/BIZUDPGothic-Regular.ttf", "fonts/BIZUDPGothic-Regular.ttf"),
    ("fonts/OFL.txt", "fonts/OFL.txt"),
    ("package/release_notes.md", "package/release_notes.md"),
]

for src, rel in COPY:
    dst = os.path.join(OUT, rel)
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    shutil.copy2(os.path.join(ROOT, src), dst)
    print("コピー:", rel)
# 配布用フォルダ一式を dist/ に複製（実行時に作られる config・ログは除く）。
# タグを push すると GitHub Actions がこれを zip にして Release に添付する。
DIST_OUT = os.path.join(OUT, "dist")
if os.path.isdir(DIST_OUT):
    shutil.rmtree(DIST_OUT)
shutil.copytree(os.path.join(ROOT, "配布用"), DIST_OUT,
                ignore=shutil.ignore_patterns("config", "cache", "LogOutput.log"))
print("コピー: dist/ (配布用フォルダ一式)")
with open(os.path.join(OUT, ".gitattributes"), "w", encoding="utf-8", newline="\n") as f:
    f.write("dist/** -text\nfonts/** -text\n")
print("完了:", OUT)
