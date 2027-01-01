#!/usr/bin/env python3
"""sweep.py — مسح عيوب شامل على مشروع يونيتي (قراءة فقط).

الأنواع: dup_type · dup_member · missing_type · missing_meta · dup_guid · missing_script ·
missing_ref · dead_code · null_deref · name_compare
الاستخدام: python3 tools/sweep.py --root DIR [--only RULE]
كل قاعدة بتطبع: RULE count=N evidence
"""
import sys, os, re, json, collections

SKIP = {".git", "Library", "Temp", "obj", "bin", "node_modules", ".godot"}

def walk(root):
    out = []
    for dp, dns, fns in os.walk(root):
        dns[:] = [d for d in dns if d not in SKIP]
        for f in fns:
            out.append(os.path.join(dp, f))
    return out

def read(p, limit=2_000_000):
    try:
        with open(p, "rb") as fh:
            return fh.read(limit).decode("utf-8", "replace")
    except Exception:
        return ""

# ---------- C# ----------
DECL = re.compile(r'\b(?:public|internal|private|protected|sealed|static|abstract|partial|\s)*\b(class|struct|interface|enum)\s+([A-Za-z_]\w*)')
NS = re.compile(r'\bnamespace\s+([A-Za-z_][\w.]*)')
USING = re.compile(r'^\s*using\s+([A-Za-z_][\w.]*)\s*;', re.M)

def cs_files(files):
    return [f for f in files if f.endswith(".cs")]

def rule_dup_type(files, root):
    seen = collections.defaultdict(list)
    for p in cs_files(files):
        c = read(p)
        ns = (NS.search(c).group(1) if NS.search(c) else "")
        for m in DECL.finditer(c):
            seen[(ns, m.group(2))].append("%s:%d" % (os.path.relpath(p, root), c[:m.start()].count("\n") + 1))
    dups = {k: v for k, v in seen.items() if len(v) > 1}
    return len(dups), ["%s.%s ×%d" % (k[0], k[1], len(v)) for k, v in list(dups.items())[:5]]

def rule_dup_member(files, root):
    """عضوين بنفس الاسم جوه نفس النوع."""
    bad = []
    for p in cs_files(files):
        c = read(p)
        for m in DECL.finditer(c):
            start = c.find("{", m.end())
            if start < 0:
                continue
            depth, i = 0, start
            while i < len(c):
                if c[i] == "{": depth += 1
                elif c[i] == "}":
                    depth -= 1
                    if depth == 0: break
                i += 1
            body = c[start:i]
            names = collections.Counter()
            for mm in re.finditer(r'(?:public|private|protected|internal)\s+(?:static\s+|readonly\s+|virtual\s+|override\s+|async\s+)*[\w<>\[\],.]+\s+([A-Za-z_]\w*)\s*\(([^)]*)\)', body):
                ptypes = re.sub(r'\s+', '', mm.group(2))
                names[(mm.group(1), ptypes)] += 1
            for mm in re.finditer(r'(?:public|private|protected|internal)\s+(?:static\s+|readonly\s+)*[\w<>\[\],.]+\s+([A-Za-z_]\w*)\s*[;=]', body):
                names[(mm.group(1), -1)] += 1
            d = ["%s/%s" % (n[0], n[1]) for n, k in names.items() if k > 1]
            if d:
                bad.append("%s · %s: %s" % (os.path.relpath(p, root), m.group(2), ",".join(d[:3])))
    return len(bad), bad[:5]

KNOWN_NS = {"System", "System.Collections", "System.Collections.Generic", "System.Linq", "System.IO",
            "System.Text", "System.Threading", "System.Threading.Tasks", "UnityEngine", "UnityEditor",
            "UnityEngine.UI", "UnityEngine.SceneManagement", "UnityEngine.Networking", "UnityEngine.AI",
            "UnityEngine.Rendering", "UnityEngine.InputSystem", "UnityEngine.Events", "UnityEngine.Serialization",
            "TMPro", "Mirror", "Nakama", "PlayFab", "PlayFab.ClientModels", "Cinemachine", "StarterAssets",
            "UnityEngine.AddressableAssets", "UnityEngine.ResourceManagement", "UnityEngine.Video",
            "BigRookGames.Weapons", "UnityEngine.TestTools", "NUnit.Framework", "UnityEngine.Timeline",
            "UnityEngine.Rendering.Universal", "UnityEngine.Animations", "UnityEngine.ProBuilder"}

