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
    /// قياس أثاث البيوت من الـGLB اللي بيتشحن في البناء: مقاس العقدة + الصندوق المحيط بالمتر.
    /// الرقم من الملف نفسه مش من تقرير. المتوقع لـChair_1: الطول ٠٫٩٠٠ م و node scale = ١٫٠.
    /// </summary>
    public static class FurnitureMeasure
    {
        const string CHAIR = "Assets/StreamingAssets/Furniture/Chair_1.glb";

        const string FURN = "Assets/StreamingAssets/Furniture/";

        // المتوقع = الارتفاع بالمتر من مانيفست الحزمة
        static readonly (string file, string label, float height)[] All =
        {
            ("Chair_1.glb",              "Chair_1",      0.900f),
            ("table-120x75x80.glb",      "table",        0.750f),
            ("drawer-unit-80x90x45.glb", "drawer_unit",  0.900f),
            ("bed-single-90x55x190.glb", "bed_single",   0.550f),
        };

        [MenuItem("Awlamy/Furniture/Measure All")]
        public static void MeasureAll()
        {
            foreach (var (file, label, h) in All) Measure(FURN + file, label, h);
        }

        public static void MeasureChair() { MeasureAll(); }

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
                if (type == 0x4E4F534A) json = Encoding.UTF8.GetString(bytes, off, len);   // "JSON"
                off += len;
            }
            if (json == null) { Debug.Log("GATE_FURNITURE bad_glb=" + path); return; }

            var root = JObject.Parse(json);
            var scales = new List<double>();
            if (root["nodes"] is JArray nodes)
                foreach (var n in nodes)
                {
                    var s = n["scale"] as JArray;
                    scales.Add(s != null && s.Count == 3 ? (double)s[0] : 1.0);
                }
            double nodeScale = 1.0; bool uniform = true;
            if (scales.Count > 0)
            {
                nodeScale = scales[0];
                foreach (var s in scales) if (Mathf.Abs((float)(s - nodeScale)) > 0.0001f) uniform = false;
            }

            // الصندوق المحيط: min/max بتاع كل accessor من نوع VEC3 مستخدم كـPOSITION
            var posIdx = new HashSet<int>();
            if (root["meshes"] is JArray meshes)
                foreach (var m in meshes)
                    if (m["primitives"] is JArray prims)
                        foreach (var p in prims)
                            if (p["attributes"]?["POSITION"] != null) posIdx.Add((int)p["attributes"]["POSITION"]);

            Vector3 bmin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 bmax = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            int used = 0;
            if (root["accessors"] is JArray accs)
                foreach (var i in posIdx)
                {
                    if (i < 0 || i >= accs.Count) continue;
                    var a = accs[i];
                    var mn = a["min"] as JArray; var mx = a["max"] as JArray;
                    if (mn == null || mx == null) continue;
                    used++;
                    for (int k = 0; k < 3; k++)
                    {
                        bmin[k] = Mathf.Min(bmin[k], (float)mn[k]);
                        bmax[k] = Mathf.Max(bmax[k], (float)mx[k]);
                    }
                }

            Vector3 size = bmax - bmin;
            // glTF: Y فوق، والوحدات متر
            float height = size.y * (float)nodeScale;
            float length = Mathf.Max(size.x, size.z) * (float)nodeScale;
            float diff = Mathf.Abs(height - expectedMeters);
            Debug.Log($"GATE_FURNITURE label={label} node_scale={nodeScale.ToString("0.###")} uniform={uniform} " +
                      $"nodes={scales.Count} accessors_used={used} " +
                      $"size_m=({size.x.ToString("0.###")},{size.y.ToString("0.###")},{size.z.ToString("0.###")}) " +
                      $"height_m={height.ToString("0.###")} length_m={length.ToString("0.###")} " +
                      $"expected={expectedMeters.ToString("0.###")} diff_m={diff.ToString("0.###")} " +
                      $"verdict={(diff <= expectedMeters * 0.10f ? "OK" : "OFF")}");
        }
    }
}
