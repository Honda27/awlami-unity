#!/usr/bin/env python3
"""U-COMPILE-1 (Unity) · فحص ستاتيك لأخطاء الكومبايل المتوقعة قبل البناء.

v2 (بعد إصلاح false positive):
  · missing_type: بيتحسب بعد بناء فهرس لكل الأنواع والـnamespaces المعلنة في المشروع
    (class/struct/interface/enum/record + namespace) عبر كل ملفات .cs — يعني
    `WheelVehicle` المعلن في VehicleBehaviour أو `ItemManager` اللي هو namespace
    مش بيتحسبوا ناقصين. الأول كان بيدوّر على الاسم في السطر بس، فكان بيطلع ٢٦ كدبة.
  · photon: بيتحسب لوحده كـ«دين هجرة» ومش بيوقف البوابة — لأن المشروع بيترجم
    وفيه مكتبة Photon فعلاً، فوجوده مش خطأ كومبايل.
  · owner في Mirror · توقيعات Nakama: زي ما هي.
الاستخدام: python3 gate/u_compile.py --root <project> [--types A,B]
"""
import sys, os, re, json, glob

PHOTON = ["PhotonView", "photonView", "PhotonNetwork", "PhotonPlayer", "MonoBehaviourPun",
          "PunRPC", "IPunObservable", "Photon.Realtime"]
MIRROR_OWNER = re.compile(r"\b(owner|Owner)\b\s*(\.|\))")
DEFAULT_TYPES = ["WheelVehicle", "ItemManager"]
DECL = re.compile(r"\b(?:class|struct|interface|enum|record)\s+([A-Za-z_]\w*)")
NSDECL = re.compile(r"\bnamespace\s+([\w.]+)")

def read(p):
    try:
        return open(p, encoding="utf-8", errors="replace").read()
    except OSError:
        return ""

def manifest_pkgs(root):
    p = os.path.join(root, "Packages", "manifest.json")
    try:
        return set(json.load(open(p, encoding="utf-8")).get("dependencies", {}).keys())
    except Exception:
        return set()

def _strip(txt):
    """يشيل التعليقات والنصوص عشان عدّ الأقواس يبقى صح."""
    txt = re.sub(r"/\*.*?\*/", " ", txt, flags=re.S)
    txt = re.sub(r"//[^\n]*", " ", txt)
    txt = re.sub(r'@"(?:[^"]|"")*"', '""', txt)
    txt = re.sub(r'"(?:\\.|[^"\\])*"', '""', txt)
    txt = re.sub(r"'(?:\\.|[^'\\])*'", "''", txt)
    return txt

TOK = re.compile(r"namespace\s+([\w.]+)|\b(?:class|struct|interface|enum|record)\s+([A-Za-z_]\w*)|[{}]")
KEYWORDS = {"where", "new", "base", "this", "in", "out", "get", "set", "return", "is", "as", "const", "static"}

def file_decls(txt):
    """يرجّع [(scope_path, type_name)] — scope = namespaces + الأنواع المحيطة.
    كده كلاس متداخل جوه كلاسين مختلفين مش تكرار. بيشيل partial."""
    txt = _strip(txt)
    PARTIAL = re.compile(r"\bpartial\s+(?:class|struct|interface|record)\s+([A-Za-z_]\w*)")
    partial = set(PARTIAL.findall(txt))
    out, stack, depth, pend = [], [], 0, None
    for m in TOK.finditer(txt):
        g = m.group(0)
        if g == "{":
            depth += 1
            if pend is not None:
                stack.append((pend, depth)); pend = None
        elif g == "}":
            if stack and stack[-1][1] == depth:
                stack.pop()
            depth -= 1
        elif m.group(1):
            rest = txt[m.end():m.end() + 8].lstrip()
            if rest.startswith("{"):
                pend = m.group(1)
            else:
                stack.append((m.group(1), 0))
        elif m.group(2):
            nm = m.group(2)
            if nm in partial or nm in KEYWORDS:
                continue
            # عدد معاملات الجنيريك جزء من هوية النوع: Foo و Foo<T> بيتعاشروا قانوني
            arity, rest, k, d = 0, txt[m.end():], 0, 0
            if rest[:1] == "<":
                for ch in rest[1:]:
                    if ch == "<":
                        d += 1
                    elif ch == ">":
                        if d == 0:
                            break
                        d -= 1
                    elif ch == "," and d == 0:
                        k += 1
                arity = k + 1
            out.append((".".join(x[0] for x in stack), nm, arity))
            pend = nm   # النوع نفسه ممكن يحتوي أنواع متداخلة
    return out

def _asmdef_of(path, root):
    d = os.path.dirname(path)
    while os.path.abspath(d).startswith(os.path.abspath(root)) and d != os.path.dirname(d):
        hits = glob.glob(os.path.join(d, "*.asmdef"))
        if hits:
            return os.path.splitext(os.path.basename(hits[0]))[0]
        d = os.path.dirname(d)
    parts = os.path.relpath(path, root).split(os.sep)
    return "Assembly-CSharp-Editor" if "Editor" in parts else "Assembly-CSharp"

