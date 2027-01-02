#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""بينسخ أيقونات UI/Icons لـResources/UI/Icons عشان Resources.Load يلاقيها.

بيشتغل جزء من التركيب — مش خطوة يدوية.
  python3 gate/install_icons.py --root .
بيرجّع عدد اللي اتنسخ. idempotent: لو الملف موجود بنفس البصمة، مابيعملش حاجة.
"""
import argparse, glob, os, re, shutil, sys, uuid

SRC = "Assets/_Project/UI/Icons"
DST = "Assets/Resources/UI/Icons"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", default=".")
    a = ap.parse_args()

    src = os.path.join(a.root, SRC)
    dst = os.path.join(a.root, DST)
    if not os.path.isdir(src):
        print(f"ICONS_SKIP why=no_src {SRC}")
        return 0

    os.makedirs(dst, exist_ok=True)
    copied = 0

    for png in sorted(glob.glob(os.path.join(src, "*.png"))):
        name = os.path.basename(png)
        out = os.path.join(dst, name)
        meta_in = png + ".meta"
        meta_out = out + ".meta"

        if os.path.exists(out) and os.path.getsize(out) == os.path.getsize(png):
            continue

        shutil.copyfile(png, out)
        copied += 1

        # guid جديد — guid مكرر بيكسر المشروع
        if os.path.exists(meta_in):
            txt = open(meta_in, encoding="utf-8", errors="replace").read()
            txt = re.sub(r"^guid: [0-9a-f]{32}", "guid: " + uuid.uuid4().hex, txt, count=1, flags=re.M)
            if "textureType: 8" not in txt:
                txt = txt.replace("TextureImporter:", "TextureImporter:\n  textureType: 8", 1)
            open(meta_out, "w", encoding="utf-8").write(txt)

    print(f"ICONS_COPIED count={copied} dst={DST}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
