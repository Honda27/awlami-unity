#!/usr/bin/env python3
"""Cut the battle-royale patch down to what the repo does NOT already have.

Why: adding a type that already exists (same namespace + same name) is CS0101 and breaks the build.
This compares our pack against the repo on disk, keeps only genuinely new types/files, and writes
a patch that cannot collide.

Usage (from the repo root):
    python3 cut_patch.py --repo . --pack ./battle-royale-pack --out battle-royale-new-only.patch
"""
import argparse, hashlib, os, re, sys

TYPE_RE = re.compile(
    r'\b(?:public|internal)\s+(?:sealed\s+|abstract\s+|static\s+|partial\s+|readonly\s+)*'
    r'(class|struct|interface|enum)\s+([A-Za-z_]\w*)')
NS_RE = re.compile(r'\bnamespace\s+([A-Za-z_][\w\.]*)')


def scan_cs(path):
    """Return {(namespace, typeName)} declared in one C# file."""
    try:
        src = open(path, encoding='utf-8-sig', errors='replace').read()
    except OSError:
        return set()
    ns = NS_RE.search(src)
    namespace = ns.group(1) if ns else ''
    return {(namespace, m.group(2)) for m in TYPE_RE.finditer(src)}


def scan_tree(root):
    types = {}
    for dp, dn, fn in os.walk(root):
        dn[:] = [d for d in dn if d not in ('.git', 'Library', 'Temp', 'obj', '__pycache__')]
        for n in fn:
            if not n.endswith('.cs'):
                continue
            p = os.path.join(dp, n)
            for t in scan_cs(p):
                types.setdefault(t, p)
    return types


def blob_hash(data):
    h = hashlib.sha1()
    h.update(b"blob %d\0" % len(data))
    h.update(data)
    return h.hexdigest()[:7]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--repo', required=True, help='repo root (contains Assets/)')
    ap.add_argument('--pack', required=True, help='our pack root (contains Assets/Awlamy/BattleRoyale or modules/)')
    ap.add_argument('--out', default='battle-royale-new-only.patch')
    ap.add_argument('--report', default='COMPARE-REPORT.md')
    args = ap.parse_args()

    repo_types = scan_tree(args.repo)
    print(f"types already in the repo: {len(repo_types)}")

    pack_files = []
    pack_root = args.pack
    for dp, dn, fn in os.walk(pack_root):
        dn[:] = [d for d in dn if d not in ('.git', '__pycache__')]
        for n in sorted(fn):
            if n.endswith('.meta') or n == '.DS_Store':
                continue          # Unity regenerates .meta on import; shipping foreign GUIDs breaks references
            p = os.path.join(dp, n)
            rel = os.path.relpath(p, pack_root)
            pack_files.append((p, rel))

    kept, skipped = [], []
    for path, rel in pack_files:
        dest = rel.replace('\\', '/')
        if dest.endswith('.cs'):
            declared = scan_cs(path)
            clashes = sorted(f"{ns+'.' if ns else ''}{t}" for (ns, t) in declared if (ns, t) in repo_types)
            if clashes:
                skipped.append((dest, clashes, [repo_types[(ns, t)] for (ns, t) in declared if (ns, t) in repo_types]))
                continue
        if os.path.exists(os.path.join(args.repo, dest)):
            skipped.append((dest, ['path exists'], [dest]))
            continue
        kept.append((path, dest))

    lines_out = []
    total = 0
    for path, dest in kept:
        raw = open(path, 'rb').read()
        text = raw.decode('utf-8', errors='surrogateescape')
        body = text.split('\n')
        if body and body[-1] == '':
            body = body[:-1]
        total += len(body)
        lines_out += [f"diff --git a/{dest} b/{dest}", "new file mode 100644",
                      f"index 0000000..{blob_hash(raw)}", "--- /dev/null", f"+++ b/{dest}",
                      f"@@ -0,0 +1,{len(body)} @@"] + ['+' + l for l in body]

    open(args.out, 'w', encoding='utf-8', errors='surrogateescape').write('\n'.join(lines_out) + '\n')

    with open(args.report, 'w', encoding='utf-8') as f:
        f.write("# Cut report\n\n")
        f.write(f"- repo types: **{len(repo_types)}**\n")
        f.write(f"- pack files: **{len(pack_files)}**\n")
        f.write(f"- kept (new): **{len(kept)}** files, {total} lines\n")
        f.write(f"- skipped (already in repo): **{len(skipped)}**\n\n")
        if skipped:
            f.write("## Skipped - already exists in the repo\n\n| pack file | clashing type(s) | existing file |\n|---|---|---|\n")
            for dest, clashes, where in skipped:
                f.write(f"| `{dest}` | {', '.join(clashes)} | `{where[0]}` |\n")

    print(f"kept: {len(kept)} files / {total} lines -> {args.out}")
    print(f"skipped (already exist): {len(skipped)}")
    for dest, clashes, where in skipped[:40]:
        print(f"  skip {dest}  ({', '.join(clashes[:3])})")
    return 0


if __name__ == '__main__':
    sys.exit(main())
