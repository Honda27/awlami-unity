#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""بينسخ أصول المشروع لـResources عشان Resources.Load يلاقيها — جزء من التركيب، مش خطوة يدوية.

  python3 gate/install_assets.py --root .

بيغطي:
  UI/Icons      → Resources/UI/Icons       (٩ صور — ButtonSkin)
  .../Sfx       → Resources/Audio/Footsteps (١١ خطوة — FootstepAudio)

idempotent: بينسخ اللي ناقص بس، وبيولّد guid جديد لكل ملف عشان مفيش تكرار.
"""
import argparse, glob, os, re, shutil, sys, uuid

JOBS = [
    ("Assets/_Project/UI/Icons", "Assets/Resources/UI/Icons", ("*.png",), True),
    ("Assets/StarterAssets/ThirdPersonController/Character/Sfx", "Assets/Resources/Audio/Footsteps", ("*.wav", "*.mp3", "*.ogg"), False),
]


def copy_job(root, src_rel, dst_rel, patterns, need_sprite):
    src = os.path.join(root, src_rel)
    dst = os.path.join(root, dst_rel)
    if not os.path.isdir(src):
        print(f"ASSETS_SKIP why=no_src {src_rel}")
        return 0

    os.makedirs(dst, exist_ok=True)
    copied = 0

    for pat in patterns:
        for f in sorted(glob.glob(os.path.join(src, pat))):
            name = os.path.basename(f)
            out = os.path.join(dst, name)
            if os.path.exists(out) and os.path.getsize(out) == os.path.getsize(f):
                continue

            shutil.copyfile(f, out)
            copied += 1

            meta_in = f + ".meta"
            meta_out = out + ".meta"
            if os.path.exists(meta_in):
                txt = open(meta_in, encoding="utf-8", errors="replace").read()
                txt = re.sub(r"^guid: [0-9a-f]{32}", "guid: " + uuid.uuid4().hex, txt, count=1, flags=re.M)
                if need_sprite and "textureType: 8" not in txt:
                    txt = txt.replace("TextureImporter:", "TextureImporter:\n  textureType: 8", 1)
                open(meta_out, "w", encoding="utf-8").write(txt)

    print(f"ASSETS_COPIED count={copied} dst={dst_rel}")
    return copied


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", default=".")
    a = ap.parse_args()

    total = 0
    for src, dst, pats, sprite in JOBS:
        total += copy_job(a.root, src, dst, pats, sprite)

    print(f"ASSETS_TOTAL copied={total}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
