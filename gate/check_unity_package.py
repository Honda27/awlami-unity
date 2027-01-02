#!/usr/bin/env python3
"""بوابة R7 — بوابة قبل الدفع لأي حزمة C#/Unity.

الاستخدام:
    check_unity_package.py [--root DIR] [--ns NAMESPACE] [--selftest]

  --root DIR   جذر الحزمة (افتراضي: المجلد الحالي). بيقرا كل .cs تحته.
  --ns NS      بادئة مساحة الأسماء اللي الحزمة بتعرّفها (افتراضي: Awlamy.Zone).
  --known FILE ملف فيه أسماء أنواع إضافية معروفة (سطر لكل نوع، # للتعليق).
  --selftest   يبني حزمة صناعية فيها ٤ أعطال ويتأكد إن البوابة ماسكة الأربعة.
               مستقل تمامًا عن --root.

الخروج: 0 = VERDICT OK · 1 = VERDICT FAIL · 2 = خطأ استخدام

الفحوص: TYPES · CONSTANTS · COMPONENTS · MEMBERS · ARITY · USING
قاعدة صارمة: FILES=0 ⇒ VERDICT FAIL. بوابة قرأت صفر ملف مش بوابة ناجحة.
"""
import re, glob, io, sys, os, shutil, tempfile

UNITY_NS = {
    'UnityEngine': ['MonoBehaviour','GameObject','Transform','Vector2','Vector3','Color','Material',
                    'Shader','Mathf','Quaternion','Texture2D','TextureFormat','PrimitiveType',
                    'MeshRenderer','Gizmos','Terrain','TerrainData','TerrainLayer','Debug',
                    'Physics','Collider','BoxCollider','Application','Resources','ScriptableObject',
                    'Input','Time','Random','LayerMask','AnimationCurve','Bounds','Rect'],
    'UnityEditor': ['AssetDatabase','MenuItem','Editor','EditorUtility','Selection','Undo','PrefabUtility'],
    'UnityEditor.SceneManagement': ['EditorSceneManager'],
    'System.Collections.Generic': ['List','Dictionary','HashSet','Queue','Stack'],
}

BUILTIN_NAMESPACES = (
    'UnityEngine', 'UnityEngine.UI', 'UnityEngine.Rendering', 'UnityEngine.AI',
    'UnityEngine.SceneManagement', 'UnityEngine.EventSystems',
    'UnityEditor', 'UnityEditor.SceneManagement',
    'System', 'System.Collections', 'System.Collections.Generic', 'System.IO',
    'System.Linq', 'System.Text', 'System.Globalization', 'System.Diagnostics',
    'TMPro',
)

BUILTIN_TYPES = set('''
AudioSource AudioClip AudioListener ParticleSystem ParticleSystemRenderer Rigidbody Rigidbody2D
BoxCollider SphereCollider CapsuleCollider MeshCollider TerrainCollider WheelCollider
Animator Animation Camera Light Canvas CanvasGroup CanvasRenderer RectTransform
CharacterController NavMeshAgent LineRenderer TrailRenderer SpriteRenderer SkinnedMeshRenderer
TextMeshProUGUI TMP_Text TMP_InputField TMP_Dropdown Button Image RawImage Slider Toggle InputField Text
AudioReverbZone AudioLowPassFilter AudioHighPassFilter ReflectionProbe WindZone Cloth Joint HingeJoint
FixedJoint ConfigurableJoint ConstantForce Cloth LODGroup OcclusionArea OffMeshLink GridLayoutGroup
VideoPlayer RenderTexture Material Shader Texture2D Terrain TerrainData TerrainLayer Gizmos
StringBuilder Stopwatch File Path Directory Regex Encoding CultureInfo Exception Math Convert
DateTime TimeSpan Guid Tuple Console Debug Stream StreamReader StreamWriter BinaryReader BinaryWriter
List Dictionary HashSet Queue Stack IEnumerable IEnumerator Action Func Nullable StringComparer
Mathf Random Vector2Int Vector3Int Vector4 Quaternion Matrix4x4 Bounds Rect RectInt Color32 Gradient
AnimationCurve Keyframe Physics Ray RaycastHit LayerMask Screen Application Resources
'''.split())

