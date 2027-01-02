#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""بوابة سكربتات الوركفلو — عيب #٧٣.

كل بلوك `run:` في أي وركفلو بيتستخرج ويتعمله `bash -n`.
التنصيص المكسور (زي 'x' جوه bash -c '...') بيتقفل بدري ويخرّب السكربت كله،
والنتيجة exit 2 مش error CS — وده اللي ضيّع رن كامل.

الاستخدام: python3 gate/u_yaml_shell.py --dir .github/workflows
"""
import argparse, os, re, subprocess, sys, tempfile

def blocks(path):
    """بيستخرج كل بلوك run: من ملف YAML بدون مكتبة خارجية."""
    lines = open(path, encoding="utf-8").read().split("\n")
    out, i = [], 0
    while i < len(lines):
        l = lines[i]
        s = l.strip()
        if s.startswith("run: |") or s.startswith("run: >") or s.startswith("run: |-"):
            indent = len(l) - len(l.lstrip())
            body, j = [], i + 1
            while j < len(lines):
                nxt = lines[j]
                if nxt.strip() == "":
                    body.append(""); j += 1; continue
                if (len(nxt) - len(nxt.lstrip())) <= indent:
                    break
                body.append(nxt); j += 1
            # شيل الـindent المشترك
            nonempty = [b for b in body if b.strip()]
            cut = min((len(b) - len(b.lstrip())) for b in nonempty) if nonempty else 0
            out.append((i + 1, "\n".join(b[cut:] if len(b) >= cut else b for b in body)))
            i = j; continue
        if s.startswith("run: ") and not s.startswith("run: |"):
            out.append((i + 1, s[5:]))
        i += 1
    return out

QUOTED_C = re.compile(r"bash\s+-c\s+'")


def nested_quote_errors(body):
    """عيب #٧٣: تنصيص مفرد جوه bash -c '...'.
    بنستخرج حمولة كل bash -c '...' وبنعمل عليها bash -n.
    لو التنصيص اتقفل بدري، الحمولة تبقى ناقصة وbash -n بيقول unexpected EOF —
    وده نفس اللي حصل في الرن 53236017585."""
    import tempfile
    bad = []
    i = 0
    n = len(body)
    while True:
        m = QUOTED_C.search(body, i)
        if not m:
            break
        j = m.end()
        line_no = body.count("\n", 0, j) + 1
        buf = []
        closed = False
        while j < n:
            if body.startswith("'\\''", j):
                buf.append("'"); j += 4; continue
            if body[j] == "'":
                closed = True; j += 1; break
            buf.append(body[j]); j += 1
        payload = "".join(buf)
        if not closed:
            bad.append((line_no, "bash -c ' من غير قفل"))
            break
        if payload.strip():
            with tempfile.NamedTemporaryFile("w", suffix=".sh", delete=False, encoding="utf-8") as t:
                t.write(payload); tmp = t.name
            r = subprocess.run(["bash", "-n", tmp], capture_output=True, text=True)
            os.unlink(tmp)
            if r.returncode != 0:
                msg = (r.stderr or "").strip().split("\n")[-1]
                bad.append((line_no, "حمولة bash -c مكسورة: " + msg))
        i = j
    return bad


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--dir", default=".github/workflows")
    a = ap.parse_args()

    files = [os.path.join(a.dir, f) for f in sorted(os.listdir(a.dir))
             if f.endswith((".yml", ".yaml"))]
    total = bad = 0
    for f in files:
        for lineno, body in blocks(f):
            if not body.strip():
                continue
            total += 1
            with tempfile.NamedTemporaryFile("w", suffix=".sh", delete=False, encoding="utf-8") as t:
                t.write(body); tmp = t.name
            r = subprocess.run(["bash", "-n", tmp], capture_output=True, text=True)
            os.unlink(tmp)
            for ln, text in nested_quote_errors(body):
                bad += 1
                print(f"GATE yaml_shell file={f} line={lineno + ln} status=FAIL kind=nested_quote")
                print(f"  {text[:160]}")
                print(f"::error::تنصيص مفرد جوه bash -c في {f} سطر {lineno + ln}")
            if r.returncode != 0:
                bad += 1
                msg = (r.stderr or "").strip().split("\n")[-1]
                print(f"GATE yaml_shell file={f} line={lineno} status=FAIL")
                print(f"  {msg}")
                print(f"::error::تنصيص أو صيغة مكسورة في {f} سطر {lineno}: {msg}")
    print(f"GATE yaml_shell blocks={total} bad={bad}")
    return 1 if bad else 0

if __name__ == "__main__":
    sys.exit(main())
