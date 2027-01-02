// PATH: Assets/_Project/Scripts/World/VegetationBuilder.cs
// بيتحقق منه: ٩٢١ شجرة على ٤٦ بستان و١٥٠ صخرة، مرسومين instanced، وكل رقم متسجل.
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// الشجر والصخور — المرحلة ٣ من world.gd (_make_trees سطر 1119 · _make_rocks سطر 1385).
/// أرقام المصدر: ٤٦ بستان (بذرة ٥١٥٠) · ٣٦٠ شجرة · ارتفاع 6.4–9.2 · عرض 0.55–0.75 × الارتفاع (بذرة ٩٩١) ·
/// مدى الرؤية ١٦٥م · استبعاد ١١م حوالين البيوت · ١٥٠ صخرة (بذرة ٤٢٤٢) · مقياس 0.8–2.2.
/// الشجر على ٨٠٠م: العدد اتوسّع بمساحة الخريطة (٣٦٠ × (800/500)² = ٩٢١) — **محسوب، مش من المصدر**.
/// سطور التحقق: TREES_MADE · TREES_INSTANCES · ROCKS_MADE · VEG_READY
/// </summary>
public class VegetationBuilder : MonoBehaviour
{
    [Header("الشجر — world.gd:1119")]
    [SerializeField] private int _groves = 46;
    [SerializeField] private int _treeTarget = 921;        // ٣٦٠ × (800/500)² — محسوب
    [SerializeField] private int _groveSeed = 5150;
    [SerializeField] private int _treeSeed = 991;
    [SerializeField] private float _treeMinH = 6.4f;
    [SerializeField] private float _treeMaxH = 9.2f;
    [SerializeField] private float _treeWidthMin = 0.55f;
    [SerializeField] private float _treeWidthMax = 0.75f;
    [SerializeField] private float _treeViewRange = 165f;
    [SerializeField] private float _houseClear = 11f;
    [SerializeField] private bool _treeColliders = true;

    [Header("الصخور — world.gd:1385")]
    [SerializeField] private int _rockCount = 150;
    [SerializeField] private int _rockSeed = 4242;
    [SerializeField] private float _rockHouseClear = 10f;
    [SerializeField] private float _rockMinScale = 0.8f;
    [SerializeField] private float _rockMaxScale = 2.2f;

    [Header("المواد")]
    [SerializeField] private Material _trunkMat;
    [SerializeField] private Material _foliageMat;
    [SerializeField] private Material _rockMat;

    private class Cell
    {
        public Vector3 Center;
        public readonly List<Matrix4x4> Trunks = new List<Matrix4x4>();
        public readonly List<Matrix4x4> Foliage = new List<Matrix4x4>();
        public readonly List<Matrix4x4> Rocks = new List<Matrix4x4>();

        // DrawMeshInstanced بتاخد Matrix4x4[] — بنحتفظ بالنسخة ونعملها مرة واحدة عند الإضافة،
        // مش ToArray() كل فريم لكل خلية (كان تخصيص مستمر في مسار الرسم).
        Matrix4x4[] _trunkArr, _foliageArr, _rockArr;
        public Matrix4x4[] TrunkArray => _trunkArr ??= Trunks.ToArray();
        public Matrix4x4[] FoliageArray => _foliageArr ??= Foliage.ToArray();
        public Matrix4x4[] RockArray => _rockArr ??= Rocks.ToArray();

        public void AddTrunk(Matrix4x4 m) { Trunks.Add(m); _trunkArr = null; }
        public void AddFoliage(Matrix4x4 m) { Foliage.Add(m); _foliageArr = null; }
        public void AddRock(Matrix4x4 m) { Rocks.Add(m); _rockArr = null; }
    }

    private readonly Dictionary<Vector2Int, Cell> _cells = new Dictionary<Vector2Int, Cell>();
    private Mesh _trunkMesh, _foliageMesh, _rockMesh;
    private float _nextCull;
    private int _treeCount, _rockCountActual;
    private HouseBuilder _houses;

