#!/usr/bin/env python3
"""register.py — يحدّث سجل العيوب بالأرقام: بيشغّل كل أداة قياس ويجمع الناتج في جدول + لقطة JSON.

الفكرة: السجل مش وثيقة بتتكتب بالإيد — أي حد بيشغّل الأمر ده على نسخة كاملة من الريبو بيطلع
نفس الجدول بالأرقام الجديدة، وبيقارنها باللقطة اللي قبلها فيقول اللي اتغيّر.

الاستخدام:
  python3 tools/register.py --root <clone> [--build-settings F] [--workflows DIR]
                            [--apk A] [--json out.json] [--baseline prev.json]

كل صف بيطلع: البند · الرقم · الحالة · الأمر اللي طلّعه.
الصف اللي مش قادر يتقاس بيطلع «مش مقيس» مع السبب — ممنوع يطلع صفر مكان مجهول.
"""
import json
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
SWEEP = os.path.join(HERE, "sweep.py")
SCAN = os.path.join(HERE, "register_scan.py")
GATE = os.path.join(os.path.dirname(HERE), "gate", "u_assets.py")


def run(cmd):
    p = subprocess.run([sys.executable] + cmd, capture_output=True, text=True)
    return (p.stdout or "") + (p.stderr or "")


def kv(text, key):
    m = re.search(r"\b%s=(\d+)" % re.escape(key), text)
    return int(m.group(1)) if m else None


def sweep_counts(root):
    out = run([SWEEP, "--root", root])
    rows = {}
    for line in out.splitlines():
        m = re.match(r"^(\w+) count=(\d+)", line)
        if m:
            rows[m.group(1)] = int(m.group(2))
    files = None
    m = re.search(r"SWEEP files=(\d+)", out)
    if m:
        files = int(m.group(1))
    return rows, files


def scan_counts(root, build_settings):
    cmd = [SCAN, "--root", root]
    if build_settings:
        cmd += ["--build-settings", build_settings]
    out = run(cmd)
    rows = {}
    for line in out.splitlines():
        m = re.match(r"^== (\w+) count=(\d+)", line)
        if m:
            rows[m.group(1)] = int(m.group(2))
    for key in ("SCENES_NOT_IN_BUILD", "EMPTY_SCENES", "UNUSED_ASSETS", "UNUSED_PREFABS",
                "NET_COMMANDS_NO_AUTHORITY", "NET_CLIENTRPC_NO_IDENTITY", "NETBEHAVIOUR_CLASSES"):
        if key in rows:
            continue
        m = re.search(r"^== %s count=(\d+)" % key, out, re.M)
        if m:
            rows[key] = int(m.group(1))
    m = re.search(r"== BUILD_SETTINGS entries=(\d+) disabled=(\d+)", out)
    if m:
        rows["BUILD_ENTRIES"], rows["BUILD_DISABLED"] = int(m.group(1)), int(m.group(2))
    m = re.search(r"files_total=(\d+)", out)
    rows["FILES"] = int(m.group(1)) if m else None
    return rows, out


def asset_gate(root):
    if not os.path.exists(GATE):
        return None
    out = run([GATE, "--root", root])
    first = out.splitlines()[0] if out.strip() else ""
    rows = {"_status": None}
    m = re.search(r"status=(\w+)", first)
    if m:
        rows["_status"] = m.group(1)
    for k in ("so_broken", "so_dead_guid", "lfs", "meta_missing", "meta_orphan",
              "scene_empty", "uncertain", "files_found", "files_read", "scenes_read"):
        rows[k] = kv(first, k)
    return rows


def workflows(dirpath):
    if not dirpath or not os.path.isdir(dirpath):
        return None
    files = [f for f in sorted(os.listdir(dirpath)) if f.endswith((".yml", ".yaml"))]
    blob = ""
    for f in files:
        with open(os.path.join(dirpath, f), encoding="utf-8", errors="replace") as fh:
            blob += fh.read()
    names = sorted(set(re.findall(r"GATE ([a-z_0-9]+)=", blob)))
    want = {"build_sha": "تطابق BUILD_SHA مع كوميت الريبو", "scene_list": "قائمة المشاهد المفعّلة"}
    missing = [w for w in want if ("GATE %s" % w) not in blob]
    if "warning CS" not in blob:
        missing.append("warning CS")
    return {"files": len(files), "gates": len(names), "names": names,
            "missing": missing, "lfs_continue": len(re.findall(r"failed_continue", blob))}


