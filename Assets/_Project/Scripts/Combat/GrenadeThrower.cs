// GrenadeThrower.cs — بيرمي قنبلة. بيتبني في اللحظة (مفيش بريفاب مطلوب).
// العميل بيطلب، السيرفر هو اللي بيولّد القنبلة ويحسب الضرر.

using Mirror;
using UnityEngine;

public sealed class GrenadeThrower : NetworkBehaviour
{
    [SerializeField] private float _cooldown = 1.2f;
    [SerializeField] private float _throwForce = 14f;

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
