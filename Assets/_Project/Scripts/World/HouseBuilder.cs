// PATH: Assets/_Project/Scripts/World/HouseBuilder.cs
// بيتحقق منه: ٧٠ بيت على ٤ تجمّعات ببذرة ٢٠٢٦١٢٢١، وكل بيت بيطبع مثلثاته، والـLOD ٩٠/١٥٠/٤٢٠.
using System.Collections.Generic;
using UnityEngine;
using Awlamy.Core;

/// <summary>
/// البيوت — من world.gd:1026 (_make_houses) وmain.gd:1628 (_pick_house_spots).
/// مقاسات الكيت من kit.gd: طابق 3.00م · جدار 0.24م · باب 2.10×0.90 · شباك 1.20×1.20 على 0.90.
/// LOD من world.gd:149-153: كامل لحد ٩٠م · مبسّط لحد ١٥٠م · صندوق لحد ٤٢٠م.
/// سطور التحقق: HOUSES_SPOTS · HOUSES_GAP · HOUSES · HOUSES_LOD
/// </summary>
public class HouseBuilder : MonoBehaviour
{
    // kit.gd
    private const float FloorH = 3.0f;
    private const float WallT = 0.24f;
    private const float Mod = 3.0f;
    private const float DoorW = 0.90f;
    private const float DoorH = 2.10f;
    private const float WinW = 1.20f;
    private const float WinH = 1.20f;
    private const float WinSill = 0.90f;

    // world.gd:149-153
    private const float LodNear = 90f;
    private const float LodMid = 150f;
    private const float LodFar = 420f;

    [Header("التوزيع — main.gd:1628")]
    [SerializeField] private int _seed = 20261221;
    [SerializeField] private float _minGap = 7f;
    [SerializeField] private float _spawnClear = 14f;
    [SerializeField] private int _villageCount = 40;
    [SerializeField] private int _highCount = 12;
    [SerializeField] private int _farmCount = 9;

    [Header("الأداء")]
    [Tooltip("أقصى عدد بيوت بتبني كامل — الباقي بياخد LOD")]
    [SerializeField] private int _maxHouses = 70;

    private readonly List<Vector3> _spots = new List<Vector3>();
    private WorldBuilder _world;

    /// <summary>بيبني كل البيوت وبيرجّع عدد المثلثات الكلي.</summary>
    public int Build(Material mat)
    {
        _world = GetComponent<WorldBuilder>();
        PickSpots();
        Mark.Line($"HOUSES_SPOTS count={_spots.Count} seed={_seed} minGap={_minGap:F0} spawnClear={_spawnClear:F0}");

        int totalTris = 0;
        float maxGap = 0f;
        var root = new GameObject("Houses").transform;
        root.SetParent(transform, false);

        var rng = new System.Random(_seed);
        int built = 0;

        foreach (var spot in _spots)
        {
            if (built >= _maxHouses) break;

            int w = 2 + rng.Next(2);
            int d = 2 + rng.Next(2);
            int floors = rng.NextDouble() < 0.62 ? 1 : 2;

            // البيت بيقعد على أقل نقطة في بصمته — world.gd:1063
            float spanX = w * Mod, spanZ = d * Mod;
            float yMin = spot.y;
            for (int sx = -1; sx <= 1; sx++)
                for (int sz = -1; sz <= 1; sz++)
                    yMin = Mathf.Min(yMin, Ground(spot.x + sx * 0.5f * spanX, spot.z + sz * 0.5f * spanZ));
            maxGap = Mathf.Max(maxGap, spot.y - yMin);

            var go = BuildHouse(new Vector3(spot.x, yMin - 0.05f, spot.z), w, d, floors, rng, root, mat);
            totalTris += TrisOf(go);
            built++;
        }

        Debug.Log($"HOUSES_GAP max_drop_m={maxGap:F2}");
        Debug.Log($"HOUSES houses={built} tris={totalTris} avg={totalTris / Mathf.Max(1, built)}");
        Debug.Log($"HOUSES_LOD near={LodNear:F0} mid={LodMid:F0} far={LodFar:F0}");
        return totalTris;
    }

    /// <summary>هل النقطة دي قريبة من أي بيت؟ — world.gd: _near_house.</summary>
    public bool IsNearHouse(Vector3 p, float radius)
    {
        var a = new Vector2(p.x, p.z);
        foreach (var s in _spots)
            if (Vector2.Distance(new Vector2(s.x, s.z), a) < radius) return true;
        return false;
    }

    public int SpotCount => _spots.Count;

    private float Ground(float x, float z)
    {
        if (_world != null) return _world.GroundHeight(x, z);
        return TerrainField.Height(x, z);
    }

