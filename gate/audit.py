#!/usr/bin/env python3
"""audit.py · مدخل واحد لكل الفحوص — بيحدد نوع المشروع ويشغّل البوابات المناسبة.

  project.godot موجود            → بوابات Godot (g_input? لا — جودو مالوش input gate) : g_tex · g_tex_import · g_perf · g_size · dump_pck (لو pck)
  ProjectSettings/ موجود         → بوابات Unity: u_input · u_quality · u_compile · u_scene · u_size · u_gradle · u_eos · u_perf
  ProjectSettings/ (يونتي) كمان   → Tools/ui_rule_gate · Tools/furniture_gate · Housing/Tests/building_*  (بوابات المشروع في مكانها)
  دايماً                          → sec_secrets

الاستخدام: python3 gate/audit.py --root <project> [--apk X] [--pck Y] [--perf Z]
كود الخروج: 0 كله PASS · 1 فيه FAIL · 2 فيه UNCERTAIN/NO-READ بس
"""
import sys, os, subprocess, datetime

HERE = os.path.dirname(os.path.abspath(__file__))
ALLOW_FILE = os.path.join(HERE, "allowed.txt")

GODOT = ["g_input.py", "g_shadow.py", "g_tex.py", "g_tex_import.py", "g_size.py", "g_perf.py", "g_texdup.py", "g_imports.py", "a_apk.py"]
UNITY = ["u_input.py", "u_quality.py", "u_compile.py", "u_scene.py", "u_assets.py", "u_size.py", "u_gradle.py", "u_eos.py", "u_perf.py", "u_ci_extra.py", "u_numbers.py"]

# بوابات المشروع: (الاسم في التقرير, المسار نسبةً للـroot, وسائط)
# مكانها الطبيعي جنب الكود اللي بتحرسه، مش منسوخة في gate/ — نسخة تانية بتعمل انحراف.
UNITY_TOOLS = [
    ("ui_rule.py",   "Tools/ui_rule_gate.py", ["--root", "."]),
    ("furniture.py", "Tools/furniture_gate.py",
     ["--pack", "Assets/StreamingAssets/Furniture",
      "--manifest", "Assets/Awlamy/BattleRoyale/Housing/Furniture/Resources/furniture-manifest.json"]),
    ("b_plan.py",    "Assets/Awlamy/BattleRoyale/Housing/Tests/building_plan_test.py", []),
    ("b_furn.py",    "Assets/Awlamy/BattleRoyale/Housing/Tests/building_furniture_test.py", []),
]


def load_allowed(path):
    """قايمة الاستثناء المؤقت: <بوابة> | <دخول> | <انتهاء أو -> | <سبب>.
    البند اللي بلا تاريخ انتهاء مرفوض — الاستثناء بلا تاريخ درع دائم."""
    out = {}
    if not os.path.exists(path):
        return out
    for line in open(path, encoding="utf-8", errors="replace"):
        line = line.split("#", 1)[0].strip()
        if not line:
            continue
        parts = [x.strip() for x in line.split("|")]
        if len(parts) < 3:
            continue
        out[parts[0]] = (parts[1], parts[2], parts[3] if len(parts) > 3 else "")
    return out


def run_tool(path, root, args):
    """بيشغّل بوابة من مكانها جوه المشروع. بيرجع (الاسم, الحالة, السطور)."""
    full = os.path.join(root, path)
    if not os.path.exists(full):
        return os.path.basename(path), "SKIP", ["missing " + path]
    cmd = [sys.executable, full] + args
    p = subprocess.run(cmd, capture_output=True, text=True, cwd=root)
    out = (p.stdout or "").strip().splitlines()
    return os.path.basename(path), ("PASS" if p.returncode == 0 else "FAIL"), out


def run(g, root, extra):
    cmd = [sys.executable, os.path.join(HERE, g), "--root", root] + extra.get(g, [])
    p = subprocess.run(cmd, capture_output=True, text=True)
    out = (p.stdout or "").strip().splitlines()
    first = out[0] if out else ""
    for s in ("SKIP", "INCOMPLETE", "UNCERTAIN", "REPORT", "FAIL", "PASS"):
        if "status=%s" % s in first:
            return g, s, out
    status = "PASS" if p.returncode == 0 else ("FAIL" if p.returncode == 1 else
              ("INCOMPLETE" if p.returncode == 3 else "UNCERTAIN"))
    return g, status, out

