#!/usr/bin/env bash
# بوابة أرقام مرجع «فيزياء ورياضيات الكود».
# كل رقم في المستند مكتوب هنا بالقيمة المتوقعة. لو الكود اتغيّر، السكربت بيقول FAIL ويخرج بكود ١.
# الاستخدام: ./verify-numbers.sh /path/to/awlami-unity
set -uo pipefail
ROOT="${1:-.}"
fail=0

check() { # name expected actual
  if [ "$2" = "$3" ]; then
    printf 'OK   %-22s = %s\n' "$1" "$3"
  else
    printf 'FAIL %-22s expected=%s actual=%s\n' "$1" "$2" "$3"
    fail=1
  fi
}

num() { # file sed-expr
  sed -n "$2" "$ROOT/$1" | head -1 | tr -d ' \t'
}

# ── الحركة ─────────────────────────────────────────────
check walk_speed    "5.07"     "$(sed -n 's/.*WalkSpeed = \([0-9.]*\)f.*/\1/p'   "$ROOT/Assets/_Project/Scripts/Player/MovementTuning.cs")"
check sprint_speed  "7.59"     "$(sed -n 's/.*SprintSpeed = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Player/MovementTuning.cs")"
check strafe_speed  "2.6"      "$(sed -n 's/.*StrafeSpeed = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Player/MovementTuning.cs")"
check gravity       "-20"      "$(sed -n 's/.*m_Gravity: {x: 0, y: \(-[0-9.]*\), z: 0}.*/\1/p' "$ROOT/ProjectSettings/DynamicsManager.asset")"
check fixed_step    "0.0333333" "$(sed -n 's/.*Fixed Timestep: \([0-9.]*\).*/\1/p' "$ROOT/ProjectSettings/TimeManager.asset")"
check max_timestep  "0.33333334" "$(sed -n 's/.*Maximum Allowed Timestep: \([0-9.]*\).*/\1/p' "$ROOT/ProjectSettings/TimeManager.asset")"
check solver_iters  "4"        "$(sed -n 's/.*m_DefaultSolverIterations: \([0-9]*\).*/\1/p' "$ROOT/ProjectSettings/DynamicsManager.asset")"
check solver_vel_iters "1"     "$(sed -n 's/.*m_DefaultSolverVelocityIterations: \([0-9]*\).*/\1/p' "$ROOT/ProjectSettings/DynamicsManager.asset")"
check bounce_thresh "2"        "$(sed -n 's/.*m_BounceThreshold: \([0-9.]*\).*/\1/p' "$ROOT/ProjectSettings/DynamicsManager.asset")"
check contact_offset "0.01"    "$(sed -n 's/.*m_DefaultContactOffset: \([0-9.]*\).*/\1/p' "$ROOT/ProjectSettings/DynamicsManager.asset")"
check sleep_thresh  "0.005"    "$(sed -n 's/.*m_SleepThreshold: \([0-9.]*\).*/\1/p' "$ROOT/ProjectSettings/DynamicsManager.asset")"
check max_depen     "10"       "$(sed -n 's/.*m_DefaultMaxDepenetrationVelocity: \([0-9.]*\).*/\1/p' "$ROOT/ProjectSettings/DynamicsManager.asset")"

# ── المظلة ─────────────────────────────────────────────
check dive_speed    "25.1"     "$(sed -n 's/.*_diveSpeed = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Match/ParachuteDrop.cs")"
check landing_speed "7"        "$(sed -n 's/.*_landingSpeed = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Match/ParachuteDrop.cs")"
check landing_height "30"      "$(sed -n 's/.*_landingHeight = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Match/ParachuteDrop.cs")"

# ── السلاح والضرر ──────────────────────────────────────
check head_mult     "2"        "$(sed -n 's/.*_headMultiplier = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Combat/HitboxRouter.cs")"
check body_mult     "1"        "$(sed -n 's/.*_bodyMultiplier = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Combat/HitboxRouter.cs")"
check max_range     "500"      "$(sed -n 's/.*_maxRange = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Combat/NetworkWeaponFire.cs")"
check max_damage    "150"      "$(sed -n 's/.*_maxDamage = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Combat/NetworkWeaponFire.cs")"
check server_fire_rate "8"     "$(sed -n 's/.*_fireRate = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Combat/NetworkWeaponFire.cs")"
check max_pellets   "12"       "$(sed -n 's/.*_maxProjectilesPerShot = \([0-9]*\).*/\1/p' "$ROOT/Assets/_Project/Scripts/Combat/NetworkWeaponFire.cs")"
check havoc_speed_units "30500" "$(sed -n 's/.*BulletSpeedUnits=\([0-9]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Weapons/WeaponCatalog.cs" | head -1)"
check falloff_floor "0.5"      "$(sed -n 's/.*FalloffFloor = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Weapons/WeaponCatalog.cs")"
check units_to_m    "0.0254"   "$(sed -n 's/.*UnitsToMeters = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Weapons/WeaponCatalog.cs")"

