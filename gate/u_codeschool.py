#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""بوابات مدرسة الكود — ratchet.

كل بوابة بتقيس رقم، وبتقارنه بأساس محفوظ في gate/codeschool-baseline.json.
الرقم لو زاد = البوابة تفشل. لو قل = البوابة تعدّي وبتطبع إن الأساس محتاج تحديث.
الهدف النهائي صفر، والإصلاح على دفعات — الأساس بينزل مع كل دفعة.

الاستخدام:
  python3 gate/u_codeschool.py --root Assets/_Project/Scripts --baseline gate/codeschool-baseline.json --fail-on-increase
  python3 gate/u_codeschool.py --root Assets/_Project/Scripts --write-baseline gate/codeschool-baseline.json
"""
import argparse, json, os, re, sys

SKIP_DIRS = {"Editor"}

def cs_files(root):
    for d, dirs, files in os.walk(root):
        dirs[:] = [x for x in dirs if x not in SKIP_DIRS]
        for f in files:
            if f.endswith(".cs"):
                yield os.path.join(d, f)

PUBLIC_FIELD = re.compile(r"^\s*public\s+(?!class|struct|interface|enum|static\s+class|sealed|abstract|override|virtual|readonly\s+struct)[A-Za-z_][\w<>,\.\[\]\?]*\s+[A-Za-z_]\w*\s*(=[^=]|;)", re.M)

KEYS = ["debug_log", "public_fields", "find_object", "camera_main", "long_files", "long_functions"]

def measure_file(p):
    """نفس القياس بالظبط، لكن لملف واحد — عشان الاستثناءات المسمّاة بالمسار."""
    c = {k: 0 for k in KEYS}
    try:
        src = open(p, encoding="utf-8", errors="replace").read()
    except Exception:
        return c
    c["debug_log"] += len(re.findall(r"Debug\.Log", src))
    c["public_fields"] += len(PUBLIC_FIELD.findall(src))
    c["find_object"] += len(re.findall(r"FindObjectOfType", src))
    c["camera_main"] += len(re.findall(r"Camera\.main", src))
    if src.count("\n") + 1 > 300:
        c["long_files"] += 1
    for m in re.finditer(r"\b(?:void|IEnumerator|int|float|bool|string|double|Task|async\s+void)\s+\w+\s*\([^)]*\)\s*\{", src):
        i = src.find("{", m.start()); depth = 0; j = i
        while j < len(src):
            if src[j] == "{": depth += 1
            elif src[j] == "}":
                depth -= 1
                if depth == 0: break
            j += 1
        if src[i:j].count("\n") > 50:
            c["long_functions"] += 1
    return c

def measure(root):
    c = {k: 0 for k in KEYS}
    for p in cs_files(root):
        for k, v in measure_file(p).items():
            c[k] += v
    return c

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", required=True)
    ap.add_argument("--baseline")
    ap.add_argument("--write-baseline")
    ap.add_argument("--fail-on-increase", action="store_true")
    ap.add_argument("--exceptions")
    a = ap.parse_args()

    now = measure(a.root)

    if a.write_baseline:
        json.dump(now, open(a.write_baseline, "w"), indent=2, ensure_ascii=False)
        print("BASELINE_WRITTEN " + json.dumps(now, ensure_ascii=False))
        return 0

    base = {}
    if a.baseline and os.path.exists(a.baseline):
        base = json.load(open(a.baseline))

    # استثناءات مسمّاة بالمسار: بتطرح عدد محدود من ملف واحد بس، باسمه وسببه.
    # مش رفع أساس — الرقم الأساسي بيفضل زي ما هو، والاستثناء بيطبع سطره.
    exc_path = a.exceptions or os.path.join(os.path.dirname(a.baseline or "gate/codeschool-baseline.json"),
                                            "codeschool-exceptions.json")
    if os.path.exists(exc_path):
        try:
            exc = json.load(open(exc_path, encoding="utf-8"))
        except Exception as e:
            print("::error::ملف الاستثناءات مش مقروء: %s" % e)
            return 1
        files = {os.path.normpath(p): p for p in cs_files(a.root)}
        for metric, items in exc.items():
            if metric.startswith("_"):
                continue
            key = metric[3:] if metric.startswith("cs_") else metric
            if key not in KEYS:
                continue
            metric = key
            for it in items:
                want = os.path.normpath(it.get("path", ""))
                hit = None
                for norm, real in files.items():
                    if norm == want or norm.endswith(want):
                        hit = real
                        break
                if hit is None:
                    print(f"GATE cs_{metric} exception_missing path={it.get('path')}")
                    continue
                got = measure_file(hit).get(metric, 0)
                allow = min(got, int(it.get("max", 0)))
                if allow:
                    now[metric] -= allow
                print(f"GATE cs_{metric} exception path={it.get('path')} found={got} allowed={allow} reason={it.get('reason','')}")

    bad = []
    for k, v in sorted(now.items()):
        b = base.get(k)
        state = "ok"
        if b is not None:
            if v > b: state = "INCREASED"; bad.append(k)
            elif v < b: state = "improved"
        print(f"GATE cs_{k} count={v} baseline={b if b is not None else '-'} {state}")

    if bad and a.fail_on_increase:
        print("::error::بوابات مدرسة الكود زادت: " + ", ".join(bad))
        return 1
    return 0

if __name__ == "__main__":
    sys.exit(main())
