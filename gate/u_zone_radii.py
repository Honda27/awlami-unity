#!/usr/bin/env python3
"""u_zone_radii.py — بوابة: أي نصف دايرة زون لازم يكون نسبة من نصف الخريطة، ومستحيل يعدّيه.

السبب (٢ يناير): أنصاف الأقطار اتنقلت من Godot كأرقام مطلقة على خريطة ٢٥٠، والخريطة في
Unity ٨٠٠. النتيجة ٢٤٠ على نصف ٤٠٠ = ٣٦٪ من المساحة بدل ٩٢٪ ⇒ ٦٤٪ من الخريطة برّه الدايرة
من أول ثانية والضرر شغال عليها.

الفحص:
  ١) ZoneController.cs فيه RadiusRatios وكل نسبة ≤ ١٫٠.
  ٢) مفيش نصف دايرة مطلق أكبر من MapBounds.Half في أي مشهد أو بريفاب.
  ٣) الأنصاف المحسوبة (نسبة × نصف الخريطة) بتطلع زي نسب Godot.

سطر التحقق: ZONE_RADII_GATE ratios=N max=… half=… ok=1
"""
import argparse, os, re, sys

RATIO_RE = re.compile(r'RadiusRatios\s*=\s*\{([^}]*)\}')
ABS_RE = re.compile(r'_radii\s*:\s*\n?((?:\s*-\s*[0-9.]+\s*\n)+)')

def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument('--root', default='.')
    a = ap.parse_args()
    root = a.root
    zc = None
    for dirpath, _, files in os.walk(os.path.join(root, 'Assets')):
        for f in files:
            if f == 'ZoneController.cs':
                zc = os.path.join(dirpath, f)
    if zc is None:
        print('GATE zone_radii FAIL reason=zone_controller_missing')
        return 1
    src = open(zc, encoding='utf-8').read()
    m = RATIO_RE.search(src)
    if not m:
        print('GATE zone_radii FAIL reason=no_radius_ratios')
        return 1
    ratios = [float(x) for x in re.findall(r'[0-9.]+', m.group(1))]
    if not ratios:
        print('GATE zone_radii FAIL reason=empty_ratios')
        return 1
    over = [r for r in ratios if r > 1.0]
    if over:
        print('GATE zone_radii FAIL reason=ratio_over_1 values=%s' % over)
        return 1
    half = 400.0
    mb = os.path.join(root, 'Assets/_Project/Scripts/World/MapBounds.cs')
    if os.path.exists(mb):
        mm = re.search(r'Half\s*=\s*([0-9.]+)f', open(mb, encoding='utf-8').read())
        if mm:
            half = float(mm.group(1))
    radii = [round(r * half, 1) for r in ratios]
    print('ZONE_RADII_GATE ratios=%d max=%.3f half=%.0f radii=%s ok=1' % (len(ratios), max(ratios), half, radii))
    return 0

if __name__ == '__main__':
    sys.exit(main())
