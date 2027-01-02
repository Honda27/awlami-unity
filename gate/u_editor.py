#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
u_editor.py — بوابة كود المحرر: أي استخدام لـUnityEditor خارج #if UNITY_EDITOR.

السبب اللي اتكتبت عشانه (١ يناير ٢٠٢٧):
  البناء فشل على ٤ ملفات فيها `using UnityEditor;` بره أي حارس.
  الكود ده بيترجم عادي جوه المحرر (لأن UnityEditor.dll موجود)، وبيموت على
  هدف أندرويد (لأن الـdll مش موجود في البناء). يعني العيب مش بيبان إلا في
  آخر خطوة — بعد ما كل حاجة تبان شغالة.

القاعدة:
  كل `using UnityEditor...` وكل `UnityEditor.` وكل [MenuItem]/[CustomEditor]
  لازم يكونوا جوه #if UNITY_EDITOR (أو UNITY_EDITOR_WIN / UNITY_EDITOR_OSX /
  UNITY_EDITOR_LINUX) وبيتقفل بـ#endif.

  الملفات اللي في مجلد Editor/ معفية: يونتي بيستبعدها من البناء أصلًا.

الحالات:
  CLEAN       مفيش استخدام بره حارس
  VIOLATION   فيه استخدام بره حارس ← العيب
  SKIPPED     ملف جوه Editor/ (معفى)

الوضع الافتراضي REPORT (exit 0) — FAIL بـ --fail-on-violation بس.

الاستخدام:
  python3 u_editor.py --root /path/to/Assets
  python3 u_editor.py --root Assets --fail-on-violation
  python3 u_editor.py --selftest
"""

import argparse
import os
import re
import shutil
import sys
import tempfile

GUARDS = ("UNITY_EDITOR", "UNITY_EDITOR_WIN", "UNITY_EDITOR_OSX", "UNITY_EDITOR_LINUX")

# استخدامات بتموت على هدف الجهاز
PATTERNS = [
    (re.compile(r"^\s*using\s+UnityEditor(\.\w+)*\s*;"), "using UnityEditor"),
    (re.compile(r"(?<![\w.])UnityEditor\s*\."), "UnityEditor."),
    (re.compile(r"\[\s*MenuItem\b"), "[MenuItem]"),
    (re.compile(r"\[\s*CustomEditor\b"), "[CustomEditor]"),
    (re.compile(r"\[\s*CustomPropertyDrawer\b"), "[CustomPropertyDrawer]"),
    (re.compile(r"(?<![\w.])EditorApplication\s*\."), "EditorApplication."),
    (re.compile(r"(?<![\w.])AssetDatabase\s*\."), "AssetDatabase."),
]


def strip_code(text):
    """يشيل // و /* */ والسترينج، ويسيب الأسطر زي ما هي."""
    out, i, n = [], 0, len(text)
    while i < n:
        c = text[i]
        nxt = text[i + 1] if i + 1 < n else ""
        if c == "/" and nxt == "/":
            while i < n and text[i] != "\n":
                i += 1
        elif c == "/" and nxt == "*":
            i += 2
            while i + 1 < n and not (text[i] == "*" and text[i + 1] == "/"):
                if text[i] == "\n":
                    out.append("\n")
                i += 1
            i += 2
        elif c == '"':
            verbatim = i > 0 and text[i - 1] == "@"
            i += 1
            while i < n:
                if text[i] == "\\" and not verbatim:
                    i += 2
                    continue
                if text[i] == '"':
                    if verbatim and i + 1 < n and text[i + 1] == '"':
                        i += 2
                        continue
                    i += 1
                    break
                if text[i] == "\n":
                    if not verbatim:
                        break
                    out.append("\n")
                i += 1
            out.append('""')
        elif c == "'":
            i += 1
            while i < n:
                if text[i] == "\\":
                    i += 2
                    continue
                if text[i] == "'":
                    i += 1
                    break
                if text[i] == "\n":
                    break
                i += 1
            out.append("''")
        else:
            out.append(c)
            i += 1
    return "".join(out)


