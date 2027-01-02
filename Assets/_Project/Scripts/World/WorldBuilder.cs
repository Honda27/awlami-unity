// PATH: Assets/_Project/Scripts/World/WorldBuilder.cs
// بيتحقق منه: بيبني الأرض ٨٠٠ متر على ٨×٨ شانكس بـLOD قريب ٢٫٥م وبعيد ٥م، وبيطبع عدد المثلثات الفعلي.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// بناء العالم — المرحلة ١+٢ من world.gd: مواد · أرض بدالة ارتفاع · بيوت.
/// أرقام المصدر: CHUNKS=4 · STEP_NEAR=2.5 · STEP_FAR=5 · قريب لحد ١٣٠م · SKIRT (٢٣٠→٢٥٠ · نزول ٣٠) · بحيرة (R=30 · عمق 3).
/// إحنا على ٨٠٠م: ٨×٨ شانكس (١٠٠م للشانك) — نفس خطوات الشبكة.
/// سطور التحقق: WORLD_TERRAIN · WORLD_HOUSES · WORLD_TOTAL · WORLD_SKIRT
/// </summary>
public class WorldBuilder : MonoBehaviour
{
    [Header("الأرض")]
    [SerializeField] private int _chunksPerSide = 8;      // ٨×٨ على ٨٠٠م = ١٠٠م للشانك
    [SerializeField] private float _stepNear = 2.5f;      // world.gd:11
    [SerializeField] private float _stepFar = 5.0f;       // world.gd:12
    [SerializeField] private float _nearRange = 130f;     // world.gd: _make_terrain

    [Header("حافة الخريطة — SKIRT (world.gd:741-743: 230→250 · نزول 30)")]
    [SerializeField] private float _skirtR0 = 368f;       // 0.92 × 400
    [SerializeField] private float _skirtR1 = 400f;
    [SerializeField] private float _skirtDrop = 30f;

    [Header("البحيرة — world.gd:736-739")]
    [SerializeField] private Vector2 _lakeCenter = new Vector2(-167f, 29.6f);   // نسبة المصدر: −41.8% و+7.4% من نصف الخريطة
    [SerializeField] private float _lakeRadius = 30f;
    [SerializeField] private float _lakeDepth = 3f;

    [Header("المواد")]
    [SerializeField] private Material _groundMat;
    [Header("سطح الأرض — SurfaceField")]
    [SerializeField] private Material _sandMat;
    [SerializeField] private Material _roadMat;

    /// <summary>خلص بناء ولا لأ — عشان البناء يتحمّل يتنادى من أكتر من نقطة من غير تكرار.</summary>
    public bool Built { get; private set; }

    private Transform _terrainRoot;
    private int _terrainTris;
    private int _skirtVerts;

    private void Start()
    {
        BuildAll();
    }

    public void BuildAll()
    {
        if (Built) return;   // البناء مرة واحدة — Start ونداء بداية الماتش ميتكرروش
        var t0 = System.DateTime.UtcNow;
        EnsureMaterial();
        BuildTerrain();
        SurfaceField.Probe();
        var houses = gameObject.GetComponent<HouseBuilder>();
        int houseTris = houses != null ? houses.Build(_groundMat) : 0;

        var veg = gameObject.GetComponent<VegetationBuilder>();
        if (veg != null) veg.Build();
        double ms = (System.DateTime.UtcNow - t0).TotalMilliseconds;

        Built = true;
        Debug.Log($"WORLD_TOTAL terrain_tris={_terrainTris} house_tris={houseTris} total={_terrainTris + houseTris} build_ms={ms:F0}");
    }