# كل نوع في مساحات يونتي المعروفة بيتعدّى من غير فحص
BUILTIN_TYPES |= set(t for v in UNITY_NS.values() for t in v)

def load_known(path):
    extra = set()
    if not path: return extra
    for line in io.open(path, encoding='utf-8', errors='replace'):
        line = line.split('#', 1)[0].strip()
        if line: extra.add(line)
    return extra

def read(p):
    return io.open(p, encoding='utf-8', errors='replace').read()

def strip_noise(s):
    out = []; i = 0; n = len(s)
    while i < n:
        if s.startswith('//', i):
            j = s.find('\n', i); i = n if j < 0 else j
        elif s.startswith('/*', i):
            j = s.find('*/', i); i = n if j < 0 else j + 2
        elif s[i] == '"':
            i += 1
            while i < n:
                if s[i] == '\\': i += 2; continue
                if s[i] == '"': i += 1; break
                i += 1
            out.append('""')
        else:
            out.append(s[i]); i += 1
    return ''.join(out)

def drop_namespaces(s):
    return re.sub(r'namespace\s+[\w.]+', 'namespace', s)

def split_params(params):
    if not params.strip(): return []
    parts = []; depth = 0; cur = ''
    for ch in params:
        if ch in '([{<': depth += 1
        elif ch in ')]}>': depth -= 1
        if ch == ',' and depth == 0:
            parts.append(cur); cur = ''
        else:
            cur += ch
    parts.append(cur)
    return [p for p in parts if p.strip()]

def match_paren(s, start):
    depth = 0
    for i in range(start, len(s)):
        if s[i] == '(': depth += 1
        elif s[i] == ')':
            depth -= 1
            if depth == 0: return i
    return -1

def count_args(s, o, c):
    body = s[o+1:c].strip()
    if not body: return 0
    depth = 0; n = 1
    for ch in body:
        if ch in '([{': depth += 1
        elif ch in ')]}': depth -= 1
        elif ch == ',' and depth == 0: n += 1
    return n