def scan_file(path):
    """يرجّع (status, violations[(line, kind, text)])."""
    try:
        raw = open(path, "r", encoding="utf-8", errors="replace").read()
    except OSError as exc:
        return "READ_FAIL", [(0, "error", str(exc))]

    code = strip_code(raw)
    lines = code.split("\n")
    raw_lines = raw.split("\n")

    # مكدّس الشروط: كل عنصر True لو الفرع الحالي محروس بـUNITY_EDITOR
    stack = []          # [(type, branch_active, any_editor)]
    violations = []

    for idx, line in enumerate(lines, 1):
        s = line.strip()

        if s.startswith("#if") or s.startswith("#elif"):
            cond = s[3:].strip() if s.startswith("#if") else s[5:].strip()
            has = any(g in cond for g in GUARDS)
            if s.startswith("#if"):
                stack.append([has, has])
            else:
                if stack:
                    # #elif داخل نفس الكتلة
                    stack[-1][0] = has
            continue
        if s.startswith("#else"):
            if stack:
                stack[-1][0] = not stack[-1][0]
            continue
        if s.startswith("#endif"):
            if stack:
                stack.pop()
            continue

        guarded = any(branch for branch, _ in stack)
        if guarded:
            continue

        for pat, kind in PATTERNS:
            if pat.search(line):
                snippet = raw_lines[idx - 1].strip()[:100] if idx - 1 < len(raw_lines) else line.strip()[:100]
                violations.append((idx, kind, snippet))
                break

    return ("VIOLATION" if violations else "CLEAN"), violations


def is_editor_folder(path):
    parts = os.path.normpath(path).split(os.sep)
    return "Editor" in parts


# 2027-01-02 (أمر المالك): كود الطرف التالت مش كودنا. أي حاجة تحت المسارات دي
# بتخرج من الفحص — Mirror بيستخدم UnityEditor جوه CompilerSymbols وده تصميمه،
# ومش إحنا اللي نصلحه.
THIRD_PARTY = ("Mirror", "Photon", "PhotonRealtime", "ThirdParty", "_AssetPacks",
               "StarterAssets", "Vendor", "Plugins", "TextMesh Pro", "BigRookGames")


def is_third_party(path):
    parts = os.path.normpath(path).split(os.sep)
    return any(p in THIRD_PARTY for p in parts)


def run(root, fail_on_violation, verbose):
    total = violations_files = clean = skipped = read_fail = 0
    rows = []

    for dirpath, dirnames, filenames in os.walk(root):
        dirnames[:] = [d for d in dirnames if d not in ("obj", "bin", ".git", "Library", "Temp")]
        for fn in filenames:
            if not fn.lower().endswith(".cs"):
                continue
            path = os.path.join(dirpath, fn)
            total += 1
            if is_editor_folder(path) or is_third_party(path):
                skipped += 1
                continue
            status, violations = scan_file(path)
            if status == "READ_FAIL":
                read_fail += 1
                rows.append((path, status, violations))
            elif status == "VIOLATION":
                violations_files += 1
                rows.append((path, status, violations))
            else:
                clean += 1

    print("ROOT %s" % root)
    print("FILES total=%d clean=%d violation=%d skipped_editor_folder=%d read_fail=%d"
          % (total, clean, violations_files, skipped, read_fail))

    for path, status, violations in sorted(rows):
        rel = os.path.relpath(path, root)
        if status == "READ_FAIL":
            print("READ_FAIL %s :: %s" % (rel, violations[0][2]))
            continue
        for line, kind, snippet in violations:
            print("EDITOR_USE file=%s line=%d kind=%s :: %s" % (rel, line, kind, snippet))

    if read_fail:
        overall = "INCOMPLETE"
    elif violations_files:
        overall = "REPORT"
    else:
        overall = "PASS"
    print("SUMMARY files=%d violations=%d status=%s" % (total, violations_files, overall))

    if fail_on_violation and violations_files and not read_fail:
        print("VERDICT FAIL :: %d ملف بيستخدم UnityEditor بره حارس" % violations_files)
        return 1
    print("VERDICT %s" % overall)
    return 0