    // ── المادة ──────────────────────────────────────────────────────
    private void EnsureMaterial()
    {
        if (_groundMat != null)
        {
            EnsureSurfaceMaterials();
            return;
        }
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            Awlamy.Core.Mark.Line("SHADER_MISSING name=Universal Render Pipeline/Lit — ضيفه في Graphics Settings → Always Included Shaders");
            shader = Shader.Find("Sprites/Default");   // مضمون موجود، وأحسن من Standard (ماجنتا تحت URP)
        }
        _groundMat = new Material(shader);
        _groundMat.color = new Color(0.42f, 0.46f, 0.32f);
        _groundMat.name = "GroundMat";
        EnsureSurfaceMaterials();
    }

    /// <summary>كل مادة بتتفحص لوحدها — مفيش return واحد بيوقف الباقي.</summary>
    private void EnsureSurfaceMaterials()
    {
        if (_groundMat == null) return;
        if (_sandMat == null) _sandMat = new Material(_groundMat) { name = "SandMat", color = SurfaceField.Sand };
        if (_roadMat == null) _roadMat = new Material(_groundMat) { name = "RoadMat", color = SurfaceField.Road };
    }

    // ── الأرض ───────────────────────────────────────────────────────
    private void BuildTerrain()
    {
        _terrainRoot = new GameObject("Terrain").transform;
        _terrainRoot.SetParent(transform, false);

        float side = TerrainField.Half * 2f;
        float chunk = side / _chunksPerSide;
        _terrainTris = 0;
        _skirtVerts = 0;

        var colliderRoot = new GameObject("TerrainCollider").transform;
        colliderRoot.SetParent(_terrainRoot, false);

        for (int cz = 0; cz < _chunksPerSide; cz++)
        {
            for (int cx = 0; cx < _chunksPerSide; cx++)
            {
                float x0 = -TerrainField.Half + cx * chunk;
                float z0 = -TerrainField.Half + cz * chunk;

                var near = BuildChunk(x0, z0, chunk, _stepNear, $"Chunk_{cx}_{cz}_near");
                var far = BuildChunk(x0, z0, chunk, _stepFar, $"Chunk_{cx}_{cz}_far");
                _terrainTris += TrisOf(near) + TrisOf(far);

                var nearGo = near.gameObject;
                nearGo.GetComponent<Renderer>().enabled = true;
                far.gameObject.SetActive(true);

                // الكوليزن من شبكة البعيد — نفس قرار المصدر
                var mc = far.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = far.sharedMesh;
                far.transform.SetParent(colliderRoot, true);
            }
        }

        StartCoroutine(CullByDistance());
        Debug.Log($"WORLD_TERRAIN chunks={_chunksPerSide * _chunksPerSide} chunk_m={chunk:F0} near_step={_stepNear} far_step={_stepFar} tris={_terrainTris}");
        Debug.Log($"WORLD_SKIRT verts={_skirtVerts} r0={_skirtR0:F0} r1={_skirtR1:F0} drop={_skirtDrop:F0}");
    }

    private MeshFilter BuildChunk(float x0, float z0, float size, float step, string name)
    {
        int cells = Mathf.RoundToInt(size / step);
        int vps = cells + 1;

        var verts = new Vector3[vps * vps];
        var uvs = new Vector2[vps * vps];
        var grassTris = new System.Collections.Generic.List<int>(cells * cells * 6);
        var sandTris  = new System.Collections.Generic.List<int>(cells * cells * 6);
        var roadTris  = new System.Collections.Generic.List<int>(cells * cells * 6);

        for (int iz = 0; iz < vps; iz++)
        {
            for (int ix = 0; ix < vps; ix++)
            {
                float x = x0 + ix * step;
                float z = z0 + iz * step;
                float h = GroundHeight(x, z);
                verts[iz * vps + ix] = new Vector3(x, h, z);
                uvs[iz * vps + ix] = new Vector2(x, z) * 0.1f;
            }
        }

        for (int iz = 0; iz < cells; iz++)
        {
            for (int ix = 0; ix < cells; ix++)
            {
                int a = iz * vps + ix;
                int b = a + vps;

                float cx = x0 + (ix + 0.5f) * step;
                float cz = z0 + (iz + 0.5f) * step;
                float road = SurfaceField.RoadWeight(cx, cz);
                float sand = SurfaceField.SandWeight(cx, cz);
                var target = road > 0.5f ? roadTris : (sand > 0.5f ? sandTris : grassTris);

                target.Add(a); target.Add(a + 1); target.Add(b);
                target.Add(a + 1); target.Add(b + 1); target.Add(b);
            }
        }

        var mesh = new Mesh();
        mesh.name = name;
        if (verts.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.subMeshCount = 3;
        mesh.SetTriangles(grassTris, 0);
        mesh.SetTriangles(sandTris, 1);
        mesh.SetTriangles(roadTris, 2);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject(name);
        go.transform.SetParent(_terrainRoot, false);
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new Material[] { _groundMat, _sandMat, _roadMat };
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return mf;
    }

    /// <summary>الارتفاع مع الحافة والبحيرة — نفس _ground_h في world.gd:747.</summary>
    public float GroundHeight(float x, float z)
    {
        float h = TerrainField.Height(x, z);

        float d = Vector2.Distance(new Vector2(x, z), _lakeCenter);
        if (d < _lakeRadius)
        {
            float t = d / _lakeRadius;
            h -= _lakeDepth * (1f - t * t);
        }

        float rr = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
        if (rr > _skirtR0)
        {
            float tt = Mathf.Clamp01((rr - _skirtR0) / (_skirtR1 - _skirtR0));
            h -= _skirtDrop * tt * tt;
            _skirtVerts++;
        }
        return SurfaceField.HeightAt(x, z, h);
    }

    private static int TrisOf(MeshFilter mf)
    {
        return mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0;
    }

    /// <summary>بيطفي الشانك القريب لما يبعد وبيشغّل البعيد — بديل visibility_range في جودت.</summary>
    private IEnumerator CullByDistance()
    {
        while (true)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 p = cam.transform.position;
                foreach (Transform chunk in _terrainRoot)
                {
                    if (chunk == null || !chunk.name.Contains("_near")) continue;
                    var mr = chunk.GetComponent<MeshRenderer>();
                    if (mr == null) continue;
                    Vector3 c = chunk.position;
                    float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(c.x, c.z));
                    mr.enabled = d < _nearRange + 100f;   // هامش = نصف ضلع الشانك
                }
            }
            yield return new WaitForSeconds(0.5f);
        }
    }
}
