#!/usr/bin/env python3
"""register_scan.py — قياسات سجل العيوب (قراءة فقط، مشاهد يونيتي).

كل رقم بيطلع مع الأمر اللي طلّعه. بيغطي الفئات:
أصول (مستخدم/مش مستخدم · meta) · مشاهد (فاضي/في البناء) · شبكة (Command بلا سلطة ·
ClientRpc بلا هوية) · أداء (أوزان) · عدّ أساسي.

الاستخدام:
  python3 register_scan.py --root /tmp/mirror2 [--build-settings FILE]
"""
import os, re, sys, json, collections

SKIP = {".git", "Library", "Temp", "obj", "bin", "node_modules"}
TEXT_EXT = {".unity", ".prefab", ".asset", ".mat", ".controller", ".cs", ".json",
            ".anim", ".mask", ".renderTexture", ".playable", ".overrideController"}
ASSET_EXT = {".png", ".jpg", ".mat", ".anim", ".asset", ".fbx", ".mask",
             ".renderTexture", ".exr", ".ttf", ".controller", ".shadergraph", ".wav", ".mp3"}

def walk(root):
    out = []
    for dp, dns, fns in os.walk(root):
        dns[:] = [d for d in dns if d not in SKIP]
        for f in fns:
            out.append(os.path.join(dp, f))
    return out

def read(p, limit=4_000_000):
    try:
        with open(p, "rb") as fh:
            return fh.read(limit).decode("utf-8", "replace")
    except Exception:
        return ""


def in_comment(t, pos):
    """هل الموضع ده جوه تعليق؟ (سطر // أو بلوك /* */) — عشان [Command] مكتوب في تعليق مايتحسبش."""
    line_start = t.rfind("\n", 0, pos) + 1
    if t[line_start:pos].lstrip().startswith("//"):
        return True
    before = t[:pos]
    if before.rfind("/*") > before.rfind("*/"):
        return True
    return False

def rel(root, p):
    return os.path.relpath(p, root).replace(os.sep, "/")

GUID_LINE = re.compile(r"^guid:\s*([0-9a-f]{32})\s*$", re.M)

