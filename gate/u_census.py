#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""U-CENSUS-1 · جرد كامل لملفات مشروع يونتي: كام ملف وحالة كل واحد.

الحالة واحدة لكل ملف، بأسبقية: ناقص > مكرر > مش مستخدم > سليم.

  ناقص    = الملف مش موجود أو محتواه مش موجود فعلًا:
            · LFS pointer (المحتوى الحقيقي مش في الريبو)
            · أصل من غير .meta (يونتي مش هيشوفه)
            · .meta من غير أصله
  مكرر    = GUID مكرر في أكتر من .meta، أو نوع C# بنفس الاسم في أكتر من ملف،
            أو محتوى متطابق بايت-بايت مع ملف تاني (≤ 2MB)
  مش مستخدم = GUID مش متسلسل في أي مشهد/بريفاب/أصل، ومش متذكر في كود،
            ومش في Resources/ أو StreamingAssets/
  سليم    = الباقي

الاستخدام:
  python3 u_census.py --root . [--json out.json] [--csv out.csv]
كود الخروج: 0 تم · 2 قراءة ناقصة
"""
import hashlib
import json
import os
import re
import subprocess
import sys

META_GUID = re.compile(r"^guid:\s*([0-9a-f]{32})", re.M)
GUID_ANY = re.compile(r"guid:\s*([0-9a-f]{32})")
DECL = re.compile(r"\b(?:class|struct|interface|enum)\s+([A-Za-z_]\w*)")
WORD = re.compile(r"[A-Za-z_]\w*")
LFS_HEAD = b"version https://git-lfs.github.com/spec"
SERIALIZED_EXT = (".unity", ".prefab", ".asset", ".controller", ".mat", ".anim",
                  ".playable", ".overrideController", ".spriteatlas", ".mixer")
PROJECT_ROOTS = ("Assets/", "Packages/", "ProjectSettings/")
HASH_MAX = 2 * 1024 * 1024
UNITY_ASSET_EXT = {".cs", ".prefab", ".asset", ".mat", ".controller", ".anim", ".unity",
                   ".png", ".jpg", ".jpeg", ".psd", ".tga", ".tif", ".exr", ".fbx", ".obj",
                   ".mtl", ".glb", ".gltf", ".wav", ".mp3", ".ogg", ".aif", ".shader",
                   ".ttf", ".otf", ".spriteatlas", ".playable", ".mixer", ".overridecontroller",
                   ".cubemap", ".rendertexture", ".physicmaterial", ".guiskin", ".inputactions",
                   ".shadergraph", ".vfx", ".terrainlayer", ".brush", ".flare", ".giparams"}
NON_ASSET_EXT = {".md", ".txt", ".csv", ".json", ".py", ".sh", ".yml", ".yaml", ".xml",
                 ".html", ".pdf", ".bat", ".ps1", ".cfg", ".ini", ".log", ".gitignore",
                 ".asmdef", ".asmref", ".rsp", ".manifest", ".lock"}


def strip_code(s):
    s = re.sub(r"/\*.*?\*/", " ", s, flags=re.S)
    s = re.sub(r"//[^\n]*", " ", s)
    return re.sub(r'"(?:[^"\\]|\\.)*"', '""', s)


def tracked(root):
    out = subprocess.run(["git", "-C", root, "ls-tree", "-r", "--name-only", "HEAD"],
                         capture_output=True, text=True, check=True).stdout
    return [l for l in out.splitlines() if l]


def main():
    a = sys.argv[1:]
    root = a[a.index("--root") + 1] if "--root" in a else "."
    json_out = a[a.index("--json") + 1] if "--json" in a else None
    csv_out = a[a.index("--csv") + 1] if "--csv" in a else None

    files = tracked(root)
    file_set = set(files)

    meta_guid, lfs, sha, cs_words, cs_decls, cs_all, ser_guids, size = {}, set(), {}, {}, {}, {}, {}, {}
    unread = []

    for p in files:
        full = os.path.join(root, p)
        try:
            size[p] = os.path.getsize(full)
        except OSError:
            unread.append(p)
            continue
        if p.endswith(".cs") or p.endswith(".meta") or p.endswith(SERIALIZED_EXT):
            try:
                with open(full, "rb") as fh:
                    b = fh.read()
            except OSError:
                unread.append(p)
                continue
            if b[:len(LFS_HEAD)] == LFS_HEAD:
                lfs.add(p)
                continue
            t = b.decode("utf-8", "replace")
            if p.endswith(".meta"):
                m = META_GUID.search(t)
                if m:
                    meta_guid[p] = m.group(1)
            elif p.endswith(".cs"):
                s = strip_code(t)
                cs_words[p] = set(WORD.findall(s))
                top = []
                allnames = [m.group(1) for m in DECL.finditer(s)]
                depth = 0
                pos = 0
                for m in re.finditer(r"[{}]|\b(?:class|struct|interface|enum)\s+([A-Za-z_]\w*)", s):
                    tok = m.group(0)
                    if tok == "{":
                        depth += 1
                    elif tok == "}":
                        depth = max(0, depth - 1)
                    else:
                        name = m.group(1)
                        before = s[max(0, m.start() - 20):m.start()]
                        if depth == 0 and "partial" not in before:
                            top.append(name)
                cs_decls[p] = top
                cs_all[p] = allnames
            else:
                ser_guids[p] = set(GUID_ANY.findall(t))
        else:
            if size[p] <= HASH_MAX:
                try:
                    with open(full, "rb") as fh:
                        b = fh.read()
                except OSError:
                    unread.append(p)
                    continue
                if b[:len(LFS_HEAD)] == LFS_HEAD:
                    lfs.add(p)
                else:
                    sha[p] = hashlib.sha256(b).hexdigest()

    # GUID → أصحابها
    guid_owner = {}
    for mp, g in meta_guid.items():
        guid_owner.setdefault(g, []).append(mp[:-5])
    asset_meta = {mp[:-5]: mp for mp in meta_guid}
    # ميتا بدون guid (مجلدات/نادرة) لسه بتعدّ ميتا موجودة
    all_meta_assets = {mp[:-5] for mp in meta_guid} | {mp[:-5] for mp in meta_guid}

    serialized = {}
    for p, gs in ser_guids.items():
        for g in gs:
            serialized[g] = serialized.get(g, 0) + 1

    type_owner = {}
    for p, names in cs_decls.items():
        for n in names:
            type_owner.setdefault(n, []).append(p)
    mentioned = {}
    for n, owners in type_owner.items():
        mentioned[n] = sum(1 for p, w in cs_words.items() if p not in owners and n in w)

    entry = set()
    for p in cs_words:
        full = os.path.join(root, p)
        try:
            with open(full, "r", encoding="utf-8", errors="replace") as fh:
                t = fh.read()
        except OSError:
            continue
        if re.search(r"\[(MenuItem|InitializeOnLoad|InitializeOnLoadMethod|RuntimeInitializeOnLoadMethod)\s*[\(\]]", t):
            entry.add(p)

    build_scenes = set()
    bs = os.path.join(root, "ProjectSettings/EditorBuildSettings.asset")
    if os.path.exists(bs):
        with open(bs, encoding="utf-8", errors="replace") as fh:
            for m in re.finditer(r"path:\s*(Assets/[^\n]+?\.unity)", fh.read()):
                build_scenes.add(m.group(1))

    by_hash = {}
    for p, h in sha.items():
        by_hash.setdefault(h, []).append(p)

    rows = []
    for p in files:
        if not p.startswith(PROJECT_ROOTS):
            continue
        status, why = "سليم", []
        if p in lfs:
            status = "ناقص"; why.append("LFS pointer — المحتوى الحقيقي مش في الريبو")
        elif p.endswith(".meta"):
            if p[:-5] not in file_set and not os.path.isdir(os.path.join(root, p[:-5])):
                status = "ناقص"; why.append("ميتا من غير أصل")
            else:
                g = meta_guid.get(p)
                if g and len(guid_owner.get(g, [])) > 1:
                    status = "مكرر"; why.append("GUID مكرر: " + ", ".join(guid_owner[g][:3]))
        elif p.startswith("Assets/"):
            if p not in asset_meta:
                status = "ناقص"; why.append("أصل من غير .meta")
        if status == "سليم" and p.endswith(".cs"):
            dup = [n for n in cs_decls.get(p, []) if len(type_owner.get(n, [])) > 1]
            if dup:
                status = "مكرر"; why.append("نوع مكرر: " + ", ".join(sorted(set(dup))[:3]))
        if status == "سليم" and p in sha:
            others = by_hash.get(sha[p], [])
            if len(others) > 1 and p != others[0]:
                status = "مكرر"; why.append("نفس محتوى " + others[0])
        if status == "سليم":
            g = meta_guid.get(asset_meta.get(p, ""), None)
            refs = serialized.get(g, 0) if g else 0
            in_res = ("/Resources/" in p or "/StreamingAssets/" in p
                      or "/Editor Default Resources/" in p or p.startswith("Assets/Editor Default Resources/"))
            ext_l = os.path.splitext(p)[1].lower()
            if ext_l in NON_ASSET_EXT:
                status = "خارج اللعبة"
            elif p.endswith(".cs"):
                names_for_calls = cs_decls.get(p) or cs_all.get(p, [])
                calls = max([mentioned.get(n, 0) for n in names_for_calls], default=0)
                if refs == 0 and calls == 0 and p not in entry:
                    status = "مش مستخدم"; why.append("مفيش مرجع ولا مستدعي كود")
            elif ext_l == ".unity":
                named = any(os.path.basename(p)[:-6] in w for w in cs_words.values())
                if not named and p not in build_scenes:
                    status = "مش مستخدم"; why.append("سين مش في EditorBuildSettings ولا متحمّل بالاسم")
            elif ext_l in UNITY_ASSET_EXT and not p.endswith(".meta"):
                if refs == 0 and not in_res:
                    status = "مش مستخدم"; why.append("GUID مش متسلسل ولا في Resources")
        rows.append({"path": p, "status": status, "why": "; ".join(why), "bytes": size.get(p, 0)})

    order = ["ناقص", "مكرر", "مش مستخدم", "خارج اللعبة", "سليم"]
    counts = {k: sum(1 for r in rows if r["status"] == k) for k in order}
    print("CENSUS files_in_project=%d | ناقص=%d مكرر=%d مش مستخدم=%d خارج_اللعبة=%d سليم=%d | repo_total=%d unread=%d"
          % (len(rows), counts["ناقص"], counts["مكرر"], counts["مش مستخدم"], counts["خارج اللعبة"], counts["سليم"], len(files), len(unread)))
    for k in order[:3]:
        sub = [r for r in rows if r["status"] == k]
        print("-- %s (%d)" % (k, len(sub)))
        for r in sub[:10]:
            print("   %s :: %s" % (r["path"], r["why"][:90]))

    if json_out:
        with open(json_out, "w", encoding="utf-8") as fh:
            json.dump({"counts": counts, "rows": rows}, fh, ensure_ascii=False, indent=1)
    if csv_out:
        with open(csv_out, "w", encoding="utf-8") as fh:
            fh.write("path,status,why,bytes\n")
            for r in rows:
                fh.write('"%s","%s","%s",%d\n' % (r["path"], r["status"], r["why"].replace('"', "'"), r["bytes"]))
    return 0 if not unread else 2


if __name__ == "__main__":
    sys.exit(main())