def selftest():
    root = tempfile.mkdtemp(prefix="ueditor-")
    try:
        def w(rel, text):
            p = os.path.join(root, rel)
            os.makedirs(os.path.dirname(p), exist_ok=True)
            open(p, "w", encoding="utf-8").write(text)

        # ١) using بره حارس → VIOLATION
        w("Bad.cs", "using UnityEditor;\nclass Bad { }\n")
        # ٢) using جوه حارس → CLEAN
        w("Good.cs", "#if UNITY_EDITOR\nusing UnityEditor;\n#endif\nclass Good { }\n")
        # ٣) UnityEditor. بره حارس → VIOLATION
        w("BadUse.cs", "class X { void F() { UnityEditor.EditorUtility.SetDirty(null); } }\n")
        # ٤) UnityEditor. جوه حارس → CLEAN
        w("GoodUse.cs", "#if UNITY_EDITOR\nclass Y { void F() { UnityEditor.EditorUtility.SetDirty(null); } }\n#endif\n")
        # ٥) ذكر في تعليق/سترينج → CLEAN
        w("Comment.cs", "class Z { /* using UnityEditor; */ string s = \"UnityEditor.EditorUtility\"; }\n")
        # ٦) [MenuItem] بره حارس → VIOLATION
        w("Menu.cs", "class M { [MenuItem(\"Tools/X\")] static void Go() { } }\n")
        # ٧) ملف جوه Editor/ → SKIPPED (مش بيتحسب)
        w("Editor/EditorOnly.cs", "using UnityEditor;\nclass E { }\n")
        # ٨) #if UNITY_EDITOR مع #else: الاستخدام في فرع #else → VIOLATION
        w("Else.cs", "#if UNITY_EDITOR\nusing UnityEditor;\n#else\nclass Q { void F() { AssetDatabase.Refresh(); } }\n#endif\n")

        def st(rel):
            return scan_file(os.path.join(root, rel))[0]

        cases = [
            ("using-outside", st("Bad.cs"), "VIOLATION"),
            ("using-inside", st("Good.cs"), "CLEAN"),
            ("call-outside", st("BadUse.cs"), "VIOLATION"),
            ("call-inside", st("GoodUse.cs"), "CLEAN"),
            ("comment-string", st("Comment.cs"), "CLEAN"),
            ("menu-item", st("Menu.cs"), "VIOLATION"),
            ("editor-folder-skipped", is_editor_folder(os.path.join(root, "Editor/EditorOnly.cs")), True),
            ("else-branch", st("Else.cs"), "VIOLATION"),
        ]
        passed = 0
        for name, got, want in cases:
            ok = got == want
            passed += 1 if ok else 0
            print("CASE %-22s got=%-12s want=%-12s %s" % (name, got, want, "PASS" if ok else "FAIL"))
        print("SELFTEST %d/%d" % (passed, len(cases)))
        return 0 if passed == len(cases) else 1
    finally:
        shutil.rmtree(root, ignore_errors=True)


def main(argv=None):
    ap = argparse.ArgumentParser(description="بوابة كود المحرر: UnityEditor بره #if UNITY_EDITOR")
    ap.add_argument("--root", help="جذر المشروع")
    ap.add_argument("--fail-on-violation", action="store_true")
    ap.add_argument("--verbose", action="store_true")
    ap.add_argument("--selftest", action="store_true")
    args = ap.parse_args(argv)

    if args.selftest:
        return selftest()
    if not args.root:
        ap.error("--root مطلوب (أو --selftest)")
    if not os.path.isdir(args.root):
        print("ROOT_MISSING %s" % args.root)
        print("SUMMARY files=0 violations=0 status=INCOMPLETE")
        return 0
    return run(args.root, args.fail_on_violation, args.verbose)


if __name__ == "__main__":
    sys.exit(main())