def apk_stats(apk):
    if not apk or not os.path.exists(apk):
        return None
    out = run([os.path.join(os.path.dirname(HERE), "gate", "a_apk.py"), "--apk", apk])
    rows = {}
    for k in ("ctex_files", "ctex_distinct", "dup_groups", "dup_bytes", "dup_pct", "apk_bytes"):
        v = kv(out, k)
        if v is not None:
            rows[k] = v
    return rows or None


def main():
    a = sys.argv[1:]
    def opt(n, d=None):
        return a[a.index(n) + 1] if n in a else d
    root = opt("--root", ".")
    bs = opt("--build-settings")
    if not bs:
        cand = os.path.join(root, "ProjectSettings", "EditorBuildSettings.asset")
        bs = cand if os.path.exists(cand) else None
    wf = opt("--workflows") or os.path.join(root, ".github", "workflows")
    apk = opt("--apk")

    sw, swept_files = sweep_counts(root)
    sc, scan_raw = scan_counts(root, bs)
    ag = asset_gate(root)
    wfc = workflows(wf)
    ak = apk_stats(apk)

    rows = []  # (key, label, value, command)

    def add(key, label, value, cmd, info=False):
        rows.append({"key": key, "label": label, "value": value, "command": cmd, "info": info})

    add("dup_type", "أسماء أنواع متعارضة", sw.get("dup_type"), "tools/sweep.py --only dup_type")
    add("dup_member", "أعضاء متعارضين", sw.get("dup_member"), "tools/sweep.py --only dup_member")
    add("missing_type", "نطاق/نوع مش موجود", sw.get("missing_type"), "tools/sweep.py --only missing_type")
    add("missing_ref", "مرجع مش موجود", sw.get("missing_ref"), "tools/sweep.py --only missing_ref")
    add("missing_meta", "‎.meta ناقص (ملفات)", sw.get("missing_meta"), "tools/sweep.py --only missing_meta")
    add("dup_guid", "GUID مكرر", sw.get("dup_guid"), "tools/sweep.py --only dup_guid")
    add("missing_script", "Missing Script — كل الملفات", sw.get("missing_script"), "tools/sweep.py --only missing_script")
    add("dead_code", "كود ميت", sw.get("dead_code"), "tools/sweep.py --only dead_code")
    add("name_compare", "مقارنة بالاسم", sw.get("name_compare"), "tools/sweep.py --only name_compare")
    add("null_deref", "مرجع مش متحقق (مرشّح)", sw.get("null_deref"), "tools/sweep.py --only null_deref")

    if ag:
        add("so_broken", "ScriptableObject بسكربت صفر", ag.get("so_broken"), "gate/u_assets.py")
        add("so_dead_guid", "ScriptableObject بجِيد ميت", ag.get("so_dead_guid"), "gate/u_assets.py")
        add("lfs", "أصول LFS بايتر", ag.get("lfs"), "gate/u_assets.py")
        add("meta_missing_dir", "مجلد بلا ‎.meta", ag.get("meta_missing"), "gate/u_assets.py")
        add("meta_orphan", "‎.meta يتيم", ag.get("meta_orphan"), "gate/u_assets.py")
        add("scene_empty", "مشهد بصفر GameObject", ag.get("scene_empty"), "gate/u_assets.py")
        add("scene_unread", "مشهد مش مقروء/باينري", ag.get("uncertain"), "gate/u_assets.py")

    add("unused_assets", "أصول مش مستخدمة (مرشّح)", sc.get("UNUSED_ASSETS"), "tools/register_scan.py")
    add("unused_prefabs", "بريفاب مش مستخدم (مرشّح)", sc.get("UNUSED_PREFABS"), "tools/register_scan.py")
    add("net_cmd_no_auth", "‎[Command] بلا فحص سلطة", sc.get("NET_COMMANDS_NO_AUTHORITY"), "tools/register_scan.py")
    add("net_rpc_no_id", "‎[ClientRpc] بلا هوية (مراجعة)", sc.get("NET_CLIENTRPC_NO_IDENTITY"), "tools/register_scan.py")
    if sc.get("BUILD_ENTRIES") is not None:
        add("scenes_not_in_build", "مشهد مش في البناء", sc.get("SCENES_NOT_IN_BUILD"),
            "grep 'path:.*\\.unity' ProjectSettings/EditorBuildSettings.asset")
        add("scenes_disabled", "مشهد معطّل في البناء", sc.get("BUILD_DISABLED"),
            "grep -B1 'path:.*\\.unity' ProjectSettings/EditorBuildSettings.asset")
    if wfc:
        add("gates_present", "بوابات موجودة في الوركفلو", wfc["gates"], "grep -ho 'GATE [a-z_0-9]*=' .github/workflows/*.yml | sort -u | wc -l", info=True)
        add("gates_missing", "بوابات ناقصة", len(wfc["missing"]), "قارن قائمة GATE باسمائها في الوركفلو")
        add("lfs_continue", "خطوات بتكمّل بعد فشل LFS", wfc["lfs_continue"], "grep -c failed_continue .github/workflows/*.yml")
    if ak:
        for k, label in (("ctex_files", "ملفات .ctex"), ("dup_groups", "مجموعات تكرار"),
                         ("dup_bytes", "بايت مكرر"), ("dup_pct", "نسبة التكرار")):
            if k in ak:
                add(k, label, ak[k], "gate/a_apk.py --apk")

    snapshot = {"root": os.path.abspath(root), "rows": rows,
                "coverage": {"files_swept": swept_files,
                             "files_found": (ag or {}).get("files_found"),
                             "files_read": (ag or {}).get("files_read"),
                             "scenes_read": (ag or {}).get("scenes_read"),
                             "asset_gate_status": (ag or {}).get("_status")},
                "workflow_missing": wfc["missing"] if wfc else None}

    print("| البند | الرقم | الحالة | الأمر اللي طلّعه |")
    print("|---|---|---|---|")
    for r in rows:
        v = r["value"]
        if v is None:
            val, st = "مش مقيس", "—"
        elif r.get("info"):
            val, st = str(v), "—"
        else:
            val, st = str(v), ("مقفول" if v == 0 else "مفتوح")
        print("| %s | **%s** | %s | `%s` |" % (r["label"], val, st, r["command"]))

    cov = snapshot["coverage"]
    print()
    print("COVERAGE files_swept=%s files_found=%s files_read=%s scenes_read=%s asset_gate=%s"
          % (cov["files_swept"], cov["files_found"], cov["files_read"],
             cov["scenes_read"], cov["asset_gate_status"]))
    if wfc:
        print("WORKFLOWS files=%d gates=%d missing=%s lfs_continue=%d"
              % (wfc["files"], wfc["gates"], ",".join(wfc["missing"]) or "-", wfc["lfs_continue"]))

    if opt("--json"):
        with open(opt("--json"), "w", encoding="utf-8") as fh:
            json.dump(snapshot, fh, ensure_ascii=False, indent=1)
        print("SNAPSHOT written=%s" % opt("--json"))

    base = opt("--baseline")
    if base and os.path.exists(base):
        with open(base, encoding="utf-8") as fh:
            old = json.load(fh)
        prev = {r["key"]: r["value"] for r in old.get("rows", [])}
        print()
        print("| البند | قبل | بعد | الفرق |")
        print("|---|---|---|---|")
        changed = 0
        for r in rows:
            k, v = r["key"], r["value"]
            o = prev.get(k)
            if o == v:
                continue
            changed += 1
            d = "—" if (o is None or v is None) else ("%+d" % (v - o))
            print("| %s | %s | %s | %s |" % (r["label"], "مش مقيس" if o is None else o,
                                             "مش مقيس" if v is None else v, d))
        print("DIFF changed=%d" % changed)
    return 0


if __name__ == "__main__":
    sys.exit(main())
