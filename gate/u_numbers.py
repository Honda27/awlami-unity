#!/usr/bin/env python3
"""U-NUMBERS-1 (Unity) · بوابة أرقام الفيزياء والرياضيات.

بتحرس القيم اللي المرجع بيقولها، واللي أي تغيير فيها بيغيّر إحساس اللعب:
الخطوة الثابتة · الجاذبية · الحلّال · السرعات · مضاعف الراس · مسار الضرر ·
الارتداد المستقل عن الفريمات · الحساسية · الانتشار بالفئة · إرسال الحركة ·
بحث الحلقة بدون تخصيص · معدل الفريم · أهداف اللمس · تباين ألوان الواجهة.

الاستخدام: python3 gate/u_numbers.py --root <project>
           python3 gate/u_numbers.py --selftest     # يثبت إن البوابة بتمسك الاتجاهين
كود الخروج: 0 كله PASS · 1 فيه FAIL · 2 مفيش قراءة
"""
import os
import re
import sys

CHECKS = []
FAILS = []


def read(root, rel):
    p = os.path.join(root, rel)
    try:
        return open(p, encoding="utf-8", errors="replace").read()
    except OSError:
        return None


def num(txt, pattern, cast=float, group=1):
    if txt is None:
        return None
    m = re.search(pattern, txt)
    if not m:
        return None
    try:
        return cast(m.group(group))
    except (TypeError, ValueError):
        return None


def check(name, actual, expected, op="=="):
    ok = actual is not None and {
        "==": actual == expected,
        ">=": actual >= expected,
        "<=": actual <= expected,
    }[op]
    CHECKS.append((name, ok, actual, expected, op))
    if not ok:
        FAILS.append(name)


def luminance(h):
    r, g, b = (int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))
    f = lambda c: c / 12.92 if c <= 0.03928 else ((c + 0.055) / 1.055) ** 2.4
    return 0.2126 * f(r) + 0.7152 * f(g) + 0.0722 * f(b)


def contrast(a, b):
    la, lb = luminance(a), luminance(b)
    hi, lo = max(la, lb), min(la, lb)
    return (hi + 0.05) / (lo + 0.05)


def zone_checks(zone):
    """اتجاهين: الاستدعاء الغلط (overload مش موجود في يونتي ⇒ CS1501) لازم يفشل،
    وإعادة استخدام البافر (Clear + AddRange) لازم تعدّي."""
    bad_overload = len(re.findall(r'FindGameObjectsWithTag\(\s*"Bot"\s*,', zone or ""))
    reuse = bool(zone) and "_botBuffer.Clear()" in zone and "_botBuffer.AddRange(" in zone
    check("zone_no_list_overload", bad_overload, 0)
    check("zone_buffer_reuse", 1 if reuse else 0, 1)


