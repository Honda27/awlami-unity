// PingSystem.cs — بينج على السيرفر، ماركر عند الكل.
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class PingSystem : NetworkBehaviour
{
    public enum PingKind { Enemy = 0, Loot = 1, Danger = 2, Go = 3 }

    [Header("الإعدادات")]
    [SerializeField] private float _cooldown = 1.5f;
    [SerializeField] private float _maxDistance = 150f;
    [SerializeField] private float _markerSeconds = 6f;
    [SerializeField] private float _markerSize = 0.6f;

    private double _lastPingAt = -99;
    private static readonly List<GameObject> _markers = new List<GameObject>();

    public bool CanPing => NetworkTime.time - _lastPingAt >= _cooldown;
    public float CooldownLeft => Mathf.Max(0f, _cooldown - (float)(NetworkTime.time - _lastPingAt));

    public void Ping(Vector3 worldPoint, PingKind kind)
    {
        if (!isLocalPlayer) return;
        if (!CanPing) { Debug.Log($"PING_REJECT reason=cooldown left={CooldownLeft:F2}"); return; }
        if (Vector3.Distance(transform.position, worldPoint) > _maxDistance)
        {
            Debug.Log($"PING_REJECT reason=range dist={Vector3.Distance(transform.position, worldPoint):F1} max={_maxDistance}");
            return;
        }
        _lastPingAt = NetworkTime.time;
        CmdPing(worldPoint, (int)kind);
    }

    [Command]
    private void CmdPing(Vector3 point, int kind)
    {
        if (Vector3.Distance(transform.position, point) > _maxDistance * 1.2f)
        {
            Debug.Log($"PING_REJECT reason=server_range netId={netId}");
            return;
        }
        Debug.Log($"PING_SENT netId={netId} kind={kind} pos={point.x:F1},{point.z:F1}");
        RpcShowPing(point, kind);
    }

    [ClientRpc]
    private void RpcShowPing(Vector3 point, int kind)
    {
        Debug.Log($"PING_SHOWN kind={kind} pos={point.x:F1},{point.z:F1}");
        SpawnMarker(point, (PingKind)kind);
    }

    private void SpawnMarker(Vector3 point, PingKind kind)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = $"PingMarker_{kind}";
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        go.transform.position = point + Vector3.up * 1.6f;
        go.transform.localScale = Vector3.one * _markerSize;

        var mat = new Material(Shader.Find("Unlit/Color"));
        mat.color = ColorFor(kind);
        go.GetComponent<MeshRenderer>().material = mat;

        var m = go.AddComponent<PingMarker>();
        m.Init(_markerSeconds);
        _markers.Add(go);
        if (_markers.Count > 24)
        {
            var old = _markers[0];
            _markers.RemoveAt(0);
            if (old != null) Destroy(old);
        }
    }

    private static Color ColorFor(PingKind kind)
    {
        switch (kind)
        {
            case PingKind.Enemy: return new Color(1f, 0.25f, 0.25f, 0.9f);
            case PingKind.Loot: return new Color(0.3f, 1f, 0.4f, 0.9f);
            case PingKind.Danger: return new Color(1f, 0.6f, 0.1f, 0.9f);
            default: return new Color(0.3f, 0.7f, 1f, 0.9f);
        }
    }
}

public class PingMarker : MonoBehaviour
{
    private float _life = 6f;
    private float _born;
    private Material _mat;
    private Color _base;

    public void Init(float seconds)
    {
        _life = seconds;
        _born = Time.time;
        _mat = GetComponent<MeshRenderer>()?.material;
        if (_mat != null) _base = _mat.color;
    }

    private void LateUpdate()
    {
        var cam = Camera.main;
        if (cam != null) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);

        float t = (Time.time - _born) / Mathf.Max(0.01f, _life);
        if (t >= 1f) { Destroy(gameObject); return; }
        if (_mat != null)
        {
            var c = _base;
            c.a = Mathf.Lerp(_base.a, 0f, t * t);
            _mat.color = c;
        }
        float pulse = 1f + Mathf.Sin(Time.time * 8f) * 0.06f;
        transform.localScale = Vector3.one * 0.6f * pulse;
    }
}
