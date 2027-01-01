#!/usr/bin/env python3
"""G-IMPORTS-1 · كل مستورد في الحزمة لازم يكون سليم ولاقي ملفه.

ثلاث حالات كلها بتخلي المورد يرجع null وقت التشغيل من غير رسالة واضحة:
  1. `valid=false` في الـ.import — الاستيراد نفسه فشل.
  2. `.import` من غير `path=` — مفيش ملف مستورد أصلًا.
  3. `path=` بيشاور على ملف **مش موجود** في الحزمة — ناقص من التصدير.

السبب: ١ يناير لقينا ٢ ملف .import بـ`valid=false` (مilitary-transport-lod0.glb بنسختين)
شحّناهم في الـAPK ومفيهمش أي بيانات. أي مشهد بيشاور عليهم بياخد null وبيبان «مش ظاهر».

تقرير افتراضيًا (status=REPORT, exit 0) · الحكم FAIL بـ--fail-on-error بس.
الاستخدام: python3 gate/g_imports.py --apk app.apk [--fail-on-error]
كود الخروج: 0 REPORT/PASS · 1 FAIL (بس مع --fail-on-error) · 3 INCOMPLETE
"""
import sys, os, re, zipfile

RE_PATH = re.compile(r'^path(?:\.\w+)?="res://([^"]+)"', re.M)
RE_VALID = re.compile(r'^valid=false', re.M)

def main():
    a = sys.argv[1:]
    apk = a[a.index("--apk") + 1] if "--apk" in a else None
    fail_on_error = "--fail-on-error" in a
    if not apk or not os.path.exists(apk):
        print("IMPORTS status=INCOMPLETE (مفيش --apk موجود)")
        return 3
    z = zipfile.ZipFile(apk)
    names = set(z.namelist())
    imports = [i for i in z.infolist() if i.filename.endswith(".import")]
    if not imports:
        print("IMPORTS status=SKIP (مفيش .import — مش تصدير Godot)")
        return 0
    invalid, no_path, missing = [], [], []
    for i in imports:
        t = z.read(i.filename).decode("utf-8", "replace")
        if RE_VALID.search(t):
            invalid.append(i.filename)
        dests = RE_PATH.findall(t)
        if not dests:
            no_path.append(i.filename)
        for d in dests:
            if d not in names and ("assets/" + d) not in names and d not in names:
                missing.append((i.filename, d))
    bad = len(invalid) + len(no_path) + len(missing)
    status = "FAIL" if (fail_on_error and bad) else ("PASS" if not bad else "REPORT")
    print("IMPORTS files_read=%d/%d imports=%d invalid=%d no_path=%d missing_dest=%d fail_on_error=%s status=%s"
          % (len(imports), len(imports), len(imports), len(invalid), len(no_path), len(missing),
             "yes" if fail_on_error else "no", status))
    for n in invalid[:8]:
        print("  %s %s · import_failed · valid=false — الاستيراد فشل" % ("FAIL" if fail_on_error else "BAD", n))
    for n in no_path[:8]:
        print("  %s %s · no_path · مفيش مسار مستورد" % ("FAIL" if fail_on_error else "BAD", n))
    for n, d in missing[:8]:
        print("  %s %s · missing_dest · %s" % ("FAIL" if fail_on_error else "BAD", n, d))
    return 1 if (fail_on_error and bad) else 0

if __name__ == "__main__":
    sys.exit(main())
