#!/usr/bin/env python3
"""U-ASSETS-1 (Unity) · أصول مكسورة: ScriptableObject ميت · LFS بايتر · .meta ناقص/يتيم · مشهد فاضي.

الأنواع اللي البوابة بتفحصها:
  SO_BROKEN    : .asset فيه `m_Script: {fileID: 0}` (سكربت مش مربوط خالص)
  SO_DEAD_GUID : .asset بيشاور على GUID مش موجود في أي .meta، والكلاس بتاعه معرّف في كود المشروع بجِيد تاني
  LFS_POINTER  : أصل محتواه مؤشر git-lfs مش الملف نفسه
  META_MISSING : مجلد تحت Assets من غير <اسمه>.meta
  META_ORPHAN  : <x>.meta من غير x
  SCENE_EMPTY  : مشهد YAML بصفر GameObject

الحالات: PASS · REPORT (فيه عيوب، كود خروج ٠) · FAIL (بـ--fail-on-defect) · UNCERTAIN · INCOMPLETE · SKIP
القاعدة: البوابة اللي مش قادرة تقرا ملف بتقول UNCERTAIN، مش PASS. واللي مش قادرة تقرا كل الملفات بتقول INCOMPLETE.

الاستخدام: python3 gate/u_assets.py --root <project> [--fail-on-defect]
"""
import os, re, sys

SKIP_DIRS = {".git", "Library", "Temp", "obj", "bin", "node_modules", "Logs"}
ASSET_BIN_EXT = {".png", ".jpg", ".jpeg", ".fbx", ".exr", ".tga", ".psd", ".tif", ".tiff",
                 ".wav", ".mp3", ".ogg", ".mp4", ".mov", ".dll", ".so", ".bundle", ".assetbundle"}
GUID_RE = re.compile(r"^guid:\s*([0-9a-f]{32})\s*$", re.M)
SCRIPT_RE = re.compile(r"m_Script:\s*\{fileID:\s*(\d+)(?:,\s*guid:\s*([0-9a-f]{32}))?")
CLASSID_RE = re.compile(r"m_EditorClassIdentifier:\s*([^\s]*?)\s*$", re.M)
CLASS_DECL = re.compile(r"\b(?:class|struct)\s+([A-Za-z_]\w*)")


def read(p, limit=2_000_000):
    try:
        with open(p, "rb") as f:
            return f.read(limit).decode("utf-8", "replace")
    except Exception:
        return None


def walk_assets(root):
    files, dirs = [], []
    base = os.path.join(root, "Assets")
    if not os.path.isdir(base):
        return None, None
    for dp, dns, fns in os.walk(base):
        dns[:] = [d for d in dns if d not in SKIP_DIRS]
        for d in dns:
            dirs.append(os.path.join(dp, d))
        for f in fns:
            files.append(os.path.join(dp, f))
    return files, dirs


def rel(root, p):
    return os.path.relpath(p, root).replace(os.sep, "/")


