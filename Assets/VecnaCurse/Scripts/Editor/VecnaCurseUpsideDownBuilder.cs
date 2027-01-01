using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using HB = VecnaCurseHawkinsBuilder;
using RK = VecnaCurseRealmKit;
using Module = VecnaCurseRealmKit.Module;

/// <summary>
/// Milestone 8: the Upside Down. A corrupted copy of the Hawkins street at UpsideDownOrigin:
/// - ash-covered ground with a ravine crossed by a broken plank bridge
/// - the Hawkins houses, dead streetlights and trees, plus the Creel House, with corrupted materials
/// - giant dead trees, root arches over the road, creeping vines, glowing cracks and floating debris
/// - a red storm sky, thick red fog and heavy ash (applied by the area's VCAtmosphereZone)
/// - rifts: arrival from the Creel memory room by the Creel House, a return gate beside it, and the
///   rift to the Mindscape at the far end of the street, where the trapped victim is (Chapter 3)
/// Safe to run more than once.
/// </summary>
public static class VecnaCurseUpsideDownBuilder
{
    const string RootName = "VC_UpsideDown";
    const string MeshFolder = "Assets/VecnaCurse/Environments/Realms/UpsideDown";
    const string MaterialFolder = "Assets/VecnaCurse/Materials/UpsideDown";
    const string HawkinsMaterials = "Assets/VecnaCurse/Materials/Hawkins/";
    const string HawkinsPrefabs = "Assets/VecnaCurse/Prefabs/Hawkins/";
    const string CreelPrefabPath = "Assets/VecnaCurse/Prefabs/VC_Env_CreelHouseExterior.prefab";

    // Street layout (matches the Hawkins builder so the two read as one place).
    const float RoadHalfWidth = 4f;
    const float SidewalkWidth = 2f;
    const float StreetStartZ = -20f;
    const float StreetEndZ = 118f;
    const float PathEndZ = 131f;
    const float PlayHalfWidth = 24f;
    const float PlayStartZ = -22f;
    const float PlayEndZ = 165f;

    // The ravine crosses the street. The bridge spans RavineZ +- BridgeHalf.
    const float RavineZ = 60f;
    const float RavineHalf = 7.5f;
    const float RavineDepth = 10f;
    const float BridgeHalf = 8f;

    static readonly float[] HouseRowsZ = { 22f, 40f, 84f, 102f };
    static readonly float[] StreetLightRowsZ = { 8f, 32f, 80f, 104f };

    internal static readonly Color FogColour = new Color(0.24f, 0.065f, 0.05f);

    static readonly Dictionary<Material, Material> corrupted = new Dictionary<Material, Material>();

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 8 Upside Down Build")]
    public static void Run()
    {
        if (!RK.BeginBuild("Upside Down")) return;
        RK.CreateFolder("Assets/VecnaCurse/Environments", "Realms");
        RK.CreateFolder("Assets/VecnaCurse/Environments/Realms", "UpsideDown");
        RK.CreateFolder("Assets/VecnaCurse/Materials", "UpsideDown");
        corrupted.Clear();

        Dictionary<string, Module> realm = RK.PrepareRealmKit();
        Dictionary<string, Module> interior = VecnaCurseCreelInteriorBuilder.PrepareKit();
        if (realm == null || interior == null) return;
        Material sky = BuildSky();

        Scene scene = RK.OpenVecnaScene();
        HB.RemoveRoot(scene, RootName);
        var root = new GameObject(RootName).transform;
        SceneManager.MoveGameObjectToScene(root.gameObject, scene);
        root.position = RK.UpsideDownOrigin;

        var parts = new Dictionary<Material, List<CombineInstance>>();
        Transform collision = RK.Group(root, "VC_Collision");
        BuildGround(root);
        PlaceCorruptedPrefabs(root);
        PlaceGrowth(realm, interior, parts, collision);
        BuildRavine(realm, parts, root, collision);
        BuildBounds(collision);
        Dictionary<Material, MeshRenderer> renderers = RK.WriteCombined(RK.Group(root, "VC_UD_Meshes"), parts, MeshFolder, "VC_UD_");
        BuildDebris(root, realm);
        BuildRifts(root, realm, interior, renderers, scene, sky);

        RK.FinishBuild(scene);
        RK.LogStats(root, "Upside Down");
        Debug.Log("[VecnaCurse] Milestone 8 Upside Down build finished.");
    }

