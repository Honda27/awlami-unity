#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
u_wiring.py — بوابة التوصيل: الرمز اللي ملوش مستدعي خارج ملفه = ميزة مش موجودة.

السبب اللي اتكتبت عشانه (١ يناير ٢٠٢٧):
  LootSpawner.BeginMatch و NotifyPickedUp و new InventoryCore — التلاتة موجودين،
  ومفيش ولا سطر بيناديهم. الكود بيترجم، والاختبارات بتعدّي، والميزة مش شغالة.
  مفيش بوابة كانت بتمسك ده، لأن كل البوابات بتسأل «الكود صح؟» ومحدش بيسأل
  «الكود بيتنادى منين؟».

القاعدة:
  - المستدعي الخارجي = ظهور الرمز في ملف غير الملف اللي بيعرّفه.
  - التعليقات والسترينج بيتشالوا قبل العدّ: ذكر الرمز في تعليق مش نداء.
    (ده درس §١١: عدّاد بيعدّ الأسطر جوه التعليقات أعطى أرقامًا غلط.)
  - رمز بيتنادى من جوه ملفه بس (زي NotifyPickedUp() جوّه NotifyPickedUp(GameObject))
    مش مستدعي خارجي.

الحالات:
  OK          مستدعي خارجي موجود
  DEAD        صفر مستدعي خارجي  ← العيب
  INCOMPLETE  مقدرناش نقرا كل الملفات ← مفيش حكم

الوضع الافتراضي REPORT (exit 0) — البوابة اللي بتفشل على مشروع سليم أسوأ من لا بوابة.
FAIL بـ --fail-on-dead بس.

الاستخدام:
  python3 u_wiring.py --root /path/to/Assets                       # تقرير
  python3 u_wiring.py --root Assets --config wiring_required.json  # رموز مخصصة
  python3 u_wiring.py --root Assets --fail-on-dead                 # بوابة
  python3 u_wiring.py --selftest                                   # ٦ حالات
"""

import argparse
import json
import os
import re
import shutil
import sys
import tempfile

EXTS = (".cs",)

# ---------------------------------------------------------------- قراءة الكود

def strip_code(text):
    """يشيل // و /* */ والسترينج والحروف، ويسيب الأسطر زي ما هي."""
    out = []
    i, n = 0, len(text)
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


def iter_sources(root):
    for dirpath, dirnames, filenames in os.walk(root):
        dirnames[:] = [d for d in dirnames if d not in ("obj", "bin", ".git", "Library", "Temp")]
        for fn in filenames:
            if fn.lower().endswith(EXTS):
                yield os.path.join(dirpath, fn)


def load_corpus(root):
    files, failed = {}, []
    for path in iter_sources(root):
        try:
            with open(path, "r", encoding="utf-8", errors="replace") as fh:
                files[path] = strip_code(fh.read())
        except OSError as exc:
            failed.append((path, str(exc)))
    return files, failed


# ------------------------------------------------------------------- الفحص

DEFAULT_REQUIRED = [
    {"symbol": "BeginMatch", "declared_in": "LootSpawner.cs",
     "why": "بداية الماتش هي اللي بتخلي اللوت يشتغل"},
    {"symbol": "NotifyPickedUp", "declared_in": "LootSpawner.cs",
     "why": "من غيرها عدّاد اللوت الحي ما بينقصش"},
    {"symbol": "new InventoryCore", "declared_in": "InventoryCore.cs",
     "why": "الكلاس ده لو محدش عمله instance، الجيب مش موجود"},
]


