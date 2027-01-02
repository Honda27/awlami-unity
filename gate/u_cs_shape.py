#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""u_cs_shape.py — فحص شكل ملفات C# قبل الدفع: #if/#endif وقوس زايد/ناقص.

السبب: CS1022/CS1027 من قوس زايد أو #endif ناقص حرقوا رنّين.
الفحص على مستوى الملف: عدّ #if مقابل #endif (مع #elif/#else مسموحين) وعدّ {}.
"""
import os, sys, re

def check(path):
    src = open(path, encoding='utf-8', errors='surrogateescape').read()
    # نشيل السترينج والتعليقات قبل عدّ الأقواس
    s = re.sub(r'//[^\n]*', '', src)
    s = re.sub(r'/\*.*?\*/', '', s, flags=re.S)
    s = re.sub(r'@"(?:[^"]|"")*"', '""', s)
    s = re.sub(r'"(?:\\.|[^"\\])*"', '""', s)
    s = re.sub(r"'(?:\\.|[^'\\])'", "''", s)
    opens = s.count('{'); closes = s.count('}')
    ifs = len(re.findall(r'^\s*#if\b', src, re.M))
    endifs = len(re.findall(r'^\s*#endif\b', src, re.M))
    hard = []
    soft = []
    # علامات تعارض دمج فاتت = CS1022 مؤكد. بالسطر، ومش في Vendor~ (مش بيتكومبايل).
    if 'Vendor~' not in path:
        for i, line in enumerate(src.split('\n'), 1):
            m = re.match(r'^(<<<<<<< |=======$|>>>>>>> )', line)
            if m:
                hard.append("conflict_marker سطر %d: %s" % (i, line.strip()[:40]))
    if ifs != endifs:
        hard.append("#if %d / #endif %d" % (ifs, endifs))
    if opens != closes:
        soft.append("braces %d/%d" % (opens, closes))
    return hard, soft

def main():
    root = "."
    a = sys.argv[1:]
    if "--root" in a: root = a[a.index("--root") + 1]
    bad = 0; total = 0; unmeasured = 0
    for dp, dn, fn in os.walk(os.path.join(root, "Assets")):
        for f in fn:
            if not f.endswith(".cs"): continue
            if os.sep + "Vendor" + os.sep in dp + os.sep:
                unmeasured += 1   # كود جاهز مش بتاعنا — بيتحسب مقيسهوش، مش PASS
                continue
            p = os.path.join(dp, f); total += 1
            hard, soft = check(p)
            if hard:
                bad += 1
                print("SHAPE %s :: %s" % (p, " · ".join(hard)))
            elif soft:
                print("SHAPE_WARN %s :: %s" % (p, " · ".join(soft)))
    status = "FAIL" if bad else ("PASS" if unmeasured == 0 else "PARTIAL")
    print("CS_SHAPE files=%d bad=%d unmeasured=%d status=%s" % (total, bad, unmeasured, status))
    return 0 if bad == 0 else 1

if __name__ == "__main__":
    sys.exit(main())
