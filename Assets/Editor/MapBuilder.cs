// =============================================================================
// MapBuilder.cs   (EDITOR ONLY - lives in Assets/Editor)
// -----------------------------------------------------------------------------
// PURPOSE
//   One-click tool that builds the whole world map in the open scene from two
//   GeoJSON files. Menu: Eastern Star > Build Map
//   وظیفه: ساخت کل نقشه از روی دو فایل GeoJSON با یک کلیک.
//
// INPUT FILES
//   Assets/Data/Geo/countries.geojson       (Natural Earth 50m countries)
//   Assets/Data/Geo/iran_provinces.geojson  (geoBoundaries IRN ADM1)
//
// WHAT IT CREATES
//   Scene:   "WorldMap" root with "Countries" and "Provinces" children.
//            Each feature = one object with a Mesh + border LineRenderers.
//            Each province also gets PolygonCollider2D + ProvinceView.
//   Assets:  Assets/Art/Maps/Meshes/*.asset  and  Assets/Art/Maps/MapMaterial.mat
//   Also:    configures the main camera and sets the game to landscape only.
//
// SAFE TO RE-RUN
//   It deletes the old "WorldMap" object and old meshes, then rebuilds.
//
// WHERE TO EDIT (common changes)
//   - Which countries appear:   Region (ISO codes, ADM0_A3).
//   - Colors / line widths:     constants in Build() and the Style section.
//   - Map stretch:              LonScale.
//   - Smallest island drawn:    MinArea.
//   - Start camera zoom:        StartCameraSize.
//
// TECHNICAL NOTES
//   Projection is simple equirectangular: x = lon * LonScale, y = lat.
//   Polygons are triangulated with ear clipping; holes are merged into the
//   outer ring with a bridge edge first (see Bridge / EarClip).
// =============================================================================

using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using EasternStar.Core;
using EasternStar.Map;

public static class MapBuilder
{
    // ------------------------------ Settings ---------------------------------

    const string GeoDir = "Assets/Data/Geo";
    const string MeshDir = "Assets/Art/Maps/Meshes";
    const string MatPath = "Assets/Art/Maps/MapMaterial.mat";

    // Horizontal squeeze (approx cos 30deg) so the map is not stretched sideways.
    const float LonScale = 0.87f;

    // Polygons smaller than this (square degrees) are skipped (tiny islands).
    const float MinArea = 0.01f;

    // Camera half-height in world units at start. Landscape 16:9 shows all of Iran.
    const float StartCameraSize = 12f;

    // Countries shown (Natural Earth ADM0_A3 codes). Add or remove codes here.
    static readonly HashSet<string> Region = new HashSet<string>
    {
        "IRN","IRQ","TUR","SYR","LBN","ISR","PSX","JOR","SAU","KWT","BHR","QAT","ARE","OMN","YEM",
        "EGY","CYP","GEO","ARM","AZE","TKM","UZB","TJK","AFG","PAK"
    };

    // ------------------------------ Style ------------------------------------

    static readonly Color SeaColor = new Color(0.04f, 0.08f, 0.13f);
    static readonly Color CountryFill = new Color(0.22f, 0.27f, 0.33f);
    static readonly Color IranUnderlayFill = new Color(0.10f, 0.30f, 0.28f);
    static readonly Color CountryLine = new Color(0.55f, 0.60f, 0.68f);
    static readonly Color ProvinceLine = new Color(0.04f, 0.14f, 0.12f);
    const float CountryLineWidth = 0.05f;
    const float ProvinceLineWidth = 0.035f;

    // Running state during one build.
    static Bounds sBounds;
    static bool sHasBounds;
    static int sMeshId;

    // ------------------------------ Entry point ------------------------------

