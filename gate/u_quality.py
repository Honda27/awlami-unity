#!/usr/bin/env python3
"""U-QUALITY-1 (Unity) · مستويات الجودة للموبايل.
من الـasset: shadowDistance <= 60 · cascades <= 2 · msaa <= 2
من الكود اللي بيشتغل فعلًا: QualitySettings.vSyncCount = 0 + Application.targetFrameRate مضبوط
  (٢ يناير ٢٠٢٧: التصميم هنا vsync مقفول وسقف فريمات صريح. قراءة الـasset وحدها كانت
   هتطلع PASS على قيمة بيغيّرها الكود عند أول مشهد — شهادة على غير الواقع.)
السطر الأول بيقول مين bad وليه بالاسم.
الاستخدام: python3 gate/u_quality.py --root <project> [--max-shadow 60]
"""
import sys, os, re

# الملفات اللي بتكتب vSyncCount وtargetFrameRate في وقت التشغيل
CODE_FILES = ["Assets/_Project/Scripts/Core/DeviceTier.cs",
              "Assets/_Project/Scripts/World/EnvironmentRig.cs"]
VSYNC_OFF = "QualitySettings.vSyncCount = 0"
TARGET_FPS = "Application.targetFrameRate"


def main():
    a = sys.argv[1:]
    root = a[a.index("--root") + 1] if "--root" in a else "."
    max_shadow = float(a[a.index("--max-shadow") + 1]) if "--max-shadow" in a else 60.0
    p = os.path.join(root, "ProjectSettings", "QualitySettings.asset")
    try:
        txt = open(p, encoding="utf-8", errors="replace").read()
    except OSError:
        print("U_QUALITY_GATE FAIL reason=no_QualitySettings.asset"); return 2
    blocks = re.split(r"\n  - serializedVersion", txt)
    levels = []
    for b in blocks[1:]:
        name = re.search(r"name:\s*(\S+)", b)
        if not name: continue
        d = re.search(r"shadowDistance:\s*([0-9.]+)", b); c = re.search(r"shadowCascades:\s*(\d+)", b)
        m = re.search(r"msaaSampleCount:\s*(\d+)", b)
        levels.append({"name": name.group(1), "dist": float(d.group(1)) if d else None,
                       "casc": int(c.group(1)) if c else None, "msaa": int(m.group(1)) if m else None})
    reasons = []
    for l in levels:
        why = []
        if l["dist"] is not None and l["dist"] > max_shadow:
            why.append("shadow=%.0f>%.0f" % (l["dist"], max_shadow))
        if l["casc"] is not None and l["casc"] > 2:
            why.append("cascades=%d>2" % l["casc"])
        if l["msaa"] is not None and l["msaa"] > 2:
            why.append("msaa=%d>2" % l["msaa"])
        l["why"] = why
        if why:
            reasons.append("%s:%s" % (l["name"], why[0]))

    # vsync وسقف الفريمات: من الكود، لأن ده اللي بيشتغل بعد أول مشهد
    seen = []
    fps_ok = False
    for rel in CODE_FILES:
        fp = os.path.join(root, rel)
        if not os.path.exists(fp):
            continue
        code = open(fp, encoding="utf-8", errors="replace").read()
        base = os.path.basename(rel)
        seen.append(base)
        if VSYNC_OFF not in code:
            reasons.append("%s:vsync_not_off" % base)
        if TARGET_FPS in code:
            fps_ok = True
    if seen and not fps_ok:
        reasons.append("target_fps:missing")
    if not seen:
        # مفيش كود بيضبط الجودة — البوابة مش قادرة تشهد على اللي بيشتغل
        print("U_QUALITY_GATE levels=%d max_shadow=%.0f bad=%d vsync_code=none target_fps=none status=UNCERTAIN reason=vsync_source:none"
              % (len(levels), max_shadow, len(reasons)))
        for l in levels:
            print("  level %-14s shadowDistance=%s cascades=%s msaa=%s" % (l["name"], l["dist"], l["casc"], l["msaa"]))
        return 2

    ok = bool(levels) and not reasons
    print("U_QUALITY_GATE levels=%d max_shadow=%.0f bad=%d vsync_code=%s target_fps=%s status=%s reason=%s"
          % (len(levels), max_shadow, len(reasons), "+".join(seen), "ok" if fps_ok else "missing",
             "PASS" if ok else "FAIL", ",".join(reasons) if reasons else "none"))
    if not levels:
        print("  note: read=0 — مفيش مستويات مقروءة (البوابة مش بتشهد)"); return 2
    for l in levels:
        print("  level %-14s shadowDistance=%s cascades=%s msaa=%s %s"
              % (l["name"], l["dist"], l["casc"], l["msaa"],
                 ("BAD " + " · ".join(l["why"])) if l["why"] else "ok"))
    for r in reasons:
        if ":" in r and not r.startswith(tuple(l["name"] for l in levels)):
            print("  code  %s" % r)
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
