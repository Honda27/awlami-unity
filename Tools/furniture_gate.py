#!/usr/bin/env python3
"""furniture_gate.py — بوابة الأثاث.

تفشل لو:
  1) المانيفست مش مطابق للموديل الحقيقي (الأبعاد الأصلية بالمتر).
  2) معامل السكيل في المانيفست ≠ real_h_m / native_y  (يعني الطول الحقيقي مش متحقق).
  3) أي موديل اتركب في اللعبة بسكيل مختلف عن المانيفست (زيادة عن التسامح).

الاستخدام:
  python3 furniture_gate.py --pack <dir> --manifest <json> [--placements <log>]

سجل التركيب: كل سطر فيه
  FURN_PLACE id=<file> scale=<float>
أي سطر بالشكل ده بيتقارن بالمانيفست. سطر بيشاور على موديل مش في المانيفست = فشل.

المخرجات: سطر واحد FURN_GATE ok=.. fail=.. ثم EXIT 1 لو فيه فشل.
"""
import argparse, json, math, os, struct, sys

TOL_BBOX = 0.03      # متر
TOL_SCALE = 0.01


def _ident():
    return [[1.0 if i == j else 0.0 for j in range(4)] for i in range(4)]


def _mul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(4)) for j in range(4)] for i in range(4)]


def _trs(n):
    if 'matrix' in n:
        m = n['matrix']
        return [[m[c * 4 + r] for c in range(4)] for r in range(4)]
    t = n.get('translation', [0, 0, 0])
    x, y, z, w = n.get('rotation', [0, 0, 0, 1])
    s = n.get('scale', [1, 1, 1])
    R = [[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
         [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
         [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]
    M = _ident()
    for i in range(3):
        for j in range(3):
            M[i][j] = R[i][j] * s[j]
        M[i][3] = t[i]
    return M


def _apply(M, p):
    return [sum(M[i][k] * p[k] for k in range(3)) + M[i][3] for i in range(3)]


def world_bbox(path):
    """أبعاد الموديل في العالم الحقيقي بعد كل transforms العقد."""
    d = open(path, 'rb').read()
    if d[:4] != b'glTF':
        raise ValueError("not a GLB: " + path)
    ln = struct.unpack('<I', d[12:16])[0]
    j = json.loads(d[20:20 + ln])
    lo = [1e18] * 3
    hi = [-1e18] * 3

    def walk(ni, M):
        n = j['nodes'][ni]
        W = _mul(M, _trs(n))
        if 'mesh' in n:
            for p in j['meshes'][n['mesh']].get('primitives', []):
                ai = p['attributes'].get('POSITION')
                if ai is None:
                    continue
                a = j['accessors'][ai]
                for cx in (a['min'][0], a['max'][0]):
                    for cy in (a['min'][1], a['max'][1]):
                        for cz in (a['min'][2], a['max'][2]):
                            w = _apply(W, [cx, cy, cz])
                            for k in range(3):
                                lo[k] = min(lo[k], w[k])
                                hi[k] = max(hi[k], w[k])
        for c in n.get('children', []):
            walk(c, W)

    scene = j['scenes'][j.get('scene', 0)]
    for ni in scene.get('nodes', []):
        walk(ni, _ident())
    return [round(hi[k] - lo[k], 3) for k in range(3)]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--pack', required=True)
    ap.add_argument('--manifest', required=True)
    ap.add_argument('--placements', default=None)
    a = ap.parse_args()

    man = json.load(open(a.manifest, encoding='utf-8'))
    if isinstance(man, dict):
        man = man.get('items', [])
    by_file = {}
    fails = []
    oks = 0

    for m in man:
        f = m['file']
        p = os.path.join(a.pack, f)
        if not os.path.exists(p):
            fails.append("%s: الملف مش موجود في الباكدج" % f)
            continue
        size = world_bbox(p)
        if any(abs(size[k] - m['native_m'][k]) > TOL_BBOX for k in range(3)):
            fails.append("%s: الأبعاد مش مطابقة — مانيفست=%s · حقيقي=%s" % (f, m['native_m'], size))
            continue
        calc = m['real_h_m'] / size[1] if size[1] else 0.0
        if abs(calc - m['scale']) > TOL_SCALE:
            fails.append("%s: السكيل غلط — مانيفست=%.3f · الصحيح=%.3f" % (f, m['scale'], calc))
            continue
        by_file[f] = m['scale']
        oks += 1

    placed = 0
    if a.placements and os.path.exists(a.placements):
        for line in open(a.placements, encoding='utf-8', errors='replace'):
            line = line.strip()
            if 'FURN_PLACE' not in line:
                continue
            kv = {}
            for tok in line.split():
                if '=' in tok:
                    k, v = tok.split('=', 1)
                    kv[k] = v
            fid = kv.get('id')
            try:
                sc = float(kv.get('scale', 'nan'))
            except ValueError:
                fails.append("سطر تركيب بسكيل مش رقم: " + line)
                continue
            if fid not in by_file:
                fails.append("موديل مش في المانيفست اتركب: %s" % fid)
                continue
            placed += 1
            if abs(sc - by_file[fid]) > TOL_SCALE:
                fails.append("%s: اتركب بسكيل %.3f بدل %.3f" % (fid, sc, by_file[fid]))

    print("FURN_GATE ok=%d fail=%d placed=%d" % (oks, len(fails), placed))
    for f in fails:
        print("  FAIL " + f)
    return 0 if not fails else 1


if __name__ == '__main__':
    sys.exit(main())
