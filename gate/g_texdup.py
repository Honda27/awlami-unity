#!/usr/bin/env python3
"""G-TEXDUP-1 · تكرار التكستشرات بالمسار — بيدور على ملفات .ctex متطابقة بالبايت تحت أسماء مختلفة.

السبب: ١٧٥ مجموعة متطابقة في APK ١ يناير = ١٩٠٫٥ ميجا من ٣٧٩٫٨ (٥٠٫١٪) محجوزة مرتين.
كل نسخة بتتحمّل كـResource مستقلة → VRAM مضاعف + مادة زيادة = draw call زيادة.

الحكم: **تقرير افتراضيًا** (status=REPORT, exit 0) — عشان بوابة بتفشل على مشروع فيه تكرار حالي
بتوقف كل بناء من غير ما تحل حاجة. الحكم FAIL بيتفعّل بـ--fail-on-dup بس، وبعد ما التوحيد ينزل.
مفيش نسبة مُخترعة: لما يتفعّل، أي مجموعة ≥ --min-kb بتفشل — التكرار نفسه عيب مش عتبة.

الاستخدام:
  python3 gate/g_texdup.py --apk app.apk            # من APK منشور
  python3 gate/g_texdup.py --dir project/.godot/imported
كود الخروج: 0 REPORT/PASS · 1 FAIL (بس مع --fail-on-dup) · 3 INCOMPLETE
"""
import sys, os, zipfile, hashlib, collections, re

# لاحقة الصيغة في اسم المستورد: NAME.webp-HASH.etc2.ctex
FMT_RE = re.compile(r'\.(s3tc_bptc|etc2_astc|etc2|s3tc|bptc|astc|mobile|desktop)\.ctex$', re.I)

def identity(name):
    """هوية التكستشر: الاسم من غير لاحقة الصيغة — نسختين بصيغتين مش تكرار."""
    return FMT_RE.sub('.ctex', name)

def _arg(a, name, default=None):
    return a[a.index(name) + 1] if name in a else default

def collect(apk, d):
    """يرجّع [(اسم, دالة تقرا البايتس, حجم)] — من zip أو مجلد."""
    out = []
    if apk and os.path.exists(apk):
        z = zipfile.ZipFile(apk)
        for i in z.infolist():
            if i.filename.endswith(".ctex"):
                out.append((i.filename, i.file_size, (lambda n=i.filename: z.read(n))))
    elif d and os.path.isdir(d):
        for root, _, files in os.walk(d):
            for f in files:
                if f.endswith(".ctex"):
                    p = os.path.join(root, f)
                    out.append((p, os.path.getsize(p), (lambda p=p: open(p, "rb").read())))
    return out

def main():
    a = sys.argv[1:]
    apk, d = _arg(a, "--apk"), _arg(a, "--dir")
    min_kb = float(_arg(a, "--min-kb", "50"))
    fail_on_dup = "--fail-on-dup" in a
    items = collect(apk, d)
    if not items:
        if apk and os.path.exists(apk):
            # APK مش Godot (يونيتي مثلًا): البوابة مش بتشهد — SKIP مش PASS ومش FAIL
            print("TEXDUP status=SKIP (مفيش .ctex في الـAPK — مش مشروع Godot)")
            return 0
        print("TEXDUP status=INCOMPLETE (المدخل مش موجود: %s)" % (apk or d))
        return 3
    total = sum(s for _, s, _ in items)
    # نسخة واحدة لكل هوية (نفضّل etc2 لأنها اللي بتتصدّر لأندرويد) قبل المقارنة
    by_ident = collections.defaultdict(dict)
    for name, size, read in items:
        ident = identity(name)
        fmt = (FMT_RE.search(name).group(1).lower() if FMT_RE.search(name) else "raw")
        by_ident[ident][fmt] = (name, size, read)
    reps = {}
    for ident, fmts in by_ident.items():
        pick = fmts.get("etc2") or fmts.get("etc2_astc") or next(iter(fmts.values()))
        reps[ident] = pick
    groups = collections.defaultdict(list)
    for ident, (name, size, read) in reps.items():
        h = hashlib.sha256()
        h.update(read())
        groups[h.hexdigest()].append((name, size))
    dups = [(k, v) for k, v in groups.items() if len(v) > 1]
    wasted = sum(v[0][1] * (len(v) - 1) for _, v in dups)
    big = [(k, v) for k, v in dups if v[0][1] * (len(v) - 1) >= min_kb * 1024]
    pct = (wasted / total * 100) if total else 0.0
    if fail_on_dup:
        status = "FAIL" if big else "PASS"
    else:
        status = "REPORT"
    print("TEXDUP files_read=%d/%d ctex=%d bytes=%.1fMB groups=%d wasted=%.1fMB (%.1f%%) min_kb=%.0f fail_on_dup=%s status=%s"
          % (len(items), len(items), len(items), total / 1048576, len(dups), wasted / 1048576, pct, min_kb,
             "yes" if fail_on_dup else "no", status))
    for k, v in sorted(dups, key=lambda kv: -kv[1][0][1] * (len(kv[1]) - 1))[:8]:
        w = v[0][1] * (len(v) - 1)
        base = os.path.basename(v[0][0]).split(".")[0][:48]
        print("  %s %.2fMB ×%d = %.1fMB · %s"
              % ("FAIL" if (fail_on_dup and w >= min_kb * 1024) else "DUP", v[0][1] / 1048576, len(v), w / 1048576, base))
    return 1 if (fail_on_dup and big) else 0

if __name__ == "__main__":
    sys.exit(main())