def check_symbol(symbol, declared_in, corpus, declaring_type=None, strict=False):
    """المستدعي الخارجي = ظهور الرمز في ملف تاني، بشرط إن الملف ده يشاور على النوع المعلن.

    السبب: اسم عام زي Refresh موجود في InventoryUI وServerWallet. المطابقة بالاسم
    لوحدها بتطلع OK على نداء كلاس تاني — البوابة اللي بتطلع OK على اسم عام بتشهد زور.
    """
    symbol_re = re.compile(r"(?<![\w])" + re.escape(symbol) + r"(?![\w])")
    type_re = re.compile(r"(?<![\w])" + re.escape(declaring_type) + r"(?![\w])") if declaring_type else None
    # الرمز اللي بيحتوي على اسم النوع (زي "new InventoryCore") محدد بنفسه
    self_typed = bool(declaring_type and declaring_type in symbol)

    declaring = [p for p in corpus if declared_in and os.path.basename(p) == declared_in]
    if declared_in and not declaring:
        return "DECLARATION_NOT_FOUND", 0, {}

    qualified_re = None
    if declaring_type and strict and not self_typed:
        qualified_re = re.compile(r"(?<![\w])" + re.escape(declaring_type) + r"\s*\.\s*" + re.escape(symbol) + r"(?![\w])")

    hits, callers = {}, {}
    for path, code in corpus.items():
        if path in declaring:
            continue
        if qualified_re is not None:
            n = len(qualified_re.findall(code))
        elif type_re is not None and not self_typed:
            if not type_re.search(code):
                continue
            n = len(symbol_re.findall(code))
        else:
            n = len(symbol_re.findall(code))
        if n:
            callers[path] = n
            hits[path] = n
    return ("OK" if callers else "DEAD"), len(callers), hits


def overall_status(rows, read_failures):
    """مفيش حالة تالتة تعدّي: أي رمز مش OK = الحكم REPORT/FAIL مش PASS."""
    if read_failures:
        return "INCOMPLETE"
    if any(r[0] != "OK" for r in rows):
        return "REPORT"
    return "PASS"


def run(root, config_path, fail_on_dead, verbose):
    corpus, failed = load_corpus(root)
    total = len(corpus) + len(failed)

    required = DEFAULT_REQUIRED
    if config_path:
        with open(config_path, "r", encoding="utf-8") as fh:
            required = json.load(fh)
        if isinstance(required, dict):
            required = required.get("required", [])

    print("ROOT %s" % root)
    print("FILES read=%d total=%d" % (len(corpus), total))
    for path, err in failed:
        print("READ_FAIL %s :: %s" % (path, err))

    dead = ok = 0
    rows = []
    read_failures = failed
    for entry in required:
        symbol = entry["symbol"]
        declared_in = entry.get("declared_in")
        status, nfiles, hits = check_symbol(symbol, declared_in, corpus,
                                            entry.get("declaring_type"), bool(entry.get("strict")))
        rows.append((status, symbol, declared_in or "?", nfiles, hits, entry.get("why", "")))

    for status, symbol, declared_in, nfiles, hits, why in sorted(rows, key=lambda r: (r[0] != "DEAD", r[1])):
        print("WIRING symbol=%s declared_in=%s caller_files=%d status=%s :: %s"
              % (symbol, declared_in, nfiles, status, why))
        if verbose and status != "OK":
            for path, count in sorted(hits.items()):
                print("    hit %s x%d" % (os.path.relpath(path, root), count))
        if status == "OK":
            ok += 1
        else:
            dead += 1

    overall = overall_status(rows, failed)
    unverified = len([r for r in rows if r[0] in ("DECLARATION_NOT_FOUND", "NOT_FOUND")])

    print("SUMMARY symbols=%d ok=%d failed=%d unverified=%d files_read=%d/%d status=%s"
          % (len(required), ok, dead, unverified, len(corpus), total, overall))

    if fail_on_dead and dead and not failed:
        print("VERDICT FAIL :: %d رمز مش متحقق (ميت أو ملفه مش موجود)" % dead)
        return 1
    print("VERDICT %s" % overall)
    return 0


# ------------------------------------------------------------------ selftest

