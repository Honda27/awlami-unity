#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""u_cs_api.py — فحص أسماء الأعضاء على الأنواع الساكنة والـenums قبل الدفع.

السبب: u_cs_shape بتقيس شكل الملف (أقواس · #if · علامات تعارض) ومش بتقيس الأنواع،
فـCS0103 (اسم مش موجود) وCS0117 (عضو مش موجود) بيفوتوا ويحرقوا رن كامل (~١٠ دقايق).

اللي بيقيسه: كل استخدام `Type.Member` اللي Type بتاعه صنف ساكن (static class) أو enum
معرّف في الريبو، في نفس مساحة الاسم أو مساحة مستوردة بـusing. العضو لو مش معلن → FAIL بالسطر.

اللي مش بيقيسه (بيتكتب في التقرير صريح): أنواع الباكدجات الخارجية (TMP · Mirror · GLTFast …)،
وتواقيع الدوال، وتحويلات الأنواع — دي محتاجة المترجم نفسه.
"""
import os
import re
import sys

SKIP_DIRS = ("Vendor~", "Library", "Temp", "obj", "Assets/Vendor", "Assets/Photon", "Assets/PlayFabSDK", "Assets/GoogleSignIn", "Assets/BigRookGames", "Assets/AssetsPack", "Assets/low-poly-forest-tree-pack", "Assets/ThirdParty")
DECL = re.compile(
    r'\b(?:(public|internal|private|protected)\s+)?'
    r'(?:static\s+|sealed\s+|abstract\s+|partial\s+|readonly\s+|unsafe\s+|new\s+)*'
    r'(static\s+)?(class|struct|interface|enum)\s+([A-Za-z_]\w*)')
MEMBER_HEAD = re.compile(
    r'\b(?:public|internal|protected|private)\s+'
    r'(?:static\s+|readonly\s+|const\s+|sealed\s+|override\s+|virtual\s+|abstract\s+|async\s+|extern\s+|new\s+|partial\s+|event\s+)*'
    r'([^;{(=]+?)\s*(?=\(|;|=|\{|=>)')
IDENT = re.compile(r'[A-Za-z_]\w*')

# أسماء أنواع يونتي اللي بتتصادم مع أصناف عندنا بنفس الاسم (DesignSystem.Color مثلًا).
UNITY_NAMES = {
    'Color', 'Color32', 'Debug', 'Mathf', 'Time', 'Random', 'Application', 'Screen',
    'Input', 'Vector2', 'Vector3', 'Vector4', 'Quaternion', 'Physics', 'Resources',
    'SceneManager', 'Object', 'GameObject', 'Transform', 'Texture2D', 'Sprite',
    'Material', 'Shader', 'GUI', 'GUILayout', 'EditorGUILayout', 'EditorUtility',
    'AssetDatabase', 'Selection', 'JsonUtility', 'PlayerPrefs', 'Cursor', 'QualitySettings',
}


def member_names(src):
    """أسماء الأعضاء المعلنة: آخر معرّف في نص الإعلان بعد شيل قوائم الأنواع العامة."""
    out = set()
    for head in MEMBER_HEAD.findall(src):
        h = re.sub(r'<[^<>]*>', '', head)          # Or<T> → Or
        h = re.sub(r'\[[^\]]*\]', '', h)           # المصفوفات
        ids = IDENT.findall(h)
        if ids:
            out.add(ids[-1])
    return out


NAMESPACE = re.compile(r'\bnamespace\s+([\w\.]+)')
USING = re.compile(r'\busing\s+(?:static\s+)?([\w\.]+)\s*;')
USAGE = re.compile(r'\b((?:[A-Z][A-Za-z0-9_]*\.)*[A-Z][A-Za-z0-9_]*)\.([A-Za-z_]\w*)')


def strip_interpolated(src):
    """$"نص {كود} نص" → الكود اللي جوه الأقواس بس. من غيره أي استخدام جوه $"..." بيتشال
    ويفوت الفحص (زي Awlamy.World.MapBounds.Size اللي كان جوه Debug.Log($"..."))."""
    out = []
    i = 0
    while True:
        m = re.search(r'\$@?"', src[i:])
        if not m:
            break
        start = i + m.start()
        q = i + m.end() - 1
        j = q + 1
        depth = 0
        buf = []
        while j < len(src):
            ch = src[j]
            if ch == '\\' and depth == 0:
                j += 2
                continue
            if ch == '{' and src[j:j + 2] != '{{':
                depth += 1
                j += 1
                continue
            if ch == '}' and depth > 0:
                depth -= 1
                j += 1
                continue
            if ch == '"' and depth == 0:
                break
            if depth > 0:
                buf.append(ch)
            j += 1
        out.append(src[i:start])
        out.append(''.join(buf))
        i = j + 1
    out.append(src[i:])
    return ''.join(out)


def strip_comments_strings(src):
    s = strip_interpolated(src)
    # ٢ يناير ٢٠٢٧: السلاسل الأول وبعدها التعليقات. الترتيب القديم كان بيشيل التعليقات
    # الأول، فأي سلسلة فيها // (زي "https://...") كانت بتتقص وتبوّظ باقي الملف — كل دالة
    # بعدها كانت تختفي من الفهرس، فالاستدعاءات عليها تطلع «مش معلن» (إنذار كاذب على كود سليم).
    s = re.sub(r'@"(?:[^"]|"")*"', '""', s)
    s = re.sub(r'"(?:\\.|[^"\\])*"', '""', s)
    s = re.sub(r'//[^\n]*', '', s)
    s = re.sub(r'/\*.*?\*/', '', s, flags=re.S)
    return s


# كودنا بس: _Project وAwlamy وEditor. الباكدجات المستضافة (Mirror · Photon · TMP …)
# وأنواعها مش مقيسة، وأسماؤها بتتشابه مع أسماء عندنا فبتعمل ضجيج.
OUR_ROOTS = ('Assets/_Project', 'Assets/Awlamy', 'Assets/Editor')


def iter_cs(root):
    for r in OUR_ROOTS:
        base = os.path.join(root, r)
        if not os.path.isdir(base):
            continue
        for dp, dn, fn in os.walk(base):
            if any(s in dp for s in SKIP_DIRS):
                continue
            for f in fn:
                if f.endswith('.cs'):
                    yield os.path.join(dp, f)


def enum_members(clean, start):
    """أعضاء الـenum من نص الإعلان نفسه."""
    j = clean.find('{', start)
    if j < 0:
        return []
    depth = 0
    for k in range(j, len(clean)):
        if clean[k] == '{':
            depth += 1
        elif clean[k] == '}':
            depth -= 1
            if depth == 0:
                body = clean[j + 1:k]
                break
    else:
        return []
    out = []
    for part in body.split(','):
        m = re.match(r'\s*([A-Za-z_]\w*)', part)
        if m:
            out.append(m.group(1))
    return out


def build_index(root):
    """{(namespace, typeName): set(members)} + مجموع الأعضاء لكل (namespace,type)."""
    idx = {}
    for path in iter_cs(root):
        try:
            src = open(path, encoding='utf-8', errors='ignore').read()
        except Exception:
            continue
        clean = strip_comments_strings(src)
        ns = ''
        m = NAMESPACE.search(clean)
        if m:
            ns = m.group(1)
        decls = [(d.start(), d.group(1), 'static' in d.group(0), d.group(3), d.group(4)) for d in DECL.finditer(clean)]
        static_members = member_names(clean)
        for pos, access, is_static, kind, name in decls:
            is_static = bool(is_static) or access == 'static'
            if kind == 'enum':
                idx.setdefault((ns, name), set()).update(enum_members(clean, pos))
            elif kind == 'class' and is_static:
                idx.setdefault((ns, name), set()).update(static_members)
            # الأصناف غير الساكنة مش بتتسجل: الاسم ممكن يكون متغير بنفس الاسم
            # (item.EquipmentStrategy) والفحص عليها بيطلع ضجيج مش عيوب.
    return idx


def main():
    root = '.'
    argv = sys.argv[1:]
    for i, a in enumerate(argv):
        if a == '--root' and i + 1 < len(argv):
            root = argv[i + 1]
    idx = build_index(root)
    by_name = {}
    for (ns, name) in idx:
        by_name.setdefault(name, []).append(ns)

    fails = []
    checked = 0
    for path in iter_cs(root):
        try:
            src = open(path, encoding='utf-8', errors='ignore').read()
        except Exception:
            continue
        clean = strip_comments_strings(src)
        m = NAMESPACE.search(clean)
        ns = m.group(1) if m else ''
        usings = set(USING.findall(clean))
        visible = set(usings) | {''}
        parts = ns.split('.') if ns else []
        for i in range(len(parts)):
            visible.add('.'.join(parts[:i + 1]))
        for lineno, line in enumerate(clean.split('\n'), 1):
            for mt in USAGE.finditer(line):
                chain, member = mt.group(1), mt.group(2)
                if mt.start() > 0 and line[mt.start() - 1] == '.':
                    continue
                segs = chain.split('.')
                tname = segs[-1]
                qual = '.'.join(segs[:-1])
                if tname not in by_name or tname in UNITY_NAMES:
                    continue
                if qual:
                    # مسار مؤهل: النوع لازم يكون في نفس مساحة الاسم المؤهلة بالظبط
                    ns_match = [qual] if (qual, tname) in idx else []
                else:
                    ns_match = [n for n in by_name[tname] if n in visible]
                if not ns_match:
                    continue
                members = set()
                for n in ns_match:
                    members |= idx.get((n, tname), set())
                if not members:
                    continue
                checked += 1
                if member in members:
                    continue
                fails.append((path, lineno, tname, member, line.strip()[:90]))
    if fails:
        for p, ln, t, mem, txt in fails[:25]:
            print('CS_API_FAIL %s:%d :: %s.%s مش معلن :: %s' % (p, ln, t, mem, txt))
        print('CS_API types=%d refs=%d fails=%d status=FAIL' % (len(by_name), checked, len(fails)))
        return 1
    print('CS_API types=%d refs=%d fails=0 status=PASS (الأنواع من الريبو بس — الباكدجات الخارجية مش مقيسة)'
          % (len(by_name), checked))
    return 0


if __name__ == '__main__':
    sys.exit(main())
