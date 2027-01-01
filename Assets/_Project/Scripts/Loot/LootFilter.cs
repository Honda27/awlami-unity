// LootFilter.cs — فلتر التقاط: بياخد اللي في القايمة وبيسيب الباقي.
using System.Collections.Generic;
using UnityEngine;
using ItemManager.Runtime;

public class LootFilter : MonoBehaviour
{
    [SerializeField] private bool _autoPickup = true;
    [SerializeField] private float _radius = 2.5f;
    [SerializeField] private float _scanInterval = 0.25f;
    [SerializeField] private int _maxPerScan = 2;

    [SerializeField] private string[] _allow = { "ammo", "med", "bandage", "armor", "helmet" };
    [SerializeField] private string[] _deny = { };

    private float _nextScan;
    private readonly Collider[] _hits = new Collider[32];
    private int _picked;
    private int _skipped;

    public bool AutoPickup { get => _autoPickup; set { _autoPickup = value; Debug.Log($"LOOTFILTER_AUTO={value}"); } }
    public int PickedCount => _picked;

    private void Start()
    {
        Debug.Log($"LOOTFILTER_READY auto={_autoPickup} radius={_radius} allow={_allow.Length} deny={_deny.Length}");
    }

    public void SetFilter(string[] allow, string[] deny)
    {
        _allow = allow ?? new string[0];
        _deny = deny ?? new string[0];
        Debug.Log($"LOOTFILTER_FILTER allow={_allow.Length} deny={_deny.Length}");
    }

    private void Update()
    {
        if (!_autoPickup) return;
        if (Time.time < _nextScan) return;
        _nextScan = Time.time + _scanInterval;

        int n = Physics.OverlapSphereNonAlloc(transform.position, _radius, _hits);
        int taken = 0;
        for (int i = 0; i < n && taken < _maxPerScan; i++)
        {
            var pickup = _hits[i].GetComponentInParent<ItemPickup>();
            if (pickup == null) continue;

            string id = pickup.Definition != null ? pickup.Definition.id : null;
            if (string.IsNullOrEmpty(id)) continue;

            if (!Matches(id))
            {
                _skipped++;
                if (_skipped % 20 == 1) Debug.Log($"LOOTFILTER_SKIP id={id}");
                continue;
            }

            pickup.Interact();
            taken++;
            _picked++;
            Debug.Log($"LOOTFILTER_PICK id={id} total={_picked}");
        }
    }

    private bool Matches(string id)
    {
        string lower = id.ToLowerInvariant();
        for (int i = 0; i < _deny.Length; i++)
            if (!string.IsNullOrEmpty(_deny[i]) && lower.Contains(_deny[i].ToLowerInvariant())) return false;
        if (_allow.Length == 0) return true;
        for (int i = 0; i < _allow.Length; i++)
            if (!string.IsNullOrEmpty(_allow[i]) && lower.Contains(_allow[i].ToLowerInvariant())) return true;
        return false;
    }
}