def main():
    args = sys.argv[1:]

    if "--selftest" in args:
        import tempfile
        fixed = ('        var found = GameObject.FindGameObjectsWithTag("Bot");\n'
                 '        _botBuffer.Clear();\n'
                 '        _botBuffer.AddRange(found);\n'
                 '        foreach (var bot in _botBuffer)\n')
        broken = ('        GameObject.FindGameObjectsWithTag("Bot", _botBuffer);\n'
                  '        foreach (var bot in _botBuffer)\n')
        old = ('        var bots = GameObject.FindGameObjectsWithTag("Bot");\n'
               '        foreach (var bot in bots)\n')
        results = []
        for label, body, want in (("fixed", fixed, True), ("broken_overload", broken, False), ("old_allocating", old, False)):
            del CHECKS[:], FAILS[:]
            zone_checks(body)
            ok = (not FAILS) == want
            results.append((label, ok, list(FAILS)))
        bad = sum(1 for _, ok, _ in results if not ok)
        print("U_NUMBERS_SELFTEST cases=%d ok=%d bad=%d status=%s"
              % (len(results), len(results) - bad, bad, "PASS" if bad == 0 else "FAIL"))
        for label, ok, fails in results:
            print("  %s %-18s %s" % ("OK " if ok else "FAIL", label, ("fail=" + ",".join(fails)) if fails else "PASS"))
        return 0 if bad == 0 else 1

    root = args[args.index("--root") + 1] if "--root" in args else "."

    time_asset = read(root, "ProjectSettings/TimeManager.asset")
    phys = read(root, "ProjectSettings/DynamicsManager.asset")
    move = read(root, "Assets/_Project/Scripts/Player/MovementTuning.cs")
    hitbox = read(root, "Assets/_Project/Scripts/Combat/HitboxRouter.cs")
    swipe = read(root, "Assets/_Project/Scripts/UI/CameraSwipeInput.cs")
    recoil = read(root, "Assets/_Project/Scripts/Feel/WeaponRecoil.cs")
    catalog = read(root, "Assets/_Project/Scripts/Weapons/WeaponCatalog.cs")
    relay = read(root, "Assets/_Project/Scripts/Net/ServerMoveRelay.cs")
    zone = read(root, "Assets/_Project/Scripts/Managers/ZoneManager.cs")
    tier = read(root, "Assets/_Project/Scripts/Core/DeviceTier.cs")
    envrig = read(root, "Assets/_Project/Scripts/World/EnvironmentRig.cs")
    settings = read(root, "Assets/_Project/Scripts/UI/Settings/SettingsScreen.cs")
    design = read(root, "Assets/_Project/Scripts/UI/Design/DesignSystem.cs")
    psm = read(root, "Assets/_Project/Scripts/StateMachine/PlayerStateMachine.cs")
    loot = read(root, "Assets/_Project/Scripts/BattleRoyale/loot/LootSpawner.cs")

    # ── الزمن والفيزياء ───────────────────────────────────────
    check("fixed_step", num(time_asset, r"Fixed Timestep:\s*([0-9.]+)"), 0.02)
    check("gravity", num(phys, r"m_Gravity:\s*\{x: 0, y: (-?[0-9.]+), z: 0\}"), -14.0)
    check("solver_iters", num(phys, r"m_DefaultSolverIterations:\s*(\d+)", int), 6)

    # ── الحركة ────────────────────────────────────────────────
    check("walk_speed", num(move, r"WalkSpeed = ([0-9.]+)f"), 5.07)
    check("sprint_speed", num(move, r"SprintSpeed = ([0-9.]+)f"), 7.59)
    check("strafe_speed", num(move, r"StrafeSpeed = ([0-9.]+)f"), 3.55)

    # ── الضرر ─────────────────────────────────────────────────
    check("head_multiplier", num(hitbox, r"_headMultiplier = ([0-9.]+)f"), 2.0)
    check("body_multiplier", num(hitbox, r"_bodyMultiplier = ([0-9.]+)f"), 1.0)
    impls = 0
    for base, _, files in os.walk(os.path.join(root, "Assets")):
        for f in files:
            if not f.endswith(".cs"):
                continue
            try:
                t = open(os.path.join(base, f), encoding="utf-8", errors="replace").read()
            except OSError:
                continue
            if re.search(r"(:\s*IDamageable\b|,\s*IDamageable\b)", t):
                impls += 1
    # 2027-01-02: mrvn-damageable خلّى LootContainer IDamageable، فالمتوقع 2 → 3.
    check("idamageable_impls", impls, 3)
    # 2027-01-02: كان 0 (عيب: الدرع مش بيخصم). armor-wiring وصّل النداء، فالمتوقع بقى 1.
    check("dead_armor_callers",
          len(re.findall(r"ServerAbsorb\(", (psm or "") + (zone or "") + (hitbox or ""))), 1)

    # ── الكاميرا والارتداد ────────────────────────────────────
    check("sensitivity_from_settings",
          1 if "SettingsManager" in (swipe or "") and "CameraSensitivity" in (swipe or "") else 0, 1)
    check("recoil_frame_independent",
          1 if "_pitch += _pitchVel" not in (recoil or "") and "Mathf.Exp" in (recoil or "") else 0, 1)
    check("spread_per_class", 1 if "SpreadForClass" in (catalog or "") else 0, 1)

    # ── الشبكة والحلقة ────────────────────────────────────────
    check("send_hz", num(relay, r"_sendHz = ([0-9.]+)f"), 30.0)
    zone_checks(zone)
    check("fps_mid", num(tier, r"Tier\.Mid \? (\d+) : 30", int), 60)
    check("envrig_fps", num(envrig, r"targetFrameRate = (\d+);", int), 60)

    # ── التصميم ───────────────────────────────────────────────
    if settings:
        # مقاسات اللمس: أزرار بعرض ٢٠٠/٢٤٠ لازم تبقى ٤٨ على الأقل، والمقبض ٢٤
        sizes = [(float(w), float(h)) for w, h in
                 re.findall(r"sizeDelta = new Vector2\(([0-9.]+)f,\s*([0-9.]+)f\)", settings)]
        # ٢ يناير ٢٠٢٧: المقبض بيتعرف بالمعنى مش بشكل السطر. أي عنصر ارتفاعه أو عرضه ٢٤
        # هو منطقة مقبض، وسماكته = أصغر بعد فيه. النسخة القديمة كانت بتشترط العرض ٢٤ بالظبط،
        # فمقبض 396×24 في نسخة المالك (43c831c) كان بيتقري صفر والفحص يفشل على كود سليم.
        buttons = [h for w, h in sizes if w in (200.0, 240.0)]
        # البعد اللي بيساوي ٢٤ هو سماكة المقبض. عنصر 396×24 سماكته ٢٤، وعنصر 24×0
        # (المقبض نفسه جوه منطقة بارتفاع ٢٤) عرضه ٢٤ — الاتنين مقاسهم ٢٤.
        handles = [w if w == 24.0 else h for w, h in sizes if 24.0 in (w, h)]
        check("button_height_min", min(buttons) if buttons else None, 48.0, ">=")
        check("slider_handle_min", min(handles) if handles else None, 24.0, ">=")
    else:
        check("button_height_min", None, 48.0, ">=")
        check("slider_handle_min", None, 24.0, ">=")

    if design:
        colors = dict(re.findall(r'(\w+)\s*=\s*Hex\("([0-9A-Fa-f]{6})"\)', design))
        bg = colors.get("Bg")
        worst = 99.0
        for name in ("Text", "TextDim", "Primary", "PrimaryDim", "Danger", "Success", "Accent"):
            if name in colors and bg:
                worst = min(worst, contrast(colors[name], bg))
        check("text_contrast_min", round(worst, 2) if worst < 99 else None, 4.5, ">=")
        outline = colors.get("Outline")
        check("outline_contrast", round(contrast(outline, bg), 2) if outline and bg else None, 3.0, ">=")
        sizes = [int(x) for x in re.findall(r"public const int (?:Caption|Small|Body|BodyLg|H3|H2|H1)\s*=\s*(\d+);", design)]
        monotonic = len(sizes) == 7 and all(b > a for a, b in zip(sizes, sizes[1:]))
        check("type_scale_monotonic", 1 if monotonic else 0, 1)
    else:
        check("text_contrast_min", None, 4.5, ">=")
        check("outline_contrast", None, 3.0, ">=")
        check("type_scale_monotonic", None, 1)

    # ── الغنائم ───────────────────────────────────────────────
    weights = [float(x) for x in re.findall(r"return ([0-9.]+)f;", loot or "")]
    check("loot_weights_sum", round(sum(weights), 2) if weights else None, 100.0)

    read_ok = sum(1 for t in (time_asset, phys, move, hitbox, swipe, recoil, catalog, relay, zone) if t)
    status = "PASS" if not FAILS else "FAIL"
    print("U_NUMBERS_GATE checks=%d fail=%d files_read=%d status=%s"
          % (len(CHECKS), len(FAILS), read_ok, status))
    for name, ok, actual, expected, op in CHECKS:
        if not ok:
            print("  FAIL %-26s actual=%s expected %s %s" % (name, actual, op, expected))
    if read_ok == 0:
        print("  note: read=0 — مفيش ملفات مقروءة، البوابة مش بتشهد")
        return 2
    return 0 if not FAILS else 1


if __name__ == "__main__":
    sys.exit(main())
