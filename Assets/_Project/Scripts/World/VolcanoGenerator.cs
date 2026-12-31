// VolcanoGenerator.cs — البركان بيتولد بالكود من نفس أرقام النسخة اللي في جودو.
// ليه بالكود مش موديل مسحوب: الأرقام (حرف ٥٥ على نصف قطر ١٢٥، قاع ٢٨) لازم تتطابق بالظبط،
// وأي موديل جاهز هيكون تقريبي. وكمان: صفر ترخيص يتسأل عنه، وصفر تنزيل.
// المرجع: data/zones.json في Honda27/awlami-zone — crater{cx:0,cz:0,r:125,rim_h_m:55,crater_depth_m:28}
using System.Collections.Generic;
using UnityEngine;

namespace Awlamy.World
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class VolcanoGenerator : MonoBehaviour
    {
        [Header("أرقام مطابقة لجودو")]
        public float craterRadius = 125f;      // r
        public float rimHeight = 55f;          // rim_h_m
        public float craterDepth = 28f;        // crater_depth_m
        public float baseRadius = 400f;        // القاعدة (جودو: ٨٠٠ قطر)
        public float baseHeight = 0f;

        [Header("الشكل")]
        [Range(16, 128)] public int radialSegments = 96;
        [Range(8, 64)] public int heightSegments = 24;
        [Tooltip("خشونة السطح — بتفرق بين الشكل الطبيعي والمخروط الرياضي")]
        public float roughness = 0.06f;
        public int seed = 12345;

        public Mesh GeneratedMesh { get; private set; }

        private void Awake() => Build();

        public void Build()
        {
            GeneratedMesh = Generate(seed);
            GetComponent<MeshFilter>().sharedMesh = GeneratedMesh;
            var mc = GetComponent<MeshCollider>();
            mc.sharedMesh = GeneratedMesh;
            mc.convex = false;
        }

        // ارتفاع السطح عند نصف قطر r — دالة واحدة بتحكم الشكل كله
        public float HeightAt(float r)
        {
            if (r <= craterRadius)
            {
                // جوه الفوهة: قاع مستوي عند -craterDepth، والحرف عند rimHeight
                float t = Mathf.Clamp01(r / craterRadius);
                return Mathf.Lerp(-craterDepth, rimHeight, t * t);
            }
            // بره الفوهة: نزول من الحرف للقاعدة
            float u = Mathf.Clamp01((r - craterRadius) / Mathf.Max(1f, baseRadius - craterRadius));
            float fall = 1f - Mathf.SmoothStep(0f, 1f, u);
            return baseHeight + (rimHeight - baseHeight) * fall;
        }

        private Mesh Generate(int s)
        {
            var rng = new System.Random(s);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // شبكة قطبية: حلقة لكل مستوى ارتفاع
            for (int y = 0; y <= heightSegments; y++)
            {
                float u = (float)y / heightSegments;
                float r = Mathf.Lerp(0f, baseRadius, u);
                for (int x = 0; x <= radialSegments; x++)
                {
                    float v = (float)x / radialSegments;
                    float ang = v * Mathf.PI * 2f;
                    float h = HeightAt(r);
                    // خشونة متناسبة مع المسافة عشان القاع يفضل مستوي
                    float n = ((float)rng.NextDouble() * 2f - 1f) * roughness * Mathf.Max(1f, r * 0.02f);
                    verts.Add(new Vector3(Mathf.Cos(ang) * r, h + n, Mathf.Sin(ang) * r));
                    uvs.Add(new Vector2(v, u));
                }
            }

            int stride = radialSegments + 1;
            for (int y = 0; y < heightSegments; y++)
            {
                for (int x = 0; x < radialSegments; x++)
                {
                    int a = y * stride + x;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            var m = new Mesh { name = "Volcano" };
            m.indexFormat = verts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
