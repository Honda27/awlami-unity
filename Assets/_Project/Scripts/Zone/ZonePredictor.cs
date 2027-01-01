// ZonePredictor.cs — بيتوقّع الحلقة الجاية من الزون.
using UnityEngine;

public class ZonePredictor : MonoBehaviour
{
    public struct Ring
    {
        public Vector3 Center;
        public float Radius;
        public bool Valid;
    }

    [SerializeField] private float _refresh = 1f;

    private float _nextRefresh;
    private Ring _current;
    private Ring _next;

    public Ring Current => _current;
    public Ring Next => _next;

    private void OnEnable()
    {
        EventBus.OnZonePhaseChanged += HandlePhaseChanged;
        Debug.Log("ZONEPREDICT_READY");
    }

    private void OnDisable()
    {
        EventBus.OnZonePhaseChanged -= HandlePhaseChanged;
    }

    private void HandlePhaseChanged(int phase)
    {
        Refresh(force: true);
    }

    private void Update()
    {
        if (Time.time < _nextRefresh) return;
        _nextRefresh = Time.time + _refresh;
        Refresh(force: false);
    }

    public void Refresh(bool force)
    {
        var zm = ZoneManager.Instance;
        if (zm == null) { if (force) Debug.Log("ZONEPREDICT_NONE reason=no_zone_manager"); return; }

        _current = new Ring { Center = zm.CurrentCenter, Radius = zm.CurrentRadius, Valid = zm.CurrentRadius > 0.01f };

        if (zm.NextRadius <= 0.01f)
        {
            _next = new Ring { Valid = false };
            if (force) Debug.Log("ZONEPREDICT_NONE reason=no_next_phase");
            return;
        }

        _next = new Ring { Center = zm.NextCenter, Radius = zm.NextRadius, Valid = true };

        if (force)
        {
            Debug.Log($"ZONEPREDICT_NEXT center={_next.Center.x:F1},{_next.Center.z:F1} radius={_next.Radius:F0} cur_radius={_current.Radius:F0} shrinking={zm.IsShrinking}");
        }
    }

    public bool IsOutsideNext(Vector3 worldPos)
    {
        if (!_next.Valid) return false;
        Vector3 flat = new Vector3(worldPos.x, 0f, worldPos.z);
        Vector3 c = new Vector3(_next.Center.x, 0f, _next.Center.z);
        return Vector3.Distance(flat, c) > _next.Radius;
    }

    public float DistanceToNextEdge(Vector3 worldPos)
    {
        if (!_next.Valid) return 0f;
        Vector3 flat = new Vector3(worldPos.x, 0f, worldPos.z);
        Vector3 c = new Vector3(_next.Center.x, 0f, _next.Center.z);
        return Vector3.Distance(flat, c) - _next.Radius;
    }

    private void OnDrawGizmosSelected()
    {
        if (_next.Valid)
        {
            Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(new Vector3(_next.Center.x, 0f, _next.Center.z), _next.Radius);
        }
    }
}