    /// <summary>Refreshes the merged meshes from the current kits without touching the scene's objects.</summary>
    internal static void RefreshMeshes(Scene scene)
    {
        Dictionary<string, Module> realm = RK.PrepareRealmKit();
        Dictionary<string, Module> interior = VecnaCurseCreelInteriorBuilder.PrepareKit();
        var scratch = new GameObject("VC_Scratch").transform;
        var parts = new Dictionary<Material, List<CombineInstance>>();
        Transform collision = RK.Group(scratch, "Collision");
        PlaceGrowth(realm, interior, parts, collision);
        BuildRavine(realm, parts, scratch, collision);
        Object.DestroyImmediate(scratch.gameObject);
        RK.RefreshCombined(RK.FindInScene(scene, "VC_UD_Meshes"), parts, MeshFolder, "VC_UD_");
    }

    // ---------- Sky ----------

    static Material BuildSky()
    {
        Color zenith = new Color(0.06f, 0.012f, 0.018f);
        Color storm = new Color(0.04f, 0.008f, 0.01f);
        Color rim = new Color(0.55f, 0.1f, 0.05f);
        return RK.MakeSky("VC_Sky_UpsideDown", (u, v) =>
        {
            float e = (v - 0.5f) * 2f;
            if (e < 0f) return Color.Lerp(FogColour, FogColour * 0.6f, Mathf.SmoothStep(0f, 1f, -e * 3f));
            Color c = Color.Lerp(FogColour, zenith, Mathf.Pow(e, 0.55f));
            // Rolling storm clouds with red-lit edges, thicker toward the horizon.
            float n = RK.WrapNoise(u, v * 0.6f, 5f, 5, 3.1f);
            float cloud = Mathf.SmoothStep(0.42f, 0.7f, n);
            c = Color.Lerp(c, storm, cloud * 0.75f);
            float edge = Mathf.SmoothStep(0.36f, 0.44f, n) * (1f - Mathf.SmoothStep(0.44f, 0.52f, n));
            c += rim * edge * 0.35f * (1f - e);
            // Faint red glow patches, as if lightning is somewhere behind the clouds.
            float glow = Mathf.SmoothStep(0.68f, 0.85f, RK.WrapNoise(u, v, 2.2f, 2, 17.3f));
            c += new Color(0.35f, 0.05f, 0.03f) * glow * (1f - e) * 0.6f;
            c.a = 1f;
            return c;
        });
    }

    static RK.Atmosphere Atmosphere(Material sky) => new RK.Atmosphere
    {
        Sky = sky,
        Ambient = new Color(0.38f, 0.21f, 0.2f),
        Fog = FogColour,
        FogStart = 3f,
        FogEnd = 70f,
        Key = new Color(1f, 0.45f, 0.38f),
        KeyIntensity = 0.55f,
        KeyEuler = new Vector3(30f, 200f, 0f),
        AshRate = 60f,
        AshA = new Color(0.5f, 0.42f, 0.4f, 0.75f),
        AshB = new Color(0.3f, 0.26f, 0.26f, 0.6f),
    };

    // ---------- Ground ----------

