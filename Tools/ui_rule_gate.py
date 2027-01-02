#!/usr/bin/env python3
"""ui_rule_gate.py — بوابة قاعدة الواجهة.

القاعدة (قرار منتج، مش إعداد تقني):
  - اللعبة landscape. portrait مقفول.
  - كل Canvas في المشروع على مرجع واحد: 844×390 · matchWidthOrHeight = 0.5
  - صفر استثناء.

بتفشل لو:
  1) أي ملف بيعمل Canvas ومش على المرجع أو مش على match 0.5.
  2) `allowedAutorotateToPortrait` أو `PortraitUpsideDown` مش صفر.
  3) `useOSAutorotation` أو أعلام landscape مش 1.
  4) `defaultScreenOrientation` مش 3 (LandscapeLeft).

الاستثناءات: Vendor/ · Editor/ · TextMesh Pro/ — كود طرف تالت مش بتاعنا.

الاستخدام: python3 Tools/ui_rule_gate.py [--root .]
المخرجات: UI_RULE canvas_files=.. on_rule=.. off_rule=.. portrait=locked|open
"""
import argparse
import os
import re
import sys

REF = "new Vector2(844f, 390f)"
MATCH = "matchWidthOrHeight = 0.5f"
SKIP_DIRS = ("/Vendor/", "/vendor/", "/Editor/", "TextMesh Pro/")


def creates_canvas(src):
    return ("AddComponent<Canvas>" in src or "new Canvas" in src
            or "GetComponent<Canvas>" in src)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", default=".")
    a = ap.parse_args()

    assets = os.path.join(a.root, "Assets")
    fails = []
    canvas_files = []
    on_rule = 0

    for dirpath, _dirs, files in os.walk(assets):
        p = dirpath.replace(os.sep, "/") + "/"
        if any(s in p for s in SKIP_DIRS):
            continue
        for fn in files:
            if not fn.endswith(".cs"):
                continue
            full = os.path.join(dirpath, fn)
            try:
                src = open(full, encoding="utf-8", errors="ignore").read()
            except OSError:
                continue
            if not creates_canvas(src):
                continue
            rel = os.path.relpath(full, a.root).replace(os.sep, "/")
            canvas_files.append(rel)
            ok_ref = REF in src
            ok_match = MATCH in src
            if ok_ref and ok_match:
                on_rule += 1
            else:
                why = []
                if not ok_ref:
                    m = re.search(r"referenceResolution = new Vector2\([^)]*\)", src)
                    why.append("ref=" + (m.group(0) if m else "<none>"))
                if not ok_match:
                    m = re.search(r"matchWidthOrHeight = [0-9.]+f", src)
                    why.append("match=" + (m.group(1) if (m := re.search(r"matchWidthOrHeight = ([0-9.]+f)", src)) else "<none>"))
                fails.append("%s — %s" % (rel, " · ".join(why)))

    # ── الاتجاه من ProjectSettings ──
    ps = os.path.join(a.root, "ProjectSettings", "ProjectSettings.asset")
    portrait_state = "missing"
    if os.path.exists(ps):
        txt = open(ps, encoding="utf-8", errors="ignore").read()

        def val(key):
            m = re.search(r"^\s*%s:\s*(\S+)\s*$" % re.escape(key), txt, re.M)
            return m.group(1) if m else None

        checks = {
            "allowedAutorotateToPortrait": "0",
            "allowedAutorotateToPortraitUpsideDown": "0",
            "allowedAutorotateToLandscapeRight": "1",
            "allowedAutorotateToLandscapeLeft": "1",
            "useOSAutorotation": "1",
            "defaultScreenOrientation": "3",
        }
        portrait_state = "locked"
        for k, want in checks.items():
            got = val(k)
            if got != want:
                portrait_state = "open"
                fails.append("ProjectSettings %s = %s (المطلوب %s)" % (k, got, want))

    off = len(canvas_files) - on_rule
    print("UI_RULE canvas_files=%d on_rule=%d off_rule=%d portrait=%s"
          % (len(canvas_files), on_rule, off, portrait_state))
    for f in fails:
        print("  FAIL " + f)
    return 0 if not fails else 1


if __name__ == "__main__":
    sys.exit(main())
