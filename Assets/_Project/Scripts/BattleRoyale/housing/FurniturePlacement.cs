// FurniturePlacement.cs — وضع الأثاث على شبكة، بحفظ وتحميل ومنع تراكب.
// ملف جديد. مابيلمسش أي ملف موجود.
//
// الفكرة: اللاعب يختار قطعة، يشوف نسخة شبح، يلفّها، ويثبّتها على شبكة.
// كل قطعة بتتحفظ بموضعها ودورانها، وبتترجع زي ما هي.
//
// الحفظ: {persistentDataPath}/furniture.json
//
// سطور التحقق: FURN_READY · FURN_GHOST · FURN_PLACE · FURN_REJECT · FURN_REMOVE

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Awlamy.BattleRoyale.Housing
{
    public sealed class FurniturePlacement : MonoBehaviour
    {
        [Serializable]
        public sealed class ItemDef
        {
            public string id;
            public GameObject prefab;
            public Vector2 footprint = new Vector2(1f, 1f);   // بالمتر
            public bool wallMounted;
        }

        [Serializable]
        public sealed class Placed
        {
            public string id;
            public float x, y, z;
            public float rotY;
        }

        [Serializable]
        sealed class SaveFile
        {
            public List<Placed> items = new List<Placed>();
        }

        [Header("الكتالوج")]
        [SerializeField] ItemDef[] _catalog;

        [Header("الشبكة")]
        [SerializeField] float _cell = 0.5f;
        [SerializeField] float _maxDistance = 6f;
        [SerializeField] LayerMask _surfaceMask = ~0;
        [SerializeField] LayerMask _blockingMask = ~0;

        [Header("حدود المكان (من OpenRA: IsCloseEnoughToBase)")]
        [Tooltip("حدود المنطقة المسموح فيها بالوضع. فاضية = أي مكان.")]
        [SerializeField] Collider _bounds;
        [Tooltip("أقصى ميل للسطح بالدرجات — يمنع الوضع على حيطة مايلة")]
        [SerializeField] float _maxSlopeDegrees = 12f;

        [Header("الشبح")]
        [SerializeField] Material _ghostMaterial;

        public bool IsPlacing { get; private set; }

        SaveFile _save = new SaveFile();
        string _path;
        GameObject _ghost;
        ItemDef _current;
        float _rotY;
        Vector3 _ghostPos;
        bool _valid;
        string _invalidReason = "";

        void Awake()
        {
            _path = Path.Combine(Application.persistentDataPath, "furniture.json");
            Load();
            Debug.Log($"FURN_READY catalog={(_catalog == null ? 0 : _catalog.Length)} placed={_save.items.Count} path={_path}");
        }

        void Start()
        {
            foreach (var p in _save.items) Spawn(p);
        }

        // ---------- التحديد ----------

        public void Begin(string itemId)
        {
            var def = Find(itemId);
            if (def == null || def.prefab == null)
            {
                Debug.Log($"FURN_REJECT reason=unknown_item id={itemId}");
                return;
            }
            Cancel();
            _current = def;
            _rotY = 0f;
            _ghost = Instantiate(def.prefab);
            _ghost.name = "GHOST_" + def.id;
            foreach (var c in _ghost.GetComponentsInChildren<Collider>()) c.enabled = false;
            if (_ghostMaterial != null)
                foreach (var r in _ghost.GetComponentsInChildren<Renderer>())
                    r.sharedMaterial = _ghostMaterial;

            IsPlacing = true;
            Debug.Log($"FURN_GHOST id={def.id}");
        }

        public void Rotate(float degrees)
        {
            _rotY = Mathf.Repeat(_rotY + degrees, 360f);
        }

        public void Cancel()
        {
            if (_ghost != null) Destroy(_ghost);
            _ghost = null;
            IsPlacing = false;
            _current = null;
        }

        void Update()
        {
            if (!IsPlacing || _ghost == null) return;

            var cam = Camera.main;
            if (cam == null) return;

            var ray = cam.ScreenPointToRay(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f));
            if (Physics.Raycast(ray, out var hit, _maxDistance, _surfaceMask))
            {
                _ghostPos = Snap(hit.point);
                _ghost.transform.position = _ghostPos;
                _ghost.transform.rotation = Quaternion.Euler(0f, _rotY, 0f);

                float slope = Vector3.Angle(hit.normal, Vector3.up);
                bool inside = _bounds == null || _bounds.bounds.Contains(_ghostPos);
                bool flat = slope <= _maxSlopeDegrees;

                _valid = inside && flat && !Blocked(_ghostPos, _current);
                _invalidReason = !inside ? "outside_bounds" : (!flat ? "too_steep" : (Blocked(_ghostPos, _current) ? "blocked" : ""));
            }
            else
            {
                _valid = false;
                _invalidReason = "no_surface";
            }
        }

        Vector3 Snap(Vector3 p) => new Vector3(
            Mathf.Round(p.x / _cell) * _cell,
            p.y,
            Mathf.Round(p.z / _cell) * _cell);

        bool Blocked(Vector3 pos, ItemDef def)
        {
            var half = new Vector3(def.footprint.x * 0.5f, 0.5f, def.footprint.y * 0.5f);
            var hits = Physics.OverlapBox(pos + Vector3.up * half.y, half, Quaternion.identity, _blockingMask);
            foreach (var h in hits)
                if (h != null && !h.transform.IsChildOf(_ghost.transform)) return true;
            return false;
        }

        // ---------- التثبيت ----------

        public bool Confirm()
        {
            if (!IsPlacing || _current == null)
            {
                Debug.Log("FURN_REJECT reason=not_placing");
                return false;
            }
            if (!_valid)
            {
                Debug.Log($"FURN_REJECT reason={(_invalidReason.Length == 0 ? "invalid_spot" : _invalidReason)}");
                return false;
            }

            var placed = new Placed
            {
                id = _current.id,
                x = _ghostPos.x,
                y = _ghostPos.y,
                z = _ghostPos.z,
                rotY = _rotY
            };
            _save.items.Add(placed);
            Save();
            Spawn(placed);
            Debug.Log($"FURN_PLACE id={placed.id} pos={placed.x:F1},{placed.y:F1},{placed.z:F1} rot={placed.rotY:F0} count={_save.items.Count}");
            Cancel();
            return true;
        }

        public bool RemoveAt(int index)
        {
            if (index < 0 || index >= _save.items.Count)
            {
                Debug.Log($"FURN_REJECT reason=bad_index index={index}");
                return false;
            }
            var p = _save.items[index];
            _save.items.RemoveAt(index);
            Save();

            var marker = transform.Find("FURN_" + p.id + "_" + index);
            if (marker != null) Destroy(marker.gameObject);
            Debug.Log($"FURN_REMOVE id={p.id} index={index} left={_save.items.Count}");
            return true;
        }

        void Spawn(Placed p)
        {
            var def = Find(p.id);
            if (def == null || def.prefab == null) return;
            var go = Instantiate(def.prefab, new Vector3(p.x, p.y, p.z), Quaternion.Euler(0f, p.rotY, 0f));
            go.name = "FURN_" + p.id + "_" + _save.items.IndexOf(p);
            go.transform.SetParent(transform, true);
        }

        ItemDef Find(string id)
        {
            if (_catalog == null) return null;
            foreach (var d in _catalog) if (d != null && d.id == id) return d;
            return null;
        }

        // ---------- الحفظ ----------

        void Load()
        {
            try
            {
                if (!File.Exists(_path)) return;
                var loaded = JsonUtility.FromJson<SaveFile>(File.ReadAllText(_path));
                if (loaded != null) _save = loaded;
            }
            catch (Exception e) { Debug.LogWarning($"FURN_LOAD_FAIL {e.Message}"); }
        }

        void Save()
        {
            try { File.WriteAllText(_path, JsonUtility.ToJson(_save, true)); }
            catch (Exception e) { Debug.LogWarning($"FURN_SAVE_FAIL {e.Message}"); }
        }
    }
}
