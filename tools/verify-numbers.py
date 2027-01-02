#!/usr/bin/env python3
# بوابة الأرقام المحسوبة لمرجع «فيزياء ورياضيات الكود».
# كل رقم محسوب في المستند بيتحسب هنا من جديد ويقارن بالمتوقع؛ أي فرق أكبر من ١٪ = FAIL وexit 1.
import math, sys

fails = []
total = 0
def check(name, expected, actual, tol=0.01):
    global total
    total += 1
    ok = abs(actual - expected) <= max(abs(expected) * tol, 1e-9)
    print(("OK   " if ok else "FAIL ") + f"{name:<26} expected={expected:<10} actual={round(actual,4)}")
    if not ok: fails.append(name)

# ── ألوان الواجهة: بتتقرا من DesignSystem.cs وبتتحاكم على معيار WCAG ──
import os, re, sys
# الجذر من مكان السكربت نفسه: tools/ جوه الريبو. المسار الثابت /workspace/awlami-unity
# كان بيشتغل جوه دوكر بس، وعلى الـrunner بيفشل بـFileNotFoundError (رن 53297549924، الخطوة ١٠).
ROOT = sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DS = os.path.join(ROOT, "Assets/_Project/Scripts/UI/Design/DesignSystem.cs")
src = open(DS, encoding="utf-8").read()
def hexof(name):
    m = re.search(name + r'\s*=\s*Hex\("([0-9A-Fa-f]{6})"\)', src)
    return m.group(1) if m else None

def lum(h):
    h = h.lstrip('#')
    r, g, b = (int(h[i:i+2], 16) / 255 for i in (0, 2, 4))
    f = lambda c: c / 12.92 if c <= 0.03928 else ((c + 0.055) / 1.055) ** 2.4
    return 0.2126 * f(r) + 0.7152 * f(g) + 0.0722 * f(b)
def contrast(a, b):
    la, lb = lum(a), lum(b)
    hi, lo = max(la, lb), min(la, lb)
    return (hi + 0.05) / (lo + 0.05)

def need(name, minimum):
    global total
    total += 1          # فحص تباين — بيطبع OK من مكان تاني، فلازم يتعدّ هنا كمان
    a, b = hexof(name), hexof("Bg")
    if not a or not b:
        print(f"FAIL {name:<22} مش موجود في DesignSystem.cs"); fails.append(name); return
    c = contrast(a, b)
    ok = c >= minimum
    print(("OK   " if ok else "FAIL ") + f"{name + '_on_bg':<22} #{a} = {c:.2f}:1  (المطلوب {minimum})")
    if not ok: fails.append(name)

for n in ("Text", "TextDim", "Primary", "PrimaryDim", "Danger", "Success", "Accent"):
    need(n, 4.5)
need("Outline", 3.0)

# ── الكاميرا: FOV ───────────────────────────────────────
def hfov(v, ar):
    return 2 * math.degrees(math.atan(math.tan(math.radians(v / 2)) * ar))
check("hfov_60_16x9", 91.5, hfov(60, 16 / 9))
check("hfov_60_19.5x9", 102.7, hfov(60, 19.5 / 9))
check("hfov_20_16x9", 34.8, hfov(20, 16 / 9))
check("zoom_60_over_20", 2.63, hfov(60, 16 / 9) / hfov(20, 16 / 9))

# ── القفزة ──────────────────────────────────────────────
def jump(g, h):
    v = math.sqrt(2 * g * h)
    return v, 2 * v / g
v0, air = jump(9.81, 1.2); check("jump_v0_g9.81_h1.2", 4.85, v0); check("jump_air_g9.81_h1.2", 0.99, air)
v0, air = jump(20.0, 1.2); check("jump_v0_g20_h1.2", 6.93, v0);  check("jump_air_g20_h1.2", 0.69, air)
v0, air = jump(9.81, 1.0); check("jump_air_pubg_1m", 0.90, air)
check("airtime_drop_pct", 30.0, (0.99 - 0.69) / 0.99 * 100, tol=0.02)

# ── الرصاص ──────────────────────────────────────────────
def drop(v, d, g=9.81):
    t = d / v
    return t, 0.5 * g * t * t
check("havoc_mps", 774.7, 30500 * 0.0254)
check("flatline_mps", 609.6, 24000 * 0.0254)
t, y = drop(774.7, 100); check("t_100m_ms", 129, t * 1000, tol=0.02); check("drop_100m_cm", 8.2, y * 100)
check("lead_100m_m", 0.98, 7.59 * t)
t, y = drop(774.7, 300); check("t_300m_ms", 387, t * 1000, tol=0.02); check("drop_300m_cm", 73.6, y * 100)
check("lead_300m_m", 2.94, 7.59 * t)
check("spread_50m_diameter", 1.31, 2 * 50 * math.tan(math.radians(1.5 / 2)))
check("spread_25m_diameter", 0.65, 2 * 25 * math.tan(math.radians(1.5 / 2)))

# ── TTK ─────────────────────────────────────────────────
def ttk(dmg, rpm, hp=100):
    n = math.ceil(hp / dmg)
    return (n - 1) * 60 / rpm
check("ttk_havoc", 0.357, ttk(20, 672))
check("ttk_r301", 0.444, ttk(15, 810))

# ── الغنائم مع الضمان ───────────────────────────────────
from functools import lru_cache
p = 0.03
@lru_cache(None)
def E(s, pity=20):
    return 1.0 if s >= pity - 1 else 1 + (1 - p) * E(s + 1)
check("loot_ev_no_pity", 33.33, 1 / p)
check("loot_ev_with_pity20", 15.21, E(0))
check("loot_p_legendary_20", 45.6, (1 - (1 - p) ** 20) * 100, tol=0.02)

# ── الشبكة ──────────────────────────────────────────────
check("net_send_interval_ms", 66.7, 1000 / 15)
check("net_lerp_tau_ms", 83.3, 1000 / 12)
check("net_total_lag_ms", 150.0, 1000 / 15 + 1000 / 12)
check("error_at_150ms_m", 1.14, 7.59 * 0.150)

# ── التباين والحلقة ─────────────────────────────────────
check("zone_initial_radius", 600, 800 * 0.75)
check("zone_initial_area_km2", 1.13, math.pi * 600 ** 2 / 1e6)

print()
# ٢ يناير ٢٠٢٧: عدّ الفحوص في المخرج — exit 0 لوحده مش شهادة
print(f"VERIFY_NUMBERS_CALC checks={total} ok={total-len(fails)} fail={len(fails)}")
if fails:
    print(f"GATE FAIL — {len(fails)} رقم مختلف: {', '.join(fails)}")
    sys.exit(1)
print("GATE PASS — كل الأرقام المحسوبة مطابقة للمستند")
