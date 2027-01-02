// BuildingBuilder.cs — بيبني واحد من الستة أنواع: أرضيات وحوائط بوكسات + أثاث في الأوض.
//
// التخطيط جاي من BuildingPlan (مقاس ومبوّب في Tests/building_plan_test.py).
// التوزيع جاي من BuildingFurniture (مقاس ومبوّب في Tests/building_furniture_test.py).
// سكيل كل قطعة من FurnitureCatalog (المانيفست) — مفيش سكيل في الكود.
//
// سطور التحقق:
//   BUILDING type=<key> rooms=<n> pieces=<n> door_path=<bool>
//   BUILDING_ROOM type=<key> idx=<i> kind=<k> pieces=<n>
//   BUILDING_FURN type=<key> piece=<file> room=<i> scale=<f>

using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Awlamy.BattleRoyale.Housing
{
    public sealed class BuildingBuilder : MonoBehaviour
    {
        [Header("النوع")]
        [Tooltip("residential · school · hospital · warehouse · market · mosque")]
        [SerializeField] string _type = "residential";

        [Header("المقاسات (من BuildingPlan)")]
        [SerializeField] float _doorWidth = BuildingPlan.DoorW;
        [SerializeField] float _doorHeight = BuildingPlan.DoorH;

        [Header("المواد")]
        [SerializeField] Material _floorMaterial;
        [SerializeField] Material _wallMaterial;

        [Header("الأثاث")]
        [SerializeField] FurnitureCatalog _catalog;
        [SerializeField] bool _withFurniture = true;

        public BuildingPlan.Plan Plan { get; private set; }
        public int PiecesPlaced { get; private set; }
        /// <summary>٢ يناير: عدّاد الأثاث اللي اتحمّل فعلًا — البوابة بتقيس ده، مش ملفات على الديسك.</summary>
        public int FurnitureLoaded { get; private set; }

        readonly List<GameObject> _built = new List<GameObject>();

        void Start()
        {
            Build();
        }

        [ContextMenu("Build Building")]
        public void Build()
        {
            Clear();
            var spec = BuildingPlan.GetSpec(_type);
            if (spec == null)
            {
                Debug.LogError("BUILDING type=" + _type + " spec_missing");
                return;
            }

            Plan = BuildingPlan.Build(spec);
            if (!Plan.Fits)
            {
                Debug.LogError("BUILDING type=" + _type + " does_not_fit used=" + Plan.UsedOnFloor0
                               + " floor=" + Plan.FloorArea[0]);
                return;
            }

            for (int f = 0; f < spec.Floors; f++)
                BuildFloor(spec, f);

            var table = BuildingFurniture.KindsFor(spec.Key);
            if (table.Length != Plan.Rooms.Count)
                Debug.LogError("BF_ROOMS type=" + spec.Key + " table=" + table.Length + " plan=" + Plan.Rooms.Count);
            // مصفوفة بعدد الأوض بالظبط — الجدول لو أقصر، آخر نوع بيتكرر بدل ما يحصل IndexOutOfRange
            var kinds = new string[Plan.Rooms.Count];
            for (int i = 0; i < kinds.Length; i++)
                kinds[i] = i < table.Length ? table[i] : (table.Length > 0 ? table[table.Length - 1] : "living");
            for (int i = 0; i < Plan.Rooms.Count; i++)
            {
                int per = BuildingFurniture.PiecesFor(kinds[i]);
                Debug.Log("BUILDING_ROOM type=" + spec.Key + " idx=" + i + " kind=" + kinds[i] + " pieces=" + per);
            }

            bool reach = BuildingPlan.AllReachable(Plan);
            Debug.Log("BUILDING type=" + spec.Key + " rooms=" + Plan.Rooms.Count
                      + " pieces=" + PiecesPlaced + " door_path=" + reach
                      + " furniture=" + FurnitureLoaded);

            if (_withFurniture) _ = PlaceFurnitureAsync(spec, kinds);
        }

        void BuildFloor(BuildingPlan.Spec spec, int f)
        {
            var root = new GameObject("Floor_" + f).transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0f, f * BuildingPlan.FloorH, 0f);
            _built.Add(root.gameObject);

            float t = BuildingPlan.WallT;
            // أرضية
            Box(root, "Slab", new Vector3(spec.W * 0.5f, -t * 0.5f, spec.D * 0.5f),
                new Vector3(spec.W, t, spec.D), _floorMaterial);

            // حوائط المحيط
            Box(root, "Wall_N", new Vector3(spec.W * 0.5f, BuildingPlan.FloorH * 0.5f, 0f),
                new Vector3(spec.W, BuildingPlan.FloorH, t), _wallMaterial);
            Box(root, "Wall_S", new Vector3(spec.W * 0.5f, BuildingPlan.FloorH * 0.5f, spec.D),
                new Vector3(spec.W, BuildingPlan.FloorH, t), _wallMaterial);
            Box(root, "Wall_W", new Vector3(0f, BuildingPlan.FloorH * 0.5f, spec.D * 0.5f),
                new Vector3(t, BuildingPlan.FloorH, spec.D), _wallMaterial);

            // حيطة الشرق فيها فتحة الباب الرئيسي
            float side = (BuildingPlan.FloorH - _doorHeight) * 0.5f;
            Box(root, "Wall_E_top", new Vector3(spec.W, _doorHeight + side, spec.D * 0.5f),
                new Vector3(t, BuildingPlan.FloorH - _doorHeight, spec.D), _wallMaterial);
            Box(root, "Wall_E_a", new Vector3(spec.W, BuildingPlan.FloorH * 0.5f, (spec.D - _doorWidth) * 0.25f),
                new Vector3(t, BuildingPlan.FloorH, (spec.D - _doorWidth) * 0.5f), _wallMaterial);
            Box(root, "Wall_E_b", new Vector3(spec.W, BuildingPlan.FloorH * 0.5f, spec.D - (spec.D - _doorWidth) * 0.25f),
                new Vector3(t, BuildingPlan.FloorH, (spec.D - _doorWidth) * 0.5f), _wallMaterial);

            // حوائط الممر — بفتحة باب لكل أوضة
            bool alongX = spec.W >= spec.D;
            float corridorMid = (alongX ? spec.D : spec.W) * 0.5f;
            float half = BuildingPlan.CorridorW * 0.5f;
            foreach (var r in Plan.Rooms)
            {
                if (r.Floor != f) continue;
                if (alongX)
                {
                    float zWall = r.Z < corridorMid ? corridorMid - half : corridorMid + half;
                    AddWallWithDoor(root, "CW_" + r.Index, new Vector3(r.X, 0f, zWall),
                                    new Vector3(r.W, 1f, t), alongX: true);
                }
                else
                {
                    float xWall = r.X < corridorMid ? corridorMid - half : corridorMid + half;
                    AddWallWithDoor(root, "CW_" + r.Index, new Vector3(xWall, 0f, r.Z),
                                    new Vector3(t, 1f, r.D), alongX: false);
                }
            }
        }

        void AddWallWithDoor(Transform root, string name, Vector3 origin, Vector3 size, bool alongX)
        {
            float span = alongX ? size.x : size.z;
            float door = Mathf.Min(_doorWidth, span * 0.6f);
            float seg = (span - door) * 0.5f;
            float t = BuildingPlan.WallT;
            float h = BuildingPlan.FloorH;

            if (alongX)
            {
                Box(root, name + "_a", origin + new Vector3(seg * 0.5f, h * 0.5f, 0f),
                    new Vector3(seg, h, t), _wallMaterial);
                Box(root, name + "_b", origin + new Vector3(span - seg * 0.5f, h * 0.5f, 0f),
                    new Vector3(seg, h, t), _wallMaterial);
                Box(root, name + "_top", origin + new Vector3(span * 0.5f, _doorHeight + (h - _doorHeight) * 0.5f, 0f),
                    new Vector3(door, h - _doorHeight, t), _wallMaterial);
            }
            else
            {
                Box(root, name + "_a", origin + new Vector3(0f, h * 0.5f, seg * 0.5f),
                    new Vector3(t, h, seg), _wallMaterial);
                Box(root, name + "_b", origin + new Vector3(0f, h * 0.5f, span - seg * 0.5f),
                    new Vector3(t, h, seg), _wallMaterial);
                Box(root, name + "_top", origin + new Vector3(0f, _doorHeight + (h - _doorHeight) * 0.5f, span * 0.5f),
                    new Vector3(t, h - _doorHeight, door), _wallMaterial);
            }
        }

        async Task PlaceFurnitureAsync(BuildingPlan.Spec spec, string[] kinds)
        {
            if (_catalog == null) _catalog = FurnitureCatalog.Instance;
            if (_catalog == null || !_catalog.Loaded)
            {
                Debug.LogError("BUILDING_FURN type=" + spec.Key + " no_catalog");
                return;
            }

            for (int i = 0; i < Plan.Rooms.Count; i++)
            {
                var room = Plan.Rooms[i];
                var pool = BuildingFurniture.SuitableFor(kinds[i]);
                int n = BuildingFurniture.PiecesFor(kinds[i]);
                if (pool == null || pool.Length == 0)
                {
                    Debug.LogError("BUILDING_FURN type=" + spec.Key + " room=" + i + " empty_pool kind=" + kinds[i]);
                    continue;
                }

                for (int j = 0; j < n; j++)
                {
                    string file = pool[j % pool.Length];
                    var go = await FurnitureLoader.LoadAsync(file);
                    if (go == null) continue;
                    if (!_catalog.ApplyManifestScale(go, file)) { Destroy(go); continue; }

                    // توزيع داخل الأوضة على شبكة ٣×١
                    float gx = room.X + room.W * ((j % 3) + 0.5f) / 3f;
                    float gz = room.Z + room.D * 0.5f;
                    float y = room.Floor * BuildingPlan.FloorH;
                    go.transform.position = new Vector3(gx, y, gz);
                    go.transform.SetParent(transform, true);

                    PiecesPlaced++;
                    FurnitureLoaded++;
                    Debug.Log("BUILDING_FURN type=" + spec.Key + " piece=" + file + " room=" + i
                              + " scale=" + _catalog.GetScale(file).ToString("0.000"));
                }
            }
        }

        GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            _built.Add(go);
            return go;
        }

        void Clear()
        {
            foreach (var g in _built) if (g != null) Destroy(g);
            _built.Clear();
            PiecesPlaced = 0;
        }
    }
}
