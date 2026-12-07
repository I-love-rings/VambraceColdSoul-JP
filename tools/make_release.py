#!/usr/bin/env python3
# -*- coding: utf-8 -*-
r"""配布用フォルダから配布用 zip を作ります。
  py -3 make_release.py                       # zip 作成
  py -3 make_release.py --install "D:\GOG Galaxy\Games\Vambrace Cold Soul"   # ゲームへ直接インストールもする
"""
import argparse, os, shutil, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
DIST = os.path.join(ROOT, "配布用")
VERSION = "1.0.0"
REQUIRED = ["winhttp.dll", "doorstop_config.ini", "日本語化パッチ_README.txt",
            os.path.join("BepInEx", "core", "BepInEx.dll"),
            os.path.join("BepInEx", "plugins", "VambraceJP", "VambraceJP.dll"),
            os.path.join("BepInEx", "plugins", "VambraceJP", "BIZUDPGothic-Regular.sdf.bytes"),
            os.path.join("BepInEx", "plugins", "VambraceJP", "BIZUDPGothic_OFL.txt")]
# 配布しないもの（実行時に作られるファイル）
SKIP_DIRS = {"config", "cache", "patchers"}
SKIP_FILES = {"LogOutput.log"}

ap = argparse.ArgumentParser()
ap.add_argument("--install", help="ゲームフォルダ（VambraceColdSoul.exe のある場所）")
ap.add_argument("--version", default=VERSION)
a = ap.parse_args()

for r in REQUIRED:
    if not os.path.exists(os.path.join(DIST, r)):
        raise SystemExit("配布用フォルダに必要なファイルがありません: " + r)

files = []
for base, dirs, fs in os.walk(DIST):
    dirs[:] = [d for d in dirs if d not in SKIP_DIRS]
    for f in fs:
        if f not in SKIP_FILES:
            files.append(os.path.join(base, f))

zpath = os.path.join(ROOT, "VambraceColdSoul_JP_Patch_v%s.zip" % a.version)
with zipfile.ZipFile(zpath, "w", zipfile.ZIP_DEFLATED) as z:
    for full in sorted(files):
        z.write(full, os.path.relpath(full, DIST))
print("作成: %s（%d ファイル）" % (zpath, len(files)))

if a.install:
    if not os.path.exists(os.path.join(a.install, "VambraceColdSoul.exe")):
        raise SystemExit("ゲームフォルダが違うようです: " + a.install)
    for full in files:
        dst = os.path.join(a.install, os.path.relpath(full, DIST))
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        shutil.copy2(full, dst)
    print("インストール完了:", a.install)
