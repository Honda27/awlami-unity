#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""u_ci_extra.py — البوابات اللي اتولدت بعد ما الوركفلو اتقفل.

السبب: خطوات gates.yml كلها inline في الـYAML، وأي تعديل فيها محتاج توكن workflow.
لكن gate/audit.py سكربت عادي والوركفلو بيناديه، فالبوابات بتتحط هنا وتشتغل في CI.

كل بوابة بترجع 0 = PASS · 1 = FAIL. الحكم الكلي = أي فشل.
"""
import os, subprocess, sys

def run(name, cmd, root):
    p = subprocess.run(cmd, cwd=root, capture_output=True, text=True)
    out = ((p.stdout or "") + (p.stderr or "")).strip().splitlines()
    last = out[-1] if out else "(no output)"
    return name, p.returncode == 0, last

def main():
    root = "."
    a = sys.argv[1:]
    if "--root" in a:
        root = a[a.index("--root") + 1]
    py = sys.executable
    checks = []
    def add(name, rel, extra=None):
        path = os.path.join(root, rel)
        if not os.path.exists(path):
            checks.append((name, None, "غايب: " + rel)); return
        checks.append((name, [py, path] + (extra or []), None))

    add("cs_api", "gate/u_cs_api.py", ["--root", "."])
    add("ui_rule", "Tools/ui_rule_gate.py", ["--root", "."])
    add("scene_objects", "gate/u_scene_objects.py", ["."])
    add("building_plan", "Assets/Awlamy/BattleRoyale/Housing/Tests/building_plan_test.py")
    add("building_furn", "Assets/Awlamy/BattleRoyale/Housing/Tests/building_furniture_test.py")
    add("furniture_manifest", "Tools/furniture_gate.py", [
        "--pack", "Assets/StreamingAssets/Furniture",
        "--manifest", "Assets/Awlamy/BattleRoyale/Housing/Furniture/Resources/furniture-manifest.json"])

    results = []
    for name, cmd, skip in checks:
        if skip:
            print("GATE %-20s SKIP  %s" % (name, skip)); continue
        n, ok, last = run(name, cmd, root)
        results.append((name, ok))
        print("GATE %-20s %-5s %s" % (name, "PASS" if ok else "FAIL", last))

    # ملف C# من غير .meta = نوع مش موجود، والخطأ اللي بعده (CS0246) بيضلّل.
    missing = []
    for dirpath, dirnames, filenames in os.walk(os.path.join(root, "Assets")):
        for f in filenames:
            if f.endswith(".cs") and not os.path.exists(os.path.join(dirpath, f + ".meta")):
                missing.append(os.path.join(dirpath, f))
    ok = len(missing) == 0
    results.append(("cs_meta", ok))
    print("GATE %-20s %-5s cs_without_meta=%d%s" % ("cs_meta", "PASS" if ok else "FAIL", len(missing),
          "" if ok else " :: " + ", ".join(missing[:5])))

    bad = [n for n, ok in results if not ok]
    print("CI_EXTRA gates=%d pass=%d fail=%d" % (len(results), len(results) - len(bad), len(bad)))
    return 1 if bad else 0

if __name__ == "__main__":
    sys.exit(main())
