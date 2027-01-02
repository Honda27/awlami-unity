// PATH: Assets/_Project/Scripts/BattleRoyale/security/ServerValidation.cs
//
// بند «سيرفر-سلطة» من SERVICES-MAP-01 — الحد الأدنى لمضاد الغش.
//
// المشكلة اللي بيحلها: `AntiCheat.cs` الموجود **بيكتشف بس**.
// `Reject()` فيه بتزوّد عدّاد وتكتب سطر لوج — **وبس**. الضرر بيبقى اتطبّق،
// والطلقة بتبقى طلعت، واللاعب بيكمل. **ده كاشف مش حماية.**
//
// الملف ده بيوقف الحاجة **قبل** ما تحصل، جوه الأوامر اللي على السيرفر.
//
// تلات نقاط تنفيذ:
//   ١. معدل الإطلاق — طلقة أسرع من السلاح → مرفوضة
//   ٢. الضرر — ضرر أكبر من أقصى ضرر ممكن للسلاح → مرفوض
//   ٣. الذخيرة — طلقة من غير ذخيرة → مرفوضة
//
// سطور التحقق: SV_FIRE_REJECT · SV_FIRE_OK · SV_DMG_REJECT · SV_AMMO_REJECT
//             · SV_KICK · SV_STATS

using System.Collections.Generic;
using Mirror;
using UnityEngine;

public static class ServerValidation
{
    /// <summary>سماحية الشبكة بالمللي — بتصغّر الفاصل المسموح بس مابتلغيهوش.</summary>
    public const float FireGraceMs = 25f;

    /// <summary>أقل فاصل مسموح كنسبة من فاصل السلاح.</summary>
    public const float MinGapRatio = 0.5f;

    /// <summary>بعد كام مخالفة يتطرد اللاعب.</summary>
    public const int KickAfterViolations = 25;

    static readonly Dictionary<int, double> _lastFireAt = new Dictionary<int, double>();
    static readonly Dictionary<int, int> _violations = new Dictionary<int, int>();

    // ── ١. معدل الإطلاق ──────────────────────────────────────────
    /// <summary>بيرجّع false لو الطلقة أسرع من اللي السلاح بيسمح بيه.</summary>
    public static bool ValidateFireRate(NetworkConnectionToClient conn, string weaponId)
    {
        if (conn == null || string.IsNullOrEmpty(weaponId)) return true;

        var spec = WeaponCatalog.Get(weaponId);
        if (spec == null) return true;                  // سلاح مش في الكتالوج — مش بنرفض بالشك

        int id = conn.connectionId;
        double now = NetworkTime.time;

        if (_lastFireAt.TryGetValue(id, out double last))
        {
            float intervalMs = spec.SecondsPerShot * 1000f;
            float minGap = Mathf.Max(intervalMs - FireGraceMs, intervalMs * MinGapRatio);
            double gapMs = (now - last) * 1000.0;

            if (gapMs < minGap)
            {
                Violation(conn, "fire_rate", $"gap_ms={gapMs:F0} min_ms={minGap:F0} weapon={weaponId}");
                return false;
            }
        }

        _lastFireAt[id] = now;
        return true;
    }

    // ── ٢. الضرر ─────────────────────────────────────────────────
    /// <summary>ضرر أكبر من أقصى ضرر ممكن للسلاح = مرفوض.</summary>
    public static bool ValidateDamage(NetworkConnectionToClient conn, string weaponId, float damage, bool headshot = false)
    {
        if (string.IsNullOrEmpty(weaponId)) return true;

        var spec = WeaponCatalog.Get(weaponId);
        if (spec == null) return true;

        float maxPerShot = (headshot ? spec.HeadshotDamage : spec.Damage) * Mathf.Max(1, spec.ProjectilesPerShot);

        // سماحية ١٠٪ لمضاعفات الإضافات (هيدشوت، مودات) — مش سماحية للغش
        if (damage > maxPerShot * 1.1f + 1f)
        {
            Violation(conn, "damage", $"got={damage:F1} max={maxPerShot:F1} weapon={weaponId} head={headshot}");
            return false;
        }

        return true;
    }

    // ── ٣. الذخيرة ───────────────────────────────────────────────
    public static bool ValidateAmmo(NetworkConnectionToClient conn, WeaponBase weapon)
    {
        if (weapon == null) return true;
        if (weapon.CurrentAmmo > 0) return true;

        Violation(conn, "ammo", $"weapon={weapon.CatalogId} ammo=0 reloading={weapon.IsReloading}");
        return false;
    }

    // ── العدّ والطرد ─────────────────────────────────────────────
    static void Violation(NetworkConnectionToClient conn, string kind, string detail)
    {
        int id = conn.connectionId;
        _violations.TryGetValue(id, out int n);
        n++;
        _violations[id] = n;

        Debug.Log($"SV_REJECT conn={id} kind={kind} n={n} {detail}");

        if (n >= KickAfterViolations)
        {
            Debug.Log($"SV_KICK conn={id} violations={n} reason={kind}");
            conn.Disconnect();
            _violations.Remove(id);
            _lastFireAt.Remove(id);
        }
    }

    public static int ViolationsOf(NetworkConnectionToClient conn)
        => conn != null && _violations.TryGetValue(conn.connectionId, out int n) ? n : 0;

    public static string Stats()
    {
        int total = 0;
        foreach (var kv in _violations) total += kv.Value;
        return $"SV_STATS connections={_violations.Count} violations={total} kick_at={KickAfterViolations}";
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Reset()
    {
        _lastFireAt.Clear();
        _violations.Clear();
        Debug.Log($"SV_READY fire_grace_ms={FireGraceMs} min_gap_ratio={MinGapRatio} kick_at={KickAfterViolations}");
    }
}