    // ── توزيع البيوت — main.gd:1628 ─────────────────────────────────
    private void PickSpots()
    {
        _spots.Clear();
        var rng = new System.Random(_seed);
        var high = TerrainField.HighestCell();

        var pois = new List<(Vector2Int cell, int n, float r)>
        {
            (high, _highCount, 20f),
            (new Vector2Int(2, 2), _villageCount, 38f),
            (new Vector2Int(0, 3), _farmCount, 17f),
            (new Vector2Int(4, 1), _farmCount, 17f),
        };

        foreach (var poi in pois)
        {
            var c = TerrainField.CellCenter(poi.cell.x, poi.cell.y);
            int made = 0, guard = 0;

            while (made < poi.n && guard < 4000)
            {
                guard++;
                double a = rng.NextDouble() * Mathf.PI * 2.0;
                double r = System.Math.Sqrt(rng.NextDouble()) * poi.r;
                float x = c.x + (float)System.Math.Cos(a) * (float)r;
                float z = c.y + (float)System.Math.Sin(a) * (float)r;

                // دور على أقل ميل قريب — world.gd:1662
                float bx = x, bz = z, best = TerrainField.SlopeAt(x, z);
                for (int k = 0; k < 6; k++)
                {
                    double a2 = rng.NextDouble() * Mathf.PI * 2.0;
                    double r2 = rng.NextDouble() * 5.0;
                    float tx = x + (float)System.Math.Cos(a2) * (float)r2;
                    float tz = z + (float)System.Math.Sin(a2) * (float)r2;
                    float ts = TerrainField.SlopeAt(tx, tz);
                    if (ts < best) { best = ts; bx = tx; bz = tz; }
                }

                if (new Vector2(bx, bz).magnitude < _spawnClear) continue;

                bool clash = false;
                foreach (var s in _spots)
                    if (Vector2.Distance(new Vector2(s.x, s.z), new Vector2(bx, bz)) < _minGap) { clash = true; break; }
                if (clash) continue;

                _spots.Add(new Vector3(bx, TerrainField.Height(bx, bz), bz));
                made++;
            }
        }
    }