    public void Build()
    {
        _houses = GetComponent<HouseBuilder>();
        EnsureMaterials();
        _trunkMesh = BuildTrunkMesh();
        _foliageMesh = BuildFoliageMesh();
        _rockMesh = BuildRockMesh();

        PlaceTrees();
        PlaceRocks();

        if (_treeColliders) BuildTreeColliders();

        Debug.Log($"TREES_INSTANCES trees={_treeCount} rocks={_rockCountActual} cells={_cells.Count} view={_treeViewRange:F0}m");
        int treeTris = _trunkMesh.triangles.Length / 3 + _foliageMesh.triangles.Length / 3;
        int rockTris = _rockMesh.triangles.Length / 3;
        Debug.Log($"VEG_READY trunk_tris={_trunkMesh.triangles.Length / 3} foliage_tris={_foliageMesh.triangles.Length / 3} rock_tris={rockTris}");
        Debug.Log($"VEG_BUDGET trees={_treeCount}x{treeTris}={_treeCount * treeTris} rocks={_rockCountActual}x{rockTris}={_rockCountActual * rockTris} total={_treeCount * treeTris + _rockCountActual * rockTris}");
    }

    private void Update()
    {
        if (Time.time < _nextCull) return;
        _nextCull = Time.time + 0.5f;
        DrawVisible();
    }

    // ── التوزيع ─────────────────────────────────────────────────────
    private void PlaceTrees()
    {
        var grng = new System.Random(_groveSeed);
        var groves = new List<Vector3>(_groves);
        for (int i = 0; i < _groves; i++)
        {
            double a = grng.NextDouble() * Mathf.PI * 2.0;
            double r = System.Math.Sqrt(grng.NextDouble()) * TerrainField.Half * 1.15;
            groves.Add(new Vector3((float)System.Math.Cos(a) * (float)r, 0f, (float)System.Math.Sin(a) * (float)r));
        }

        var rng = new System.Random(_treeSeed);
        var spots = new List<Vector3>();
        int tries = 0;
        float clampR = TerrainField.Half * 0.7f;

        while (spots.Count < _treeTarget && tries < 12000)
        {
            tries++;
            var g = groves[rng.Next(groves.Count)];
            float px = g.x + (float)(rng.NextDouble() * 32.0 - 16.0);
            float pz = g.z + (float)(rng.NextDouble() * 32.0 - 16.0);
            px = Mathf.Clamp(px, -clampR, clampR);
            pz = Mathf.Clamp(pz, -clampR, clampR);

            if (NearHouse(px, pz, _houseClear)) continue;
            float y = Ground(px, pz);
            spots.Add(new Vector3(px, y, pz));
        }

        Debug.Log($"TREES_MADE spots={spots.Count} tries={tries} groves={groves.Count} clamp={clampR:F0}m");

        foreach (var p in spots)
        {
            float h = Mathf.Lerp(_treeMinH, _treeMaxH, (float)rng.NextDouble());
            float w = h * Mathf.Lerp(_treeWidthMin, _treeWidthMax, (float)rng.NextDouble());
            float rot = (float)rng.NextDouble() * 360f;

            var cell = CellAt(p);
            var m = Matrix4x4.TRS(p, Quaternion.Euler(0f, rot, 0f), new Vector3(w, h, w));
            cell.AddTrunk(m);
            cell.AddFoliage(m);
            _treeCount++;
        }
    }

    private void PlaceRocks()
    {
        var rng = new System.Random(_rockSeed);
        int placed = 0, tries = 0;
        float maxR = TerrainField.Half * 1.3f;

        while (placed < _rockCount && tries < 3000)
        {
            tries++;
            float x = (float)(rng.NextDouble() * 2.0 - 1.0) * maxR;
            float z = (float)(rng.NextDouble() * 2.0 - 1.0) * maxR;
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) > TerrainField.Half * 0.95f) continue;
            if (NearHouse(x, z, _rockHouseClear)) continue;

