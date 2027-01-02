#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""يبني build/farm-status.json و build/farm.html من ردود GitHub API.
الاستخدام: python3 ci/farm_status.py --jobs build/jobs.json --arts build/arts.json \
             --repo OWNER/REPO --run RUN_ID --sha SHA --artifacts-dir build/artifacts
"""
import argparse, glob, json, os


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--jobs", default="build/jobs.json")
    ap.add_argument("--arts", default="build/arts.json")
    ap.add_argument("--repo", default="")
    ap.add_argument("--run", default="")
    ap.add_argument("--sha", default="")
    ap.add_argument("--artifacts-dir", default="build/artifacts")
    ap.add_argument("--out", default="build")
    a = ap.parse_args()

    def load(p):
        try:
            return json.load(open(p, encoding="utf-8"))
        except Exception:
            return {}

    jobs = load(a.jobs).get("jobs", []) or []
    arts = load(a.arts).get("artifacts", []) or []

    apks = []
    for p in sorted(glob.glob(os.path.join(a.artifacts_dir, "**", "*.apk"), recursive=True)):
        apks.append({"file": os.path.basename(p), "bytes": os.path.getsize(p)})

    rows = []
    for j in jobs:
        name = j.get("name") or ""
        if name == "farm-status":
            continue
        steps = j.get("steps") or []
        bad = [s for s in steps if s.get("conclusion") == "failure"]
        rows.append({
            "job": name,
            "status": j.get("status"),
            "conclusion": j.get("conclusion"),
            "failed_step": bad[0].get("name") if bad else None,
            "exit_code": "1" if bad else ("0" if j.get("conclusion") == "success" else None),
            "started_at": j.get("started_at"),
            "completed_at": j.get("completed_at"),
        })

    out = {
        "repo": a.repo,
        "run_id": a.run,
        "sha": (a.sha or "")[:7],
        "jobs": rows,
        "artifacts": [{"name": x.get("name"), "bytes": x.get("size_in_bytes")} for x in arts],
        "apks": apks,
        "apk_count": len(apks),
        "apk_bytes": sum(x["bytes"] for x in apks),
    }
    os.makedirs(a.out, exist_ok=True)
    with open(os.path.join(a.out, "farm-status.json"), "w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=2)

    color = {"success": "#1a7f37", "failure": "#c1121f", "skipped": "#6e7681",
             "cancelled": "#6e7681", "in_progress": "#9a6700", "queued": "#9a6700"}
    trs = []
    for r in rows:
        c = r["conclusion"] or r["status"] or "—"
        trs.append(
            "<tr><td class='j'>%s</td><td><span class='s' style='background:%s'>%s</span></td>"
            "<td class='m'>%s</td></tr>" % (
                r["job"], color.get(c, "#9a6700"), c, r["failed_step"] or "—"))
    apk_li = "".join("<li>%s — <b>%s</b> بايت</li>" % (x["file"], format(x["bytes"], ","))
                     for x in apks) or "<li>مفيش APK</li>"
    art_li = "".join("<li>%s — %s بايت</li>" % (x["name"], format(x["bytes"] or 0, ","))
                     for x in out["artifacts"]) or "<li>مفيش</li>"

    html = """<!doctype html><html lang="ar" dir="rtl"><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>مزرعة البناء — {sha}</title>
<style>
body{{margin:0;background:#0e1116;color:#e6edf3;font:15px/1.55 -apple-system,system-ui,"Segoe UI",Tahoma,sans-serif;padding:16px}}
h1{{font-size:19px;margin:0 0 4px}}
.sub{{color:#9aa7b4;font-size:13px;margin-bottom:14px;word-break:break-all}}
.k{{display:flex;gap:10px;margin-bottom:16px;flex-wrap:wrap}}
.k div{{background:#161b22;border:1px solid #26303a;border-radius:10px;padding:10px 14px;flex:1;min-width:100px}}
.k b{{display:block;font-size:20px;margin-top:2px}}
table{{width:100%;border-collapse:collapse;background:#161b22;border:1px solid #26303a;border-radius:10px;overflow:hidden}}
td{{padding:10px;border-bottom:1px solid #26303a;font-size:14px;vertical-align:top}}
tr:last-child td{{border-bottom:0}}
.j{{font-weight:600}}
.s{{color:#fff;border-radius:6px;padding:2px 8px;font-size:12px;white-space:nowrap}}
.m{{color:#9aa7b4;font-size:12px}}
h2{{font-size:15px;margin:18px 0 6px;color:#9aa7b4}}
ul{{padding-inline-start:18px;margin:8px 0;font-size:14px}}
</style>
<h1>مزرعة البناء</h1>
<div class="sub">{repo} · كوميت {sha} · رن {run}</div>
<div class="k"><div>وظائف<b>{njobs}</b></div><div>APK<b>{napk}</b></div><div>حجم APK<b>{size}</b></div></div>
<table>{rows}</table>
<h2>الـAPK</h2><ul>{apks}</ul>
<h2>الأرتيفاكتس</h2><ul>{arts}</ul>
<script>window.FARM={data};</script>
</html>""".format(
        sha=out["sha"], repo=out["repo"], run=out["run_id"], njobs=len(rows),
        napk=out["apk_count"], size=format(out["apk_bytes"], ","),
        rows="".join(trs), apks=apk_li, arts=art_li,
        data=json.dumps(out, ensure_ascii=False))

    with open(os.path.join(a.out, "farm.html"), "w", encoding="utf-8") as f:
        f.write(html)
    print("farm-status.json jobs=%d apks=%d bytes=%d html=%d" % (
        len(rows), out["apk_count"], out["apk_bytes"], len(html)))


if __name__ == "__main__":
    main()