def rule_missing_type(files, root):
    """using X; لمجلد/نطاق مش معرّف عندنا ولا معروف."""
    ours = set()
    for p in cs_files(files):
        for m in NS.finditer(read(p)):
            ours.add(m.group(1))
    bad = []
    for p in cs_files(files):
        c = read(p)
        guarded = set()
        stack = []
        for i, l in enumerate(c.split("\n")):
            if re.match(r'\s*#if\b', l): stack.append(i)
            elif re.match(r'\s*#endif\b', l):
                if stack: guarded.update(range(stack.pop(), i + 1))
        for m in USING.finditer(c):
            if c[:m.start()].count("\n") in guarded:
                continue
            ns = m.group(1)
            base = ns.split(".")[0]
            if ns in KNOWN_NS or ns in ours or base in {x.split(".")[0] for x in ours} or base in ("Unity", "UnityEngine", "UnityEditor", "Nakama", "Mirror", "PlayFab", "TMPro", "Cinemachine",
                        "Newtonsoft", "System", "Microsoft"):
                continue
            bad.append("%s → %s" % (os.path.relpath(p, root), ns))
    return len(bad), bad[:5]

def rule_null_deref(files, root):
    """GetComponent<X>() وبعده استخدام مباشر على نفس السطر."""
    bad = []
    for p in cs_files(files):
        for i, l in enumerate(read(p).split("\n"), 1):
            if re.search(r'GetComponent<[^>]+>\(\)\s*\.\s*\w+', l) or \
               re.search(r'=\s*GetComponent<[^>]+>\(\)\s*;.*\n', l):
                bad.append("%s:%d" % (os.path.relpath(p, root), i))
    return len(bad), bad[:5]

def rule_name_compare(files, root):
    """مقارنة بالاسم بدل المعرف."""
    pats = [(r'CompareTag\s*\(\s*"([^"]+)"', 'CompareTag'),
            (r'FindGameObjectsWithTag\s*\(\s*"([^"]+)"', 'FindByTag'),
            (r'GameObject\.Find\s*\(\s*"([^"]+)"', 'GameObject.Find'),
            (r'transform\.Find\s*\(\s*"([^"]+)"', 'transform.Find'),
            (r'LayerMask\.(?:GetMask|NameToLayer)\s*\(\s*"([^"]+)"', 'LayerMask')]
    hits, undefined = [], []
    tm = os.path.join(root, "ProjectSettings/TagManager.asset")
    defined = set()
    if os.path.exists(tm):
        t = read(tm)
        defined = set(x.strip() for x in re.findall(r'^  - (.+)$', t.split("layers:")[0], re.M))
        tail = t.split("layers:", 1)[1].split("m_SortingLayers")[0] if "layers:" in t else ""
        defined |= set(x.strip() for x in re.findall(r'^  - (.+)$', tail, re.M))
    for p in cs_files(files):
        for i, l in enumerate(read(p).split("\n"), 1):
            for pat, name in pats:
                m = re.search(pat, l)
                if m:
                    hits.append("%s:%d %s(\"%s\")" % (os.path.relpath(p, root), i, name, m.group(1)))
                    if name in ("CompareTag", "FindByTag", "LayerMask") and defined and m.group(1) not in defined:
                        undefined.append("%s:%d %s" % (os.path.relpath(p, root), i, m.group(1)))
    ev = ["%d مقارنة بالاسم" % len(hits)]
    if undefined:
        ev.append("منها %d لتاج/لاير غير معرّف: %s" % (len(undefined), ",".join(sorted({u.split()[-1] for u in undefined}))))
    else:
        ev.append("كل الأسماء معرّفة في TagManager")
    return len(hits), ev

# ---------- Unity assets ----------
def rule_missing_meta(files, root):
    have = {f for f in files}
    missing = []
    for f in files:
        if f.endswith(".meta"):
            continue
        rel = os.path.relpath(f, root)
        if not rel.startswith("Assets"):
            continue          # ProjectSettings/Packages مالهمش .meta
        if not os.path.exists(f + ".meta"):
            missing.append(rel)
    return len(missing), missing[:5]

def rule_dup_guid(files, root):
    g = collections.defaultdict(list)
    bad_format = 0
    for f in files:
        if not f.endswith(".meta"):
            continue
        m = re.search(r'^guid:\s*([0-9a-fA-F]+)', read(f), re.M)
        if not m:
            continue
        val = m.group(1)
        if not re.fullmatch(r'[0-9a-f]{32}', val):
            bad_format += 1
        g[val].append(os.path.relpath(f, root))
    dups = {k: v for k, v in g.items() if len(v) > 1}
    ev = ["%s ×%d" % (k[:8], len(v)) for k, v in list(dups.items())[:5]]
    if bad_format:
        ev.append("guid بصيغة غلط: %d" % bad_format)
    return len(dups) + bad_format, ev

def guids(files):
    s = set()
    for f in files:
        if f.endswith(".meta"):
            m = re.search(r'^guid:\s*([0-9a-fA-F]{32})', read(f), re.M)
            if m:
                s.add(m.group(1))
    return s

