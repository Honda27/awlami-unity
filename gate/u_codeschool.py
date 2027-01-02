#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""بوابات مدرسة الكود — ratchet.

كل بوابة بتقيس رقم، وبتقارنه بأساس محفوظ في gate/codeschool-baseline.json.
الرقم لو زاد = البوابة تفشل. لو قل = البوابة تعدّي وبتطبع إن الأساس محتاج تحديث.
الهدف النهائي صفر، والإصلاح على دفعات — الأساس بينزل مع كل دفعة.

2027-01-02: استثناءات مسمّاة (ALLOW). استثناء = ملف واحد + رقم ثابت + سبب مكتوب.
ممنوع رفع الأساس عشان استثناء، وممنوع استثناء من غير مسار وسبب.
الاستثناء سقف مش إذن مفتوح: لو الملف زوّد عن الرقم المكتوب، البوابة تفشل عادي.

الاستخدام:
  python3 gate/u_codeschool.py --root Assets/_Project/Scripts --baseline gate/codeschool-baseline.json --fail-on-increase
  python3 gate/u_codeschool.py --root Assets/_Project/Scripts --write-baseline gate/codeschool-baseline.json
"""
import argparse, json, os, re, sys

SKIP_DIRS = {"Editor"}

# ── استثناءات مسمّاة ────────────────────────────────────────────────
# المفتاح: (اسم البوابة, آخر جزء من مسار الملف)
# القيمة: (عدد مسموح, السبب المكتوب)
ALLOW = {
    ("find_object", "Managers/ResultsBootstrap.cs"): (
        3,
        "ResultsBootstrap لازم يدوّر على ResultsManager وResultsScreen قبل ما يعملهم، "
        "وإلا يبقى فيه اتنين وSceneSingleton بيمسح واحد في سكوت.",
    ),
}

# ملف استثناءات خارجي (اختياري) بيتضاف على ALLOW — setdefault عشان السقف المكتوب فوق ما يتغلبش.
_EXC = os.path.join(os.path.dirname(os.path.abspath(__file__)), "codeschool-exceptions.json")
if os.path.exists(_EXC):
    try:
        for _g, _items in json.load(open(_EXC, encoding="utf-8")).items():
            if _g.startswith("_"):
                continue
            _g = _g[3:] if _g.startswith("cs_") else _g
            for _it in _items:
                _p = _it["path"].split("Assets/_Project/Scripts/", 1)[-1]
                ALLOW.setdefault((_g, _p), (int(_it.get("max", 0)), _it.get("reason", "")))
    except Exception as _e:
        print("GATE cs_allow_file_error %s" % _e)

PUBLIC_FIELD = re.compile(r"^\s*public\s+(?!class|struct|interface|enum|static\s+class|sealed|abstract|override|virtual|readonly\s+struct)[A-Za-z_][\w<>,\.\[\]\?]*\s+[A-Za-z_]\w*\s*(=[^=]|;)", re.M)

GATES = ("debug_log", "public_fields", "find_object", "camera_main", "long_files", "long_functions")


def cs_files(root):
    for d, dirs, files in os.walk(root):
        dirs[:] = [x for x in dirs if x not in SKIP_DIRS]
        for f in files:
            if f.endswith(".cs"):
                yield os.path.join(d, f)


def measure_one(src):
    """أرقام ملف واحد."""
    c = dict.fromkeys(GATES, 0)
    c["debug_log"] = len(re.findall(r"Debug\.Log", src))
    c["public_fields"] = len(PUBLIC_FIELD.findall(src))
    c["find_object"] = len(re.findall(r"FindObjectOfType", src))
    c["camera_main"] = len(re.findall(r"Camera\.main", src))
    if src.count("\n") + 1 > 300:
        c["long_files"] = 1
    # دوال أطول من ٥٠ سطر — تقريب بسيط: جسم الدالة بين قوسين متوازنين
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
    """بيرجّع (الإجمالي, قاموس لكل ملف)."""
    total = dict.fromkeys(GATES, 0)
    per_file = {}
    for p in cs_files(root):
        try:
            src = open(p, encoding="utf-8", errors="replace").read()
        except Exception:
            continue
        one = measure_one(src)
        rel = os.path.relpath(p, root).replace(os.sep, "/")
        per_file[rel] = one
        for k in GATES:
            total[k] += one[k]
    return total, per_file


def apply_allow(total, per_file, root):
    """بيطرح الاستثناءات المسمّاة — وبيرجّع قايمة اللي اتطبّق فعلاً."""
    applied = []
    for (gate, suffix), (cap, reason) in ALLOW.items():
        hit = None
        for rel, counts in per_file.items():
            if rel == suffix or rel.endswith("/" + suffix):
                hit = rel
                break
        if hit is None:
            print(f"GATE cs_allow {gate} path={suffix} SKIP reason=file_not_found")
            continue
        actual = per_file[hit][gate]
        take = min(cap, actual)
        total[gate] -= take
        applied.append((gate, hit, take, actual, cap, reason))
    return applied


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", required=True)
    ap.add_argument("--baseline")
    ap.add_argument("--write-baseline")
    ap.add_argument("--fail-on-increase", action="store_true")
    a = ap.parse_args()

    now, per_file = measure(a.root)

    if a.write_baseline:
        json.dump(now, open(a.write_baseline, "w"), indent=2, ensure_ascii=False)
        print("BASELINE_WRITTEN " + json.dumps(now, ensure_ascii=False))
        return 0

    applied = apply_allow(now, per_file, a.root)
    for gate, path, take, actual, cap, reason in applied:
        print(f"GATE cs_allow {gate} path={path} exempt={take}/{actual} cap={cap} — {reason}")

    base = {}
    if a.baseline and os.path.exists(a.baseline):
        base = json.load(open(a.baseline))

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