    [MenuItem("Eastern Star/Build Map")]
    static void Build()
    {
        string countriesPath = Path.Combine(GeoDir, "countries.geojson");
        string provincesPath = Path.Combine(GeoDir, "iran_provinces.geojson");
        if (!File.Exists(countriesPath) || !File.Exists(provincesPath))
        {
            Debug.LogError("MapBuilder: GeoJSON files not found in " + GeoDir);
            return;
        }

        EnsureFolders();
        Material mat = GetMaterial();

        // Fresh start: remove old meshes and the old map object.
        if (AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.DeleteAsset(MeshDir);
        AssetDatabase.CreateFolder("Assets/Art/Maps", "Meshes");
        GameObject old = GameObject.Find("WorldMap");
        if (old != null) Object.DestroyImmediate(old);

        GameObject root = new GameObject("WorldMap");
        GameObject countriesGo = Child(root, "Countries");
        GameObject provincesGo = Child(root, "Provinces");
        sBounds = new Bounds();
        sHasBounds = false;
        sMeshId = 0;

        // ---- Countries (drawn first; Iran is an underlay below its provinces)
        int countryCount = 0;
        JObject countries = JObject.Parse(File.ReadAllText(countriesPath));
        foreach (JToken feature in countries["features"])
        {
            string code = (string)feature["properties"]["ADM0_A3"];
            if (code == null || !Region.Contains(code)) continue;

            string name = (string)feature["properties"]["NAME"] ?? code;
            var polygons = ParseGeometry(feature["geometry"]);
            Color fill = code == "IRN" ? IranUnderlayFill : CountryFill;

            GameObject go = BuildFeature(name, polygons, mat, countriesGo.transform,
                z: 0f, fill: fill, meshOrder: 0,
                lineColor: CountryLine, lineWidth: CountryLineWidth, lineOrder: 1);
            if (go != null) countryCount++;
        }

        // ---- Iran provinces (selectable)
        int provinceCount = 0;
        JObject provinces = JObject.Parse(File.ReadAllText(provincesPath));

        // The geoBoundaries IRN ADM1 file contains 32 features but only 31 real
        // provinces: "Mazandaran" appears twice with the same name (two shapeIDs,
        // the second copy is a partial duplicate), so the second one is skipped.
        // Note: shapeISO is NOT reliable here (Tehran has shapeISO = null),
        // so the province name is used as the stable key.
        var seenProvinces = new HashSet<string>();
        var builtProvinceNames = new List<string>();

        foreach (JToken feature in provinces["features"])
        {
            string name = (string)feature["properties"]["shapeName"] ?? ("Province " + provinceCount);

            string provinceKey = name.Trim().ToLowerInvariant();
            if (!seenProvinces.Add(provinceKey))
            {
                Debug.LogWarning("MapBuilder: skipping duplicate province '" + name + "'.");
                continue;
            }

            var polygons = ParseGeometry(feature["geometry"]);

            // White vertex color: the real color comes from ProvinceView at runtime.
            GameObject go = BuildFeature(name, polygons, mat, provincesGo.transform,
                z: -0.1f, fill: Color.white, meshOrder: 2,
                lineColor: ProvinceLine, lineWidth: ProvinceLineWidth, lineOrder: 3);
            if (go == null) continue;

            ProvinceView view = go.AddComponent<ProvinceView>();
            view.index = provinceCount;
            view.provinceName = name;
            // Three alternating greens so neighbors are easy to tell apart.
            view.baseColor = Color.HSVToRGB(0.42f, 0.45f, 0.42f + 0.08f * (provinceCount % 3));

            // Collider: outer ring of every polygon (holes ignored).
            PolygonCollider2D collider = go.AddComponent<PolygonCollider2D>();
            var outerRings = new List<Vector2[]>();
            foreach (var polygon in polygons)
                if (polygon.Count > 0 && Area(polygon[0]) >= MinArea) outerRings.Add(polygon[0]);
            collider.pathCount = outerRings.Count;
            for (int i = 0; i < outerRings.Count; i++) collider.SetPath(i, outerRings[i]);

            builtProvinceNames.Add(name);
            provinceCount++;
        }

        // Check that every built province has a Persian name (guide step 2).
        ProvinceCatalog.Validate(builtProvinceNames);

        root.AddComponent<WorldMapController>();
        SetupCamera();
        SetupManagers();
        SetupLandscape();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();

        Debug.Log("MapBuilder: done. Countries: " + countryCount + ", Iran provinces: " + provinceCount + " (expected 31)");
        if (provinceCount != 31)
            Debug.LogWarning("MapBuilder: province count is not 31. Check the data source.");
    }

    // ------------------------------ Scene setup ------------------------------

    static void SetupCamera()
    {
        Camera cam = Object.FindFirstObjectByType<Camera>();
        if (cam == null) { Debug.LogWarning("MapBuilder: no camera in scene."); return; }

        cam.orthographic = true;
        cam.orthographicSize = StartCameraSize;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = SeaColor;

        // Start centered on Iran (lon 53, lat 32).
        Vector2 center = Project(53f, 32f);
        cam.transform.position = new Vector3(center.x, center.y, -10f);

        MapCameraController ctrl = cam.GetComponent<MapCameraController>();
        if (ctrl == null) ctrl = cam.gameObject.AddComponent<MapCameraController>();
        if (sHasBounds)
        {
            // Camera cannot leave the map.
            ctrl.boundsMin = new Vector2(sBounds.min.x, sBounds.min.y);
            ctrl.boundsMax = new Vector2(sBounds.max.x, sBounds.max.y);
        }
        EditorUtility.SetDirty(ctrl);
    }

    // Creates (or reuses) the "GameManagers" object that carries the game-wide
    // managers, so the owner does not have to wire them by hand in the scene.
    static void SetupManagers()
    {
        GameObject managers = GameObject.Find("GameManagers");
        if (managers == null) managers = new GameObject("GameManagers");

        if (managers.GetComponent<TimeManager>() == null)
            managers.AddComponent<TimeManager>();

        if (managers.GetComponent<TimeDebugUI>() == null)
            managers.AddComponent<TimeDebugUI>();

        EditorUtility.SetDirty(managers);
    }

    // The game is landscape-only: auto-rotate between the two landscape sides.
    static void SetupLandscape()
    {
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
    }

    // ------------------------------ Building objects -------------------------

    // Builds one map feature (country or province) from its polygons.
    // Returns null if nothing was large enough to draw.
    static GameObject BuildFeature(string name, List<List<Vector2[]>> polygons, Material mat,
        Transform parent, float z, Color fill, int meshOrder,
        Color lineColor, float lineWidth, int lineOrder)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        foreach (var polygon in polygons)
        {
            if (polygon.Count == 0 || Area(polygon[0]) < MinArea) continue;
            AddPolygon(polygon, vertices, triangles);
        }
        if (vertices.Count == 0) return null;

        Mesh mesh = new Mesh { name = name };
        if (vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        var colors = new Color[vertices.Count];
        for (int i = 0; i < colors.Length; i++) colors[i] = fill;
        mesh.SetColors(colors);
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, MeshDir + "/" + (sMeshId++).ToString("D3") + "_" + SafeFileName(name) + ".asset");

        if (!sHasBounds) { sBounds = mesh.bounds; sHasBounds = true; }
        else sBounds.Encapsulate(mesh.bounds);

        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0, 0, z);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;
        renderer.sortingOrder = meshOrder;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        AddOutlines(go.transform, polygons, mat, lineColor, lineWidth, lineOrder);
        return go;
    }

    // One LineRenderer per ring (outer rings and holes).
    static void AddOutlines(Transform parent, List<List<Vector2[]>> polygons, Material mat,
        Color color, float width, int order)
    {
        GameObject group = new GameObject("Outline");
        group.transform.SetParent(parent, false);

        foreach (var polygon in polygons)
        {
            foreach (Vector2[] ring in polygon)
            {
                if (Area(ring) < MinArea) continue;

                GameObject ringGo = new GameObject("Ring");
                ringGo.transform.SetParent(group.transform, false);
                LineRenderer line = ringGo.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.loop = true;
                line.positionCount = ring.Length;
                var positions = new Vector3[ring.Length];
                for (int i = 0; i < ring.Length; i++) positions[i] = ring[i];
                line.SetPositions(positions);
                line.startWidth = line.endWidth = width;
                line.startColor = line.endColor = color;
                line.sharedMaterial = mat;
                line.sortingOrder = order;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
            }
        }
    }

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder("Assets/Art/Maps")) AssetDatabase.CreateFolder("Assets/Art", "Maps");
    }

    // Unlit material shared by every map object (good for mobile).
    static Material GetMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        return mat;
    }

    static GameObject Child(GameObject parent, string name)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent.transform, false);
        return child;
    }

    static string SafeFileName(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s.Replace(' ', '_');
    }

    // ------------------------------ GeoJSON reading --------------------------

    // lon/lat -> map units.
    static Vector2 Project(float lon, float lat) => new Vector2(lon * LonScale, lat);

    // Returns: list of polygons; each polygon = list of rings
    // (ring 0 = outer boundary, others = holes).
    static List<List<Vector2[]>> ParseGeometry(JToken geometry)
    {
        var result = new List<List<Vector2[]>>();
        string type = (string)geometry["type"];
        JToken coords = geometry["coordinates"];
        if (type == "Polygon")
            result.Add(ParsePolygon(coords));
        else if (type == "MultiPolygon")
            foreach (JToken polygon in coords) result.Add(ParsePolygon(polygon));
        return result;
    }

    static List<Vector2[]> ParsePolygon(JToken rings)
    {
        var polygon = new List<Vector2[]>();
        foreach (JToken ring in rings)
        {
            var points = new List<Vector2>();
            foreach (JToken pt in ring)
            {
                Vector2 v = Project((float)pt[0], (float)pt[1]);
                // Skip consecutive duplicates.
                if (points.Count == 0 || (points[points.Count - 1] - v).sqrMagnitude > 1e-10f) points.Add(v);
            }
            // GeoJSON repeats the first point at the end; remove it.
            if (points.Count > 1 && (points[0] - points[points.Count - 1]).sqrMagnitude < 1e-10f)
                points.RemoveAt(points.Count - 1);
            if (points.Count >= 3) polygon.Add(points.ToArray());
        }
        return polygon;
    }

    // ------------------------------ Triangulation ----------------------------
    // Ear clipping with holes. Outer ring is made counter-clockwise, holes
    // clockwise, holes are bridged into the outer ring, then ears are clipped.

    static void AddPolygon(List<Vector2[]> rings, List<Vector3> vertices, List<int> triangles)
    {
        var outer = new List<Vector2>(rings[0]);
        if (SignedArea(outer) < 0) outer.Reverse();

        var holes = new List<List<Vector2>>();
        for (int i = 1; i < rings.Count; i++)
        {
            var hole = new List<Vector2>(rings[i]);
            if (SignedArea(hole) > 0) hole.Reverse();
            holes.Add(hole);
        }

        List<Vector2> merged = holes.Count > 0 ? Bridge(outer, holes) : outer;
        List<int> indices = EarClip(merged);

        int baseIndex = vertices.Count;
        foreach (Vector2 p in merged) vertices.Add(new Vector3(p.x, p.y, 0));
        foreach (int i in indices) triangles.Add(baseIndex + i);
    }

    // Merge every hole into the outer ring through a "bridge" edge.
    static List<Vector2> Bridge(List<Vector2> outer, List<List<Vector2>> holes)
    {
        holes.Sort((a, b) => MaxX(b).CompareTo(MaxX(a)));
        for (int h = 0; h < holes.Count; h++)
        {
            List<Vector2> hole = holes[h];

            // Start the bridge at the hole's right-most vertex.
            int holeStart = 0;
            for (int i = 1; i < hole.Count; i++)
                if (hole[i].x > hole[holeStart].x) holeStart = i;
            Vector2 holePoint = hole[holeStart];

            // Try outer vertices from nearest to farthest until one is visible.
            var current = outer;
            var order = new List<int>();
            for (int i = 0; i < outer.Count; i++) order.Add(i);
            order.Sort((a, b) => (current[a] - holePoint).sqrMagnitude.CompareTo((current[b] - holePoint).sqrMagnitude));

            int outerIndex = -1;
            foreach (int candidate in order)
            {
                if (IsVisible(holePoint, outer[candidate], outer, holes, h)) { outerIndex = candidate; break; }
            }
            if (outerIndex < 0) continue; // could not bridge: skip this hole

            var merged = new List<Vector2>();
            for (int i = 0; i <= outerIndex; i++) merged.Add(outer[i]);
            for (int k = 0; k <= hole.Count; k++) merged.Add(hole[(holeStart + k) % hole.Count]);
            merged.Add(outer[outerIndex]);
            for (int i = outerIndex + 1; i < outer.Count; i++) merged.Add(outer[i]);
            outer = merged;
        }
        return outer;
    }

    static bool IsVisible(Vector2 a, Vector2 b, List<Vector2> outer, List<List<Vector2>> holes, int fromHole)
    {
        if (EdgesBlock(a, b, outer)) return false;
        for (int h = fromHole; h < holes.Count; h++)
            if (EdgesBlock(a, b, holes[h])) return false;
        return true;
    }

    static bool EdgesBlock(Vector2 a, Vector2 b, List<Vector2> ring)
    {
        for (int i = 0; i < ring.Count; i++)
        {
            Vector2 c = ring[i], d = ring[(i + 1) % ring.Count];
            if (c == a || c == b || d == a || d == b) continue;
            if (SegmentsCross(a, b, c, d)) return true;
        }
        return false;
    }

    static bool SegmentsCross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        float d1 = Cross(b - a, c - a), d2 = Cross(b - a, d - a);
        float d3 = Cross(d - c, a - c), d4 = Cross(d - c, b - c);
        return ((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0)) && ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0));
    }

    // Returns triangle indices into the polygon point list.
    static List<int> EarClip(List<Vector2> p)
    {
        var result = new List<int>();
        var remaining = new List<int>();
        for (int i = 0; i < p.Count; i++) remaining.Add(i);

        int pos = 0, fails = 0;
        while (remaining.Count > 3)
        {
            int m = remaining.Count;
            if (pos >= m) pos = 0;
            int ia = remaining[(pos + m - 1) % m], ib = remaining[pos], ic = remaining[(pos + 1) % m];
            Vector2 a = p[ia], b = p[ib], c = p[ic];

            // An ear must be a convex corner with no other vertex inside it.
            bool isEar = Cross(b - a, c - a) > 1e-9f;
            if (isEar)
            {
                for (int j = 0; j < m; j++)
                {
                    int ij = remaining[j];
                    if (ij == ia || ij == ib || ij == ic) continue;
                    Vector2 q = p[ij];
                    if (q == a || q == b || q == c) continue; // bridge duplicates
                    if (InsideTriangle(q, a, b, c)) { isEar = false; break; }
                }
            }

            if (isEar)
            {
                result.Add(ia); result.Add(ic); result.Add(ib);
                remaining.RemoveAt(pos);
                fails = 0;
                pos = Mathf.Max(0, pos - 1);
            }
            else
            {
                pos++;
                fails++;
                if (fails > m)
                {
                    // Stuck (degenerate data): drop the flattest vertex and go on.
                    int worst = 0;
                    float smallest = float.MaxValue;
                    for (int j = 0; j < m; j++)
                    {
                        Vector2 pa = p[remaining[(j + m - 1) % m]], pb = p[remaining[j]], pc = p[remaining[(j + 1) % m]];
                        float area = Mathf.Abs(Cross(pb - pa, pc - pa));
                        if (area < smallest) { smallest = area; worst = j; }
                    }
                    remaining.RemoveAt(worst);
                    fails = 0;
                    pos = 0;
                }
            }
        }
        if (remaining.Count == 3)
        {
            result.Add(remaining[0]); result.Add(remaining[2]); result.Add(remaining[1]);
        }
        return result;
    }

    // ------------------------------ Small math helpers -----------------------

    static bool InsideTriangle(Vector2 q, Vector2 a, Vector2 b, Vector2 c)
        => Cross(b - a, q - a) >= 0 && Cross(c - b, q - b) >= 0 && Cross(a - c, q - c) >= 0;

    static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

    static float SignedArea(IList<Vector2> ring)
    {
        float sum = 0;
        for (int i = 0; i < ring.Count; i++)
        {
            Vector2 a = ring[i], b = ring[(i + 1) % ring.Count];
            sum += a.x * b.y - b.x * a.y;
        }
        return sum * 0.5f;
    }

    static float Area(Vector2[] ring) => Mathf.Abs(SignedArea(ring));

    static float MaxX(List<Vector2> ring)
    {
        float max = float.MinValue;
        foreach (Vector2 v in ring) if (v.x > max) max = v.x;
        return max;
    }
}