// Grenade.cs — القنبلة اليدوية. تحويل لـ main.gd ٢٥٦٢–٢٦٦٧ (١٠٦ سطر).
//
// الأرقام من الخريطة: نطاق ٦ م · ضرر ٩٥ في المركز → ١٢ على الحرف · فتيل ٢٫٦ ث.
// الانفجار سيرفر-سلطة: العميل بيرمي (Command) والسيرفر هو اللي بيحسب الضرر.

using System.Collections;
using Mirror;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class Grenade : NetworkBehaviour
{
    [Header("الأرقام")]
    [SerializeField] private float _fuseSeconds = 2.6f;
    [SerializeField] private float _radius = 6f;
    [SerializeField] private float _centerDamage = 95f;
    [SerializeField] private float _edgeDamage = 12f;
    [SerializeField] private float _throwForce = 14f;

    [Header("الأثر")]
    [SerializeField] private float _explosionSeconds = 0.35f;

    private string _ownerId = "";
    private bool _exploded;

    public float Radius => _radius;
    public float Fuse => _fuseSeconds;

    [Server]
    public void ServerThrow(string ownerId, Vector3 origin, Vector3 direction)
    {
        _ownerId = ownerId ?? "";
        transform.position = origin;
        var rb = GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.AddForce(direction.normalized * _throwForce, ForceMode.VelocityChange);
        StartCoroutine(FuseRoutine());
        Debug.Log($"GRENADE_THROW owner={_ownerId} fuse={_fuseSeconds} radius={_radius}");
    }

    [Server]
    IEnumerator FuseRoutine()
    {
        yield return new WaitForSeconds(_fuseSeconds);
        Explode();
    }

    [Server]
    void Explode()
    {
        if (_exploded) return;
        _exploded = true;

        var hits = Physics.OverlapSphere(transform.position, _radius);
        int damaged = 0;
        foreach (var h in hits)
        {
            var target = h.GetComponentInParent<IDamageable>();
            if (target == null) continue;

            float dist = Vector3.Distance(transform.position, h.bounds.ClosestPoint(transform.position));
            float t = Mathf.Clamp01(dist / Mathf.Max(0.01f, _radius));
            float dmg = Mathf.Lerp(_centerDamage, _edgeDamage, t);   // ٩٥ في المركز → ١٢ على الحرف
            target.ApplyDamage(new DamageInfo(dmg, _ownerId, "grenade", h.bounds.ClosestPoint(transform.position), Vector3.up, false));
            damaged++;
        }

        Debug.Log($"GRENADE_EXPLODE owner={_ownerId} at={transform.position} radius={_radius} targets={damaged}");
        RpcExplode(transform.position);
        NetworkServer.Destroy(gameObject);
    }

    [ClientRpc]
    void RpcExplode(Vector3 at)
    {
        // أثر بصري بسيط: كرة بتكبر وتختفي — مفيش أصول مطلوبة
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.transform.position = at;
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        if (Awlamy.Feel.CameraImpulse.Instance != null) Awlamy.Feel.CameraImpulse.Instance.Explosion(at, _radius);
        var b = go.AddComponent<ExplosionFlash>();
        b.Seconds = _explosionSeconds;
        b.Radius = _radius;
    }
}
