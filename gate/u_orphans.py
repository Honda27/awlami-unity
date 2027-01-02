#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""U-ORPHANS-1 · سكربت موجود ومش موصول = الميزة مش موجودة.

بيحسب لكل ملف C# في كود اللعبة:
  · مرجع سيريالايزد: الـGUID بتاعه موجود في أي .unity/.prefab/.asset؟
  · مستدعي كود: اسم أي class/struct/interface/enum فيه مذكور في ملف C# تاني؟ (التعليقات والسترينج بتتشال)

يتيم = مفيش مرجع سيريالايزد ومفيش مستدعي كود.

الأوضاع:
  --report        يطبع القايمة كاملة (افتراضي)
  --baseline F    يقارن بقايمة أساس ويطبع الجديد بس
  --fail-on-new   يفشل (exit 1) لو فيه يتيم جديد مش في الأساس  ← ده اللي بيتحط في الـCI

الاستخدام:
  python3 gate/u_orphans.py --root . --baseline gate/orphans-baseline.json --fail-on-new
  python3 gate/u_orphans.py --root . --write-baseline gate/orphans-baseline.json

كود الخروج: 0 نضيف · 1 فيه يتيم جديد · 2 قراءة ناقصة (ملفات مش مقروءة)
"""
import json
import os
import re
import sys

META_GUID = re.compile(r"^guid:\s*([0-9a-f]{32})", re.M)
GUID_ANY = re.compile(r"guid:\s*([0-9a-f]{32})")
DECL = re.compile(r"\b(?:class|struct|interface|enum)\s+([A-Za-z_]\w*)")
GAME_ROOTS = ("Assets/_Project", "Assets/Awlamy", "Assets/Game", "Assets/Scripts")
EDITOR_TOOLING = ("Assets/Editor",)
SCENE_EXT = (".unity", ".prefab", ".asset")


def read(p, limit=8_000_000):
    try:
        with open(p, "rb") as fh:
            return fh.read(limit).decode("utf-8", "replace")
    except OSError:
        return None


def strip_code(s):
    s = re.sub(r"/\*.*?\*/", " ", s, flags=re.S)
    s = re.sub(r"//[^\n]*", " ", s)
    return re.sub(r'"(?:[^"\\]|\\.)*"', '""', s)


def is_editor(path):
    return path.startswith(EDITOR_TOOLING) or "/Editor/" in path


def main():
    a = sys.argv[1:]
    root = a[a.index("--root") + 1] if "--root" in a else "."
    baseline_path = a[a.index("--baseline") + 1] if "--baseline" in a else None
    write_baseline = a[a.index("--write-baseline") + 1] if "--write-baseline" in a else None
    fail_on_new = "--fail-on-new" in a

    metas, code, unread = {}, {}, []
    for dp, dn, fn in os.walk(os.path.join(root, "Assets")):
        dn[:] = [d for d in dn if d not in (".git", "Library", "Temp")]
        for f in fn:
            p = os.path.join(dp, f)
            rel = os.path.relpath(p, root)
            if f.endswith(".meta"):
                c = read(p, 4096)
                m = META_GUID.search(c or "")
                if m:
                    metas[m.group(1)] = rel[:-5]
            elif f.endswith(".cs"):
                c = read(p)
                if c is None:
                    unread.append(rel)
                else:
                    code[rel] = c

    serialized = {}
    for dp, dn, fn in os.walk(os.path.join(root, "Assets")):
        dn[:] = [d for d in dn if d not in (".git", "Library", "Temp")]
        for f in fn:
            if not f.endswith(SCENE_EXT):
                continue
            c = read(os.path.join(dp, f))
            if not c:
                continue
            for g in set(GUID_ANY.findall(c)):
                serialized[g] = serialized.get(g, 0) + 1

    stripped = {p: strip_code(c) for p, c in code.items()}
    classes = {p: [m.group(1) for m in DECL.finditer(stripped[p])] for p in code}

    rows = []
    exempt = []
    for p, c in code.items():
        if not p.startswith(GAME_ROOTS + EDITOR_TOOLING):
            continue
        guid = None
        mp = read(os.path.join(root, p + ".meta"), 4096)
        if mp:
            m = META_GUID.search(mp)
            if m:
                guid = m.group(1)
        refs = serialized.get(guid, 0) if guid else 0
        callers = 0
        for other, text in stripped.items():
            if other == p:
                continue
            for cls in classes[p]:
                if re.search(r"\b%s\b" % re.escape(cls), text):
                    callers += 1
                    break
        if refs == 0 and callers == 0:
            # 2027-01-02: مش كل ملف مالوش مستدعي يبقى يتيم.
            # [RuntimeInitializeOnLoadMethod] و[MenuItem] مداخل يشغّلها المحرك/الإيديتور
            # من غير أي مرجع في الكود. بيتستثنوا وبيتسجلوا بالسبب — مش بيتشالوا بالسكوت.
            entry = None
            if re.search(r"RuntimeInitializeOnLoadMethod", c):
                entry = "runtime_init"
            elif re.search(r"\bMenuItem\s*\(", c):
                entry = "menu_item"
            if entry:
                exempt.append({"path": p, "reason": entry})
                continue
            rows.append({"path": p, "kind": "editor" if is_editor(p) else "runtime",
                         "bytes": len(c.encode("utf-8", "ignore")),
                         "classes": classes[p]})

    rows.sort(key=lambda r: r["path"])
    runtime = [r for r in rows if r["kind"] == "runtime"]
    editor = [r for r in rows if r["kind"] == "editor"]
    print("ORPHANS total=%d runtime=%d editor=%d files=%d metas=%d unread=%d exempt=%d"
          % (len(rows), len(runtime), len(editor), len(code), len(metas), len(unread), len(exempt)))
    for e in sorted(exempt, key=lambda x: x["path"]):
        why = "RuntimeInitializeOnLoadMethod" if e["reason"] == "runtime_init" else "MenuItem"
        print("  EXEMPT %s reason=%s" % (e["path"], why))

    if write_baseline:
        json.dump({"orphans": [r["path"] for r in rows]}, open(write_baseline, "w"), indent=1)
        print("baseline written: %s" % write_baseline)

    new = []
    if baseline_path and os.path.exists(baseline_path):
        base = set(json.load(open(baseline_path)).get("orphans", []))
        new = [r for r in rows if r["path"] not in base]
        gone = sorted(base - {r["path"] for r in rows})
        print("NEW since baseline: %d" % len(new))
        for r in new:
            print("  NEW %s [%s] %d bytes" % (r["path"], r["kind"], r["bytes"]))
        if gone:
            print("LEFT the orphan list since baseline: %d" % len(gone))
            for g in gone:
                print("  FIXED %s" % g)
    else:
        for r in runtime:
            print("  RUNTIME %s %d bytes" % (r["path"], r["bytes"]))
        for r in editor:
            print("  EDITOR  %s %d bytes" % (r["path"], r["bytes"]))

    if unread:
        print("INCOMPLETE: %d files unreadable" % len(unread))
        return 2
    if fail_on_new and new:
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
