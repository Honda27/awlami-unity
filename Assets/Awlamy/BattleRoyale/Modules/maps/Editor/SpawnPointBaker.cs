#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Awlamy.BattleRoyale.Maps.EditorTools
{
    /// <summary>
    /// One menu item that fills the open scene with spawn points: plans them with SpawnPointPlanner,
    /// drops each one onto the terrain with a raycast, and parents them under a single object.
    /// This is how a 30-spawn map becomes a 100-spawn map without hand-placing anything.
    /// </summary>
    public static class SpawnPointBaker
    {
        [MenuItem("Awlamy/Battle Royale/Bake 100 Spawn Points")]
        public static void Bake()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogError("Open a scene first.");
                return;
            }

            var existing = GameObject.Find("SpawnPoints_100");
            if (existing != null) Object.DestroyImmediate(existing);

            var parent = new GameObject("SpawnPoints_100");
            var points = SpawnPointPlanner.Plan(1000f, 1000f, MapCatalog.SpawnTarget, 15f, scene.name.GetHashCode());

            int placed = 0;
            for (int i = 0; i < points.Count; i++)
            {
                var go = new GameObject($"SpawnPoint_{i + 1:000}");
                go.transform.SetParent(parent.transform);

                float x = points[i].X;
                float z = points[i].Z;
                float y = 0f;

                if (Physics.Raycast(new Vector3(x, 1000f, z), Vector3.down, out RaycastHit hit, 2000f))
                    y = hit.point.y;

                go.transform.position = new Vector3(x, y, z);
                placed++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[SpawnPointBaker] placed {placed} spawn points in '{scene.name}'.");
        }
    }
}
#endif
