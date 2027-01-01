#!/usr/bin/env python3
"""U-INPUT-1 (Unity) · الواجهة بتستقبل لمس على أندرويد.
يفشل لو: Canvas فيه أزرار بدون GraphicRaycaster · مشهد فيه أزرار بدون EventSystem ·
activeInputHandler=1 (Input System بس) والـUI شغال بـStandaloneInputModule.

ملاحظة مهمة: مكوّنات المونو في ملفات المشاهد بتتكتب بالـGUID بس — الكلمة
«GraphicRaycaster» أو «EventSystem» مش بتظهر في الـYAML خالص. فالفحص هنا بالـGUID.
الاستخدام: python3 gate/u_input.py --root <unity_project>
"""
import sys, os, re, glob

GUID_RAYCASTER = "dc42784cf147c0c48a680349fa168899"   # UnityEngine.UI.GraphicRaycaster
GUID_EVENTSYS  = "76c392e42b5098c458856cdf6ecaaaa1"   # UnityEngine.EventSystems.EventSystem
GUID_STANDALONE = "4f231c4fb786f3946a6b90b886c48677"  # StandaloneInputModule
GUID_INPUTSYS  = "01614664b831546d2ae94a42149d80ac"   # InputSystemUIInputModule

def read(p):
    try:
        return open(p, encoding="utf-8", errors="replace").read()
    except OSError:
        return ""

def n(txt, guid, word=None):
    """عدد المكوّنات: بالـGUID (الطريقة الصح في المشاهد الحقيقية)،
    أو بالاسم الحرفي لو الملف بيستخدمه (مشاريع وهمية/بريفيوهات نصية)."""
    by_guid = len(re.findall(r"guid:\s*" + guid, txt))
    by_word = len(re.findall(r"\b" + word + r"\b", txt)) if word else 0
    return max(by_guid, by_word)

def main():
    a = sys.argv[1:]
    root = a[a.index("--root") + 1] if "--root" in a else "."
    ps = read(os.path.join(root, "ProjectSettings", "ProjectSettings.asset"))
    manifest = read(os.path.join(root, "Packages", "manifest.json"))
    m = re.search(r"activeInputHandler:\s*(\d+)", ps)
    handler = m.group(1) if m else None
    has_is = "com.unity.inputsystem" in manifest
    all_scenes = glob.glob(os.path.join(root, "Assets", "**", "*.unity"), recursive=True)
    # النطاق: المشاهد اللي فعلاً بتتبني (EditorBuildSettings) — مش أمثلة الحزم
    ebs = read(os.path.join(root, "ProjectSettings", "EditorBuildSettings.asset"))
    build_scenes = []
    if ebs and "--all-scenes" not in a:
        for blk in re.findall(r"- enabled:\s*(\d+)\s*\n\s*path:\s*(\S+)", ebs):
            if blk[0] == "1":
                build_scenes.append(os.path.join(root, blk[1]))
        build_scenes = [p for p in build_scenes if os.path.exists(p)]
    scenes = build_scenes if build_scenes else all_scenes
    scope = "build" if build_scenes else "all"
    canvases = ray = es = buttons = 0
    bad = []
    notes = []
    for sc in scenes:
        txt = read(sc); rel = os.path.relpath(sc, root)
        c = len(re.findall(r"^Canvas:", txt, re.M))
        g = n(txt, GUID_RAYCASTER, "GraphicRaycaster")
        e = n(txt, GUID_EVENTSYS, "EventSystem")
        b = len(re.findall(r"m_OnClick:", txt))
        canvases += c; ray += g; es += e; buttons += b
        if b and c and g == 0:
            bad.append((rel, "canvas_without_graphicraycaster", b))
        if b and e == 0:
            bad.append((rel, "no_eventsystem", b))
        if b and handler == "1" and n(txt, GUID_STANDALONE, "StandaloneInputModule"):
            bad.append((rel, "inputsystem_with_standalone_module", b))
        if b and e and not (n(txt, GUID_INPUTSYS) or n(txt, GUID_STANDALONE, "StandaloneInputModule")):
            notes.append((rel, "eventsystem_without_input_module", b))
    read_ok = bool(ps) and len(scenes) > 0
    ok = read_ok and not bad
    print("U_INPUT_GATE scope=%s activeInputHandler=%s inputsystem_pkg=%s scenes=%d canvases=%d raycaster=%d eventsystems=%d buttons=%d bad=%d status=%s"
          % (scope, handler or "?", str(has_is).lower(), len(scenes), canvases, ray, es, buttons, len(bad), "PASS" if ok else "FAIL"))
    if not read_ok:
        print("  note: read=0 — مفيش ProjectSettings.asset أو مفيش مشاهد (البوابة مش بتشهد)"); return 2
    for b in bad[:15]:
        print("  bad %s :: %s buttons=%d" % b)
    for b in notes[:10]:
        print("  note %s :: %s buttons=%d (المشهد فيه EventSystem بس مفيش موديول إدخال — لو مش بيتضاف من كود يبقى كل زر ميت)" % b)
    return 0 if ok else 1

if __name__ == "__main__":
    sys.exit(main())