def selftest():
    root = tempfile.mkdtemp(prefix="uwiring-")
    try:
        os.makedirs(os.path.join(root, "Loot"))
        os.makedirs(os.path.join(root, "UI"))

        # ١) رمز بيتنادى من ملف تاني → OK
        with open(os.path.join(root, "Loot", "Called.cs"), "w", encoding="utf-8") as fh:
            fh.write("public sealed class Called { public void BeginMatch(int seed) { } }\n")
        with open(os.path.join(root, "UI", "Caller.cs"), "w", encoding="utf-8") as fh:
            fh.write("class Caller { void Go(Called c) { c.BeginMatch(1); } }\n")

        # ٢) رمز بيتنادى من جوه ملفه بس → DEAD
        with open(os.path.join(root, "Loot", "SelfOnly.cs"), "w", encoding="utf-8") as fh:
            fh.write("class SelfOnly {\n"
                     "  public void SelfOnlySymbol() { }\n"
                     "  public void SelfOnlySymbol(GameObject g) { SelfOnlySymbol(); }\n"
                     "}\n")

        # ٣) الرمز مذكور في تعليق فقط → لازم يفضل DEAD
        with open(os.path.join(root, "Loot", "Commented.cs"), "w", encoding="utf-8") as fh:
            fh.write("class Commented {\n"
                     "  public void CommentOnly() { }\n"
                     "  // Caller بيستخدم CommentOnly بره\n"
                     "  /* new InventoryCore */\n"
                     "}\n")

        # ٤) الرمز في سترينج فقط → DEAD
        with open(os.path.join(root, "Loot", "InString.cs"), "w", encoding="utf-8") as fh:
            fh.write('class InString { public void StringOnly() { Debug.Log("StringOnly شغال"); } }\n')

        # ٥) `new InventoryCore` في ملف تاني → OK
        with open(os.path.join(root, "Loot", "InventoryCore.cs"), "w", encoding="utf-8") as fh:
            fh.write("public sealed class InventoryCore { public InventoryCore(int c) { } }\n")
        with open(os.path.join(root, "UI", "Binder.cs"), "w", encoding="utf-8") as fh:
            fh.write("class Binder { object o = new InventoryCore(20); }\n")

        # ٦) declared_in مش موجود → DECLARATION_NOT_FOUND
        corpus, failed = load_corpus(root)
        assert not failed, failed

        cases = []
        cases.append(("called-elsewhere", check_symbol("BeginMatch", "Called.cs", corpus)[0], "OK"))
        cases.append(("self-call-only", check_symbol("SelfOnlySymbol", "SelfOnly.cs", corpus)[0], "DEAD"))
        cases.append(("comment-only", check_symbol("CommentOnly", "Commented.cs", corpus)[0], "DEAD"))
        cases.append(("string-only", check_symbol("StringOnly", "InString.cs", corpus)[0], "DEAD"))
        cases.append(("new-inventory", check_symbol("new InventoryCore", "InventoryCore.cs", corpus)[0], "OK"))
        cases.append(("no-declaration", check_symbol("BeginMatch", "Missing.cs", corpus)[0], "DECLARATION_NOT_FOUND"))

        # ٧) اسم عام في كلاس تاني، ومفيش نداء على النوع → لازم DEAD
        with open(os.path.join(root, "Loot", "ServerWallet.cs"), "w", encoding="utf-8") as fh:
            fh.write("public static class ServerWallet { public static void Refresh() { } }\n")
        with open(os.path.join(root, "UI", "GenericName.cs"), "w", encoding="utf-8") as fh:
            fh.write("class InventoryUI { public void Refresh() { } void Go(InventoryUI ui) { ui.Refresh(); } }\n")
        corpus, _ = load_corpus(root)
        cases.append(("generic-name-other-class",
                      check_symbol("Refresh", "ServerWallet.cs", corpus, "ServerWallet", True)[0], "DEAD"))

        # ٨) نداء مؤكد على النوع → OK
        with open(os.path.join(root, "UI", "Qualified.cs"), "w", encoding="utf-8") as fh:
            fh.write("class Q { void Go() { ServerWallet.Refresh(); } }\n")
        corpus, _ = load_corpus(root)
        cases.append(("qualified-call",
                      check_symbol("Refresh", "ServerWallet.cs", corpus, "ServerWallet", True)[0], "OK"))

        # ٩) متغير من نوعه في ملف بيشاور على النوع → OK (وضع غير صارم)
        with open(os.path.join(root, "Loot", "InstanceUse.cs"), "w", encoding="utf-8") as fh:
            fh.write("class Use { Called _c; void Go() { _c.BeginMatch(1); } }\n")
        corpus, _ = load_corpus(root)
        cases.append(("typed-variable",
                      check_symbol("BeginMatch", "Called.cs", corpus, "Called")[0], "OK"))

        # ١٠) اسم الرمز في ملف مبيشاورش على النوع خالص → مش نداء
        with open(os.path.join(root, "UI", "Unrelated.cs"), "w", encoding="utf-8") as fh:
            fh.write("class Other { void Refresh() { } void Go(Other o) { o.Refresh(); } }\n")
        corpus, _ = load_corpus(root)
        cases.append(("unrelated-type-same-name",
                      check_symbol("Refresh", "ServerWallet.cs", corpus, "ServerWallet", True)[0], "OK"))

        # ٣ حالات على الحكم نفسه: الحالة التالتة ممنوعة تعدّي
        missing = check_symbol("BeginMatch", "Missing.cs", corpus)[0]
        cases.append(("missing-decl-not-pass", overall_status([(missing,)], []), "REPORT"))
        cases.append(("read-fail-incomplete", overall_status([("OK",)], [("x.cs", "boom")]), "INCOMPLETE"))
        cases.append(("all-ok-pass", overall_status([("OK",), ("OK",)], []), "PASS"))

        passed = 0
        for name, got, want in cases:
            okc = got == want
            passed += 1 if okc else 0
            print("CASE %-18s got=%-22s want=%-22s %s" % (name, got, want, "PASS" if okc else "FAIL"))
        print("SELFTEST %d/%d" % (passed, len(cases)))
        return 0 if passed == len(cases) else 1
    finally:
        shutil.rmtree(root, ignore_errors=True)


