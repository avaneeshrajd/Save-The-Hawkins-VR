using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using HB = VecnaCurseHawkinsBuilder;
using RK = VecnaCurseRealmKit;
using Module = VecnaCurseRealmKit.Module;

/// <summary>
/// Milestone 9: Vecna's Mindscape at MindscapeOrigin. An endless dark red void with:
/// - the central boss arena (a floating rock disc, radius 14) with three anchor pedestals and a boss mark
/// - the arrival island, joined to the arena by a root bridge
/// - giant roots rising out of the void, trees hanging upside down, glowing red cracks
/// - suspended clocks and fragments of the Creel House drifting in the air, and floating rocks
/// - a red-veined void sky and dark red fog (applied by the area's VCAtmosphereZone)
/// Falling off any edge fades and returns the player to the arrival island.
/// Safe to run more than once.
/// </summary>
public static class VecnaCurseMindscapeBuilder
{
    const string RootName = "VC_Mindscape";
    const string MeshFolder = "Assets/VecnaCurse/Environments/Realms/Mindscape";

    const float ArenaRadius = 14f;
    const float IslandRadius = 5f;
    static readonly Vector3 IslandCentre = new Vector3(0f, 0f, -36f);

    static readonly Color FogColour = new Color(0.16f, 0.025f, 0.03f);

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 9 Mindscape Build")]
    public static void Run()
    {
        if (!RK.BeginBuild("Mindscape")) return;
        RK.CreateFolder("Assets/VecnaCurse/Environments", "Realms");
        RK.CreateFolder("Assets/VecnaCurse/Environments/Realms", "Mindscape");

        Dictionary<string, Module> realm = RK.PrepareRealmKit();
        Dictionary<string, Module> interior = VecnaCurseCreelInteriorBuilder.PrepareKit();
        if (realm == null || interior == null) return;
        Material sky = BuildSky();

        Scene scene = RK.OpenVecnaScene();
        HB.RemoveRoot(scene, RootName);
        var root = new GameObject(RootName).transform;
        SceneManager.MoveGameObjectToScene(root.gameObject, scene);
        root.position = RK.MindscapeOrigin;

        var parts = new Dictionary<Material, List<CombineInstance>>();
        Transform collision = RK.Group(root, "VC_Collision");
        BuildPlatforms(realm, parts, collision);
        BuildArena(root, realm, parts, collision);
        BuildRootsAndTrees(realm, parts);
        BuildFragments(realm, interior, parts);
        Dictionary<Material, MeshRenderer> renderers = RK.WriteCombined(RK.Group(root, "VC_MS_Meshes"), parts, MeshFolder, "VC_MS_");
        BuildFloaters(root, realm);
        BuildPortals(root, realm, renderers, scene, sky);

        RK.FinishBuild(scene);
        RK.LogStats(root, "Mindscape");
        Debug.Log("[VecnaCurse] Milestone 9 Mindscape build finished.");
    }

    /// <summary>Refreshes the merged meshes from the current kits without touching the scene's objects.</summary>
    internal static void RefreshMeshes(Scene scene)
    {
        Dictionary<string, Module> realm = RK.PrepareRealmKit();
        Dictionary<string, Module> interior = VecnaCurseCreelInteriorBuilder.PrepareKit();
        var scratch = new GameObject("VC_Scratch").transform;
        var parts = new Dictionary<Material, List<CombineInstance>>();
        Transform collision = RK.Group(scratch, "Collision");
        BuildPlatforms(realm, parts, null);
        BuildArena(scratch, realm, parts, collision);
        BuildRootsAndTrees(realm, parts);
        BuildFragments(realm, interior, parts);
        Object.DestroyImmediate(scratch.gameObject);
        RK.RefreshCombined(RK.FindInScene(scene, "VC_MS_Meshes"), parts, MeshFolder, "VC_MS_");
    }

    // ---------- Sky ----------

    static Material BuildSky()
    {
        Color zenith = new Color(0.035f, 0.004f, 0.01f);
        Color below = new Color(0.05f, 0.006f, 0.01f);
        Color vein = new Color(0.85f, 0.12f, 0.05f);
        return RK.MakeSky("VC_Sky_Mindscape", (u, v) =>
        {
            float e = (v - 0.5f) * 2f;
            // Bright band at the horizon, fading to near black above and into the void below.
            Color c = e >= 0f ? Color.Lerp(FogColour, zenith, Mathf.Pow(e, 0.45f)) : Color.Lerp(FogColour, below, Mathf.Pow(-e, 0.6f));
            // Swirling smoke.
            float smoke = RK.WrapNoise(u, v, 4f, 4, 8.2f);
            c = Color.Lerp(c, c * 1.8f, Mathf.SmoothStep(0.5f, 0.75f, smoke) * 0.6f);
            // Glowing veins: thin ridges of a second noise, strongest near the horizon.
            float n = RK.WrapNoise(u, v * 1.4f, 7f, 4, 41.7f);
            float ridge = 1f - Mathf.Abs(n * 2f - 1f);
            float veins = Mathf.SmoothStep(0.9f, 0.985f, ridge);
            c += vein * veins * Mathf.Lerp(0.9f, 0.25f, Mathf.Abs(e));
            c.a = 1f;
            return c;
        });
    }

