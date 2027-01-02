// FurnitureLoader.cs — تحميل موديل أثاث واحد من StreamingAssets/Furniture.
// مشترك بين RoomFurniture وBuildingBuilder — مكان واحد للتحميل، مش نسختين.
//
// سطور التحقق: FURN_LOAD id=<file> ok=true tris=<n> · FURN_LOAD id=<file> ok=false err=<…>

using System;
using System.IO;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;
using UnityEngine.Networking;

namespace Awlamy.BattleRoyale.Housing
{
    public static class FurnitureLoader
    {
        public static string Folder => Path.Combine(Application.streamingAssetsPath, "Furniture");

        public static async Task<GameObject> LoadAsync(string file)
        {
            if (string.IsNullOrEmpty(file)) return null;

            string path = Path.Combine(Folder, file);
            byte[] bytes = null;

            if (path.Contains("://") || Application.platform == RuntimePlatform.Android)
            {
                using (var req = UnityWebRequest.Get(path))
                {
                    var op = req.SendWebRequest();
                    while (!op.isDone) await Task.Yield();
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