# ── الدرع ──────────────────────────────────────────────
check max_plates    "3"        "$(sed -n 's/.*MaxPlates = \([0-9]*\).*/\1/p' "$ROOT/Assets/_Project/Scripts/Player/ArmorSystem.cs")"
check plate_value   "50"       "$(sed -n 's/.*PlateValue = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Player/ArmorSystem.cs")"

# ── الكاميرا والارتداد ─────────────────────────────────
check scoped_fov    "20"       "$(sed -n 's/.*_scopedFOV = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Weapons/SniperWeapon.cs")"
check h_sensitivity "0.15"     "$(sed -n 's/.*_horizontalSensitivity = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/UI/CameraSwipeInput.cs")"
check v_sensitivity "0.1"      "$(sed -n 's/.*_verticalSensitivity = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/UI/CameraSwipeInput.cs")"
check recoil_v_min  "0.6"      "$(sed -n 's/.*_verticalMin = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Feel/WeaponRecoil.cs")"
check recoil_v_max  "1.6"      "$(sed -n 's/.*_verticalMax = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Feel/WeaponRecoil.cs")"
check recoil_h_min  "-0.5"     "$(sed -n 's/.*_horizontalMin = \(-\?[0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Feel/WeaponRecoil.cs")"
check recoil_recovery "0.28"   "$(sed -n 's/.*_recoverySeconds = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Feel/WeaponRecoil.cs")"

# ── الشبكة ─────────────────────────────────────────────
check send_hz       "15"       "$(sed -n 's/.*_sendHz = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Net/ServerMoveRelay.cs")"
check net_lerp      "12"       "$(sed -n 's/.*_lerpSpeed = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Net/ServerMoveRelay.cs")"
check max_speed     "12"       "$(sed -n 's/.*_maxSpeed = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Net/ServerMoveRelay.cs")"

# ── الغنائم ────────────────────────────────────────────
check loot_common   "60"       "$(sed -n 's/.*case 0: return \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/BattleRoyale/loot/LootSpawner.cs")"
check loot_uncommon "25"       "$(sed -n 's/.*case 1: return \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/BattleRoyale/loot/LootSpawner.cs")"
check loot_rare     "12"       "$(sed -n 's/.*case 2: return \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/BattleRoyale/loot/LootSpawner.cs")"
check loot_epic     "3"        "$(sed -n 's/.*default: return \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/BattleRoyale/loot/LootSpawner.cs")"

# ── الحلقة ─────────────────────────────────────────────
check map_size      "800"      "$(sed -n 's/.*_mapSize = \([0-9.]*\)f.*/\1/p' "$ROOT/Assets/_Project/Scripts/Managers/ZoneManager.cs")"
check zone_dps      "5"        "$(sed -n 's/.*_damagePerSecond = \([0-9]*\);.*/\1/p' "$ROOT/Assets/_Project/Scripts/Managers/ZoneManager.cs")"

# ── عدّ الاستيفاء على الدوران ───────────────────────────
lerp=$(grep -rn "Quaternion.Lerp" "$ROOT/Assets/_Project" --include=*.cs 2>/dev/null | wc -l | tr -d ' ')
slerp=$(grep -rn "Quaternion.Slerp" "$ROOT/Assets/_Project" --include=*.cs 2>/dev/null | wc -l | tr -d ' ')
check "rotation_lerp_calls" "6" "$lerp"
check "rotation_slerp_calls" "1" "$slerp"

# ── حقائق بانية (بتفشل لو الاتصال اتصلح — وده المطلوب) ──
idam=$(grep -rl ": IDamageable\|, IDamageable" "$ROOT/Assets" --include=*.cs 2>/dev/null | wc -l | tr -d ' ')
check "IDamageable_impls" "1" "$idam"
absorb=$(grep -rn "ServerAbsorb(" "$ROOT/Assets" --include=*.cs 2>/dev/null | grep -v "ArmorSystem.cs" | wc -l | tr -d ' ')
check "ServerAbsorb_callers" "0" "$absorb"
sens=$(grep -rn "CameraSensitivity" "$ROOT/Assets/_Project" --include=*.cs 2>/dev/null | grep -c "CameraSwipeInput.cs" | tr -d ' ')
check "sensitivity_wired" "0" "$sens"

echo
if [ "$fail" -eq 0 ]; then echo "GATE PASS — كل الأرقام مطابقة للمستند"; else echo "GATE FAIL — رقم في الكود اختلف عن المستند، حدّث المستند أو ارجع الكود"; fi
exit "$fail"