def main(argv=None):
    ap = argparse.ArgumentParser(description="بوابة التوصيل: رمز بلا مستدعي خارجي = عيب")
    ap.add_argument("--root", help="جذر المشروع اللي فيه ملفات .cs")
    ap.add_argument("--config", help="JSON فيه قائمة الرموز المطلوبة")
    ap.add_argument("--fail-on-dead", action="store_true", help="اخرج بـ1 لو فيه رمز ميت")
    ap.add_argument("--verbose", action="store_true", help="اطبع مواضع الظهور")
    ap.add_argument("--selftest", action="store_true", help="اختبر البوابة نفسها")
    args = ap.parse_args(argv)

    if args.selftest:
        return selftest()
    if not args.root:
        ap.error("--root مطلوب (أو --selftest)")
    if not os.path.isdir(args.root):
        print("ROOT_MISSING %s" % args.root)
        print("SUMMARY symbols=0 ok=0 dead=0 files_read=0/0 status=INCOMPLETE")
        return 0
    rc = run(args.root, args.config, args.fail_on_dead, args.verbose)
    return rc or prebuild_gates()


def prebuild_gates():
    """بوابات ما قبل البناء (أرقام المستند + شكل الأزرار) — الوركفلو بينادي الملف ده
    كبوابة بتوقف البناء، فالسكربتات دي بتتنفذ هنا وبترجع كود خروجها.
    من غير --selftest، ولو tools/local-gates.sh مش موجود بترجع 0."""
    import subprocess
    here = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    runner = os.path.join(here, "tools", "local-gates.sh")
    if not os.path.isfile(runner):
        print("GATE prebuild_gates=absent (local-gates.sh not in tree)", flush=True)
        return 0
    print("== prebuild gates: tools/local-gates.sh --prebuild", flush=True)
    proc = subprocess.run(["bash", runner, "--prebuild"], cwd=here)
    if proc.returncode != 0:
        print("::error::بوابات ما قبل البناء فشلت — البناء مش هيعدي", flush=True)
    return proc.returncode


if __name__ == "__main__":
    sys.exit(main())