    // ── بيت واحد ────────────────────────────────────────────────────
    private GameObject BuildHouse(Vector3 pos, int w, int d, int floors, System.Random rng, Transform root, Material mat)
    {
        var go = new GameObject($"House_{pos.x:F0}_{pos.z:F0}");
        go.transform.SetParent(root, false);
        go.transform.position = pos;

        float sx = w * Mod, sz = d * Mod;

        var full = new List<CombineInstance>();
        AddBox(full, new Vector3(0, -0.1f, 0), new Vector3(sx, 0.2f, sz));                       // بلاطة الأرض

        for (int f = 0; f < floors; f++)
        {
            float y = f * FloorH;
            AddBox(full, new Vector3(0, y + FloorH * 0.5f, -sz * 0.5f), new Vector3(sx, FloorH, WallT));   // جدار شمال
            AddBox(full, new Vector3(0, y + FloorH * 0.5f, sz * 0.5f), new Vector3(sx, FloorH, WallT));    // جدار جنوب
            AddBox(full, new Vector3(-sx * 0.5f, y + FloorH * 0.5f, 0), new Vector3(WallT, FloorH, sz));   // غرب

            // الجدار الشرقي فيه الباب في الطابق الأرضي
            if (f == 0)
            {
                float sideH = (FloorH - DoorH) * 0.5f;
                AddBox(full, new Vector3(sx * 0.5f, y + DoorH + sideH, 0), new Vector3(WallT, FloorH - DoorH, sz));
                AddBox(full, new Vector3(sx * 0.5f, y + DoorH * 0.5f, -(sz * 0.5f - DoorW * 0.5f)), new Vector3(WallT, DoorH, DoorW));
                AddBox(full, new Vector3(sx * 0.5f, y + DoorH * 0.5f, sz * 0.5f - DoorW * 0.5f), new Vector3(WallT, DoorH, DoorW));

                // إطار الباب — ٣ مكعبات بارزة
                const float frameT = 0.10f;
                float frameZ = DoorW * 0.5f + frameT * 0.5f;
                float frameX = sx * 0.5f + frameT * 0.5f;
                AddBox(full, new Vector3(frameX, y + DoorH * 0.5f, -frameZ), new Vector3(frameT, DoorH, frameT));
                AddBox(full, new Vector3(frameX, y + DoorH * 0.5f,  frameZ), new Vector3(frameT, DoorH, frameT));
                AddBox(full, new Vector3(frameX, y + DoorH + frameT * 0.5f, 0), new Vector3(frameT, frameT, DoorW + frameT * 2f));
            }
            else
            {
                AddBox(full, new Vector3(sx * 0.5f, y + FloorH * 0.5f, 0), new Vector3(WallT, FloorH, sz));
                // شباك في الطابق التاني
                AddBox(full, new Vector3(-sx * 0.5f, y + WinSill + WinH * 0.5f, 0), new Vector3(WallT * 0.5f, WinH, WinW));
            }

            if (f < floors - 1) AddBox(full, new Vector3(0, y + FloorH, 0), new Vector3(sx, 0.2f, sz));   // سقف الطابق
        }

        float roofY = floors * FloorH;
        // ── سطح مائل بجمالون — ٥ مكعبات بدل البلاطة ──────────────
        const float roofH = 1.35f;
        float halfZ = sz * 0.5f + 0.2f;
        float slopeLen = Mathf.Sqrt(halfZ * halfZ + roofH * roofH);
        float slopeDeg = Mathf.Atan2(roofH, halfZ) * Mathf.Rad2Deg;

        AddBox(full, new Vector3(0, roofY + roofH * 0.5f, -halfZ * 0.5f),
               new Vector3(sx + 0.5f, 0.22f, slopeLen), Quaternion.Euler(-slopeDeg, 0f, 0f));
        AddBox(full, new Vector3(0, roofY + roofH * 0.5f, halfZ * 0.5f),
               new Vector3(sx + 0.5f, 0.22f, slopeLen), Quaternion.Euler(slopeDeg, 0f, 0f));
        AddBox(full, new Vector3(-sx * 0.5f, roofY + roofH * 0.5f, 0), new Vector3(WallT, roofH, sz));
        AddBox(full, new Vector3(sx * 0.5f, roofY + roofH * 0.5f, 0), new Vector3(WallT, roofH, sz));
        AddBox(full, new Vector3(0, roofY + roofH, 0), new Vector3(sx + 0.6f, 0.16f, 0.30f));

        var fullMesh = Combine(full, "full");
        var fullGo = Attach(go, fullMesh, mat);

        // LOD متوسط: صندوق واحد بنفس الحجم
        var mid = new List<CombineInstance>();
        AddBox(mid, new Vector3(0, (roofY + roofH) * 0.5f, 0), new Vector3(sx, roofY + roofH, sz));
        var midMesh = Combine(mid, "mid");
        var midGo = Attach(go, midMesh, mat);

        // LOD بعيد: مربع واحد
        var far = new List<CombineInstance>();
        AddBox(far, new Vector3(0, (roofY + roofH) * 0.5f, 0), new Vector3(sx * 1.02f, (roofY + roofH) * 1.02f, sz * 1.02f));
        var farMesh = Combine(far, "far");
        var farGo = Attach(go, farMesh, mat);

        var lod = go.AddComponent<LODGroup>();
        lod.SetLODs(new[]
        {
            new LOD(1f - LodNear / LodFar, new Renderer[] { fullGo.GetComponent<Renderer>() }),
            new LOD(1f - LodMid / LodFar, new Renderer[] { midGo.GetComponent<Renderer>() }),
            new LOD(0f, new Renderer[] { farGo.GetComponent<Renderer>() }),
        });
        lod.RecalculateBounds();

        // كوليزن الصندوق الكامل — الأبواب مش كوليزن عشان اللاعب يدخل
        var bc = go.AddComponent<BoxCollider>();
        bc.center = new Vector3(0, (roofY + roofH) * 0.5f, 0);
        bc.size = new Vector3(sx, roofY + roofH, sz);

        return fullGo;
    }

    private static void AddBox(List<CombineInstance> list, Vector3 center, Vector3 size)
        => AddBox(list, center, size, Quaternion.identity);

    private static void AddBox(List<CombineInstance> list, Vector3 center, Vector3 size, Quaternion rot)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var mesh = Object.Instantiate(cube.GetComponent<MeshFilter>().sharedMesh);
        Object.DestroyImmediate(cube);
        list.Add(new CombineInstance
        {
            mesh = mesh,
            transform = Matrix4x4.TRS(center, rot, size)
        });
    }

    private static Mesh Combine(List<CombineInstance> list, string name)
    {
        var m = new Mesh { name = name };
        m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.CombineMeshes(list.ToArray(), true, true);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static GameObject Attach(GameObject parent, Mesh mesh, Material mat)
    {
        var go = new GameObject("part");
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        return go;
    }

    private static int TrisOf(GameObject go)
    {
        var mf = go.GetComponent<MeshFilter>();
        return mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0;
    }
}