    static RK.Atmosphere Atmosphere(Material sky) => new RK.Atmosphere
    {
        Sky = sky,
        Ambient = new Color(0.4f, 0.2f, 0.22f),
        Fog = FogColour,
        FogStart = 18f,
        FogEnd = 150f,
        Key = new Color(1f, 0.38f, 0.32f),
        KeyIntensity = 0.7f,
        KeyEuler = new Vector3(40f, 30f, 0f),
        AshRate = 30f,
        AshA = new Color(1f, 0.32f, 0.15f, 0.85f),
        AshB = new Color(0.75f, 0.12f, 0.08f, 0.6f),
    };

    // ---------- Walkable platforms ----------

    static void BuildPlatforms(Dictionary<string, Module> realm, Dictionary<Material, List<CombineInstance>> parts, Transform collision)
    {
        RK.Add(parts, realm["Platform_Arena"], RK.Place(Vector3.zero, 0f));
        RK.Add(parts, realm["Platform_Small"], RK.Place(IslandCentre, 40f));
        float deck0 = IslandCentre.z + IslandRadius - 0.6f, deck1 = -ArenaRadius + 0.6f;
        RK.Add(parts, realm["Bridge_Root"], Matrix4x4.TRS(new Vector3(0f, 0f, deck0), Quaternion.identity, new Vector3(1f, 1f, (deck1 - deck0) / 10f)));
        if (collision == null) return; // mesh refresh: the floor colliders in the scene stay as they are
        AddDiscCollider(collision, "ArenaFloor", Vector3.zero, ArenaRadius, "VC_MS_ArenaFloor");
        AddDiscCollider(collision, "IslandFloor", IslandCentre, IslandRadius, "VC_MS_IslandFloor");

        // Root bridge from the island's edge to the arena's edge, overlapping both a little.
        float z0 = IslandCentre.z + IslandRadius - 0.6f;
        float z1 = -ArenaRadius + 0.6f;
        float length = z1 - z0;
        RK.AddBox(collision, "BridgeDeck", new Vector3(0f, -0.15f, (z0 + z1) * 0.5f), Quaternion.identity, new Vector3(2.0f, 0.3f, length));
    }

    static void AddDiscCollider(Transform parent, string name, Vector3 centre, float radius, string meshName)
    {
        Mesh disc = RK.SaveMesh(RK.DiscMesh(radius, 32), MeshFolder, meshName);
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.AddComponent<MeshCollider>().sharedMesh = disc;
        go.isStatic = true;
    }

    // ---------- Arena ----------

    static void BuildArena(Transform root, Dictionary<string, Module> realm, Dictionary<Material, List<CombineInstance>> parts, Transform collision)
    {
        // Three energy anchors for the boss fight's second phase, and the boss's mark facing the bridge.
        Transform anchors = RK.Group(root, "VC_MS_AnchorPoints");
        for (int i = 0; i < 3; i++)
        {
            float a = Mathf.Deg2Rad * (i * 120f);   // 0, 120, 240 degrees: none blocks the bridge or the exit
            var position = new Vector3(Mathf.Cos(a) * 10.5f, 0f, Mathf.Sin(a) * 10.5f);
            Matrix4x4 place = RK.Place(position, 0f, 1.2f);
            RK.Add(parts, realm["Pedestal"], place);
            RK.AddModuleBox(collision, realm["Pedestal"], place, 0f, Vector3.one * 1.2f);
            RK.Marker(anchors, $"VC_EnergyAnchor_{i + 1}", position + Vector3.up * 1.35f, 0f);
        }
        RK.Marker(root, "VC_BossSpawn", new Vector3(0f, 0f, 6f), 180f);

        // Glowing cracks across the arena and the island.
        var random = new System.Random(9);
        for (int i = 0; i < 8; i++)
        {
            float a = Rand(random, 0f, Mathf.PI * 2f), r = Rand(random, 2f, 10.5f);
            RK.Add(parts, realm["CrackGlow"], RK.Place(new Vector3(Mathf.Cos(a) * r, 0.005f, Mathf.Sin(a) * r), Rand(random, 0f, 360f), Rand(random, 1f, 1.7f)));
        }
        RK.Add(parts, realm["CrackGlow"], RK.Place(IslandCentre + new Vector3(0.8f, 0.005f, 0.5f), 70f, 0.9f));
    }

    // ---------- Roots, hanging trees ----------

