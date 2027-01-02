#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Awlamy.EditorTools
{
    /// <summary>
    /// قياس أثاث البيوت من الـGLB اللي بيتشحن في البناء — بالـnode transforms، مش بالـaccessor الخام.
    /// الارتفاع في المشهد = ارتفاع الميش بعد الـnode × معامل المانيفست (الكتالوج بيطبّقه وقت التركيب).
    /// المتوقع: كرسي ٠٫٩٠٠ · طربيزة ٠٫٧٥٠ · أدراج ٠٫٩٠٠ · سرير ٠٫٥٥٠ — سماحية ١٠٪.
    /// </summary>
    public static class FurnitureMeasure
    {
        const string FURN = "Assets/StreamingAssets/Furniture/";
        const string MANIFEST = "Assets/Awlamy/BattleRoyale/Housing/Furniture/Resources/furniture-manifest.json";

        static readonly (string file, string label, float height)[] All =
        {
            ("Chair_1.glb",              "Chair_1",      0.900f),
            ("table-120x75x80.glb",      "table",        0.750f),
            ("drawer-unit-80x90x45.glb", "drawer_unit",  0.900f),
            ("bed-single-90x55x190.glb", "bed_single",   0.550f),
        };

        [MenuItem("Awlamy/Furniture/Measure All")]
        public static void MeasureAll() { foreach (var (f, l, h) in All) Measure(FURN + f, l, h); }
        public static void MeasureChair() { MeasureAll(); }

        static JObject ReadManifest()
        {
            if (!File.Exists(MANIFEST)) return null;
            try { return JObject.Parse(File.ReadAllText(MANIFEST)); } catch { return null; }
        }

        static float ManifestScale(JObject man, string file)
        {
            var items = man?["items"] as JArray;
            if (items == null) return 1f;
            foreach (var it in items)
                if ((string)it["file"] == file && it["scale"] != null) return (float)it["scale"];
            return 1f;
        }

        public static void Measure(string path, string label, float expectedMeters)
        {
            if (!File.Exists(path)) { Debug.Log("GATE_FURNITURE missing=" + path); return; }
            byte[] bytes = File.ReadAllBytes(path);
            string json = null;
            int off = 12;
            while (off + 8 <= bytes.Length)
            {
                int len = System.BitConverter.ToInt32(bytes, off); off += 4;
                int type = System.BitConverter.ToInt32(bytes, off); off += 4;
                if (len < 0 || off + len > bytes.Length) break;
                if (type == 0x4E4F534A) json = Encoding.UTF8.GetString(bytes, off, len);
                off += len;
            }
            if (json == null) { Debug.Log("GATE_FURNITURE bad_glb=" + path); return; }

            var root = JObject.Parse(json);
            var nodes = root["nodes"] as JArray;
            var meshes = root["meshes"] as JArray;
            var accs = root["accessors"] as JArray;
            if (nodes == null || meshes == null || accs == null) { Debug.Log("GATE_FURNITURE empty=" + path); return; }

            Vector3 bmin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 bmax = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            var scaleVals = new List<float>();

            Walk(root, nodes, meshes, accs, root["scenes"]?[root["scene"] != null ? (int)root["scene"] : 0]?["nodes"] as JArray,
                 Matrix4x4.identity, ref bmin, ref bmax, scaleVals);

            Vector3 size = bmax - bmin;
            float manScale = ManifestScale(ReadManifest(), Path.GetFileName(path));
            float rawH = size.y;
            float sceneH = rawH * manScale;
            float diff = Mathf.Abs(sceneH - expectedMeters);
            float nodeScale = scaleVals.Count > 0 ? scaleVals[0] : 1f;
            bool uniform = true;
            foreach (var s in scaleVals) if (Mathf.Abs(s - nodeScale) > 0.0001f) uniform = false;

            Debug.Log($"GATE_FURNITURE label={label} file={Path.GetFileName(path)} " +
                      $"node_scale={nodeScale.ToString("0.###")} uniform={uniform} nodes={nodes.Count} " +
                      $"size_m=({size.x.ToString("0.###")},{size.y.ToString("0.###")},{size.z.ToString("0.###")}) " +
                      $"raw_h_m={rawH.ToString("0.###")} manifest_scale={manScale.ToString("0.###")} " +
                      $"scene_h_m={sceneH.ToString("0.###")} expected={expectedMeters.ToString("0.###")} " +
                      $"diff_m={diff.ToString("0.###")} verdict={(diff <= expectedMeters * 0.10f ? "OK" : "OFF")}");
        }

        static void Walk(JObject root, JArray nodes, JArray meshes, JArray accs, JArray roots,
                         Matrix4x4 parent, ref Vector3 bmin, ref Vector3 bmax, List<float> scaleVals)
        {
            if (roots == null) return;
            foreach (var tok in roots)
            {
                int i = (int)tok;
                if (i < 0 || i >= nodes.Count) continue;
                var n = nodes[i];
                var m = NodeMatrix(n);
                if (n["scale"] is JArray sc && sc.Count == 3) scaleVals.Add((float)sc[0]);
                var world = parent * m;
                if (n["mesh"] != null)
                {
                    int mi = (int)n["mesh"];
                    if (mi >= 0 && mi < meshes.Count && meshes[mi]["primitives"] is JArray prims)
                        foreach (var pr in prims)
                        {
                            var pi = pr["attributes"]?["POSITION"];
                            if (pi == null) continue;
                            int ai = (int)pi;
                            if (ai < 0 || ai >= accs.Count) continue;
                            var a = accs[ai];
                            var lo = a["min"] as JArray; var hi = a["max"] as JArray;
                            if (lo == null || hi == null) continue;
                            for (int cx = 0; cx < 2; cx++)
                                for (int cy = 0; cy < 2; cy++)
                                    for (int cz = 0; cz < 2; cz++)
                                    {
                                        var p = new Vector3(cx == 0 ? (float)lo[0] : (float)hi[0],
                                                            cy == 0 ? (float)lo[1] : (float)hi[1],
                                                            cz == 0 ? (float)lo[2] : (float)hi[2]);
                                        var w = world.MultiplyPoint3x4(p);
                                        bmin = Vector3.Min(bmin, w); bmax = Vector3.Max(bmax, w);
                                    }
                        }
                }
                Walk(root, nodes, meshes, accs, n["children"] as JArray, world, ref bmin, ref bmax, scaleVals);
            }
        }

        static Matrix4x4 NodeMatrix(JToken n)
        {
            if (n["matrix"] is JArray mj && mj.Count == 16)
            {
                var m = new Matrix4x4();
                for (int c = 0; c < 4; c++)
                    for (int r = 0; r < 4; r++)
                        m[r, c] = (float)mj[c * 4 + r];
                return m;
            }
            var t = n["translation"] as JArray; var rq = n["rotation"] as JArray; var s = n["scale"] as JArray;
            var pos = t != null ? new Vector3((float)t[0], (float)t[1], (float)t[2]) : Vector3.zero;
            var rot = rq != null ? new Quaternion((float)rq[0], (float)rq[1], (float)rq[2], (float)rq[3]) : Quaternion.identity;
            var scl = s != null ? new Vector3((float)s[0], (float)s[1], (float)s[2]) : Vector3.one;
            return Matrix4x4.TRS(pos, rot, scl);
        }
    }
}
#endif