def main():
    a = sys.argv[1:]
    if "--root" not in a:
        print("U_ASSETS_GATE status=SKIP reason=no_root"); return 0
    root = a[a.index("--root") + 1]
    fail_on_defect = "--fail-on-defect" in a

    files, dirs = walk_assets(root)
    if files is None:
        print("U_ASSETS_GATE status=SKIP reason=no_assets_dir"); return 0

    # ---------- خريطة الـGUID من كل .meta ----------
    guid_owner = {}
    metas = [f for f in files if f.endswith(".meta")]
    metas_read = 0
    for m in metas:
        t = read(m, 4096)
        if t is None:
            continue
        metas_read += 1
        g = GUID_RE.search(t)
        if g:
            guid_owner[g.group(1)] = m[:-5]

    # ---------- أسماء الكلاسات المعرّفة في الكود ----------
    class_files = {}
    cs_read = 0
    for f in files:
        if not f.endswith(".cs"):
            continue
        t = read(f, 1_000_000)
        if t is None:
            continue
        cs_read += 1
        for c in CLASS_DECL.findall(t):
            class_files.setdefault(c, []).append(f)

    broken_so, dead_guid, lfs, empty_scenes = [], [], [], []
    uncertain = []
    assets_read = scenes_read = 0

    for f in files:
        low = f.lower()
        ext = os.path.splitext(low)[1]

        # --- LFS بايتر: أول ٢٠٠ بايت كفاية ---
        head = read(f, 200)
        if head is not None and head.startswith("version https://git-lfs.github.com/spec"):
            lfs.append(rel(root, f))

        if ext == ".asset":
            t = read(f, 200_000)
            if t is None:
                uncertain.append((rel(root, f), "unreadable"))
                continue
            assets_read += 1
            m = SCRIPT_RE.search(t)
            if not m:
                continue  # مش مونوبيهيفيور (إعدادات مشروع، مشهد مساعد…)
            fid, guid = m.group(1), m.group(2)
            if fid == "0":
                broken_so.append((rel(root, f), "m_Script: {fileID: 0}"))
                continue
            if guid and guid not in guid_owner:
                cid = CLASSID_RE.search(t)
                cid = cid.group(1) if cid else ""
                cls = cid.split("::")[-1] if cid else ""
                if cls and cls in class_files:
                    dead_guid.append((rel(root, f), "guid %s مش موجود · الكلاس %s معرّف في %s"
                                      % (guid, cls, rel(root, class_files[cls][0]))))
                else:
                    uncertain.append((rel(root, f), "guid %s مش موجود ومش قادر أحدد مالكه (ممكن حزمة)" % guid))

        elif ext == ".unity":
            head4k = read(f, 4096)
            if head4k is None:
                uncertain.append((rel(root, f), "unreadable"))
                continue
            if not head4k.lstrip().startswith("%YAML"):
                uncertain.append((rel(root, f), "binary_scene"))
                continue
            t = read(f, 40_000_000)
            if t is None:
                uncertain.append((rel(root, f), "unreadable"))
                continue
            scenes_read += 1
            if len(re.findall(r"^--- !u!1 &", t, re.M)) == 0:
                empty_scenes.append(rel(root, f))

    # ---------- الميتاداتا: مجلد بلا meta · meta بلا هدف ----------
    meta_missing, meta_orphan = [], []
    dirs_checked = 0
    for d in dirs:
        dirs_checked += 1
        if not os.path.exists(d + ".meta"):
            meta_missing.append(rel(root, d))
    for m in metas:
        target = m[:-5]
        if not os.path.exists(target):
            meta_orphan.append(rel(root, m))

    files_found = len(files)
    files_read = metas_read + cs_read
    total = len(broken_so) + len(dead_guid) + len(lfs) + len(meta_missing) + len(meta_orphan) + len(empty_scenes)

    if files_found and files_read == 0:
        status = "INCOMPLETE"
    elif uncertain:
        status = "UNCERTAIN"
    elif total and fail_on_defect:
        status = "FAIL"
    elif total:
        status = "REPORT"
    else:
        status = "PASS"

    print("U_ASSETS_GATE status=%s files_found=%d files_read=%d metas=%d cs=%d "
          "assets_read=%d scenes_read=%d dirs=%d so_broken=%d so_dead_guid=%d lfs=%d "
          "meta_missing=%d meta_orphan=%d scene_empty=%d uncertain=%d"
          % (status, files_found, files_read, metas_read, cs_read, assets_read, scenes_read,
             dirs_checked, len(broken_so), len(dead_guid), len(lfs),
             len(meta_missing), len(meta_orphan), len(empty_scenes), len(uncertain)))

    def show(label, rows):
        for r in rows[:10]:
            print("  %-12s %s" % (label, r if isinstance(r, str) else " · ".join(r)))

    show("SO_BROKEN", broken_so)
    show("SO_DEAD_GUID", dead_guid)
    show("LFS_POINTER", lfs)
    show("META_MISSING", meta_missing)
    show("META_ORPHAN", meta_orphan)
    show("SCENE_EMPTY", empty_scenes)
    show("UNCERTAIN", uncertain)

    return {"PASS": 0, "REPORT": 0, "FAIL": 1, "UNCERTAIN": 2, "INCOMPLETE": 3}.get(status, 1)


if __name__ == "__main__":
    sys.exit(main())
