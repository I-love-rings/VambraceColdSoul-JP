#!/usr/bin/env python3
# -*- coding: utf-8 -*-
r"""SDF アトラスに入れる文字セット（charset.txt）を作ります。
  ゲームの日本語テーブル（*_Jpn）と英語テーブル（*_Eng）で使われている文字
  + ASCII + Latin-1 + JIS X 0208 の非漢字（1〜8区）と第1水準漢字（16〜47区）
  py -3 make_charset.py ["ゲームフォルダ"] [出力先]
"""
import os, sqlite3, sys
GAME = sys.argv[1] if len(sys.argv) > 1 else r"D:\GOG Galaxy\Games\Vambrace Cold Soul"
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "charset.txt")
db = os.path.join(GAME, "VambraceColdSoul_Data", "StreamingAssets", "IcenaireDB.db")
c = sqlite3.connect("file:%s?mode=ro" % db.replace("\\", "/"), uri=True)
chars = set(chr(i) for i in range(0x20, 0x7F)) | set(chr(i) for i in range(0xA0, 0x100))
for lang in ("Jpn", "Eng"):
    for t, col in (("CharText", "Char_Name_Value"), ("MainText", "Text_Value"), ("SubText", "Text_Value"),
                   ("SystemText", "Text_Value"), ("CutsceneText", "Text_Value")):
        for (v,) in c.execute("SELECT %s FROM %s_%s" % (col, t, lang)):
            if v:
                chars.update(v)
for ku in list(range(1, 9)) + list(range(16, 48)):
    for ten in range(1, 95):
        try:
            chars.add(bytes([0xA0 + ku, 0xA0 + ten]).decode("euc_jp"))
        except UnicodeDecodeError:
            pass
chars = sorted(ch for ch in chars if ord(ch) >= 0x20 and ord(ch) <= 0xFFFF and ch not in "\u3000")
chars.append("\u3000")
with open(OUT, "w", encoding="utf-8") as f:
    f.write("".join(chars))
print("%d 文字を %s に書き出しました" % (len(chars), OUT))
