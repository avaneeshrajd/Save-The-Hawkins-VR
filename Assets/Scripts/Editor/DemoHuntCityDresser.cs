using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Menu: Save The Hawkins > Dress Demo Hunt City.
/// Fills the open Hawkin City scene with abandoned-street props (reused low-poly Vecna's Curse
/// prefabs: cars, barriers, streetlights with fake light pools, poles, dead trees, bikes, newspapers)
/// plus ground variety (puddles, cracks/ash). Everything sits under "Demo Hunt Dressing",
/// is marked static (batched at build) and is seeded, so re-running gives the same layout.
/// Quest budget: ~20k triangles total, no realtime lights, shared materials.
/// </summary>
public static class DemoHuntCityDresser
{
    const string RootName = "Demo Hunt Dressing";
    const string PrefabDir = "Assets/VecnaCurse/Prefabs/Hawkins/";
    const string GenDir = "Assets/Save The Hawkins/Generated";
    const float GroundMin = -1f, GroundMax = 1.6f; // street level only (no rooftops)
    const int Seed = 1986;

    static readonly List<Vector3> used = new List<Vector3>();
    static readonly List<(Vector3 c, float r)> keepClear = new List<(Vector3, float)>();
    static NavMeshTriangulation tri;
    static float[] cumulative;
    static float totalArea;

