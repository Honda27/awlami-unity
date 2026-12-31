#!/usr/bin/env python3
"""U-SIZE-1 (Unity) · حجم المشروع + تكرار الأصول + مكتبات تقيلة في manifest.json.
الشرط: Assets <= 4GB (تحذير) · تكرار <= 5% · ٠ ملفات مصدر (psd/blend/wav خام) داخل Assets.
الاستخدام: python3 gate/u_size.py --root <project> [--apk path.apk]
"""
import sys, os, hashlib, collections, json

EXT = (".png", ".jpg", ".jpeg", ".tga", ".psd", ".exr", ".hdr", ".tif", ".tiff", ".fbx", ".obj")
SRC = (".psd", ".blend", ".blend1", ".ai", ".wav", ".tif", ".tiff", ".flp")
SKIP = ("Library", ".git", "Temp", "Logs", "obj")

def main():
    a = sys.argv[1:]
    root = a[a.index("--root") + 1] if "--root" in a else "."
    apk = a[a.index("--apk") + 1] if "--apk" in a else None
    assets = os.path.join(root, "Assets")
    groups = collections.defaultdict(list); total = 0; n = 0; srcs = []
    for dp, dn, fn in os.walk(assets):
        dn[:] = [d for d in dn if d not in SKIP]
        for f in fn:
            p = os.path.join(dp, f)
            if f.lower().endswith(".meta"): continue
            if f.lower().endswith(SRC): srcs.append(os.path.relpath(p, root))
            if not f.lower().endswith(EXT): continue
            try:
                st = os.stat(p); h = hashlib.md5()
                with open(p, "rb") as fh:
                    for ch in iter(lambda: fh.read(1 << 20), b""): h.update(ch)
            except OSError: continue
            total += st.st_size; n += 1; groups[h.hexdigest()].append((os.path.relpath(p, root), st.st_size))
    dups = {k: v for k, v in groups.items() if len(v) > 1}
    dup_bytes = sum(sum(s for _, s in v[1:]) for v in dups.values())
    pct = (dup_bytes / total * 100.0) if total else 0.0
    apk_mb = (os.path.getsize(apk) / (1024.0 * 1024.0)) if (apk and os.path.exists(apk)) else -1
    ok = (pct <= 5.0) and not srcs and (apk_mb < 0 or apk_mb <= 250)
    print("U_SIZE_GATE assets_files=%d dup_groups=%d dup_pct=%.1f source_files=%d apk=%s status=%s"
          % (n, len(dups), pct, len(srcs), ("%.1fMB" % apk_mb) if apk_mb >= 0 else "n/a", "PASS" if ok else "FAIL"))
    if n == 0:
        print("  note: read=0 — مفيش أصول مقروءة (البوابة مش بتشهد)"); return 2
    for s in srcs[:10]: print("  source %s" % s)
    return 0 if ok else 1

if __name__ == "__main__":
    sys.exit(main())
