#!/usr/bin/env python3
"""U-SIZE-1 (Unity) · حجم المشروع + تكرار الأصول + مصادر خام في Assets.
الشرط: تكرار <= 5% · صفر مصادر خام (psd/blend/wav…) إلا المسجّل بسببه في gate/fps_allow.txt · APK <= 250MB
السطر الأول بيقول الشرط اللي فشل بالاسم: reason=srcs:N · reason=dup:X.XX% · reason=apk:Nmb
الاستخدام: python3 gate/u_size.py --root <project> [--apk path.apk] [--allow gate/fps_allow.txt]
"""
import sys, os, hashlib, collections

HERE = os.path.dirname(os.path.abspath(__file__))

EXT = (".png", ".jpg", ".jpeg", ".tga", ".psd", ".exr", ".hdr", ".tif", ".tiff", ".fbx", ".obj",
       ".wav", ".mp3", ".ogg")  # صوت كمان: التكرار في الأصوات مكانش بيتقاس خالص
SRC = (".psd", ".blend", ".blend1", ".ai", ".wav", ".tif", ".tiff", ".flp")
SKIP = ("Library", ".git", "Temp", "Logs", "obj")


def load_allow(path):
    """قايمة استثناء المصادر: مسار نسبي + سبب بعد # · السطر اللي آخره / بيغطي مجلد كامل."""
    if not path or not os.path.exists(path):
        return []
    out = []
    with open(path, encoding="utf-8", errors="replace") as fh:
        for line in fh:
            line = line.split("#", 1)[0].strip().replace("\\", "/")
            if not line:
                continue
            if line.startswith("./"):
                line = line[2:]
            out.append(line)
    return out


def allowed(rel, allow):
    rel = rel.replace("\\", "/")
    for a in allow:
        if a.endswith("/"):
            if rel.startswith(a):
                return True
        elif rel == a:
            return True
    return False


def main():
    a = sys.argv[1:]
    root = a[a.index("--root") + 1] if "--root" in a else "."
    apk = a[a.index("--apk") + 1] if "--apk" in a else None
    allow_p = a[a.index("--allow") + 1] if "--allow" in a else os.path.join(HERE, "fps_allow.txt")
    allow = load_allow(allow_p)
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
    srcs_bad = [s for s in srcs if not allowed(s, allow)]
    srcs_ok = len(srcs) - len(srcs_bad)

    # شرط واحد بالاسم لكل سبب فشل — مش رقمين جنب بعض يخليك تخمّن مين السبب
    reasons = []
    if srcs_bad: reasons.append("srcs:%d" % len(srcs_bad))
    if pct > 5.0: reasons.append("dup:%.2f%%" % pct)
    if apk_mb > 250: reasons.append("apk:%.1fmb" % apk_mb)
    ok = not reasons
    print("U_SIZE_GATE assets_files=%d dup_groups=%d dup_bytes=%.1fKB dup_pct=%.2f source_files=%d allowed=%d apk=%s status=%s reason=%s"
          % (n, len(dups), dup_bytes / 1024.0, pct, len(srcs), srcs_ok,
             ("%.1fMB" % apk_mb) if apk_mb >= 0 else "n/a",
             "PASS" if ok else "FAIL", ",".join(reasons) if reasons else "none"))
    if n == 0:
        print("  note: read=0 — مفيش أصول مقروءة (البوابة مش بتشهد)"); return 2
    for s in srcs_bad[:10]:
        print("  source ! %s   ← مش مسجّل في %s" % (s, os.path.relpath(allow_p, root)))
    if len(srcs_bad) > 10:
        print("  source ! ... و%d كمان" % (len(srcs_bad) - 10))
    if pct > 5.0:
        for k, v in sorted(dups.items(), key=lambda kv: -sum(s for _, s in kv[1]))[:5]:
            print("  dup %.1fKB x%d %s" % (sum(s for _, s in v) / 1024.0, len(v), v[0][0]))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
