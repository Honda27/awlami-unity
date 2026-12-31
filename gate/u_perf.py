#!/usr/bin/env python3
"""U-PERF-1 (Unity) · قراءة تقرير أداء من ProfilerRecorder وفرض الحدود.
التقرير المتوقع: JSON فيه {"fps_avg","draw_calls","objects","frames","frames_under_30"}.
الحدود: draws<=800 · objects<=30000 · fps>=30 · slow<=5%.
الاستخدام: python3 gate/u_perf.py --file report.json
"""
import sys, json, re

def main():
    a = sys.argv[1:]
    if "--file" not in a:
        print("U_PERF_GATE FAIL reason=no_report"); return 2
    raw = open(a[a.index("--file") + 1], encoding="utf-8", errors="replace").read()
    m = re.search(r"(\{.*\})", raw, re.S)
    if not m:
        print("U_PERF_GATE FAIL reason=no_json read_bytes=%d" % len(raw)); return 2
    try:
        d = json.loads(m.group(1))
    except json.JSONDecodeError as e:
        print("U_PERF_GATE FAIL reason=bad_json %s" % e); return 2
    draws = d.get("draw_calls", d.get("draws")); objs = d.get("objects")
    fps = d.get("fps_avg"); frames = d.get("frames"); slow = d.get("frames_under_30")
    slow_pct = (slow / frames * 100.0) if (slow is not None and frames) else None
    fails = []
    if draws is None: fails.append("draws_missing")
    elif draws > 800: fails.append("draws>800")
    elif draws == 0 and fps: fails.append("draws=0_but_rendering")
    if objs is not None and objs > 30000: fails.append("objects>30000")
    if fps is not None and fps < 30: fails.append("fps<30")
    if slow_pct is not None and slow_pct > 5: fails.append("slow_pct>5")
    print("U_PERF_GATE draws=%s objects=%s fps_avg=%s slow_pct=%s status=%s fails=%s"
          % (draws, objs, fps, ("%.1f" % slow_pct) if slow_pct is not None else "n/a",
             "PASS" if not fails else "FAIL", ",".join(fails) or "-"))
    return 0 if not fails else 1

if __name__ == "__main__":
    sys.exit(main())