    [MenuItem("Save The Hawkins/Dress Demo Hunt City")]
    public static void Dress()
    {
        var old = GameObject.Find(RootName);
        if (old != null) Object.DestroyImmediate(old);
        used.Clear();
        keepClear.Clear();
        Random.InitState(Seed);
        BuildTriangles();
        if (cumulative == null) { Debug.LogError("Dresser: no NavMesh in scene."); return; }

        // Keep the player start, enemy spawn points and the 3 gate landmarks open.
        keepClear.Add((Vector3.zero, 9f));
        var spawns = GameObject.Find("EnemySpawnPoints");
        if (spawns != null) foreach (Transform t in spawns.transform) keepClear.Add((t.position, 3f));
        foreach (var n in new[] { "Hawkins Middle School", "777", "Hawkins Public Library" })
        {
            var g = GameObject.Find(n);
            if (g == null) continue;
            Bounds b = new Bounds(g.transform.position, Vector3.zero);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            keepClear.Add((b.center, Mathf.Max(b.extents.x, b.extents.z) + 10f));
        }

        var root = new GameObject(RootName).transform;
        GameObject P(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + n + ".prefab");

        // Edge props: parked/crashed along road edges, so main paths stay open.
        Scatter(root, "Cars", new[] { P("VC_Env_SedanRed"), P("VC_Env_SedanTeal") }, 26, 6f, true, 1.4f, Car, true);
        Scatter(root, "Street Lights", new[] { P("VC_Env_StreetLight") }, 30, 10f, true, 0.4f, FaceInward, false);
        Scatter(root, "Telephone Poles", new[] { P("VC_Env_TelephonePole") }, 24, 8f, true, 0.3f, AlongEdge, false);
        Scatter(root, "Dead Trees", new[] { P("VC_Env_DeadTree_0"), P("VC_Env_DeadTree_1"), P("VC_Env_DeadTree_2") }, 18, 7f, true, 1.6f, RandomYaw, true);
        // Open-ground props.
        Scatter(root, "Road Barriers", new[] { P("VC_Env_RoadBarrier") }, 10, 9f, false, 0f, RandomYaw, true);
        Scatter(root, "Bicycles", new[] { P("VC_Env_Bicycle") }, 12, 3f, false, 0f, LyingDown, false);
        Scatter(root, "Newspapers", new[] { P("VC_Env_Newspaper") }, 70, 1.5f, false, 0f, FlatOnGround, false);

        LightingZones(root);
        Atmosphere();
        Physics.SyncTransforms(); // new prop colliders visible to the decal raycasts
        // Ground variety: shared materials, flat quads just above the road.
        Decals(root, "Puddles", PuddleMaterial(), 45, new Vector2(1.5f, 4f), 0.015f);
        Decals(root, "Cracks and Ash", CrackMaterial(), 160, new Vector2(1.5f, 4.5f), 0.02f);
        // Broken road: potholes ringed by rubble, and long fissures glowing red from the Upside Down.
        var holes = Decals(root, "Potholes", Mat("DH_Pothole", "Universal Render Pipeline/Unlit", "DH_PotholeMask", Pothole, new Color(0.015f, 0.012f, 0.012f, 0.95f)), 60, new Vector2(1.8f, 3.6f), 0.025f);
        Decals(root, "Fissures", Mat("DH_Fissure", "Universal Render Pipeline/Unlit", "DH_FissureMask", Fissure, new Color(1f, 0.22f, 0.12f, 1f)), 30, new Vector2(4f, 9f), 0.03f, 0.3f);
        Rubble(root, holes);

        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);

        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Debug.Log($"Dresser: placed {root.GetComponentsInChildren<Renderer>().Length} renderers under '{RootName}'.");
    }

    // ---------------------------------------------------------------- lighting + fog
    // Pools of light with dark gaps: ~25% of streetlights dead, a few flickering,
    // some abandoned cars with headlights left on. All fake (unlit quads), no realtime lights.
    static void LightingZones(Transform root)
    {
        var lights = root.Find("Street Lights");
        Material poolMat = null;
        if (lights != null)
            for (int i = 0; i < lights.childCount; i++)
            {
                Renderer lamp = null, pool = null;
                foreach (var r in lights.GetChild(i).GetComponentsInChildren<Renderer>(true))
                    if (r.name == "VC_LightPool") pool = r; else if (r.sharedMaterials.Length > 1) lamp = r;
                if (pool == null) continue;
                poolMat = pool.sharedMaterial;
                float roll = Random.value;
                if (roll < 0.25f) pool.enabled = false; // dead light: dark gap
                else if (roll < 0.40f && lamp != null)
                {
                    var f = lights.GetChild(i).gameObject.AddComponent<EmissiveFlicker>();
                    var so = new SerializedObject(f);
                    so.FindProperty("pattern").enumValueIndex = (int)EmissiveFlicker.Pattern.Flicker;
                    var targets = so.FindProperty("targets");
                    targets.arraySize = 2;
                    targets.GetArrayElementAtIndex(0).FindPropertyRelative("renderer").objectReferenceValue = lamp;
                    targets.GetArrayElementAtIndex(0).FindPropertyRelative("materialIndex").intValue = 1;
                    targets.GetArrayElementAtIndex(1).FindPropertyRelative("renderer").objectReferenceValue = pool;
                    targets.GetArrayElementAtIndex(1).FindPropertyRelative("materialIndex").intValue = -1;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

        var cars = root.Find("Cars");
        if (cars == null || poolMat == null) return;
        for (int i = 0; i < cars.childCount; i += 4) // every 4th car: headlights left on
        {
            Transform car = cars.GetChild(i);
            var beam = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            beam.name = "Headlight Pool";
            beam.transform.SetParent(car, false);
            beam.transform.localPosition = new Vector3(0f, 0.04f, 5.2f);
            beam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            beam.transform.localScale = new Vector3(3.2f, 5.5f, 1f);
            var r = beam.GetComponent<MeshRenderer>();
            r.sharedMaterial = poolMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    // Purple distance fog (same mood as Vecna's Curse). Hides pop-in and lets the camera
    // cull everything past the fog, which saves GPU time on Quest.
    static void Atmosphere()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.20f, 0.16f, 0.22f);
        RenderSettings.fogStartDistance = 14f;
        RenderSettings.fogEndDistance = 115f;
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.CompareTag("MainCamera")) { c.farClipPlane = 220f; EditorUtility.SetDirty(c); } // gate beams (unfogged) stay visible across the map
    }

    // ---------------------------------------------------------------- placement
    delegate Quaternion Orient(Vector3 edgeNormal);

    static Quaternion Car(Vector3 n)
    {
        Quaternion along = Quaternion.LookRotation(Vector3.Cross(Vector3.up, n), Vector3.up);
        if (Random.value < 0.25f) // abandoned at an angle / crashed
            return Quaternion.Euler(Random.Range(-4f, 4f), Random.Range(0f, 360f), Random.Range(-6f, 6f));
        return along * Quaternion.Euler(0f, Random.value < 0.5f ? 0f : 180f + Random.Range(-12f, 12f), 0f);
    }
    static Quaternion FaceInward(Vector3 n) => Quaternion.LookRotation(n, Vector3.up);
    static Quaternion AlongEdge(Vector3 n) => Quaternion.LookRotation(Vector3.Cross(Vector3.up, n), Vector3.up);
    static Quaternion RandomYaw(Vector3 n) => Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
    static Quaternion LyingDown(Vector3 n) => Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Quaternion.Euler(0f, 0f, 84f);
    static Quaternion FlatOnGround(Vector3 n) => Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Quaternion.Euler(90f, 0f, 0f);

    static void Scatter(Transform root, string group, GameObject[] prefabs, int count, float spacing,
        bool atEdge, float edgeOffset, Orient orient, bool blocksEnemies)
    {
        var g = new GameObject(group).transform;
        g.SetParent(root, false);
        int placed = 0;
        for (int attempt = 0; attempt < count * 40 && placed < count; attempt++)
        {
            Vector3 p = RandomStreetPoint();
            Vector3 normal = Vector3.forward;
            if (atEdge)
            {
                if (!NavMesh.FindClosestEdge(p, out NavMeshHit e, NavMesh.AllAreas) || e.distance > 12f) continue;
                normal = e.normal.sqrMagnitude > 0.01f ? e.normal : Vector3.forward;
                p = e.position + normal * edgeOffset;
            }
            if (!Free(p, spacing) || !Ground(ref p)) continue;
            var prefab = prefabs[Random.Range(0, prefabs.Length)];
            if (prefab == null) continue;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, g);
            go.transform.SetPositionAndRotation(p, orient(normal));
            if (blocksEnemies)
            {
                // Static carve, computed once: enemies path around props without a NavMesh rebake.
                var col = go.GetComponentInChildren<Collider>();
                if (col != null)
                {
                    var obs = go.AddComponent<NavMeshObstacle>();
                    obs.shape = NavMeshObstacleShape.Box;
                    Bounds b = col.bounds;
                    obs.center = go.transform.InverseTransformPoint(b.center);
                    obs.size = new Vector3(Mathf.Min(b.size.x, 3f), b.size.y, Mathf.Min(b.size.z, 5f));
                    obs.carving = true;
                    obs.carveOnlyStationary = true;
                }
            }
            used.Add(p);
            placed++;
        }
    }

    static List<Vector3> Decals(Transform root, string group, Material mat, int count, Vector2 sizeRange, float lift, float aspect = 0f)
    {
        var spots = new List<Vector3>();
        var g = new GameObject(group).transform;
        g.SetParent(root, false);
        int placed = 0;
        for (int attempt = 0; attempt < count * 30 && placed < count; attempt++)
        {
            Vector3 p = RandomStreetPoint();
            if (!Clear(p) || !Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore)) continue;
            if (hit.collider.GetComponentInParent<NavMeshObstacle>() != null) continue; // not on top of props
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = group;
            q.transform.SetParent(g, false);
            q.transform.position = hit.point + hit.normal * (lift + placed * 0.00005f);
            q.transform.rotation = Quaternion.LookRotation(-hit.normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            float s = Random.Range(sizeRange.x, sizeRange.y);
            q.transform.localScale = aspect > 0f ? new Vector3(s * aspect, s, 1f) : new Vector3(s, s * Random.Range(0.6f, 1f), 1f);
            spots.Add(hit.point);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            placed++;
        }
        return spots;
    }

    // Broken asphalt chunks around each pothole (12-tri cubes, one shared material, batched).
    static void Rubble(Transform root, List<Vector3> holes)
    {
        var g = new GameObject("Rubble").transform;
        g.SetParent(root, false);
        var mat = LoadOrCreate("DH_Rubble", "Universal Render Pipeline/Lit");
        mat.SetColor("_BaseColor", new Color(0.16f, 0.16f, 0.17f));
        mat.SetFloat("_Smoothness", 0.15f);
        mat.enableInstancing = true;
        foreach (var h in holes)
            for (int i = 0, n = Random.Range(3, 7); i < n; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(c.GetComponent<Collider>());
                c.name = "Chunk";
                c.transform.SetParent(g, false);
                Vector2 o = Random.insideUnitCircle.normalized * Random.Range(0.7f, 1.6f);
                float sz = Random.Range(0.12f, 0.38f);
                c.transform.localScale = new Vector3(sz * Random.Range(0.8f, 1.6f), sz * Random.Range(0.25f, 0.5f), sz);
                c.transform.position = h + new Vector3(o.x, c.transform.localScale.y * 0.3f, o.y);
                c.transform.rotation = Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(0f, 360f), Random.Range(-25f, 25f));
                var r = c.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
    }

    static Material Mat(string name, string shader, string texName, System.Func<int, int, float> alpha, Color color)
    {
        var mat = LoadOrCreate(name, shader);
        mat.SetTexture("_BaseMap", Texture(texName, alpha));
        mat.SetColor("_BaseColor", color);
        Transparent(mat);
        return mat;
    }

    // Ragged dark hole with a lighter broken rim.
    static float Pothole(int x, int y)
    {
        Vector2 p = new Vector2(x / 127f - 0.5f, y / 127f - 0.5f) * 2f;
        float ang = Mathf.Atan2(p.y, p.x);
        float edge = 0.62f + 0.12f * Mathf.Sin(ang * 5f + 2f) + 0.07f * Mathf.Sin(ang * 11f) + 0.08f * (Mathf.PerlinNoise(x * 0.15f, y * 0.15f) - 0.5f);
        float d = p.magnitude;
        float hole = Mathf.Clamp01((edge - d) * 10f);
        float rim = Mathf.Clamp01(1f - Mathf.Abs(d - edge - 0.08f) * 12f) * 0.55f;
        return Mathf.Max(hole, rim);
    }

    // Long jagged split (texture V = length), bright core fading out: reads as a glowing fissure.
    static float Fissure(int x, int y)
    {
        float v = y / 127f, u = x / 127f - 0.5f;
        float center = 0.12f * Mathf.Sin(v * 9f) + 0.06f * Mathf.Sin(v * 23f + 1f);
        float width = 0.10f + 0.12f * Mathf.Sin(v * Mathf.PI);
        float dist = Mathf.Abs(u - center);
        float core = Mathf.Clamp01(1f - dist / width);
        return Mathf.Sqrt(core) * Mathf.Clamp01(Mathf.Sin(v * Mathf.PI) * 3f);
    }

    static bool Clear(Vector3 p)
    {
        foreach (var k in keepClear) if (Flat(p - k.c) < k.r) return false;
        return true;
    }

    static bool Free(Vector3 p, float spacing)
    {
        if (!Clear(p)) return false;
        foreach (var u in used) if (Flat(p - u) < spacing) return false;
        return true;
    }

    static bool Ground(ref Vector3 p)
    {
        if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore)) return false;
        p = hit.point;
        return p.y > GroundMin && p.y < GroundMax;
    }

    static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

    static void BuildTriangles()
    {
        tri = NavMesh.CalculateTriangulation();
        int n = tri.indices.Length / 3;
        cumulative = null;
        if (n == 0) return;
        cumulative = new float[n];
        totalArea = 0f;
        for (int t = 0; t < n; t++)
        {
            Vector3 a = tri.vertices[tri.indices[t * 3]], b = tri.vertices[tri.indices[t * 3 + 1]], c = tri.vertices[tri.indices[t * 3 + 2]];
            bool street = Mathf.Max(a.y, b.y, c.y) < GroundMax && Mathf.Min(a.y, b.y, c.y) > GroundMin;
            totalArea += street ? Vector3.Cross(b - a, c - a).magnitude * 0.5f : 0f;
            cumulative[t] = totalArea;
        }
    }

    static Vector3 RandomStreetPoint()
    {
        float r = Random.value * totalArea;
        int t = System.Array.BinarySearch(cumulative, r);
        if (t < 0) t = ~t;
        t = Mathf.Min(t, cumulative.Length - 1);
        Vector3 a = tri.vertices[tri.indices[t * 3]], b = tri.vertices[tri.indices[t * 3 + 1]], c = tri.vertices[tri.indices[t * 3 + 2]];
        float u = Random.value, v = Random.value;
        if (u + v > 1f) { u = 1f - u; v = 1f - v; }
        return a + (b - a) * u + (c - a) * v;
    }

    // ---------------------------------------------------------------- materials
    static Material PuddleMaterial()
    {
        var mat = LoadOrCreate("DH_Puddle", "Universal Render Pipeline/Lit");
        mat.SetTexture("_BaseMap", Texture("DH_PuddleMask", Puddle));
        mat.SetColor("_BaseColor", new Color(0.03f, 0.03f, 0.05f, 0.9f));
        mat.SetFloat("_Smoothness", 0.95f);
        mat.SetFloat("_Metallic", 0f);
        Transparent(mat);
        return mat;
    }

    static Material CrackMaterial()
    {
        var mat = LoadOrCreate("DH_CracksAsh", "Universal Render Pipeline/Unlit");
        mat.SetTexture("_BaseMap", Texture("DH_CracksMask", Cracks));
        mat.SetColor("_BaseColor", new Color(0.02f, 0.015f, 0.015f, 0.85f));
        Transparent(mat);
        return mat;
    }

    static void Transparent(Material m)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 50; // before other transparents
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
    }

    static Material LoadOrCreate(string name, string shader)
    {
        if (!AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.CreateFolder("Assets/Save The Hawkins", "Generated");
        string path = $"{GenDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    static Texture2D Texture(string name, System.Func<int, int, float> alpha)
    {
        string path = $"{GenDir}/{name}.png";
        if (!System.IO.File.Exists(path))
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(x, y)));
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 128;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // Irregular blob with a soft rim.
    static float Puddle(int x, int y)
    {
        Vector2 p = new Vector2(x / 127f - 0.5f, y / 127f - 0.5f) * 2f;
        float ang = Mathf.Atan2(p.y, p.x);
        float edge = 0.7f + 0.15f * Mathf.Sin(ang * 3f + 1f) + 0.08f * Mathf.Sin(ang * 7f);
        return Mathf.Clamp01((edge - p.magnitude) * 6f);
    }

    // Ash smudge with branching crack lines.
    static float Cracks(int x, int y)
    {
        Vector2 p = new Vector2(x / 127f - 0.5f, y / 127f - 0.5f) * 2f;
        float smudge = Mathf.Clamp01(1f - p.magnitude) * 0.45f * Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
        float crack = 0f;
        for (int i = 0; i < 5; i++)
        {
            float a = i * 1.257f + 0.4f;
            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            float along = Vector2.Dot(p, d);
            if (along < 0f) continue;
            float wobble = Mathf.Sin(along * 14f + i) * 0.04f;
            float off = Mathf.Abs(Vector2.Dot(p, new Vector2(-d.y, d.x)) - wobble);
            crack = Mathf.Max(crack, Mathf.Clamp01(1f - off * 40f) * Mathf.Clamp01(1f - along));
        }
        return Mathf.Clamp01(smudge + crack);
    }
}