    /// <summary>Hawkins terrain shape, plus the ravine and uneven ash drifts off the road.</summary>
    internal static float Height(float x, float z)
    {
        float h = HB.TerrainHeight(x, z);
        float d = Mathf.Abs(z - RavineZ);
        h -= RavineDepth * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RavineHalf - 2.5f, RavineHalf, d)));
        float offRoad = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RoadHalfWidth + SidewalkWidth + 0.5f, RoadHalfWidth + SidewalkWidth + 3f, Mathf.Abs(x)));
        h += (Mathf.PerlinNoise(x * 0.15f + 7f, z * 0.15f + 3f) - 0.5f) * 0.6f * offRoad;
        return h;
    }

    static void BuildGround(Transform root)
    {
        Material ground = Corrupt(Load(HawkinsMaterials + "VC_Hawkins_DeadGrass.mat"));
        Material road = Corrupt(Load(HawkinsMaterials + "VC_Hawkins_Road.mat"));
        Material sidewalk = Corrupt(Load(HawkinsMaterials + "VC_Hawkins_Sidewalk.mat"));
        Material dirt = Corrupt(Load(HawkinsMaterials + "VC_Hawkins_DirtPath.mat"));

        Mesh terrain = RK.SaveMesh(TerrainMesh(), MeshFolder, "VC_UD_TerrainMesh");
        GameObject t = MeshObject(root, "VC_UD_Terrain", terrain, ground);
        t.AddComponent<MeshCollider>().sharedMesh = terrain;
        t.isStatic = true;

        float inner = RoadHalfWidth, outer = RoadHalfWidth + SidewalkWidth;
        float gap0 = RavineZ - BridgeHalf, gap1 = RavineZ + BridgeHalf;
        foreach (var (z0, z1, tag) in new[] { (StreetStartZ, gap0, "South"), (gap1, StreetEndZ, "North") })
        {
            Strip(root, "VC_UD_Road" + tag, road, -inner, inner, z0, z1, 0.02f, 8f, 1f);
            Strip(root, "VC_UD_SidewalkL" + tag, sidewalk, -outer, -inner, z0, z1, 0.03f, 2f, 1f);
            Strip(root, "VC_UD_SidewalkR" + tag, sidewalk, inner, outer, z0, z1, 0.03f, 2f, 1f);
        }
        Strip(root, "VC_UD_PathToCreelHouse", dirt, -2f, 2f, StreetEndZ, PathEndZ, 0.03f, 4f, 1f);
    }

    static Mesh TerrainMesh()
    {
        // Finer cells where the player walks and round the ravine, coarse in the hills.
        var xs = Steps(-110f, -30f, 8f, -30f, 30f, 2.5f, 30f, 110f, 8f);
        var zs = Steps(-90f, -24f, 6f, -24f, RavineZ - 12f, 2.5f, RavineZ - 12f, RavineZ + 12f, 1.2f, RavineZ + 12f, 170f, 3f, 170f, 270f, 10f);
        int nx = xs.Count, nz = zs.Count;
        var vertices = new Vector3[nx * nz];
        var uvs = new Vector2[vertices.Length];
        for (int j = 0; j < nz; j++)
        {
            for (int i = 0; i < nx; i++)
            {
                float x = xs[i], z = zs[j];
                vertices[j * nx + i] = new Vector3(x, Height(x, z), z);
                uvs[j * nx + i] = new Vector2(x, z) / 8f;
            }
        }
        var triangles = new int[(nx - 1) * (nz - 1) * 6];
        int t = 0;
        for (int j = 0; j < nz - 1; j++)
        {
            for (int i = 0; i < nx - 1; i++)
            {
                int a = j * nx + i, b = a + nx;
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = a + 1;
                triangles[t++] = a + 1; triangles[t++] = b; triangles[t++] = b + 1;
            }
        }
        var mesh = new Mesh { indexFormat = vertices.Length < 65000 ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>Coordinates from (start, end, step) triples, without repeats at the joins.</summary>
    static List<float> Steps(params float[] spans)
    {
        var list = new List<float>();
        for (int s = 0; s + 2 < spans.Length; s += 3)
        {
            for (float v = spans[s]; v < spans[s + 1] - 0.001f; v += spans[s + 2])
                list.Add(v);
        }
        list.Add(spans[spans.Length - 2]);
        return list;
    }

    static void Strip(Transform parent, string name, Material material, float minX, float maxX, float minZ, float maxZ,
        float y, float tileLength, float uWidthTiles)
    {
        int segments = Mathf.Max(1, Mathf.CeilToInt((maxZ - minZ) / 10f));
        var vertices = new Vector3[(segments + 1) * 2];
        var uvs = new Vector2[vertices.Length];
        var triangles = new int[segments * 6];
        for (int s = 0; s <= segments; s++)
        {
            float z = Mathf.Lerp(minZ, maxZ, (float)s / segments);
            vertices[s * 2] = new Vector3(minX, y, z);
            vertices[s * 2 + 1] = new Vector3(maxX, y, z);
            uvs[s * 2] = new Vector2(0f, (z - minZ) / tileLength);
            uvs[s * 2 + 1] = new Vector2(uWidthTiles, (z - minZ) / tileLength);
        }
        for (int s = 0, t = 0; s < segments; s++)
        {
            int a = s * 2;
            triangles[t++] = a; triangles[t++] = a + 2; triangles[t++] = a + 1;
            triangles[t++] = a + 1; triangles[t++] = a + 2; triangles[t++] = a + 3;
        }
        var mesh = new Mesh { vertices = vertices, uv = uvs, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        MeshObject(parent, name, RK.SaveMesh(mesh, MeshFolder, name + "Mesh"), material).isStatic = true;
    }

    // ---------- Corrupted copies of Hawkins ----------

    static void PlaceCorruptedPrefabs(Transform root)
    {
        var random = new System.Random(1983);
        GameObject house = LoadPrefab(HawkinsPrefabs + "VC_Env_AmericanHouse.prefab");
        GameObject light = LoadPrefab(HawkinsPrefabs + "VC_Env_StreetLight.prefab");
        var trees = new List<GameObject>();
        for (int i = 0; i < 3; i++)
        {
            GameObject tree = LoadPrefab($"{HawkinsPrefabs}VC_Env_DeadTree_{i}.prefab");
            if (tree != null) trees.Add(tree);
        }

        Transform houses = RK.Group(root, "VC_UD_Houses");
        if (house != null)
        {
            foreach (float z in HouseRowsZ)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    // Sunk a little and leaning, as if the ground is swallowing them.
                    var euler = new Vector3(Rand(random, -2f, 2f), side < 0 ? 90f : -90f, Rand(random, -3f, 3f));
                    PlaceCorrupt(house, houses, new Vector3(side * 15f, -Rand(random, 0.3f, 0.8f), z), euler);
                }
            }
        }

        Transform lights = RK.Group(root, "VC_UD_DeadStreetLights");
        if (light != null)
        {
            for (int i = 0; i < StreetLightRowsZ.Length; i++)
            {
                bool left = i % 2 == 0;
                var euler = new Vector3(0f, left ? 90f : -90f, Rand(random, -9f, 9f));
                PlaceCorrupt(light, lights, new Vector3(left ? -5.2f : 5.2f, 0f, StreetLightRowsZ[i]), euler);
            }
        }

        Transform treeGroup = RK.Group(root, "VC_UD_DeadTrees");
        int placed = 0;
        for (int attempt = 0; attempt < 600 && placed < 26 && trees.Count > 0; attempt++)
        {
            float side = random.NextDouble() < 0.5 ? -1f : 1f;
            float x = side * Mathf.Lerp(RoadHalfWidth + SidewalkWidth + 2f, 70f, (float)random.NextDouble());
            float z = Mathf.Lerp(PlayStartZ, PlayEndZ, (float)random.NextDouble());
            if (!Clear(x, z, 10f)) continue;
            GameObject tree = PlaceCorrupt(trees[placed % trees.Count], treeGroup, new Vector3(x, Height(x, z) - 0.05f, z),
                new Vector3(0f, Rand(random, 0f, 360f), 0f));
            tree.transform.localScale = Vector3.one * Rand(random, 0.8f, 1.3f);
            placed++;
        }

        GameObject creel = LoadPrefab(CreelPrefabPath);
        if (creel != null) PlaceCorrupt(creel, root, new Vector3(0f, 0f, 138f), Vector3.zero).name = "VC_UD_CreelHouse";
    }

    /// <summary>True if (x, z) keeps clear of the road, houses, ravine, Creel lot and rift ends.</summary>
    static bool Clear(float x, float z, float houseGap)
    {
        if (Mathf.Abs(x) < RoadHalfWidth + SidewalkWidth + 1.5f && z < StreetEndZ + 2f) return false;
        foreach (float rowZ in HouseRowsZ)
        {
            if (Mathf.Abs(Mathf.Abs(x) - 15f) < houseGap && Mathf.Abs(z - rowZ) < houseGap) return false;
        }
        if (Mathf.Abs(z - RavineZ) < RavineHalf + 2f) return false;
        if (Mathf.Abs(x) < 14f && z > StreetEndZ - 4f) return false;
        if (Mathf.Abs(x) < 10f && z < 4f) return false;
        return true;
    }

    static GameObject PlaceCorrupt(GameObject prefab, Transform parent, Vector3 localPosition, Vector3 euler)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        instance.transform.SetLocalPositionAndRotation(localPosition, Quaternion.Euler(euler));
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = Corrupt(materials[i]);
            renderer.sharedMaterials = materials;
        }
        // Flicker scripts would restore the living colours; the Upside Down's lamps are dead.
        foreach (EmissiveFlicker flicker in instance.GetComponentsInChildren<EmissiveFlicker>(true))
            Object.DestroyImmediate(flicker);
        return instance;
    }

    /// <summary>A darker, redder copy of a material: lit surfaces lose their colour, lamps die, glows turn red.</summary>
    static Material Corrupt(Material source)
    {
        if (source == null) return null;
        if (corrupted.TryGetValue(source, out Material done)) return done;
        string name = "VC_UD_" + source.name.Replace("VC_Hawkins_", "").Replace("VC_Creel_", "Creel").Replace("VC_", "");
        string path = $"{MaterialFolder}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source);
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.shader = source.shader;
            material.CopyPropertiesFromMaterial(source);
        }
        string shader = source.shader != null ? source.shader.name : "";
        if (material.HasProperty("_BaseColor"))
        {
            Color c = source.GetColor("_BaseColor");
            if (shader.Contains("Particles")) c = new Color(0.3f, 0.05f, 0.03f, c.a);                       // glow pools
            else if (shader.Contains("Unlit")) c = new Color(c.r * 0.12f, c.g * 0.03f, c.b * 0.03f, c.a);   // dead lamps
            else
            {
                float grey = c.grayscale;
                c = new Color(Mathf.Lerp(c.r, grey, 0.6f) * 0.6f, Mathf.Lerp(c.g, grey, 0.6f) * 0.36f, Mathf.Lerp(c.b, grey, 0.6f) * 0.36f, c.a);
            }
            material.SetColor("_BaseColor", c);
        }
        if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", Color.black);
        EditorUtility.SetDirty(material);
        corrupted[source] = material;
        return material;
    }

    // ---------- Growth: giant trees, roots, vines, cracks ----------

    static void PlaceGrowth(Dictionary<string, Module> realm, Dictionary<string, Module> interior,
        Dictionary<Material, List<CombineInstance>> parts, Transform collision)
    {
        var random = new System.Random(4);

        // Giant dead trees in the playable strip, and more beyond it as silhouettes in the fog.
        Vector2[] giants =
        {
            new Vector2(-19f, 10f), new Vector2(19f, 30f), new Vector2(-21f, 74f), new Vector2(20f, 92f),
            new Vector2(-18f, 116f), new Vector2(21f, 126f), new Vector2(-12f, -12f), new Vector2(15f, -16f),
            new Vector2(-44f, 40f), new Vector2(48f, 100f), new Vector2(-52f, 150f), new Vector2(40f, -30f),
            new Vector2(-38f, 95f), new Vector2(55f, 30f),
        };
        for (int i = 0; i < giants.Length; i++)
        {
            Vector2 g = giants[i];
            float scale = Rand(random, 0.9f, 1.25f);
            float yaw = Rand(random, 0f, 360f);
            var position = new Vector3(g.x, Height(g.x, g.y) - 0.3f, g.y);
            RK.Add(parts, realm[i % 2 == 0 ? "GiantTree_A" : "GiantTree_B"], RK.Place(position, yaw, scale));
            if (Mathf.Abs(g.x) < PlayHalfWidth)
                RK.AddBox(collision, "GiantTreeTrunk", position + Vector3.up * 4f, Quaternion.identity, new Vector3(2.4f, 8f, 2.4f) * scale);
        }

        // Root arches over the road (4.8 m clear underneath) and a few off it.
        var arches = new (Vector3 start, float yaw, float scale)[]
        {
            (new Vector3(-5f, 0f, 28f), 90f, 1f), (new Vector3(5f, 0f, 96f), -90f, 1f),
            (new Vector3(-12f, 0f, 4f), 30f, 1.3f), (new Vector3(12f, 0f, 110f), 200f, 1.2f), (new Vector3(-9f, 0f, 46f), 160f, 1.1f),
        };
        foreach (var arch in arches)
        {
            Matrix4x4 place = RK.Place(new Vector3(arch.start.x, Height(arch.start.x, arch.start.z), arch.start.z), arch.yaw, arch.scale);
            RK.Add(parts, realm["RootArch"], place);
            foreach (float along in new[] { 0.3f, 9.7f })
            {
                Vector3 foot = place.MultiplyPoint3x4(new Vector3(0f, 0.8f, along));
                RK.AddBox(collision, "RootFoot", foot, Quaternion.Euler(0f, arch.yaw, 0f), new Vector3(1.6f, 1.6f, 1.2f) * arch.scale);
            }
        }

        // Creeping vines over road and ground, and vine masses climbing the houses.
        for (int i = 0; i < 20; i++)
        {
            float x = Rand(random, -20f, 20f), z = Rand(random, -16f, 125f);
            if (Mathf.Abs(z - RavineZ) < RavineHalf + 1f) continue;
            RK.Add(parts, realm["VineCarpet"], RK.Place(new Vector3(x, Height(x, z) + 0.03f, z), Rand(random, 0f, 360f), Rand(random, 1f, 1.6f)));
        }
        foreach (float z in HouseRowsZ)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                float yaw = side < 0 ? 90f : -90f;
                RK.Add(parts, interior["VineMass"], RK.Place(new Vector3(side * 10.2f, -0.2f, z - 2.5f), yaw + Rand(random, -20f, 20f), 1.6f));
                RK.Add(parts, interior["VineMass"], RK.Place(new Vector3(side * 10.4f, 0.5f, z + 3f), yaw + Rand(random, -20f, 20f), 1.3f));
            }
        }

        // Glowing cracks in the road and ground.
        for (int i = 0; i < 12; i++)
        {
            float x = Rand(random, -12f, 12f), z = Rand(random, -14f, 122f);
            if (Mathf.Abs(z - RavineZ) < RavineHalf + 1.5f) continue;
            float y = Mathf.Abs(x) < RoadHalfWidth + SidewalkWidth ? 0.035f : Height(x, z) + 0.02f;
            RK.Add(parts, realm["CrackGlow"], RK.Place(new Vector3(x, y, z), Rand(random, 0f, 360f), Rand(random, 0.8f, 1.5f)));
        }
    }

    // ---------- Ravine and bridge ----------

    static void BuildRavine(Dictionary<string, Module> realm, Dictionary<Material, List<CombineInstance>> parts, Transform root, Transform collision)
    {
        float z0 = RavineZ - BridgeHalf;
        RK.Add(parts, realm["Bridge_Planks"], RK.Place(new Vector3(0f, 0f, z0), 0f));
        RK.AddBox(collision, "BridgeDeck", new Vector3(0f, -0.1f, RavineZ), Quaternion.identity, new Vector3(2.3f, 0.2f, BridgeHalf * 2f));
        // Invisible rails keep the player on the deck (the drawn rails are broken).
        foreach (float x in new[] { -1.2f, 1.2f })
            RK.AddBox(collision, "BridgeRail", new Vector3(x, 0.6f, RavineZ), Quaternion.identity, new Vector3(0.1f, 1.2f, BridgeHalf * 2f));

        // Walls along both lips of the ravine, open only at the bridge.
        foreach (float z in new[] { RavineZ - RavineHalf - 0.2f, RavineZ + RavineHalf + 0.2f })
        {
            foreach (float side in new[] { -1f, 1f })
            {
                float inner = 1.25f, outer = PlayHalfWidth;
                RK.AddBox(collision, "RavineEdge", new Vector3(side * (inner + outer) * 0.5f, 0f, z), Quaternion.identity, new Vector3(outer - inner, 6f, 0.4f));
            }
        }
        // Rocks tumbled into the ravine.
        var random = new System.Random(60);
        for (int i = 0; i < 14; i++)
        {
            float x = Rand(random, -22f, 22f), z = RavineZ + Rand(random, -4f, 4f);
            RK.Add(parts, realm[i % 2 == 0 ? "Rock_A" : "Rock_B"], RK.Place(new Vector3(x, Height(x, z) + 0.3f, z), Rand(random, 0f, 360f), Rand(random, 1.2f, 2.6f)));
        }

        // Anyone who drops in comes back at the north end of the bridge.
        Transform respawn = RK.Marker(root, "VC_Arrival_UD_Bridge", new Vector3(0f, 0f, RavineZ + BridgeHalf + 2f), 180f);
        RK.AddPortal(root, "VC_FallCatch_UD", root.TransformPoint(new Vector3(0f, -RavineDepth + 2f, RavineZ)), root.rotation,
            new Vector3(PlayHalfWidth * 2f + 20f, 2f, RavineHalf * 2f), respawn);
    }

    static void BuildBounds(Transform collision)
    {
        float length = PlayEndZ - PlayStartZ, midZ = (PlayEndZ + PlayStartZ) * 0.5f;
        RK.AddBox(collision, "BoundsLeft", new Vector3(-PlayHalfWidth, 5f, midZ), Quaternion.identity, new Vector3(1f, 10f, length));
        RK.AddBox(collision, "BoundsRight", new Vector3(PlayHalfWidth, 5f, midZ), Quaternion.identity, new Vector3(1f, 10f, length));
        RK.AddBox(collision, "BoundsBack", new Vector3(0f, 5f, PlayStartZ), Quaternion.identity, new Vector3(PlayHalfWidth * 2f, 10f, 1f));
        RK.AddBox(collision, "BoundsFar", new Vector3(0f, 5f, PlayEndZ), Quaternion.identity, new Vector3(PlayHalfWidth * 2f, 10f, 1f));
    }

    // ---------- Floating debris ----------

    static void BuildDebris(Transform root, Dictionary<string, Module> realm)
    {
        Transform field = RK.Group(root, "VC_UD_FloatingDebris");
        field.gameObject.AddComponent<FloatingDebrisField>();
        var random = new System.Random(77);
        string[] kinds = { "Rock_A", "Plank", "Rock_B", "Plank" };
        for (int i = 0; i < 24; i++)
        {
            float x = Rand(random, -20f, 20f), z = Rand(random, -12f, 130f);
            var position = new Vector3(x, Height(x, z) + Rand(random, 2.5f, 10f), z);
            Matrix4x4 place = Matrix4x4.TRS(position, Quaternion.Euler(Rand(random, 0f, 360f), Rand(random, 0f, 360f), Rand(random, 0f, 360f)),
                Vector3.one * Rand(random, 0.5f, 1.4f));
            RK.Instance(field, kinds[i % kinds.Length], realm[kinds[i % kinds.Length]], place);
        }
    }

    // ---------- Rifts, victim and atmosphere ----------

    static void BuildRifts(Transform root, Dictionary<string, Module> realm, Dictionary<string, Module> interior,
        Dictionary<Material, MeshRenderer> renderers, Scene scene, Material sky)
    {
        RK.AddZone(root, RK.UpsideDownZoneName, scene, Atmosphere(sky));

        // Arrival from the Creel memory room: the front yard of the Upside Down Creel House, facing down the street.
        RK.Marker(root, "VC_Arrival_UpsideDown", new Vector3(0f, 0f, 124f), 180f);
        RK.AddGate(root, realm, "VC_Portal_UD_Return", new Vector3(5.5f, 0f, 126f), -90f, 1f);

        // The rift to the Mindscape at the far end of the street, and the arrival point when coming back.
        RK.AddGate(root, realm, "VC_Portal_UD_Rift", new Vector3(0f, 0f, -10f), 0f, 1.3f);
        RK.Marker(root, "VC_Arrival_UpsideDownRift", new Vector3(0f, 0f, -6f), 0f);

        // The trapped victim (Chapter 3): a vine cocoon by the rift. Gameplay is added in Phase 3.
        Transform victim = RK.Marker(root, "VC_VictimSpot", new Vector3(-3.2f, 0f, 1.5f), 150f);
        var cocoon = new Dictionary<Material, List<CombineInstance>>();
        RK.Add(cocoon, interior["VineMass"], RK.Place(Vector3.zero, 0f, 1.1f));
        RK.Add(cocoon, interior["VineMass"], Matrix4x4.TRS(new Vector3(0f, 0.4f, 0.2f), Quaternion.Euler(0f, 130f, 8f), Vector3.one * 0.9f));
        RK.WriteCombined(victim, cocoon, MeshFolder, "VC_UD_Cocoon_");

        // The glowing cracks pulse.
        Material crack = AssetDatabase.LoadAssetAtPath<Material>($"{RK.MaterialFolder}/VC_Realm_Crack.mat");
        if (crack != null && renderers.TryGetValue(crack, out MeshRenderer cracks))
            RK.AddFlicker(cracks.gameObject, new List<Renderer> { cracks }, EmissiveFlicker.Pattern.Smoulder, 0.35f);
    }

    // ---------- Helpers ----------

    static float Rand(System.Random random, float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

    static Material Load(string path)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) Debug.LogWarning($"[VecnaCurse] {path} missing; run the Milestone 4 build.");
        return material;
    }

    static GameObject LoadPrefab(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) Debug.LogWarning($"[VecnaCurse] {path} missing; its corrupted copy is skipped.");
        return prefab;
    }

    static GameObject MeshObject(Transform parent, string name, Mesh mesh, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }
}