def rule_missing_script(files, root):
    """Missing Script الحقيقي = m_Script: {fileID: 0}. أي guid خارج الشجرة = خارج نطاق المسح مش عيب."""
    gs = guids(files)
    bad, outside = [], 0
    for f in files:
        if not f.endswith((".unity", ".prefab", ".asset", ".mat")):
            continue
        for i, l in enumerate(read(f).split("\n"), 1):
            if re.search(r'm_Script:\s*\{fileID:\s*0\}', l):
                bad.append("%s:%d MISSING" % (os.path.relpath(f, root), i))
                continue
            m = re.search(r'm_Script:\s*\{fileID:\s*\d+,\s*guid:\s*([0-9a-f]{32})', l)
            if m and m.group(1) not in gs:
                outside += 1
    if outside:
        bad.append("(مراجع لسكربتات خارج شجرة المسح: %d — مش عيب)" % outside)
    return len([b for b in bad if "MISSING" in b]), bad[:5]

def rule_missing_ref(files, root):
    """{fileID: N} بيشاور على أوبجكت مش موجود في نفس الملف."""
    bad = []
    for f in files:
        if not f.endswith((".unity", ".prefab", ".asset", ".mat", ".anim")):
            continue
        c = read(f)
        ids = set(re.findall(r'^--- !u!\d+ &(-?\d+)', c, re.M))
        for m in re.finditer(r'\{fileID:\s*(-?\d+)\}', c):
            v = m.group(1)
            if v in ("0",) or v in ids:
                continue
            bad.append("%s:%d fileID=%s" % (os.path.relpath(f, root), c[:m.start()].count("\n") + 1, v))
    return len(bad), bad[:5]

def rule_dead_code(files, root):
    """سكربت اسم نوعه مش مذكور في أي مشهد/بريفاب/كود تاني."""
    cs = cs_files(files)
    texts = {p: read(p) for p in files if p.endswith((".cs", ".unity", ".prefab", ".asset"))}
    types = {}
    for p in cs:
        for m in DECL.finditer(texts[p]):
            types[m.group(2)] = p
    # فهرس GUID لكل سكربت من .meta بتاعه
    gmap = {}
    for p in cs:
        mp = p + ".meta"
        if os.path.exists(mp):
            m = re.search(r'^guid:\s*([0-9a-f]{32})', read(mp), re.M)
            if m:
                gmap[p] = m.group(1)
    scenes = {q: txt for q, txt in texts.items() if q.endswith((".unity", ".prefab", ".asset"))}
    # أداء: البحث كان بيعمل regex جديد لكل نوع × كل ملف (ملايين العمليات).
    # بنعمل الفهرس مرة واحدة: كلمات كل ملف .cs في set، وكل نصوص المشاهد في blob واحد.
    # النتيجة نفسها: كلمة مطابقة = \bName\b لنوع معرّف كمعرّف صحيح.
    scenes_blob = "\n".join(scenes.values())
    code_tokens = {q: set(re.findall(r"[A-Za-z_]\w*", txt)) for q, txt in texts.items() if q.endswith(".cs")}
    dead, unjudged = [], set()
    for t, p in types.items():
        g = gmap.get(p)
        if g is None:
            unjudged.add(os.path.relpath(p, root))
            continue
        in_scene = bool(g) and (g in scenes_blob)
        in_code = any(q != p and t in toks for q, toks in code_tokens.items())
        if not in_scene and not in_code:
            dead.append("%s (%s)" % (t, os.path.relpath(p, root)))
    if unjudged:
        dead.append("(مش قابل للحكم — بلا ميتا: %d سكربت)" % len(unjudged))
    return len([d for d in dead if not d.startswith("(")]), dead[:6]

RULES = {
    "dup_type": rule_dup_type, "dup_member": rule_dup_member, "missing_type": rule_missing_type,
    "null_deref": rule_null_deref, "name_compare": rule_name_compare, "missing_meta": rule_missing_meta,
    "dup_guid": rule_dup_guid, "missing_script": rule_missing_script, "missing_ref": rule_missing_ref,
    "dead_code": rule_dead_code,
}

def main():
    a = sys.argv[1:]
    root = a[a.index("--root") + 1] if "--root" in a else "."
    only = a[a.index("--only") + 1] if "--only" in a else None
    files = walk(root)
    rules = {only: RULES[only]} if only in RULES else RULES
    for name, fn in rules.items():
        try:
            n, ev = fn(files, root)
        except Exception as e:
            print("%s count=ERROR evidence=%s" % (name, str(e)[:60])); continue
        print("%s count=%d evidence=%s" % (name, n, " | ".join(str(x) for x in ev)[:200]))
    print("SWEEP files=%d rules=%d" % (len(files), len(rules)))
    return 0

if __name__ == "__main__":
    sys.exit(main())