    static void BuildRootsAndTrees(Dictionary<string, Module> realm, Dictionary<Material, List<CombineInstance>> parts)
    {
        var random = new System.Random(21);
        // Giant roots rising out of the void round the arena, arching over the gap.
        for (int i = 0; i < 9; i++)
        {
            float a = i * 40f + Rand(random, -10f, 10f);
            float r = Rand(random, 19f, 27f);
            var start = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * r, Rand(random, -16f, -9f), Mathf.Cos(a * Mathf.Deg2Rad) * r);
            float yaw = a + 90f + Rand(random, -25f, 25f);
            Matrix4x4 place = Matrix4x4.TRS(start, Quaternion.Euler(Rand(random, -25f, -5f), yaw, Rand(random, -10f, 10f)), Vector3.one * Rand(random, 2.4f, 3.4f));
            RK.Add(parts, realm["RootArch"], place);
        }
        // Trees hanging upside down from nowhere.
        var hanging = new[] { new Vector3(-26f, 34f, 22f), new Vector3(30f, 38f, -8f), new Vector3(8f, 42f, 40f), new Vector3(-34f, 30f, -30f) };
        for (int i = 0; i < hanging.Length; i++)
        {
            Matrix4x4 place = Matrix4x4.TRS(hanging[i], Quaternion.Euler(180f, Rand(random, 0f, 360f), Rand(random, -8f, 8f)), Vector3.one * Rand(random, 1f, 1.4f));
            RK.Add(parts, realm[i % 2 == 0 ? "GiantTree_A" : "GiantTree_B"], place);
        }
        // Distant islands drifting in the void.
        var islands = new[] { new Vector3(-30f, 6f, 18f), new Vector3(34f, -4f, 10f), new Vector3(-24f, -8f, -30f), new Vector3(28f, 10f, -26f), new Vector3(0f, 14f, 44f) };
        foreach (Vector3 at in islands)
            RK.Add(parts, realm["Platform_Small"], RK.Place(at, Rand(random, 0f, 360f), Rand(random, 0.8f, 1.5f)));
    }

    // ---------- Creel House fragments ----------

    /// <summary>Broken pieces of the Creel House, tilted on the distant islands and in the air.</summary>
    static void BuildFragments(Dictionary<string, Module> realm, Dictionary<string, Module> interior, Dictionary<Material, List<CombineInstance>> parts)
    {
        var fragments = new (Vector3 at, Vector3 euler, int kind)[]
        {
            (new Vector3(-31f, 6f, 17f), new Vector3(0f, 60f, 6f), 0),
            (new Vector3(34f, -4f, 9f), new Vector3(-8f, -120f, 0f), 1),
            (new Vector3(-23f, -8f, -31f), new Vector3(0f, 20f, -10f), 2),
            (new Vector3(27f, 10f, -27f), new Vector3(12f, 200f, 4f), 0),
            (new Vector3(0f, 14f, 43f), new Vector3(0f, 180f, 0f), 1),
            (new Vector3(-16f, 22f, 30f), new Vector3(35f, 90f, -20f), 2),
            (new Vector3(20f, 18f, 26f), new Vector3(-25f, 10f, 160f), 0),
            (new Vector3(-40f, 12f, -6f), new Vector3(15f, 130f, 30f), 1),
        };
        foreach (var f in fragments)
        {
            Matrix4x4 frame = Matrix4x4.TRS(f.at, Quaternion.Euler(f.euler), Vector3.one);
            switch (f.kind)
            {
                case 0:   // a room corner: floor, window wall, door wall
                    for (int x = 0; x < 2; x++)
                    {
                        for (int z = 0; z < 2; z++)
                            RK.Add(parts, interior["Floor_Tile"], frame * Matrix4x4.Translate(new Vector3(x * 2f - 2f, 0f, z * 2f - 2f)));
                    }
                    RK.Add(parts, interior["Wall_Window"], frame * Matrix4x4.Translate(new Vector3(-2f, 0f, -2.12f)));
                    RK.Add(parts, interior["Wall_Plain"], frame * Matrix4x4.Translate(new Vector3(0f, 0f, -2.12f)));
                    RK.Add(parts, interior["Wall_Door"], frame * Matrix4x4.TRS(new Vector3(-2.12f, 0f, 2f), Quaternion.Euler(0f, 90f, 0f), Vector3.one));
                    break;
                case 1:   // a staircase going nowhere, with a door standing beside it
                    RK.Add(parts, interior["Stairs"], frame);
                    RK.Add(parts, interior["DoorLeaf"], frame * Matrix4x4.TRS(new Vector3(1.6f, 0f, 1.2f), Quaternion.Euler(0f, -30f, 0f), Vector3.one));
                    break;
                default:  // a lone wall with a clock on it
                    RK.Add(parts, interior["Wall_Plain"], frame * Matrix4x4.Translate(new Vector3(-1f, 0f, 0f)));
                    RK.Add(parts, realm["ClockFace"], frame * Matrix4x4.TRS(new Vector3(0f, 1.9f, 0.14f), Quaternion.identity, Vector3.one * 0.9f));
                    break;
            }
        }
    }

    // ---------- Things that drift ----------

    static void BuildFloaters(Transform root, Dictionary<string, Module> realm)
    {
        var random = new System.Random(12);

        // Suspended clocks facing the arena, turning slowly.
        Transform clocks = RK.Group(root, "VC_MS_SuspendedClocks");
        var clockField = clocks.gameObject.AddComponent<FloatingDebrisField>();
        SetField(clockField, 0.8f, 0.25f, 3f);
        for (int i = 0; i < 10; i++)
        {
            float a = i * 36f + Rand(random, -12f, 12f);
            float r = Rand(random, 22f, 55f);
            var position = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * r, Rand(random, 4f, 26f), Mathf.Cos(a * Mathf.Deg2Rad) * r);
            float faceYaw = Mathf.Atan2(-position.x, -position.z) * Mathf.Rad2Deg;
            Matrix4x4 place = Matrix4x4.TRS(position, Quaternion.Euler(Rand(random, -15f, 15f), faceYaw, Rand(random, -30f, 30f)), Vector3.one * Rand(random, 2f, 5f));
            RK.Instance(clocks, "Clock", realm["ClockFace"], place);
        }

        // Floating rocks close round the arena.
        Transform rocks = RK.Group(root, "VC_MS_FloatingRocks");
        rocks.gameObject.AddComponent<FloatingDebrisField>();
        for (int i = 0; i < 26; i++)
        {
            float a = Rand(random, 0f, Mathf.PI * 2f), r = Rand(random, 16f, 45f);
            var position = new Vector3(Mathf.Cos(a) * r, Rand(random, -6f, 16f), Mathf.Sin(a) * r);
            Matrix4x4 place = Matrix4x4.TRS(position, Quaternion.Euler(Rand(random, 0f, 360f), Rand(random, 0f, 360f), 0f), Vector3.one * Rand(random, 0.8f, 3f));
            RK.Instance(rocks, "Rock", realm[i % 2 == 0 ? "Rock_A" : "Rock_B"], place);
        }
    }

    static void SetField(FloatingDebrisField field, float bobHeight, float bobSpeed, float spin)
    {
        var so = new SerializedObject(field);
        so.FindProperty("bobHeight").floatValue = bobHeight;
        so.FindProperty("bobSpeed").floatValue = bobSpeed;
        so.FindProperty("spinDegreesPerSecond").floatValue = spin;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Portals and atmosphere ----------

    static void BuildPortals(Transform root, Dictionary<string, Module> realm, Dictionary<Material, MeshRenderer> renderers, Scene scene, Material sky)
    {
        RK.AddZone(root, RK.MindscapeZoneName, scene, Atmosphere(sky));

        Transform arrival = RK.Marker(root, "VC_Arrival_Mindscape", IslandCentre + new Vector3(0f, 0f, -1.5f), 0f);
        // Escape rift behind the boss mark. Phase 3 will keep it closed until Vecna falls.
        RK.AddGate(root, realm, "VC_Portal_MS_Exit", new Vector3(0f, 0f, 12f), 180f, 1.2f);

        // Falling into the void returns the player to the arrival island.
        RK.AddPortal(root, "VC_FallCatch_MS", root.TransformPoint(new Vector3(0f, -45f, 0f)), root.rotation, new Vector3(400f, 4f, 400f), arrival);

        // Red glow under the anchors, pulsing with the cracks.
        var pulse = new List<Renderer>();
        Material poolMaterial = RK.PoolMaterial("VC_Realm_PoolCrack", new Color(0.45f, 0.06f, 0.04f));
        Transform pools = RK.Group(root, "VC_MS_GlowPools");
        foreach (Transform anchor in root.Find("VC_MS_AnchorPoints"))
            pulse.Add(RK.AddPool(pools, "Pool_Anchor", new Vector3(anchor.localPosition.x, 0.02f, anchor.localPosition.z), 3.2f, poolMaterial));
        pulse.Add(RK.AddPool(pools, "Pool_Arena", new Vector3(0f, 0.015f, 0f), 18f, poolMaterial));
        Material crack = AssetDatabase.LoadAssetAtPath<Material>($"{RK.MaterialFolder}/VC_Realm_Crack.mat");
        if (crack != null && renderers.TryGetValue(crack, out MeshRenderer cracks)) pulse.Add(cracks);
        RK.AddFlicker(pools.gameObject, pulse, EmissiveFlicker.Pattern.Smoulder, 0.4f);
    }

    static float Rand(System.Random random, float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
}
