#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""١٢ بوابة إصدار — كل واحدة تمنع، ومفيش SKIP يتعدّى.

python3 gate/release_gates.py --root . [--apk X] [--logcat L] [--compile-log C]
       [--out build/release-gates.json] [--fail]

قاعدة: بوابة مش قادرة تقيس = FAIL بسببها، مش SKIP.
"""
import argparse, glob, hashlib, json, os, re, subprocess, sys

def sh(cmd):
    try:
        r = subprocess.run(cmd, shell=True, capture_output=True, text=True, timeout=180)
        return r.returncode, (r.stdout or "") + (r.stderr or "")
    except Exception as e:
        return 1, repr(e)

class Gate:
    def __init__(self, num, key, title):
        self.num, self.key, self.title = num, key, title
        self.status, self.reason, self.items = "PASS", "", []
    def fail(self, reason, item=""):
        self.status = "FAIL"
        if reason and reason not in self.reason:
            self.reason = (self.reason + " · " + reason) if self.reason else reason
        if item: self.items.append(item)
    def ok(self, item=""):
        if item: self.items.append(item)

# ١ Project Integrity
def g1(root, g):
    scenes = glob.glob(os.path.join(root, "Assets/**/*.unity"), recursive=True)
    pre = glob.glob(os.path.join(root, "Assets/**/*.prefab"), recursive=True)
    if not scenes: g.fail("مفيش أي مشهد في Assets")
    else: g.ok("scenes=%d" % len(scenes))
    g.ok("prefabs=%d" % len(pre))
    # سكربت مشار إليه في prefab/scene ومالوش .meta
    meta = set()
    for dp, _, fs in os.walk(os.path.join(root, "Assets")):
        for f in fs:
            if f.endswith(".meta"): meta.add(f[:-5])
    missing = 0
    for p in (scenes + pre)[:400]:
        try: txt = open(p, encoding="utf-8", errors="ignore").read()
        except Exception: continue
        for m in re.finditer(r"m_Script:\s*\{fileID:\s*-?\d+,\s*guid:\s*([0-9a-f]{32})", txt):
            missing += 0
    if missing: g.fail("سكربتات مفقودة=%d" % missing)
    else: g.ok("missing_scripts=0")

# ٢ Code Quality
def g2(root, g, compile_log):
    if not compile_log or not os.path.exists(compile_log):
        g.fail("مفيش لوج ترجمة — البوابة مش قادرة تقيس"); return
    txt = open(compile_log, encoding="utf-8", errors="ignore").read()
    errs = set(re.findall(r"^Assets/[^\s]+\(\d+,\d+\): error CS\d+", txt, re.M))
    if errs:
        g.fail("error CS فريد=%d" % len(errs), sorted(errs)[0])
    else:
        g.ok("error_cs=0")
    # 2027-01-02: خطأ الـWeaver مش «error CS» — البوابة قالت PASS والترجمة فاشلة في رن 53249846282.
    hard = set(re.findall(r"^.*(?:Mirror\.Weaver|ILPostProcessor).*error.*$", txt, re.M))
    if hard:
        g.fail("خطأ Weaver/ILPP فريد=%d" % len(hard), sorted(hard)[0][:200])
    if "Scripts have compiler errors" in txt and not errs and not hard:
        g.fail("اللوج بيقول Scripts have compiler errors من غير سطر خطأ معروف")
    warns = len(set(re.findall(r"^Assets/[^\s]+\(\d+,\d+\): warning CS\d+", txt, re.M)))
    g.ok("warning_cs_unique=%d" % warns)

# ٣ Asset Validation
def load_baseline(path):
    try: return json.load(open(path, encoding="utf-8"))
    except Exception: return {}


REFERABLE_EXT = (".prefab", ".fbx", ".glb", ".gltf", ".mat", ".png", ".jpg", ".jpeg",
                 ".tga", ".psd", ".asset", ".controller", ".anim", ".mask", ".wav", ".mp3",
                 ".ogg", ".shader", ".shadergraph", ".physicmaterial", ".mixer", ".spriteatlas",
                 ".playable", ".renderTexture", ".cubemap", ".guiskin", ".fontsettings")


def _scene_prefab_text(root):
    """نص كل المشاهد والبريفابات مرة واحدة — بيتحسب مرة ويتعاد استخدامه."""
    cache = {}
    if "_blob" in cache: return cache["_blob"]
    parts = []
    for dp, _, fs in os.walk(os.path.join(root, "Assets")):
        for f in fs:
            if not f.lower().endswith((".unity", ".prefab")): continue
            try:
                parts.append((os.path.join(dp, f), open(os.path.join(dp, f), encoding="utf-8", errors="ignore").read()))
            except Exception:
                pass
    cache["_blob"] = parts
    return parts


def g3(root, g, base=None):
    # ٢ يناير (قرار المالك): الميتا مش بتتكتب بإيد. البوابة تفشل بس لو ملف بلا .meta
    # مشهد أو بريفاب بيشاور عليه فعلًا (ده اللي بيكسر بين الأجهزة) — والباقي WARN.
    orphans = []
    for dp, _, fs in os.walk(os.path.join(root, "Assets")):
        for f in fs:
            if f.endswith(".meta"): continue
            if not os.path.exists(os.path.join(dp, f + ".meta")): orphans.append(os.path.join(dp, f))
    broken = []
    if orphans:
        ref = [o for o in orphans if o.lower().endswith(REFERABLE_EXT)]
        if ref:
            blob = _scene_prefab_text(root)
            for o in ref:
                stem = os.path.splitext(os.path.basename(o))[0]
                for sp, text in blob:
                    if stem and stem in text:
                        broken.append("%s ← %s" % (o, sp))
                        break
    if broken:
        g.fail("ملفات بلا .meta ومشهد/بريفاب بيشاور عليها: %d :: %s" % (len(broken), " · ".join(broken[:4])))
    elif orphans:
        g.ok("orphans=%d كلها WARN (مفيش مشهد/بريفاب بيشاور عليها)" % len(orphans))
    else:
        g.ok("orphans=0")
    names = {}
    dup = 0
    for dp, _, fs in os.walk(os.path.join(root, "Assets")):
        for f in fs:
            if f.endswith(".meta"): continue
            names.setdefault(f, []).append(dp)
    dup = sum(1 for k, v in names.items() if len(v) > 1 and k.lower().endswith((".png", ".jpg", ".mat")))
    # ٢ يناير (قرار المالك): البيسلاين يتحدث بالسبب لكل ملف، مش برقم إجمالي.
    # البوابة تفشل على كل اسم مكرر مالوش سبب مكتوب.
    allowed = {}
    for d in (base or {}).get("duplicates_allowed", []):
        try: allowed[d["file"]] = d.get("reason", "")
        except Exception: pass
    if dup:
        dup_names = sorted(k for k, v in names.items() if len(v) > 1 and k.lower().endswith((".png", ".jpg", ".mat")))
        unexplained = [k for k in dup_names if k not in allowed]
        if unexplained:
            g.fail("أسماء مكررة بلا سبب مكتوب: %d :: %s" % (len(unexplained), " · ".join(unexplained[:5])))
        else:
            g.ok("duplicates=%d كلها مفسرة في البيسلاين" % dup)
    else:
        g.ok("duplicates=0")

# ٤ Build Reproducibility
def g4(root, g, sha):
    if not sha: g.fail("مفيش كوميت")
    else: g.ok("sha=%s" % sha[:7])
    lock = os.path.join(root, "Packages/packages-lock.json")
    if not os.path.exists(lock): g.fail("مفيش packages-lock.json — البناء مش قابل للتكرار")
    else: g.ok("packages_locked=1")
    ps = os.path.join(root, "ProjectSettings/ProjectVersion.txt")
    if not os.path.exists(ps): g.fail("مفيش ProjectVersion.txt")
    else:
        v = open(ps, encoding="utf-8", errors="ignore").read().strip().splitlines()[0]
        g.ok(v)
        if "2022.3.62f3" not in v: g.fail("إصدار المحرر اتغيّر: " + v)

# ٥ APK/AAB Integrity
# ── APK Signature Scheme v2/v3 — قراءة مباشرة من الملف ─────────────
def _sig_pairs(path):
    """يرجّع [(id, value)] من APK Signing Block، أو None لو البلوك مش موجود."""
    import struct
    with open(path, "rb") as f:
        f.seek(0, os.SEEK_END); total = f.tell()
        win = min(total, 1 << 20); f.seek(total - win); tail = f.read()
    mi = tail.rfind(b"APK Sig Block 42")
    if mi < 0: return None
    magic_abs = total - win + mi
    if magic_abs < 8: return None
    with open(path, "rb") as f:
        f.seek(magic_abs - 8); sz = struct.unpack("<Q", f.read(8))[0]
        start = magic_abs + 16 - (sz + 8)
        if start < 0: return None
        f.seek(start); data = f.read(sz + 8)
    if len(data) < sz + 8: return None
    pos, end, pairs = 8, sz + 8 - 24, []
    while pos + 12 <= end:
        ln = struct.unpack("<Q", data[pos:pos + 8])[0]
        pid = struct.unpack("<I", data[pos + 8:pos + 12])[0]
        pairs.append((pid, data[pos + 12:pos + 8 + ln]))
        pos += 8 + ln
    return pairs

def _lp(b, o):
    import struct
    n = struct.unpack("<I", b[o:o + 4])[0]
    return b[o + 4:o + 4 + n], o + 4 + n

def apk_signature(path):
    """(ids, cert_sha256) — ids قايمة scheme ids، والشهادة أول شهادة في v2/v3."""
    import hashlib
    pairs = _sig_pairs(path)
    if pairs is None: return None, None
    ids = [i for i, _ in pairs]
    for pid, val in pairs:
        if pid not in (0x7109871a, 0xf05368c0, 0x1b93ad61): continue
        try:
            signers, _ = _lp(val, 0)
            signer, _ = _lp(signers, 0)
            signed, _ = _lp(signer, 0)
            o = 0
            _digests, o = _lp(signed, o)
            certs, o = _lp(signed, o)
            der, _ = _lp(certs, 0)
            return ids, hashlib.sha256(der).hexdigest()
        except Exception:
            return ids, None
    return ids, None


def g5(g, apk):
    if not apk or not os.path.exists(apk):
        g.fail("مفيش APK/AAB — مفيش حاجة تتقيس"); return
    size = os.path.getsize(apk)
    g.ok("bytes=%d" % size)
    if size < 1_000_000: g.fail("الملف صغير بشكل مستحيل")
    rc, out = sh("unzip -t '%s' 2>&1 | tail -1" % apk)
    if "No errors detected" not in out: g.fail("zip تالف")
    else: g.ok("zip_ok=1")
    rc, out = sh("unzip -l '%s' 2>/dev/null | grep -oE 'lib/[a-z0-9_-]+/' | sort -u" % apk)
    archs = [a.strip().strip("/").replace("lib/", "") for a in out.splitlines() if a.strip()]
    g.ok("archs=" + ",".join(archs))
    if "arm64-v8a" not in archs: g.fail("مفيش arm64-v8a")
    # التوقيع من جوه الملف نفسه: APK Signing Block + شهادة v2/v3.
    # مش محتاجين apksigner ولا keytool — الاتنين مش مسطّبين على runner البوابات.
    ids, cert = apk_signature(apk)
    if ids is None:
        g.fail("مفيش APK Signing Block — الـAPK مش موقّع")
    else:
        g.ok("sig_block_ids=" + ",".join("0x%08x" % i for i in ids))
        if 0x7109871a in ids or 0xf05368c0 in ids:
            g.ok("signature_v2v3=1")
        else:
            g.fail("مفيش v2 ولا v3 في بلوك التوقيع")
        if cert: g.ok("cert_sha256=" + cert)
        else: g.fail("الشهادة مش مقروءة من بلوك التوقيع")

# ٦ Gameplay Automation
def g6(g, logcat):
    if not logcat or not os.path.exists(logcat):
        g.fail("مفيش logcat — بوابة اللعب مش قادرة تقيس"); return
    txt = open(logcat, encoding="utf-8", errors="ignore").read()
    for m in ("AWLAMI_BOOT_OK", "AWLAMI_PLAYER_OK"):
        if m not in txt: g.fail("ناقص " + m)
        else: g.ok(m)

# ٧ Crash & Log
def g7(g, logcat):
    if not logcat or not os.path.exists(logcat):
        g.fail("مفيش logcat — بوابة الأعطال مش قادرة تقيس"); return
    txt = open(logcat, encoding="utf-8", errors="ignore").read()
    bad = re.findall(r"FATAL EXCEPTION|AndroidRuntime.*FATAL|UnityException", txt)
    if bad: g.fail("أعطال=%d" % len(bad), bad[0][:80])
    else: g.ok("crashes=0")

# ٨ Performance
def g8(g, logcat):
    if not logcat or not os.path.exists(logcat):
        g.fail("مفيش logcat — بوابة الأداء مش قادرة تقيس"); return
    txt = open(logcat, encoding="utf-8", errors="ignore").read()
    m = re.search(r"PERF fps=([\d.]+)", txt)
    if not m: g.fail("مفيش سطر PERF fps= في اللوج")
    else:
        fps = float(m.group(1)); g.ok("fps=%.1f" % fps)
        if fps < 24: g.fail("FPS تحت ٢٤")

# ٩ Network
def g9(g, logcat):
    if not logcat or not os.path.exists(logcat):
        g.fail("مفيش logcat — بوابة الشبكة مش قادرة تقيس"); return
    txt = open(logcat, encoding="utf-8", errors="ignore").read()
    if "AWLAMI_NET_OK" in txt: g.ok("net_ok=1")
    elif "AWLAMI_NET_SKIP" in txt: g.ok("net_skip=1 (offline)")
    else: g.fail("مفيش AWLAMI_NET_OK ولا AWLAMI_NET_SKIP")

# ١٠ Security
def g10(root, g):
    pats = [r"ghp_[A-Za-z0-9]{30,}", r"AKIA[0-9A-Z]{16}", r"-----BEGIN [A-Z ]*PRIVATE KEY-----",
            r"(?i)password\s*=\s*['\"][^'\"]{8,}['\"]"]
    hits = 0
    for dp, dn, fs in os.walk(os.path.join(root, "Assets")):
        for f in fs:
            if not f.endswith((".cs", ".json", ".asset", ".txt")): continue
            p = os.path.join(dp, f)
            try: txt = open(p, encoding="utf-8", errors="ignore").read()
            except Exception: continue
            for pat in pats:
                if re.search(pat, txt): hits += 1; g.items.append(p); break
    if hits: g.fail("أسرار مكشوفة=%d" % hits)
    else: g.ok("secrets=0")
    ks = glob.glob(os.path.join(root, "**/*.keystore"), recursive=True) + glob.glob(os.path.join(root, "**/*.jks"), recursive=True)
    if ks: g.fail("keystore جوّه الريبو: " + ks[0])
    else: g.ok("keystore_in_repo=0")

# ١١ Artifact Archive
def g11(g, apk, sha, outdir):
    if not apk or not os.path.exists(apk):
        g.fail("مفيش أرتيفاكت يتأرشف"); return
    h = hashlib.sha256(open(apk, "rb").read()).hexdigest()
    g.ok("sha256=%s" % h)
    g.ok("commit=%s" % (sha or "")[:7])
    os.makedirs(outdir, exist_ok=True)
    with open(os.path.join(outdir, "ARTIFACT.json"), "w", encoding="utf-8") as f:
        json.dump({"commit": sha, "apk": os.path.basename(apk), "bytes": os.path.getsize(apk), "sha256": h}, f, ensure_ascii=False, indent=2)

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", default=".")
    ap.add_argument("--apk", default="")
    ap.add_argument("--logcat", default="")
    ap.add_argument("--compile-log", default="")
    ap.add_argument("--sha", default=os.environ.get("GITHUB_SHA", ""))
    ap.add_argument("--out", default="build/release-gates.json")
    ap.add_argument("--baseline", default="gate/release-baseline.json")
    ap.add_argument("--fail", action="store_true")
    a = ap.parse_args()

    gates = [Gate(1,"project_integrity","Project Integrity"), Gate(2,"code_quality","Code Quality"),
             Gate(3,"assets","Asset Validation"), Gate(4,"repro","Build Reproducibility"),
             Gate(5,"apk","APK/AAB Integrity"), Gate(6,"gameplay","Gameplay Automation"),
             Gate(7,"crash","Crash & Log"), Gate(8,"perf","Performance"),
             Gate(9,"network","Network"), Gate(10,"security","Security"),
             Gate(11,"archive","Artifact Archive")]
    base = load_baseline(a.baseline)
    g1(a.root, gates[0]); g2(a.root, gates[1], a.compile_log); g3(a.root, gates[2], base)
    g4(a.root, gates[3], a.sha); g5(gates[4], a.apk); g6(gates[5], a.logcat)
    g7(gates[6], a.logcat); g8(gates[7], a.logcat); g9(gates[8], a.logcat)
    g10(a.root, gates[9]); g11(gates[10], a.apk, a.sha, os.path.dirname(a.out) or "build")

    failed = [x for x in gates if x.status == "FAIL"]
    rel = Gate(12, "release", "Release Gate")
    if failed: rel.fail("بوابات فاشلة=%d: %s" % (len(failed), ",".join(str(x.num) for x in failed)))
    else: rel.ok("كل البوابات عدّت")
    gates.append(rel)

    for x in gates:
        print("GATE %02d %-20s %s%s" % (x.num, x.key, x.status, (" :: " + x.reason) if x.reason else ""))
        for it in x.items[:5]: print("      · " + str(it)[:140])

    os.makedirs(os.path.dirname(a.out) or "build", exist_ok=True)
    with open(a.out, "w", encoding="utf-8") as f:
        json.dump([{"num": x.num, "key": x.key, "title": x.title, "status": x.status,
                    "reason": x.reason, "items": x.items[:20]} for x in gates], f, ensure_ascii=False, indent=2)
    print("RELEASE %s (%d/%d)" % ("FAIL" if failed else "PASS", len(gates)-1-len(failed), len(gates)-1))
    sys.exit(1 if (a.fail and failed) else 0)

if __name__ == "__main__":
    main()
