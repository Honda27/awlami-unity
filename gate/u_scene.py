#!/usr/bin/env python3
"""U-SCENE-1 (Unity) · سلامة المشاهد والـprefabs: سكربتات ميتة ومراجع guid.

الحكم:
  FAIL      = `m_Script: {fileID: 0}` — سكربت مش مربوط فعلًا (المشهد هيلعب ناقص من غير ما يشتكي)
  UNCERTAIN = guid مش موجود في أي .meta في المشروع — غالبًا مكوّن من باكدج (uGUI/TMP/URP/InputSystem)
              ومش حكم، لأن .meta الباكدجات مش في الريبو
  INFO      = guid موجود في المشروع → مربوط صح

كل رقم معاه الملف اللي اتقرا. القراءة أقل من ١٠٠٪ = INCOMPLETE.
الاستخدام: python3 gate/u_scene.py --root <project> [--expect-scenes N] [--list-read]
كود الخروج: 0 PASS · 1 FAIL · 2 UNCERTAIN بس · 3 INCOMPLETE
"""
import sys, os, re, collections

META_GUID = re.compile(r"^guid:\s*([0-9a-f]{32})", re.M)
SCRIPT_REF = re.compile(r"m_Script:\s*\{fileID:\s*(-?\d+),\s*guid:\s*([0-9a-f]{32})")
MISSING = re.compile(r"m_Script:\s*\{fileID:\s*0\}")

def main():
    a = sys.argv[1:]
    root = a[a.index("--root") + 1] if "--root" in a else "."
    expect = int(a[a.index("--expect-scenes") + 1]) if "--expect-scenes" in a else None
    list_read = "--list-read" in a

    guids = {}
    for dp, dn, fn in os.walk(os.path.join(root, "Assets")):
        for f in fn:
            if f.endswith(".meta"):
                p = os.path.join(dp, f)
                try:
                    m = META_GUID.search(open(p, encoding="utf-8", errors="replace").read())
                except OSError:
                    continue
                if m:
                    guids[m.group(1)] = os.path.relpath(p, root)[:-5]

    scenes, read = [], 0
    for dp, dn, fn in os.walk(os.path.join(root, "Assets")):
        dn[:] = [d for d in dn if d not in (".git", "Library", "Temp")]
        for f in fn:
            if f.endswith((".unity", ".prefab")):
                scenes.append(os.path.relpath(os.path.join(dp, f), root))

    fails, unbound, bound = [], [], 0
    for rel in scenes:
        try:
            txt = open(os.path.join(root, rel), encoding="utf-8", errors="replace").read()
            read += 1
        except OSError:
            continue
        for m in MISSING.finditer(txt):
            line = txt[:m.start()].count("\n") + 1
            fails.append((rel, line, "missing_script", "m_Script fileID 0"))
        for m in SCRIPT_REF.finditer(txt):
            fid, guid = m.group(1), m.group(2)
            if fid == "0":
                continue
            if guid in guids:
                bound += 1
            else:
                line = txt[:m.start()].count("\n") + 1
                unbound.append((rel, line, guid))

    status = "PASS" if not fails else "FAIL"
    if expect is not None and read < expect:
        status = "INCOMPLETE"
    print("U_SCENE_GATE scenes_read=%d/%s metas=%d bound_refs=%d unbound_refs=%d missing=%d status=%s"
          % (read, expect if expect else "?", len(guids), bound, len(unbound), len(fails), status))
    for f in fails[:25]:
        print("  FAIL %s:%d · %s · %s" % f)
    seen = collections.Counter(g for _, _, g in unbound)
    for g, c in seen.most_common(10):
        ex = next(u for u in unbound if u[2] == g)
        print("  UNCERTAIN %s:%d · guid %s ×%d (مش في أي .meta — احتمال باكدج)" % (ex[0], ex[1], g[:8], c))
    if list_read:
        for rel in scenes:
            print("  read %s" % rel)
    if status == "INCOMPLETE":
        return 3
    if not fails and unbound:
        return 2
    return 0 if not fails else 1

if __name__ == "__main__":
    sys.exit(main())