            float s = Mathf.Lerp(_rockMinScale, _rockMaxScale, (float)rng.NextDouble());
            var p = new Vector3(x, Ground(x, z), z);
            var cell = CellAt(p);
            cell.AddRock(Matrix4x4.TRS(p, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), new Vector3(s, s * 0.8f, s)));
            placed++;
        }
        _rockCountActual = placed;
        Debug.Log($"ROCKS_MADE rocks={placed} tries={tries}");
    }

    private Cell CellAt(Vector3 p)
    {
        var key = new Vector2Int(Mathf.FloorToInt(p.x / 100f), Mathf.FloorToInt(p.z / 100f));
        if (!_cells.TryGetValue(key, out var cell))
        {
            cell = new Cell { Center = new Vector3(key.x * 100f + 50f, 0f, key.y * 100f + 50f) };
            _cells[key] = cell;
        }
        return cell;
    }

    private bool NearHouse(float x, float z, float radius)
    {
        if (_houses == null) return false;
        return _houses.IsNearHouse(new Vector3(x, 0f, z), radius);
    }

    private float Ground(float x, float z)
    {
        var wb = GetComponent<WorldBuilder>();
        return wb != null ? wb.GroundHeight(x, z) : TerrainField.Height(x, z);
    }

    // ── الرسم ───────────────────────────────────────────────────────
    private void DrawVisible()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 cp = cam.transform.position;
        float range = _treeViewRange;

        foreach (var kv in _cells)
        {
            var cell = kv.Value;
            float d = Vector2.Distance(new Vector2(cp.x, cp.z), new Vector2(cell.Center.x, cell.Center.z));
            if (d > range + 100f) continue;

            if (cell.Trunks.Count > 0)
                DrawSafe(_trunkMesh, _trunkMat, cell.TrunkArray, cell.Trunks.Count,
                    UnityEngine.Rendering.ShadowCastingMode.On);
            if (cell.Foliage.Count > 0)
                DrawSafe(_foliageMesh, _foliageMat, cell.FoliageArray, cell.Foliage.Count,
                    UnityEngine.Rendering.ShadowCastingMode.On);
            if (cell.Rocks.Count > 0)
                DrawSafe(_rockMesh, _rockMat, cell.RockArray, cell.Rocks.Count,
                    UnityEngine.Rendering.ShadowCastingMode.Off);
        }
    }

    /// <summary>
    /// ٢ يناير: DrawMeshInstanced بيرمي InvalidOperationException لو المادة مش مفعّل عليها
    /// Enable GPU Instancing — وده حصل ٤٥١ مرة على الجهاز. بنظبط العلم هنا مرة لكل مادة،
    /// ولو لسه بيرمي بنسقط لـDrawMesh عادي بدل ما الاستثناء يوقّع الرسم.
    /// </summary>
    static void DrawSafe(Mesh mesh, Material mat, Matrix4x4[] batch, int count,
                         UnityEngine.Rendering.ShadowCastingMode shadows)
    {
        if (mesh == null || mat == null || batch == null || count <= 0) return;
        if (!mat.enableInstancing) mat.enableInstancing = true;
        try
        {
            Graphics.DrawMeshInstanced(mesh, 0, mat, batch, count, null, shadows, true);
        }
        catch (System.InvalidOperationException)
        {
            for (int i = 0; i < count && i < batch.Length; i++)
                Graphics.DrawMesh(mesh, batch[i], mat, 0, null, 0, null, shadows, true);
            Debug.Log("VEG_INSTANCING fallback=DrawMesh mat=" + mat.name + " count=" + count);
        }
    }

    private void BuildTreeColliders()
    {
        var root = new GameObject("TreeColliders").transform;
        root.SetParent(transform, false);
        foreach (var kv in _cells)
            foreach (var m in kv.Value.Trunks)
            {
                var go = new GameObject("TreeCol");
                go.transform.SetParent(root, false);
                go.transform.position = (Vector3)m.GetColumn(3) + Vector3.up * 4.5f;
                var cap = go.AddComponent<CapsuleCollider>();
                cap.radius = 0.3f;      // world.gd: shape.radius = 0.3
                cap.height = 9.0f;      // world.gd: shape.height = 9.0
            }
    }

    // ── الميشات — مخصصة ومنخفضة، مش بدائيات يونتي ────────────────────
    // القاعدة: العدد × مثلثاته = الرقم اللي بيحكم. الشجرة بتتكرر ٩٢١ مرة، فكل مثلث = ٩٢١ مثلث.

    /// <summary>جذع ٦ أضلاع بدون قواعد — ١٢ مثلث (المصدر: أسطوانة ٦ أضلاع).</summary>
    private static Mesh BuildTrunkMesh()
    {
        const int sides = 6;
        var verts = new Vector3[sides * 4];
        var tris = new int[sides * 6];
        float r = 0.5f;

        for (int i = 0; i < sides; i++)
        {
            float a0 = (float)i / sides * Mathf.PI * 2f;
            float a1 = (float)(i + 1) / sides * Mathf.PI * 2f;
            Vector3 b0 = new Vector3(Mathf.Cos(a0) * r, 0f, Mathf.Sin(a0) * r);
            Vector3 b1 = new Vector3(Mathf.Cos(a1) * r, 0f, Mathf.Sin(a1) * r);
            Vector3 t0 = b0 + Vector3.up;
            Vector3 t1 = b1 + Vector3.up;

            int v = i * 4;
            verts[v + 0] = b0; verts[v + 1] = b1; verts[v + 2] = t0; verts[v + 3] = t1;

            int t = i * 6;
            tris[t + 0] = v + 0; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
            tris[t + 3] = v + 1; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
        }

        var m = new Mesh { name = "Trunk6" };
        m.vertices = verts;
        m.triangles = tris;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    /// <summary>أوراق: ٣ كتل، كل واحدة ثماني السطوح متقسّم مرة = ٣٢ مثلث ⇒ ٩٦ مثلث.</summary>
    private static Mesh BuildFoliageMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();

        AddBlob(verts, tris, new Vector3(0f, 0.58f, 0f), 0.52f);
        AddBlob(verts, tris, new Vector3(0.24f, 0.76f, -0.14f), 0.34f);
        AddBlob(verts, tris, new Vector3(-0.2f, 0.70f, 0.18f), 0.30f);

        var m = new Mesh { name = "FoliageLow" };
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    /// <summary>ثماني السطوح متقسّم مرة — ٣٢ مثلث لكل كتلة.</summary>
    private static void AddBlob(List<Vector3> verts, List<int> tris, Vector3 center, float radius)
    {
        Vector3[] baseV =
        {
            new Vector3(0, 1, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1),
            new Vector3(-1, 0, 0), new Vector3(0, 0, -1), new Vector3(0, -1, 0)
        };
        int[,] baseF =
        {
            {0,1,2},{0,2,3},{0,3,4},{0,4,1},
            {5,2,1},{5,3,2},{5,4,3},{5,1,4}
        };

        for (int f = 0; f < 8; f++)
        {
            Vector3 a = baseV[baseF[f, 0]], b = baseV[baseF[f, 1]], c = baseV[baseF[f, 2]];
            Vector3 ab = (a + b) * 0.5f, bc = (b + c) * 0.5f, ca = (c + a) * 0.5f;

            int i0 = verts.Count;
            verts.Add(center + a.normalized * radius);
            verts.Add(center + b.normalized * radius);
            verts.Add(center + c.normalized * radius);
            verts.Add(center + ab.normalized * radius);
            verts.Add(center + bc.normalized * radius);
            verts.Add(center + ca.normalized * radius);

            tris.AddRange(new[] { i0 + 0, i0 + 3, i0 + 5 });
            tris.AddRange(new[] { i0 + 3, i0 + 1, i0 + 4 });
            tris.AddRange(new[] { i0 + 5, i0 + 4, i0 + 2 });
            tris.AddRange(new[] { i0 + 3, i0 + 4, i0 + 5 });
        }
    }

    /// <summary>صخرة: كرة ٨ أضلاع × ٤ حلقات ≈ ٦٤ مثلث (المصدر: نفس الإعداد).</summary>
    private static Mesh BuildRockMesh()
    {
        const int seg = 8, rings = 4;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        var rng = new System.Random(4242);

        for (int r = 0; r <= rings; r++)
        {
            float v = (float)r / rings;
            float phi = v * Mathf.PI;
            for (int s = 0; s <= seg; s++)
            {
                float u = (float)s / seg;
                float theta = u * Mathf.PI * 2f;
                float jitter = 0.85f + (float)rng.NextDouble() * 0.3f;
                verts.Add(new Vector3(
                    Mathf.Sin(phi) * Mathf.Cos(theta),
                    Mathf.Cos(phi),
                    Mathf.Sin(phi) * Mathf.Sin(theta)) * jitter);
            }
        }

        int stride = seg + 1;
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < seg; s++)
            {
                int a = r * stride + s;
                int b = a + stride;
                tris.AddRange(new[] { a, b, a + 1 });
                tris.AddRange(new[] { a + 1, b, b + 1 });
            }

        var m = new Mesh { name = "RockLow" };
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private void EnsureMaterials()
    {
        if (_trunkMat == null) _trunkMat = MakeMat(new Color(0.24f, 0.19f, 0.14f));   // world.gd trunk_mat
        if (_foliageMat == null) _foliageMat = MakeMat(new Color(0.34f, 0.50f, 0.24f)); // world.gd mat.albedo
        if (_rockMat == null) _rockMat = MakeMat(new Color(0.52f, 0.52f, 0.50f));
    }

    private static Material MakeMat(Color c)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null)
        {
            Awlamy.Core.Mark.Line("SHADER_MISSING name=Universal Render Pipeline/Lit — ضيفه في Graphics Settings → Always Included Shaders");
            sh = Shader.Find("Sprites/Default");   // مضمون موجود، وأحسن من Standard (ماجنتا تحت URP)
        }
        var m = new Material(sh) { color = c };
        m.enableInstancing = true;                      // 2027-01-02: DrawMeshInstanced بيرفض مادة من غيرها
        return m;
    }
}
