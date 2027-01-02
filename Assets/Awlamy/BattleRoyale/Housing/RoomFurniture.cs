// RoomFurniture.cs — بيحط الأثاث الحقيقي جوه الأوضة، بسكيل المانيفست لكل موديل.
//
// الموديلات في StreamingAssets/Furniture/*.glb (منقولة من باكدج Quaternius الداخلي، CC0).
// السكيل بيتاخد من FurnitureCatalog — مش رقم في الكود، ومش سكيل واحد للباكدج.
//
// سطور التحقق:
//   ROOM_FURN_BEGIN n=<count>
//   FURN_LOAD id=<file> ok=true tris=<n>
//   FURN_SCALE id=<file> scale=<float> source=manifest
//   FURN_PLACE id=<file> scale=<float>
//   ROOM_FURN_END placed=<n> rejected=<n>

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;
using UnityEngine.Networking;

namespace Awlamy.BattleRoyale.Housing
{
    public sealed class RoomFurniture : MonoBehaviour
    {
        [Header("الربط")]
        [SerializeField] RoomBuilder _room;
        [SerializeField] FurnitureCatalog _catalog;

        [Header("الموديلات")]
        [Tooltip("أسماء ملفات GLB جوه StreamingAssets/Furniture. فاضية = كل اللي في المانيفست.")]
        [SerializeField] string[] _files;

        [Header("الترتيب")]
        [Tooltip("مسافة بين القطع على الأرضية (متر)")]
        [SerializeField] float _spacing = 0.9f;
        [Tooltip("ارتفاع القطعة عن الأرضية (متر)")]
        [SerializeField] float _yLift = 0f;

        public int Placed { get; private set; }
        public int Rejected { get; private set; }

        readonly List<GameObject> _spawned = new List<GameObject>();

        void Start()
        {
            if (_room == null) _room = GetComponent<RoomBuilder>();
            if (_catalog == null) _catalog = FurnitureCatalog.Instance;
            if (_catalog == null || !_catalog.Loaded)
            {
                Debug.LogError("ROOM_FURN no_catalog");
                return;
            }
            _ = PlaceAllAsync();
        }

        [ContextMenu("Place Furniture")]
        public void PlaceAll()
        {
            _ = PlaceAllAsync();
        }

        public async Task PlaceAllAsync()
        {
            Placed = 0;
            Rejected = 0;

            var files = _files != null && _files.Length > 0 ? _files : DefaultFiles();
            Debug.Log("ROOM_FURN_BEGIN n=" + files.Length);

            var floor = _room != null ? _room.Floor : null;
            var origin = floor != null ? floor.position : transform.position;
            float size = _room != null ? _room.FloorSize : 4f;
            int perRow = Mathf.Max(1, Mathf.FloorToInt(size / Mathf.Max(0.1f, _spacing)));

            for (int i = 0; i < files.Length; i++)
            {
                string file = files[i];
                var go = await LoadOneAsync(file);
                if (go == null) { Rejected++; continue; }

                // السكيل من المانيفست — والرفض لو مش مطابق
                if (!_catalog.ApplyManifestScale(go, file)) { Rejected++; Destroy(go); continue; }

                int cx = i % perRow;
                int cz = i / perRow;
                go.transform.position = origin + new Vector3(
                    (cx - (perRow - 1) * 0.5f) * _spacing,
                    _yLift,
                    cz * _spacing);
                go.name = "FURN_" + Path.GetFileNameWithoutExtension(file);

                _spawned.Add(go);
                Placed++;
            }

            Debug.Log("ROOM_FURN_END placed=" + Placed + " rejected=" + Rejected);
        }

        string[] DefaultFiles()
        {
            // المانيفست هو المصدر — مفيش قايمة مكررة في الكود
            var list = new List<string>();
            var e = _catalog != null ? _catalog.Count : 0;
            if (e > 0)
            {
                // نقرا الأسماء من المانيفست نفسه عن طريق الـResources
                var ta = Resources.Load<TextAsset>("furniture-manifest");
                if (ta != null)
                {
                    var m = JsonUtility.FromJson<FurnitureCatalog.Manifest>(ta.text);
                    if (m != null && m.items != null)
                        foreach (var it in m.items)
                            if (it != null && !string.IsNullOrEmpty(it.file)) list.Add(it.file);
                }
            }
            return list.ToArray();
        }

        async Task<GameObject> LoadOneAsync(string file)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Furniture", file);
            byte[] bytes = null;

            // Android: StreamingAssets جوه الـAPK — لازم UnityWebRequest
            if (path.Contains("://") || Application.platform == RuntimePlatform.Android)
            {
                using (var req = UnityWebRequest.Get(path))
                {
                    // UnityWebRequestAsyncOperation مالوش GetAwaiter — بنستنى بالاستطلاع.
                    var _op = req.SendWebRequest();
                    while (!_op.isDone) await Task.Yield();
#if UNITY_2020_2_OR_NEWER
                    if (req.result != UnityWebRequest.Result.Success)
#else
                    if (req.isNetworkError || req.isHttpError)
#endif
                    {
                        Debug.LogError("FURN_LOAD id=" + file + " ok=false err=" + req.error);
                        return null;
                    }
                    bytes = req.downloadHandler.data;
                }
            }
            else
            {
                try { bytes = File.ReadAllBytes(path); }
                catch (Exception e)
                {
                    Debug.LogError("FURN_LOAD id=" + file + " ok=false err=" + e.Message);
                    return null;
                }
            }

            if (bytes == null || bytes.Length == 0)
            {
                Debug.LogError("FURN_LOAD id=" + file + " ok=false err=empty");
                return null;
            }

            var gltf = new GltfImport();
            bool ok = await gltf.Load(bytes, new Uri(path.StartsWith("file://") ? path : "file://" + path));
            if (!ok)
            {
                Debug.LogError("FURN_LOAD id=" + file + " ok=false err=gltf");
                return null;
            }

            var root = new GameObject(file);
            await gltf.InstantiateMainSceneAsync(root.transform);

            int tris = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;

            Debug.Log("FURN_LOAD id=" + file + " ok=true tris=" + tris);
            return root;
        }
    }
}