def analyse(root, ns, known=None):
    known = set(known or ())
    files = sorted(glob.glob(os.path.join(root, '**', '*.cs'), recursive=True))
    src = {f: drop_namespaces(strip_noise(read(f))) for f in files}
    raw = {f: read(f) for f in files}
    errs = []
    warns = []

    classes = {}
    for f in files:
        for m in re.finditer(r'\bclass\s+(\w+)', src[f]):
            classes.setdefault(m.group(1), f)

    ns_re = re.escape(ns)

    # TYPES — أي <ns>.<Type> لازم يكون معرّف
    for f in files:
        for t in sorted(set(re.findall(ns_re + r'\.(\w+)', src[f]))):
            if t not in classes:
                errs.append(('TYPES', f, 'undefined type %s.%s' % (ns, t)))

    # CONSTANTS — C.member لمّا C كلاس في الحزمة وعنده public const
    const_owners = {}
    for f in files:
        for m in re.finditer(r'class\s+(\w+)', src[f]):
            pass
    for cname, cf in classes.items():
        if re.search(r'class\s+' + cname + r'[\s\S]{0,4000}?public const', src[cf]):
            consts = set(re.findall(r'public const \w+\s+(\w+)\s*=', src[cf]))
            for f in files:
                for m in re.finditer(r'(?<![\w.])' + cname + r'\.(\w+)', src[f]):
                    if m.group(1) not in consts:
                        errs.append(('CONSTANTS', f, '%s.%s not a const of %s' % (cname, m.group(1), cname)))

    # COMPONENTS + MEMBERS — تتبّع المتغيرات من AddComponent<..>() و new T(..)
    members = {}
    for cname, cf in classes.items():
        body = src[cf]
        idx = body.find('class ' + cname)
        seg = body[idx: idx + 6000]
        members[cname] = set(re.findall(r'public\s+[\w<>\[\],. ]+?\s+(\w+)\s*(?:=|;)', seg)) | \
                         set(re.findall(r'public\s+[\w<>\[\],. ]+?\s+(\w+)\s*\(', seg))
    for f in files:
        vartypes = {}
        for m in re.finditer(r'var\s+(\w+)\s*=\s*[^;\n]*?AddComponent<([\w.]+)>', src[f]):
            vartypes[m.group(1)] = m.group(2).split('.')[-1]
        for m in re.finditer(r'var\s+(\w+)\s*=\s*new\s+([\w.]+)\s*\(', src[f]):
            vartypes[m.group(1)] = m.group(2).split('.')[-1]
        for m in re.finditer(r'var\s+(\w+)\s*=\s*new\s+([\w.]+)\s*\[', src[f]):
            vartypes[m.group(1)] = m.group(2).split('.')[-1]
        for m in re.finditer(r'(?:Add|Get)Component<([\w.]+)>', src[f]):
            full = m.group(1); t = full.split('.')[-1]
            if t in classes or t in BUILTIN_TYPES or t in known:
                continue
            if any(full.startswith(nsx + '.') for nsx in [ns]):
                errs.append(('COMPONENTS', f, '%s — type under %s but not defined' % (full, ns)))
            else:
                warns.append(('COMPONENTS', f, '%s — نوع مش معرّف في المشروع ومش في لستة المدمج (تحذير)' % full))
        for v, t in vartypes.items():
            if t not in classes or t in BUILTIN_TYPES or t in known: continue
            for m in re.finditer(r'(?<![\w.])' + re.escape(v) + r'\.(\w+)\s*=', src[f]):
                if m.group(1) not in members.get(t, set()):
                    line = src[f][:m.start()].count('\n') + 1
                    errs.append(('MEMBERS', f, 'line %d: %s.%s — %s has no such member' % (line, v, m.group(1), t)))

    # NEW — كائنات متعملة بأنواع مش معروفة: تحذير مش فشل
    for f in files:
        for m in re.finditer(r'new\s+([A-Z][\w.]*)\s*\(', src[f]):
            full = m.group(1); t = full.split('.')[-1]
            if t in classes or t in BUILTIN_TYPES or t in known: continue
            if full.startswith(ns + '.'):
                continue  # متغطي في TYPES
            warns.append(('NEW', f, 'new %s() — نوع مش معرّف في المشروع ومش مدمج (تحذير)' % full))

    # ARITY
    sig = {}
    for f in files:
        for m in re.finditer(r'(?:static\s+)?[\w<>\[\],.\s]+?\s(\w+)\s*\(([^)]*)\)\s*\{', src[f]):
            name, params = m.group(1), m.group(2)
            if name in ('if','for','foreach','while','switch','catch','using','return','new','lock'): continue
            parts = split_params(params)
            sig.setdefault(name, []).append((len([p for p in parts if '=' not in p]), len(parts), f))
    for f in files:
        for name, cands in sig.items():
            for m in re.finditer(r'(?<![\w.])' + re.escape(name) + r'\s*\(', src[f]):
                o = src[f].index('(', m.start()); c = match_paren(src[f], o)
                if c < 0: continue
                if re.match(r'\s*\{', src[f][c+1:c+40]): continue
                got = count_args(src[f], o, c)
                if not any(req <= got <= tot for req, tot, _ in cands):
                    req, tot, df = cands[0]
                    line = src[f][:m.start()].count('\n') + 1
                    errs.append(('ARITY', f, 'line %d: %s() called with %d, signature allows %d..%d (%s)'
                                 % (line, name, got, req, tot, os.path.basename(df))))

    # USING
    for f in files:
        present = set(re.findall(r'using\s+([\w.]+)\s*;', raw[f]))
        for uns, types in UNITY_NS.items():
            if uns in present: continue
            for t in types:
                if re.search(r'(?<![\w.])' + t + r'(?![\w])', src[f]):
                    errs.append(('USING', f, 'uses %s but missing "using %s;"' % (t, uns)))
                    break
    return errs, warns, len(files)

