#!/usr/bin/env python3
# -*- coding: utf-8 -*-
r"""BIZ UDPGothic から TextMeshPro（旧版）用の SDF アトラスを作り、配布用フォルダに置きます。
Windows 標準の .NET Framework 付属 csc.exe と WPF を使うので、追加のインストールは不要です。
  py -3 build_atlas.py ["ゲームフォルダ"]   （既定: D:\GOG Galaxy\Games\Vambrace Cold Soul）
1. tools\make_charset.py で文字セットを作る（ゲームの日本語テキストの文字 + JIS 第1水準など）
2. SdfAtlasGen.exe をビルドして実行 → 配布用\BepInEx\plugins\VambraceJP\BIZUDPGothic-Regular.sdf.bytes
"""
import os, subprocess, sys, tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
GAME = sys.argv[1] if len(sys.argv) > 1 else r"D:\GOG Galaxy\Games\Vambrace Cold Soul"
FW = r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
CSC = os.path.join(FW, "csc.exe")
WORK = os.path.join(ROOT, "work")
EXE = os.path.join(WORK, "SdfAtlasGen.exe")
CHARSET = os.path.join(ROOT, "tools", "charset.txt")
OUTDIR = os.path.join(ROOT, "配布用", "BepInEx", "plugins", "VambraceJP")
FONTS = [("BIZUDPGothic-Regular.ttf", "BIZUDPGothic-Regular.sdf.bytes")]
POINT_SIZE, PADDING, ATLAS, SUPERSAMPLE = 56, 6, 4096, 4

os.makedirs(WORK, exist_ok=True)
os.makedirs(OUTDIR, exist_ok=True)
subprocess.run([sys.executable, os.path.join(ROOT, "tools", "make_charset.py"), GAME, CHARSET], check=True)

args = ["-nologo", "-target:exe", "-optimize", "-utf8output", '-out:"%s"' % EXE,
        '-r:"%s"' % os.path.join(FW, "WPF", "PresentationCore.dll"),
        '-r:"%s"' % os.path.join(FW, "WPF", "WindowsBase.dll"),
        '-r:"%s"' % os.path.join(FW, "System.Xaml.dll"),
        '-r:"%s"' % os.path.join(FW, "System.dll"), '-r:"%s"' % os.path.join(FW, "System.Core.dll"),
        '"%s"' % os.path.join(HERE, "SdfAtlasGen.cs")]
rsp = os.path.join(tempfile.gettempdir(), "vambracejp_atlas.rsp")
with open(rsp, "w", encoding="utf-8-sig") as f:
    f.write("\n".join(args))
r = subprocess.run([CSC, "-noconfig", "@" + rsp], capture_output=True)
print(r.stdout.decode("utf-8", "replace"))
if r.returncode != 0:
    sys.exit("SdfAtlasGen のビルドに失敗しました")

for ttf, out in FONTS:
    dst = os.path.join(OUTDIR, out)
    r = subprocess.run([EXE, os.path.join(ROOT, "fonts", ttf), CHARSET, dst,
                        str(POINT_SIZE), str(PADDING), str(ATLAS), str(SUPERSAMPLE)])
    if r.returncode != 0:
        sys.exit("アトラス生成に失敗しました: " + ttf)
    # 確認用 PNG は work に移す（配布物には入れない）
    prev = os.path.splitext(dst)[0] + ".preview.png"
    if os.path.exists(prev):
        os.replace(prev, os.path.join(WORK, os.path.basename(prev)))
print("完了")
