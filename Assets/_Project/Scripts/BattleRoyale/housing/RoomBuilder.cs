// RoomBuilder.cs — أوضة ٤×٤ من بريميتيفز، عشان نظام الأثاث يتشاف شغال.
// ملف جديد. مابيلمسش أي ملف موجود. مفيش أصول ولا موديلات.
//
// بيبني: أرضية ٤×٤ · ٣ حوائط كاملة · حيطة رابعة فيها **باب ١×٢٫١** · سقف ·
//        لمبة جوّه · نقطة ظهور للاعب في النص.
// وبيوفّر سطح للأثاث (الأرضية) ومكان للكاميرا.
//
// الاستخدام: حط المكوّن على GameObject فاضي، وشغّل. أو نادي Build() من الكود.
//
// سطور التحقق: ROOM_BUILD walls=… door=1 floor=4x4 · ROOM_READY colliders=…

using System.Collections.Generic;
using UnityEngine;

namespace Awlamy.BattleRoyale.Housing
{
    public sealed class RoomBuilder : MonoBehaviour
    {
        [Header("المقاسات")]
        [SerializeField] float _size = 4f;
        [SerializeField] float _height = 2.8f;
        [SerializeField] float _thickness = 0.2f;

        [Header("الباب")]
        [SerializeField] float _doorWidth = 1f;
        [SerializeField] float _doorHeight = 2.1f;
        [SerializeField] bool _doorOnNorthWall = true;

        [Header("الشكل")]
        [SerializeField] Material _wallMaterial;
        [SerializeField] Material _floorMaterial;
        [SerializeField] bool _withCeiling = true;
        [SerializeField] bool _withLight = true;

        [Header("تجربة الأثاث")]
        [SerializeField] bool _placeDemoFurniture = false;

        public Transform Floor { get; private set; }
<<<<<<< HEAD
        public float FloorSize { get { return _size; } }
=======
        public float FloorSize => _size;
>>>>>>> feat/ui-rule-landscape
        public Vector3 SpawnPoint => transform.position + new Vector3(0f, 0.1f, 0f);

        readonly List<GameObject> _built = new List<GameObject>();

        void Awake()
        {
            if (_built.Count == 0) Build();
        }

        [ContextMenu("Build Room")]
        public void Build()
        {
            Clear();

            var root = new GameObject("Room").transform;
            root.SetParent(transform, false);
            _built.Add(root.gameObject);

            // الأرضية
            var floor = Box(root, "Floor",
                new Vector3(0f, -_thickness * 0.5f, 0f),
                new Vector3(_size, _thickness, _size),
                _floorMaterial);
            Floor = floor.transform;

            float half = _size * 0.5f;

            // حيطة شمال (فيها الباب) أو كاملة
            if (_doorOnNorthWall) BuildWallWithDoor(root, half);
            else Wall(root, "Wall_N", new Vector3(0f, _height * 0.5f, half), new Vector3(_size, _height, _thickness));

            // باقي الحيطة
            Wall(root, "Wall_S", new Vector3(0f, _height * 0.5f, -half), new Vector3(_size, _height, _thickness));
            Wall(root, "Wall_E", new Vector3(half, _height * 0.5f, 0f), new Vector3(_thickness, _height, _size));
            Wall(root, "Wall_W", new Vector3(-half, _height * 0.5f, 0f), new Vector3(_thickness, _height, _size));

            // السقف
            if (_withCeiling)
                Box(root, "Ceiling", new Vector3(0f, _height, 0f), new Vector3(_size, _thickness, _size), _wallMaterial);

            // اللمبة
            if (_withLight)
            {
                var lightGo = new GameObject("RoomLight");
                lightGo.transform.SetParent(root, false);
                lightGo.transform.localPosition = new Vector3(0f, _height - 0.3f, 0f);
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = _size * 1.2f;
                l.intensity = 1.4f;
                l.color = new Color(1f, 0.95f, 0.86f);
                _built.Add(lightGo);
            }

            int colliders = root.GetComponentsInChildren<Collider>().Length;
            Debug.Log($"ROOM_BUILD walls=4 door={(_doorOnNorthWall ? 1 : 0)} floor={(int)_size}x{(int)_size} height={_height}");
            Debug.Log($"ROOM_READY colliders={colliders} spawn={SpawnPoint}");
        }

        void BuildWallWithDoor(Transform root, float half)
        {
            float sideWidth = (_size - _doorWidth) * 0.5f;
            float sideOffset = (_doorWidth * 0.5f) + (sideWidth * 0.5f);
            float z = half;

            Wall(root, "Wall_N_L", new Vector3(-sideOffset, _height * 0.5f, z), new Vector3(sideWidth, _height, _thickness));
            Wall(root, "Wall_N_R", new Vector3(sideOffset, _height * 0.5f, z), new Vector3(sideWidth, _height, _thickness));

            float lintelHeight = _height - _doorHeight;
            if (lintelHeight > 0.01f)
                Wall(root, "Wall_N_Lintel",
                    new Vector3(0f, _doorHeight + lintelHeight * 0.5f, z),
                    new Vector3(_doorWidth, lintelHeight, _thickness));
        }

        void Wall(Transform root, string name, Vector3 localPos, Vector3 size)
        {
            Box(root, name, localPos, size, _wallMaterial);
        }

        GameObject Box(Transform root, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            _built.Add(go);
            return go;
        }

        void Clear()
        {
            foreach (var go in _built)
                if (go != null) DestroyImmediate(go);
            _built.Clear();
        }

        /// <summary>سطح الأرضية — بيتحط في _surfaceMask بتاع FurniturePlacement.</summary>
        public Transform Surface() => Floor;
    }
}