def report(root, ns, known):
    errs, warns, nf = analyse(root, ns, known)
    kinds = {}
    for k, f, msg in errs: kinds[k] = kinds.get(k, 0) + 1
    print("FILES=%d ROOT=%s NS=%s" % (nf, root, ns))
    for k, f, msg in errs:
        print("%s %s: %s" % (k, os.path.relpath(f, root), msg))
    print("ERRORS=%d %s" % (len(errs), " ".join("%s=%d" % (k, v) for k, v in sorted(kinds.items())) or "-"))
    for k, f, msg in warns:
        print("WARN %s %s: %s" % (k, os.path.relpath(f, root), msg))
    print("WARNINGS=%d" % len(warns))
    ns_hits = 0
    for f in glob.glob(os.path.join(root, '**', '*.cs'), recursive=True):
        if ns in read(f):
            ns_hits += 1
    print("NS_HITS=%d" % ns_hits)
    if ns_hits == 0:
        print("VERDICT FAIL (NS '%s' مش موجود في أي ملف — البوابة هتعدّي كل حاجة وهي مش بتفحص)" % ns)
        return 1
    if nf == 0:
        print("VERDICT FAIL (FILES=0 — البوابة مشافتش ولا ملف)")
        return 1
    ok = not errs
    print("VERDICT " + ("OK" if ok else "FAIL"))
    return 0 if ok else 1

SELFTEST_FILES = {
 'Assets/Selftest/Runtime/Thing.cs': """using UnityEngine;
namespace Demo.Pkg
{
    public class Thing : MonoBehaviour
    {
        public int ok;
        public void Ping() { }
    }
}
""",
 'Assets/Selftest/Editor/Types.cs': """namespace Demo.Pkg.EditorTools
{
    public static class T1
    {
        public static void F() { var g = Demo.Pkg.Ghost; }
    }
}
""",
 'Assets/Selftest/Editor/Arity.cs': """namespace Demo.Pkg.EditorTools
{
    public static class A1
    {
        static void H(int a, int b) { }
        public static void F() { H(1); }
    }
}
""",
 'Assets/Selftest/Editor/Members.cs': """using UnityEngine;
namespace Demo.Pkg.EditorTools
{
    public static class M1
    {
        public static void F()
        {
            var go = new GameObject("x");
            var c = go.AddComponent<Demo.Pkg.Thing>();
            c.zzz = 1;
        }
    }
}
""",
 'Assets/Selftest/Editor/Using.cs': """namespace Demo.Pkg.EditorTools
{
    public static class U1
    {
        public static void F() { var g = new GameObject("y"); }
    }
}
""",
}

def selftest():
    tmp = tempfile.mkdtemp()
    try:
        for rel, body in SELFTEST_FILES.items():
            p = os.path.join(tmp, rel)
            os.makedirs(os.path.dirname(p), exist_ok=True)
            io.open(p, 'w', encoding='utf-8').write(body)
        errs, warns, nf = analyse(tmp, 'Demo.Pkg')
        caught = {k: sum(1 for e in errs if e[0] == k) for k in ('TYPES','ARITY','MEMBERS','USING')}
        for k, v in caught.items():
            print("SELFTEST %-9s caught=%s" % (k, v > 0))
        good = all(v > 0 for v in caught.values())
        print("SELFTEST FILES=%d caught=%d/4 VERDICT %s" % (nf, sum(1 for v in caught.values() if v), "OK" if good else "FAIL"))
        return 0 if good else 1
    finally:
        shutil.rmtree(tmp, ignore_errors=True)

def main(argv):
    root = '.'; ns = 'Awlamy.Zone'; sel = False; known_path = None
    i = 1
    while i < len(argv):
        a = argv[i]
        if a == '--selftest': sel = True; i += 1
        elif a == '--root': root = argv[i+1]; i += 2
        elif a == '--ns': ns = argv[i+1]; i += 2
        elif a == '--known': known_path = argv[i+1]; i += 2
        elif a in ('-h','--help'):
            print(__doc__); return 0
        elif a.startswith('-'):
            print("unknown flag " + a, file=sys.stderr); return 2
        else:
            root = a; i += 1
    if sel: return selftest()
    if not os.path.isdir(root):
        print("root not found: " + root, file=sys.stderr); return 2
    return report(root, ns, load_known(known_path))

if __name__ == '__main__':
    sys.exit(main(sys.argv))
