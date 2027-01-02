#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""U-PREDISPATCH-1 · بوابة قبل الدفع: تقرا الكوميت وتقول عدّي / هيفشل، من غير رن.

الفحوص اللي بتاخد صفر رنات:
  ١) .cs من غير .meta        → يونتي مش بيكومبايله، وأي حد بيستخدم نوعه يقع بـCS0246
  ٢) #if/#endif غير متوازن   → CS1027
  ٣) {} غير متوازن           → CS1513/CS1022
  ٤) باكدج من manifest.json نسخته بتستهدف يونتي تانية (باكدجات git بتتقرا من GitHub)
  ٥) --api اسم.عضو ...       → يتأكد من وجوده في وثائق 2022.3

الاستخدام:
  python3 u_predispatch.py --repo /tmp/unity --commit 26f5f23 [--api Transform.DOScale]
كود الخروج: 0 عدّي · 1 هيفشل · 2 مقيسهوش
"""
import json
import os
import re
import subprocess
import sys
import urllib.request

META_EXT = (".cs",)
API_DOC = "https://docs.unity3d.com/2022.3/Documentation/ScriptReference/%s.html"
PKG_DOC = "https://docs.unity3d.com/Packages/com.unity.ugui@1.0/api/UnityEngine.UI.%s.html"
UNITY_TARGET = (2022, 3)


def git(repo, *args):
    return subprocess.run(["git", "-C", repo, *args], capture_output=True, text=True).stdout


def show(repo, commit, path):
    return subprocess.run(["git", "-C", repo, "show", f"{commit}:{path}"],
                          capture_output=True).stdout.decode("utf-8", "replace")


def strip_code(t):
    t = re.sub(r"/\*.*?\*/", " ", t, flags=re.S)
    t = re.sub(r"//[^\n]*", " ", t)
    t = re.sub(r'@"(?:[^"]|"")*"', '""', t)
    t = re.sub(r'\$@"(?:[^"]|"")*"', '""', t)
    t = re.sub(r'\$"(?:[^"\\]|\\.)*"', '""', t)
    t = re.sub(r'"(?:[^"\\]|\\.)*"', '""', t)
    t = re.sub(r"'(?:[^'\\]|\\.)*'", "''", t)
    return t


def fetch(url):
    try:
        with urllib.request.urlopen(url, timeout=20) as r:
            return r.status, r.read(200000).decode("utf-8", "replace")
    except urllib.error.HTTPError as e:
        return e.code, ""
    except Exception:
        return 0, ""


def main():
    a = sys.argv[1:]
    repo = a[a.index("--repo") + 1] if "--repo" in a else "."
    commit = a[a.index("--commit") + 1] if "--commit" in a else "HEAD"
    api = a[a.index("--api") + 1].split(",") if "--api" in a else []
    baseline = a[a.index("--baseline") + 1] if "--baseline" in a else None

    files = [p for p in git(repo, "ls-tree", "-r", "--name-only", commit).splitlines() if p]
    fails, warns, unknown = [], [], []

    cs = [p for p in files if p.endswith(".cs")]
    meta = set(p[:-5] for p in files if p.endswith(".cs.meta"))

    # ١) ميتا — عيب في الريبو مش مانع كومبايل: يونتي بيولّد الميتا وقت الاستيراد
    for p in cs:
        if p not in meta:
            warns.append(("cs_without_meta", p, "ميتا مش متكومتة (يونتي بيولّدها وقت الاستيراد)"))

    # خط الأساس: ملفات متوازنة غلط في كوميت معروف إنه بيكومبايل = إيجابيات كاذبة من الهيوريستيك
    base_bad = set()
    if baseline:
        bfiles = [q for q in git(repo, "ls-tree", "-r", "--name-only", baseline).splitlines() if q.endswith(".cs")]
        for q in bfiles:
            t = strip_code(show(repo, baseline, q))
            d = len(re.findall(r"^\s*#if\b", t, re.M)) - len(re.findall(r"^\s*#endif\b", t, re.M))
            if d != 0 or t.count("{") != t.count("}"):
                base_bad.add(q)

    # ٢ + ٣) توازن #if و {}
    for p in cs:
        if p in base_bad:
            continue
        t = strip_code(show(repo, commit, p))
        d = len(re.findall(r"^\s*#if\b", t, re.M)) - len(re.findall(r"^\s*#endif\b", t, re.M))
        if d != 0:
            fails.append(("if_endif", p, "فرق %+d → CS1027" % d))
        b = t.count("{") - t.count("}")
        if b != 0:
            fails.append(("braces", p, "فرق %+d → CS1513/CS1022" % b))

    # ٣ب) علامات تعارض دمج غير محلولة — كود مش بيترجم
    MARK = re.compile(r"^(<<<<<<< |=======$|>>>>>>> |\|\|\|\|\|\|\| )", re.M)
    for p in files:
        if p.startswith("Vendor~/") or p.endswith((".png", ".jpg", ".fbx", ".wav", ".dll", ".so", ".apk", ".tgz", ".unity3d")):
            continue
        t = show(repo, commit, p)
        m = MARK.search(t)
        if m:
            line = t[:m.start()].count("\n") + 1
            fails.append(("conflict_marker", p, "سطر %d: %s" % (line, m.group(1).strip())))

    # ٤) نسخ الباكدجات
    man = show(repo, commit, "Packages/manifest.json")
    try:
        deps = json.loads(man).get("dependencies", {})
    except Exception:
        deps = {}
    for name, spec in deps.items():
        if not isinstance(spec, str) or "github.com" not in spec:
            continue
        m = re.search(r"github\.com/([^/]+)/([^/.]+)", spec)
        path = re.search(r"path=([^#&]+)", spec)
        tag = spec.split("#")[-1] if "#" in spec else ""
        if not m:
            continue
        owner, proj = m.group(1), m.group(2)
        base = (path.group(1).strip("/") + "/") if path else ""
        for br in (tag, "main", "master"):
            if not br:
                continue
            st, body = fetch(f"https://raw.githubusercontent.com/{owner}/{proj}/{br}/{base}package.json")
            if st == 200:
                try:
                    pj = json.loads(body)
                except Exception:
                    break
                u = str(pj.get("unity", ""))
                mm = re.match(r"(\d+)\.(\d+)", u)
                if mm and (int(mm.group(1)), int(mm.group(2))) > UNITY_TARGET:
                    fails.append(("package_unity", name, f"{u} > 2022.3 (من {owner}/{proj}@{br})"))
                break
        else:
            unknown.append(("package_unity", name, "package.json مش مقروء"))

    # ٥) أسماء Unity API — بنجرّب الأشكال اللي يونتي بتستخدمها في عناوين الوثائق
    for sym in api:
        cands = [sym.replace(".", "-"), sym, "UI." + sym.replace(".", "-"), "UI." + sym]
        cls = sym.split(".")[0]
        cands += [cls.replace(".", "-"), cls]
        sts = []
        for c in dict.fromkeys(cands):
            st, _ = fetch(API_DOC % c)
            sts.append((c, st))
            if st == 200:
                break
        if any(st == 200 for _, st in sts):
            continue
        # UGUI وTMP وثائقهم في باكدج مش في ScriptReference
        st, body = fetch(PKG_DOC % cls)
        if st == 200 and sym.split(".")[-1] in body:
            continue
        if any(st == 0 for _, st in sts):
            unknown.append(("api", sym, "الشبكة مارجعتش"))
        else:
            fails.append(("api_missing", sym, "مش موجود في وثائق 2022.3 (جرّبت %d عنوان)" % len(sts)))

    print("PREDISPATCH commit=%s baseline=%s files=%d cs=%d fails=%d warns=%d unmeasured=%d"
          % (commit, baseline or "-", len(files), len(cs), len(fails), len(warns), len(unknown)))
    for kind, p, why in fails:
        print("  FAIL %-16s %s :: %s" % (kind, p, why))
    for kind, p, why in warns:
        print("  WARN %-16s %s :: %s" % (kind, p, why))
    for kind, p, why in unknown:
        print("  UNMEASURED %-10s %s :: %s" % (kind, p, why))
    if fails:
        print("VERDICT: هيفشل — %d سبب" % len(fails))
        return 1
    print("VERDICT: عدّي" + (" (فيه %d حاجة مقيسهوش)" % len(unknown) if unknown else ""))
    return 2 if unknown else 0


if __name__ == "__main__":
    sys.exit(main())