def type_index(root):
    """فهرس الأنواع والـnamespaces + المكرر الحقيقي (CS0101 = نفس الاسم في نفس الـnamespace).
    بيتجاهل مجلدات بتنتهي بـ~ (يونيتي بيرميها) ومجلدات Tests."""
    declared, namespaces = set(), set()
    seen = {}
    roots = [os.path.join(root, "Assets"), os.path.join(root, "Packages")]
    lib = os.path.join(root, "Library", "PackageCache")
    if os.path.isdir(lib):
        roots.append(lib)
    for r in roots:
        for f in glob.glob(os.path.join(r, "**", "*.cs"), recursive=True):
            parts = f.split(os.sep)
            if any(p.endswith("~") for p in parts) or "Tests" in parts:
                continue
            txt = read(f)
            declared.update(DECL.findall(txt))
            for ns in NSDECL.findall(txt):
                namespaces.add(ns); namespaces.update(ns.split("."))
            asm = _asmdef_of(f, root)
            # الملفات اللي فيها #if بتعرّف نفس النوع بإصدارات مختلفة — مش تكرار حقيقي
            if "#if" in txt:
                declared.update(DECL.findall(txt))
                continue
            for scope, nm, arity in file_decls(txt):
                declared.add(nm)
                seen.setdefault((asm, scope, nm + "`" + str(arity)), []).append(os.path.relpath(f, root))
    dups = {k: v for k, v in seen.items() if len(v) > 1}
    return declared, namespaces, dups

def main():
    a = sys.argv[1:]
    root = a[a.index("--root") + 1] if "--root" in a else "."
    extra = a[a.index("--types") + 1].split(",") if "--types" in a else []
    types = DEFAULT_TYPES + [t for t in extra if t]
    pkgs = manifest_pkgs(root)
    declared, namespaces, dups = type_index(root)
    files = glob.glob(os.path.join(root, "Assets", "**", "*.cs"), recursive=True)
    findings = []
    photon = []
    for f in files:
        rel = os.path.relpath(f, root)
        try:
            lines = read(f).splitlines()
        except OSError:
            continue
        for i, ln in enumerate(lines, 1):
            s = ln.strip()
            if s.startswith("//") or s.startswith("*") or s.startswith("/*"):
                continue
            if re.match(r"using\s", s) or re.match(r"namespace\s", s):
                continue
            for tok in PHOTON:
                if tok in ln:
                    photon.append((rel, i, ln.strip()[:110]))
            for t in types:
                if re.search(r"\b%s\b" % re.escape(t), ln):
                    if t in declared or t in namespaces:
                        continue
                    findings.append((rel, i, "missing_type", ln.strip()[:110],
                                     "النوع %s مش معلن في أي ملف — إما يتضاف أو يتشال بالتعليق مع نقل للمكان الصح" % t))
    for (asm, scope, nm), where in sorted(dups.items()):
        findings.append((where[0], 0, "duplicate_type",
                         "%s معلن في %d ملف في نفس الـassembly «%s» ونفس النطاق «%s»: %s"
                         % (nm, len(where), asm, scope or "(عام)", ", ".join(sorted(set(where))[:3])),
                         "نوع واحد بنفس الاسم في أكتر من ملف = CS0101 — واحد يتشال أو يتغطى في namespace مختلف"))
    by_kind = {}
    for f in findings:
        by_kind[f[2]] = by_kind.get(f[2], 0) + 1
    ours = sum(1 for p in photon if p[0].startswith(("Assets/_Project", "Assets/Awlamy")))
    ok = not findings
    # البوابة دي فحص نصي — مش تصريف. مش بتشهد على نوع مش موجود (زي CS0246 اللي
    # فات في البناء ٢٢). التصريف الحقيقي هو وظيفة compile في unity-build.yml
    # (BuildScript.CompileOnly) — أي -executeMethod في يونتي بيتنادى بعد تصريف ناجح بس.
    status = "STATIC_CLEAN" if ok else "FAIL"
    print("U_COMPILE_GATE files=%d findings=%d kinds=%s status=%s declared_types=%d photon_legacy=%d (منها في كودنا %d) static_only=1"
          % (len(files), len(findings), json.dumps(by_kind, ensure_ascii=False), status,
             len(declared), len(photon), ours))
    if not files:
        print("  note: read=0 — مفيش ملفات .cs تحت Assets (البوابة مش بتشهد)"); return 2
    for f in findings[:40]:
        print("  %s:%d · %s · %s" % (f[0], f[1], f[2], f[3]))
    if photon:
        print("  note: photon_legacy مش بيوقف البوابة (المشروع بيترجم ومكتبة Photon موجودة) — أول ٣:")
        for p in photon[:3]:
            print("    %s:%d · %s" % p)
    # 0 = نضيف نصياً (STATIC_CLEAN — مش تصريف) · 1 = فيه مخالفة نصية
    # التصريف الحقيقي هو job الـcompile في unity-build.yml، مش البوابة دي.
    return 0 if ok else 1

if __name__ == "__main__":
    sys.exit(main())