def main():
    a = sys.argv[1:]
    def opt(n, d=None):
        return a[a.index(n) + 1] if n in a else d
    root = opt("--root", ".")
    extra = {}
    if opt("--apk"):
        for g in ("u_size.py", "g_size.py", "g_texdup.py", "g_imports.py", "a_apk.py"):
            extra[g] = ["--apk", opt("--apk")]
    if opt("--pck"): extra["g_size.py"] = extra.get("g_size.py", []) + ["--pck", opt("--pck")]
    if opt("--perf"):
        extra["u_perf.py"] = ["--file", opt("--perf")]
        extra["g_perf.py"] = ["--file", opt("--perf")]

    is_godot = os.path.exists(os.path.join(root, "project.godot"))
    is_unity = os.path.exists(os.path.join(root, "ProjectSettings", "ProjectSettings.asset"))
    gates = []
    if is_godot: gates += GODOT
    if is_unity: gates += UNITY
    gates += ["g_texdup.py", "g_imports.py", "a_apk.py", "sec_secrets.py"] if not is_godot and not is_unity else ["sec_secrets.py"]

    # العدّ النهائي: بوابات المشروع بتتضاف بعد القايمة، فالرقم لازم يشملها من الأول
    total = len(gates) + (len(UNITY_TOOLS) if is_unity else 0)
    print("AUDIT root=%s kind=%s gates=%d" % (root, "godot" if is_godot else ("unity" if is_unity else "generic"), total))
    res = []
    for g in gates:
        if g in ("u_perf.py", "g_perf.py", "a_apk.py", "g_texdup.py", "g_imports.py") and g not in extra:
            why = "--perf" if g in ("u_perf.py", "g_perf.py") else "--apk"
            res.append((g, "SKIP")); print("GATE %-16s SKIP (محتاج %s)" % (g, why)); continue
        name, status, out = run(g, root, extra)
        res.append((name, status))
        print("GATE %-16s %-10s %s" % (name, status, out[0] if out else "(no output)"))
        for line in out[1:6]:
            print("     %s" % line)
    if is_unity:
        for name, path, args in UNITY_TOOLS:
            nm, status, out = run_tool(path, root, args)
            res.append((nm, status))
            # السطر المميز هو اللي فيه كلمة البوابة (FURN_GATE · BUILDING_PLAN · UI_RULE …)
            key = {"ui_rule_gate.py": "UI_RULE", "furniture_gate.py": "FURN_GATE",
                   "building_plan_test.py": "BUILDING_PLAN",
                   "building_furniture_test.py": "BUILDING_FURN"}.get(nm, "")
            head = next((l for l in out if key and key in l), out[0] if out else "(no output)")
            print("GATE %-16s %-10s %s" % (nm, status, head))
            for line in out:
                if line != head and line.strip():
                    print("     %s" % line)

    # الاستثناء المؤقت: مين فشل وهو مسموح، ومين مسموح وهو مش فاشل خلاص (يتشال)
    allowed = load_allowed(ALLOW_FILE)
    today = datetime.date.today().isoformat()
    failing = set(n for n, st in res if st == "FAIL")
    for gate in sorted(allowed):
        since, expires, reason = allowed[gate]
        if gate not in failing:
            print("ALLOWED_STALE gate=%s since=%s — مش فاشل خلاص، اشيله من gate/allowed.txt" % (gate, since))
        elif expires in ("", "-"):
            print("ALLOWED_NO_EXPIRY gate=%s since=%s reason=%s — استثناء بلا تاريخ انتهاء مرفوض" % (gate, since, reason))
        elif expires < today:
            print("ALLOWED_EXPIRED gate=%s since=%s expires=%s reason=%s" % (gate, since, expires, reason))
        else:
            print("ALLOWED gate=%s since=%s expires=%s reason=%s" % (gate, since, expires, reason))

    bad = [r for r in res if r[1] == "FAIL"]
    soft = [r for r in res if r[1] in ("UNCERTAIN", "INCOMPLETE", "NO-READ")]
    print("AUDIT_SUMMARY gates=%d pass=%d fail=%d soft=%d skip=%d report=%d"
          % (len(res), sum(1 for r in res if r[1] == "PASS"), len(bad), len(soft),
             sum(1 for r in res if r[1] == "SKIP"), sum(1 for r in res if r[1] == "REPORT")))
    return 1 if bad else (2 if soft else 0)

if __name__ == "__main__":
    sys.exit(main())
