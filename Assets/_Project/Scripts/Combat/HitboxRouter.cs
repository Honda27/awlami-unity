// HitboxRouter.cs — بيحوّل الـCollider اللي الطلقة لمسته لصاحبه، وبيوصّل الضرر للـIDamageable.
// بيتحط على نفس الكائن اللي فيه NetworkIdentity (الجذر)، وبيجمع كل الهيت-بوكس اللي تحته،
// فمفيش Command على كائن من غير هوية شبكة.
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class HitboxRouter : NetworkBehaviour
{
    [Header("Hitboxes")]
    [SerializeField] private Collider[] _hitboxes;
    [SerializeField] private string _headNameHint = "head";

    [Header("Multipliers")]
    [SerializeField] private float _bodyMultiplier = 1f;
    [SerializeField] private float _headMultiplier = 2f;

    private IDamageable _owner;
    private static readonly Dictionary<Collider, HitboxRouter> Registry = new Dictionary<Collider, HitboxRouter>();

    public IDamageable Owner => _owner;

    private void Awake()
    {
        _owner = GetComponentInParent<IDamageable>();
        if (_hitboxes == null || _hitboxes.Length == 0)
            _hitboxes = GetComponentsInChildren<Collider>(true);

        foreach (var c in _hitboxes)
        {
            if (c == null) continue;
            Registry[c] = this;
        }
    }

    private void OnDestroy()
    {
        if (_hitboxes == null) return;
        foreach (var c in _hitboxes)
            if (c != null && Registry.ContainsKey(c) && Registry[c] == this) Registry.Remove(c);
    }

    /// <summary>بيرجّع الراوتر المسؤول عن الكوليدر ده (أو null).</summary>
    public static HitboxRouter Find(Collider c)
    {
        if (c == null) return null;
        if (Registry.TryGetValue(c, out var r) && r != null) return r;
        var up = c.GetComponentInParent<HitboxRouter>();
        if (up != null) Registry[c] = up;
        return up;
    }

    public bool IsHead(Collider c)
    {
        if (c == null) return false;
        return c.gameObject.name.ToLowerInvariant().Contains(_headNameHint);
    }

    /// <summary>بيعدّل الضرر حسب مكان الإصابة. السيرفر بس هو اللي بيناديها.</summary>
    public DamageInfo Scale(DamageInfo info, Collider c)
    {
        bool head = IsHead(c);
        var scaled = info;
        scaled.Amount = info.Amount * (head ? _headMultiplier : _bodyMultiplier);
        scaled.Headshot = head;
        return scaled;
    }

    /// <summary>
    /// المسار الأساسي: السيرفر عنده النتيجة من الـRaycast وبيطبّقها.
    /// بيرجّع true لو الضرر اتطبّق.
    /// </summary>
    public bool ApplyOnServer(DamageInfo info, Collider c)
    {
        if (!isServer) return false;
        var target = _owner != null ? _owner : GetComponentInParent<IDamageable>();
        if (target == null) return false;
        var scaled = Scale(info, c);
        if (!target.IsAlive) return false;
        target.ApplyDamage(scaled);
        return true;
    }

    /// <summary>
    /// مسار احتياطي لو عميل عايز يبلّغ عن إصابة (مش المسار الأساسي — السيرفر هو اللي بيحسب).
    /// </summary>
    // سقف ضرر السيرفر: المسار الاحتياطي ده بياخد رقم من العميل، فبيتقصّ هنا
    [SerializeField] private float _serverMaxDamage = 40f;

    /// <summary>
    /// ٢ يناير: **الباب اتقفل**. السيرفر بقى بيعمل Raycast بنفسه في `NetworkWeaponFire.ServerResolve`،
    /// فأي مسار بياخد ضرر جاهز من العميل بقى سطح غش. الكود سايب كمرجع (مفيش مسح)
    /// بس بيرفض ويرجع من غير ما ياخد أي ضرر من العميل.
    /// </summary>
    [Command]
    public void CmdReportHit(float amount, string attackerId, string weaponId, Vector3 point, Vector3 normal, bool head)
    {
        Debug.Log($"CHEAT_REPORT_REJECTED netId={netId} amount={amount:F1} attacker={attackerId ?? "-"} weapon={weaponId ?? "-"} head={(head ? 1 : 0)}");
        return;

        // ── المسار القديم (معطّل عن قصد — مرجع فقط) ──────────────────────
#pragma warning disable CS0162
        var target = _owner != null ? _owner : GetComponentInParent<IDamageable>();
        if (target == null || !target.IsAlive) return;
        float safe = Mathf.Clamp(amount, 0f, _serverMaxDamage);
        target.ApplyDamage(new DamageInfo(safe, attackerId, weaponId, point, normal, head));
#pragma warning restore CS0162
    }
}
