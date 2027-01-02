// GrenadeThrower.cs — بيرمي قنبلة. بيتبني في اللحظة (مفيش بريفاب مطلوب).
// العميل بيطلب، السيرفر هو اللي بيولّد القنبلة ويحسب الضرر.

using Mirror;
using UnityEngine;

public sealed class GrenadeThrower : NetworkBehaviour
{
    [SerializeField] private float _cooldown = 1.2f;
    [SerializeField] private float _throwForce = 14f;

    [Tooltip("معرّف القنبلة في الجرد. فاضي = بيجرّب الأسماء المعروفة وبعدها بيطبع سطر.")]
    [SerializeField] private string _grenadeItemId = "";
    static readonly string[] KnownIds = { "grenade", "frag", "ordnance", "arc_star", "thermite" };

    private float _next;

    void Update()
    {
        if (!isLocalPlayer) return;
        if (Input.GetKeyDown(KeyCode.G)) TryThrow();
    }

    public void TryThrow()
    {
        if (Time.time < _next) return;
        _next = Time.time + _cooldown;
        CmdThrow(transform.position + transform.forward * 0.6f + Vector3.up * 0.4f, transform.forward + Vector3.up * 0.25f);
    }

    [Command]
    void CmdThrow(Vector3 origin, Vector3 dir)
    {
        // ٢ يناير: الرمي كان بلا حد — cooldown بس ومفيش خصم من الجرد.
        var inv = GetComponentInParent<Awlamy.Loot.PlayerInventory>();
        if (inv != null)
        {
            string used = null;
            if (!string.IsNullOrEmpty(_grenadeItemId) && inv.ServerCountOf(_grenadeItemId) > 0) used = _grenadeItemId;
            if (used == null)
                for (int i = 0; i < KnownIds.Length; i++)
                    if (inv.ServerCountOf(KnownIds[i]) > 0) { used = KnownIds[i]; break; }
            if (used == null) { Debug.Log($"GRENADE_CONSUME_SKIP netId={netId} reason=no_grenade_in_inventory"); return; }
            inv.ServerRemove(used, 1);
            Debug.Log($"GRENADE_CONSUME id={used} netId={netId}");
        }
        else Debug.Log($"GRENADE_CONSUME_SKIP netId={netId} reason=no_inventory");

        var go = new GameObject("Grenade");
        go.transform.position = origin;
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.4f;
        var col = go.AddComponent<SphereCollider>();
        col.radius = 0.12f;
        var g = go.AddComponent<Grenade>();
        NetworkServer.Spawn(go);
        g.ServerThrow(netId.ToString(), origin, dir.normalized * _throwForce);
        Debug.Log($"GRENADE_SPAWN owner={netId}");
    }
}
