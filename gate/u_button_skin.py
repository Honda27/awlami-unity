#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""بوابة شكل الأزرار — مفيش زر على sprite اليونتي المدمج.

السبب: `0000000000000000f000000000000000` هو مستطيل أبيض بحواف دائرية — مش صورة مصدر.
مهند شاف الأزرار المسطحة وقال «الصور اتلغت»، وكان صح.

البوابة بتقرا ملفات المشاهد، بتلاقي كل Button (عن طريق m_OnClick)،
بتروح لـm_TargetGraphic وبعدها لـm_Sprite، وبتحسب:
  builtin  = الزر على الـsprite المدمج      ← لازم صفر
  no_sprite= الزر من غير sprite أصلاً       ← لازم صفر
  real     = الزر على sprite حقيقي، أو عليه مكوّن ButtonSkin (بـ--skin-guid)

الاستخدام:
  python3 gate/u_button_skin.py --root Assets/_Project/Scenes --fail-on-builtin
  python3 gate/u_button_skin.py --root Assets/_Project/Scenes --fail-on-builtin --skin-guid <guid>
"""
import argparse, glob, os, re, sys

BUILTIN = "0000000000000000f000000000000000"


def parse(path):
    txt = open(path, encoding="utf-8", errors="replace").read()
    parts = re.split(r"^--- !u!(\d+) &(\d+)", txt, flags=re.M)
    docs = {}
    for i in range(1, len(parts), 3):
        docs[parts[i + 1]] = parts[i + 2]
    return docs


def scan(root, skin_guid=None):
    total = builtin = nosprite = real = 0
    offenders = []

    for path in sorted(glob.glob(os.path.join(root, "*.unity"))):
        docs = parse(path)

        # الأجسام اللي عليها مكوّن ButtonSkin — بالـguid
        skinned = set()
        if skin_guid:
            for _fid, _body in docs.items():
                if skin_guid in _body:
                    g = re.search(r"m_GameObject:\s*\{fileID:\s*(\d+)\}", _body)
                    if g:
                        skinned.add(g.group(1))

        for fid, body in docs.items():
            if "m_OnClick:" not in body:
                continue
            total += 1

            m = re.search(r"m_TargetGraphic:\s*\{fileID:\s*(\d+)\}", body)
            tg = m.group(1) if m else "0"

            sprite = None
            if tg != "0" and tg in docs:
                sm = re.search(r"m_Sprite:\s*\{fileID:\s*(\d+)(?:,\s*guid:\s*([0-9a-f]+))?", docs[tg])
                if sm and sm.group(1) != "0":
                    sprite = sm.group(2) or sm.group(1)

            go_m = re.search(r"m_GameObject:\s*\{fileID:\s*(\d+)\}", body)
            has_skin = bool(skin_guid) and go_m is not None and go_m.group(1) in skinned

            if has_skin:
                real += 1
            elif sprite is None:
                nosprite += 1
                offenders.append((os.path.basename(path), fid, "no_sprite"))
            elif sprite == BUILTIN:
                builtin += 1
                offenders.append((os.path.basename(path), fid, "builtin"))
            else:
                real += 1

    return total, builtin, nosprite, real, offenders


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", required=True)
    ap.add_argument("--fail-on-builtin", action="store_true")
    ap.add_argument("--skin-guid", default=None,
                    help="guid مكوّن ButtonSkin — الزر اللي عليه يبقى سليم من غير sprite في المشهد")
    a = ap.parse_args()

    total, builtin, nosprite, real, offenders = scan(a.root, a.skin_guid)
    print(f"GATE btn_total={total} real={real} builtin={builtin} no_sprite={nosprite}")

    for o in offenders:
        print(f"  OFFENDER scene={o[0]} button={o[1]} why={o[2]}")

    if (builtin or nosprite) and a.fail_on_builtin:
        print(f"::error::أزرار على الافتراضي: builtin={builtin} no_sprite={nosprite} من {total}")
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
