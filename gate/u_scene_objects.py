#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""U-SCENE-OBJECTS-1 · مشهد مفعّل في البناء وفاضي = شاشة فاضية للاعب.

القاعدة اللي البوابة دي بتحرسها:
  «أي مشهد مفعّل في EditorBuildSettings لازم يكون فيه GameObject واحد على الأقل،
   ومفيش مكوّن سكربت مقطوع (m_Script: {fileID: 0}) في أي مشهد أو بريفاب.»

السبب: Results.unity مفعّل في البناء، حجمه 3,478 بايت، وفيه صفر GameObject —
واللعبة بتعمل LoadScene("Results") بعد كل ماتش، فاللاعب بيطلع على شاشة فاضية.

الاستخدام:
  python3 gate/u_scene_objects.py --root .                    # تقرير + حكم
  python3 gate/u_scene_objects.py --root . --allow allow.json # استثناءات معروفة (قائمة مسارات)
كود الخروج: 0 نضيف · 1 فيه عيب · 2 قراءة ناقصة
"""
import json
import os
import re
import sys

SCENE_GO = re.compile(r"^--- !u!1 &", re.M)
MISSING_SCRIPT = re.compile(r"m_Script:\s*\{fileID:\s*0\}")


def read(p):
    try:
        with open(p, "rb") as fh:
            return fh.read(16_000_000).decode("utf-8", "replace")
    except OSError:
        return None


def main():
    a = sys.argv[1:]
    root = a[a.index("--root") + 1] if "--root" in a else "."
    allow_path = a[a.index("--allow") + 1] if "--allow" in a else None
    allow = set()
    if allow_path and os.path.exists(allow_path):
        data = json.load(open(allow_path))
        allow = set(data.get("scenes", []) if isinstance(data, dict) else data)

    ebs = read(os.path.join(root, "ProjectSettings/EditorBuildSettings.asset"))
    if ebs is None:
        print("SCENE_OBJECTS status=INCOMPLETE why=no_EditorBuildSettings")
        return 2

    enabled = re.findall(r"- enabled: 1\s*\n\s*path: (.+)", ebs)
    disabled = re.findall(r"- enabled: 0\s*\n\s*path: (.+)", ebs)
    print("SCENE_OBJECTS enabled=%d disabled=%d" % (len(enabled), len(disabled)))

    fails, unread = [], []
    for p in enabled:
        p = p.strip()
        c = read(os.path.join(root, p))
        if c is None:
            unread.append(p)
            print("  UNREAD  %s" % p)
            continue
        gos = len(SCENE_GO.findall(c))
        missing = len(MISSING_SCRIPT.findall(c))
        state = "OK"
        if gos == 0 and p not in allow:
            state = "EMPTY"
            fails.append((p, "empty_scene", gos, len(c)))
        if missing:
            state = "MISSING_SCRIPT"
            fails.append((p, "missing_script", missing, len(c)))
        print("  %-14s %s GameObjects=%d missing_script=%d bytes=%d"
              % (state, p, gos, missing, len(c)))

    # مشاهد وبريفابز خارج البناء: سكربت مقطوع فيها عيب برضه
    for dp, dn, fn in os.walk(os.path.join(root, "Assets")):
        dn[:] = [d for d in dn if d not in (".git", "Library", "Temp")]
        for f in fn:
            if not f.endswith((".unity", ".prefab")):
                continue
            rel = os.path.relpath(os.path.join(dp, f), root)
            c = read(os.path.join(dp, f))
            if not c:
                continue
            n = len(MISSING_SCRIPT.findall(c))
            if n:
                fails.append((rel, "missing_script", n, len(c)))

    print("SCENE_OBJECTS fails=%d unread=%d allow=%d" % (len(fails), len(unread), len(allow)))
    for p, why, n, b in fails:
        print("  FAIL %-14s %s n=%d bytes=%d" % (why, p, n, b))
    if unread:
        return 2
    return 1 if fails else 0


if __name__ == "__main__":
    sys.exit(main())