def main():
    root = None
    build_settings = None
    a = sys.argv[1:]
    i = 0
    while i < len(a):
        if a[i] == "--root":
            root = a[i + 1]; i += 2
        elif a[i] == "--build-settings":
            build_settings = a[i + 1]; i += 2
        else:
            i += 1
    if not root:
        print("need --root"); sys.exit(2)
    root = os.path.abspath(root)
    files = walk(root)
    byext = collections.Counter(os.path.splitext(f)[1].lower() for f in files)

    print("== INVENTORY")
    print("files_total=%d" % len(files))
    for e, n in byext.most_common():
        if e:
            print("  ext %-14s %d" % (e, n))

    # ---------- meta ----------
    meta_files = [f for f in files if f.endswith(".meta")]
    meta_for = set(f[:-5] for f in meta_files)
    missing_meta = []
    for f in files:
        if f.endswith(".meta"):
            continue
        if not f.startswith(os.path.join(root, "Assets")):
            continue
        if f not in meta_for:
            missing_meta.append(rel(root, f))
    print("== MISSING_META count=%d" % len(missing_meta))
    for p in missing_meta[:20]:
        print("   " + p)

    # ---------- guid map ----------
    guid_of = {}
    dup = collections.defaultdict(list)
    for m in meta_files:
        g = GUID_LINE.search(read(m, 4096))
        if g:
            guid_of[m[:-5]] = g.group(1)
            dup[g.group(1)].append(rel(root, m[:-5]))
    print("== GUID_DUP count=%d" % sum(1 for v in dup.values() if len(v) > 1))
    for g, v in dup.items():
        if len(v) > 1:
            print("   %s -> %s" % (g, v))

    # ---------- reference index ----------
    texts = {}
    for f in files:
        if os.path.splitext(f)[1].lower() in TEXT_EXT:
            texts[f] = read(f)
    blob = "\n".join(texts.values())
    refcount = collections.Counter()
    for p, g in guid_of.items():
        refcount[g] = blob.count(g)

    # ---------- unused assets ----------
    unused_assets, unused_prefabs = [], []
    for p, g in guid_of.items():
        r = rel(root, p)
        ext = os.path.splitext(p)[1].lower()
        # own .meta counted once in blob -> reference from itself
        others = refcount[g] - 1
        if others > 0:
            continue
        if "/Resources/" in r:
            continue
        if ext == ".prefab":
            unused_prefabs.append(r)
        elif ext in ASSET_EXT:
            unused_assets.append(r)
    print("== UNUSED_ASSETS count=%d" % len(unused_assets))
    for p in sorted(unused_assets):
        print("   " + p)
    print("== UNUSED_PREFABS count=%d" % len(unused_prefabs))
    for p in sorted(unused_prefabs):
        print("   " + p)

    # ---------- scenes ----------
    scenes = sorted(f for f in files if f.endswith(".unity"))
    print("== SCENES count=%d" % len(scenes))
    scene_go = {}
    for s in scenes:
        t = texts.get(s) or read(s)
        n_go = len(re.findall(r"^--- !u!1 &", t, re.M))
        n_mb = len(re.findall(r"^--- !u!114 &", t, re.M))
        scene_go[s] = n_go
        print("   %-52s gameobjects=%-5d mono=%d" % (rel(root, s), n_go, n_mb))
    empty = [rel(root, s) for s, n in scene_go.items() if n == 0]
    print("== EMPTY_SCENES count=%d" % len(empty))

    if build_settings and os.path.exists(build_settings):
        bs = read(build_settings)
        in_build = re.findall(r"path:\s*(\S+\.unity)", bs)
        disabled = []
        for m in re.finditer(r"- enabled:\s*(\d)\s*\n\s*path:\s*(\S+\.unity)", bs):
            if m.group(1) == "0":
                disabled.append(m.group(2))
        not_in_build = [rel(root, s) for s in scenes if rel(root, s) not in in_build]
        print("== BUILD_SETTINGS entries=%d disabled=%d" % (len(in_build), len(disabled)))
        for d in disabled:
            print("   disabled: " + d)
        print("== SCENES_NOT_IN_BUILD count=%d" % len(not_in_build))
        for p in not_in_build:
            print("   " + p)

    # ---------- network ----------
    GUARDS = ("isLocalPlayer", "isServer", "isOwned", "isOwner", "hasAuthority",
              "authority", "NetworkServer.active", "isClient", "connectionToClient",
              "IsLocalPlayer", "isLocalPlayer")
    cmds, rpcs = [], []
    nb_classes = []
    for f in files:
        if not f.endswith(".cs"):
            continue
        t = texts.get(f) or read(f)
        r = rel(root, f)
        for m in re.finditer(r"\bclass\s+(\w+)\s*:\s*[^{]*NetworkBehaviour", t):
            nb_classes.append((r, m.group(1)))
        for attr, bucket in ((r"\[Command\]", cmds), (r"\[ClientRpc\]", rpcs)):
            for m in re.finditer(attr, t):
                if in_comment(t, m.start()):
                    continue
                i = t.find("{", m.end())
                if i < 0:
                    continue
                depth, j = 0, i
                while j < len(t):
                    if t[j] == "{":
                        depth += 1
                    elif t[j] == "}":
                        depth -= 1
                        if depth == 0:
                            break
                    j += 1
                sig = t[m.end():i].strip().replace("\n", " ")
                body = t[i:j]
                line = t.count("\n", 0, m.start()) + 1
                bucket.append({"file": r, "line": line, "sig": sig, "body": body})

    print("== NET_COMMANDS count=%d" % len(cmds))
    unguarded = [c for c in cmds if not any(g in c["body"] for g in GUARDS)]
    print("== NET_COMMANDS_NO_AUTHORITY count=%d" % len(unguarded))
    for c in unguarded:
        print("   %s:%d  %s" % (c["file"], c["line"], c["sig"][:90]))
    print("== NET_CLIENTRPC count=%d" % len(rpcs))
    noid = [c for c in rpcs if not re.search(r"NetworkConnection|connection|conn\b|player|Player|client", c["sig"])]
    print("== NET_CLIENTRPC_NO_IDENTITY count=%d" % len(noid))
    for c in noid:
        print("   %s:%d  %s" % (c["file"], c["line"], c["sig"][:90]))

    # عدّادات خام بدون تعليقات
    def count_attr(name):
        n = 0
        for f in files:
            if not f.endswith(".cs"):
                continue
            t = texts.get(f) or read(f)
            for m in re.finditer(name, t):
                if not in_comment(t, m.start()):
                    n += 1
        return n
    print("== NET_TARGETRPC count=%d" % count_attr(r"\[TargetRpc\]"))
    print("== NET_SYNCVAR count=%d" % count_attr(r"\[SyncVar"))
    print("== NETBEHAVIOUR_CLASSES count=%d" % len(nb_classes))
    for r, c in nb_classes:
        print("   %-56s %s" % (r, c))
    # هل سكربت شبكة متحطوط في بريفاب؟
    nb_guids = {}
    for r, c in nb_classes:
        p = os.path.join(root, r)
        if p in guid_of:
            nb_guids[c] = guid_of[p]
    attached = []
    for g, c in nb_guids.items():
        for f in files:
            if f.endswith(".prefab") and g in (texts.get(f) or ""):
                attached.append((rel(root, f), c))
    print("== NETBEHAVIOUR_IN_PREFAB count=%d" % len(attached))
    for p, c in sorted(attached):
        print("   %-52s %s" % (p, c))

    # ---------- weight ----------
    heavy = []
    for f in files:
        try:
            sz = os.path.getsize(f)
        except OSError:
            continue
        heavy.append((sz, rel(root, f)))
    heavy.sort(reverse=True)
    total = sum(s for s, _ in heavy)
    print("== WEIGHT total_bytes=%d" % total)
    for s, p in heavy[:10]:
        print("   %10d  %s" % (s, p))

if __name__ == "__main__":
    main()
