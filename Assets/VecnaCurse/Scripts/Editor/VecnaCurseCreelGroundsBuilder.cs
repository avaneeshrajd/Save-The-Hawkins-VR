using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using HB = VecnaCurseHawkinsBuilder;

/// <summary>
/// Milestone 6: Creel House grounds and a walkable porch.
/// - Replaces the house's single body collider with body, door bay, porch deck, landing, stair ramp
///   and invisible rails, measured from the model in Blender.
/// - Adds facade vines to the house prefab.
/// - Builds VC_CreelGrounds: iron fence with a gate, dead shrubs and dry grass, large dead trees
///   and floating debris. Models come from Tools/Blender/creel_grounds.py. Safe to run more than once.
/// </summary>
public static class VecnaCurseCreelGroundsBuilder
{
    const string VecnaSceneGuid = "1a6c1a3dc077547c782db1ad2f309ed5";
    const string HousePrefabPath = "Assets/VecnaCurse/Prefabs/VC_Env_CreelHouseExterior.prefab";
    const string GroundsModelPath = "Assets/VecnaCurse/Environments/CreelHouse/CreelGrounds.fbx";
    const string TreePrefabFolder = "Assets/VecnaCurse/Prefabs/Hawkins/";
    const string RootName = "VC_CreelGrounds";
    const string CollisionName = "VC_Collision";
    const string VinesName = "VC_Vines";

    // House placement (matches VecnaCurseCreelBuilder) and lot bounds, in metres.
    static readonly Vector3 HousePosition = new Vector3(0f, 0f, 138f);
    const float LotHalfWidth = 16f;
    const float LotFrontZ = 121f;
    const float LotBackZ = 156f;
    const float GateHalfWidth = 2.4f;

    // Porch measurements in house-prefab space (door side faces -Z).
    const float DeckTop = 1.65f;
    const float WallZ = -1.73f;
    const float BayFrontZ = -2.94f;
    const float DeckFrontZ = -4.2f;
    const float LandingFrontZ = -5.75f;
    const float StairsFootZ = -8.0f;
    const float BackZ = 6.86f;
    const float HouseHalfWidth = 6.2f;
    const float StairHalfWidth = 2.58f;
    const float RailHeight = 1.1f;

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 6 Creel Grounds Build")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[VecnaCurse] Exit Play Mode before building the Creel grounds.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.LogWarning("[VecnaCurse] Creel grounds build cancelled. Nothing changed.");
            return;
        }

        Dictionary<string, Mesh> meshes = LoadMeshes();
        if (meshes == null) return;

        GameObject house = PrefabUtility.LoadPrefabContents(HousePrefabPath);
        try
        {
            DecorateHouse(house);
            PrefabUtility.SaveAsPrefabAsset(house, HousePrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(house);
        }

        Scene scene = EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(VecnaSceneGuid), OpenSceneMode.Single);
        HB.RemoveRoot(scene, RootName);
        var root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, scene);

        BuildFence(root.transform, meshes);
        BuildVegetation(root.transform, meshes);
        PlaceTrees(root.transform);
        BuildDebris(root.transform, meshes);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[VecnaCurse] Milestone 6 Creel grounds build finished.");
    }

    static Dictionary<string, Mesh> LoadMeshes()
    {
        if (!HB.ConfigureModel(GroundsModelPath, new Dictionary<string, Material>())) return null;

        var meshes = new Dictionary<string, Mesh>();
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(GroundsModelPath))
        {
            if (asset is Mesh mesh) meshes[mesh.name] = mesh;
        }
        foreach (string name in new[] { "FenceSegment", "FencePillar", "Shrub_0", "GrassClump", "DebrisPlank", "DebrisRock", "CreelHouse_Vines" })
        {
            if (!meshes.ContainsKey(name))
            {
                Debug.LogError($"[VecnaCurse] Mesh {name} missing from {GroundsModelPath}. Run Tools/Blender/creel_grounds.py.");
                return null;
            }
        }
        return meshes;
    }

    // ---------- House ----------

    /// <summary>Walkable porch colliders and facade vines. Also called by the Creel House build.</summary>
    internal static void DecorateHouse(GameObject houseRoot)
    {
        foreach (BoxCollider old in houseRoot.GetComponents<BoxCollider>())
            Object.DestroyImmediate(old);
        RemoveChild(houseRoot.transform, CollisionName);

        var collision = new GameObject(CollisionName).transform;
        collision.SetParent(houseRoot.transform, false);

        AddBox(collision, "Body", new Vector3(0f, 8f, (WallZ + BackZ) * 0.5f), new Vector3(HouseHalfWidth * 2f, 16f, BackZ - WallZ));
        AddBox(collision, "DoorBay", new Vector3(0f, 6f, (BayFrontZ + WallZ) * 0.5f), new Vector3(2.6f, 12f, WallZ - BayFrontZ));
        AddBox(collision, "Deck", new Vector3(0f, DeckTop * 0.5f, (DeckFrontZ + WallZ) * 0.5f), new Vector3(HouseHalfWidth * 2f, DeckTop, WallZ - DeckFrontZ));
        AddBox(collision, "Landing", new Vector3(0f, DeckTop * 0.5f, (LandingFrontZ + DeckFrontZ) * 0.5f), new Vector3(StairHalfWidth * 2f, DeckTop, DeckFrontZ - LandingFrontZ));

        // Stairs as a smooth ramp (about 36 degrees, under the CharacterController's 45 degree limit).
        float run = LandingFrontZ - StairsFootZ;
        float angle = Mathf.Atan2(DeckTop, run);
        const float thickness = 0.2f;
        var stairs = AddBox(collision, "StairRamp", Vector3.zero, new Vector3(StairHalfWidth * 2f - 0.2f, thickness, Mathf.Sqrt(run * run + DeckTop * DeckTop) + 0.3f));
        Vector3 topMid = new Vector3(0f, DeckTop * 0.5f, (LandingFrontZ + StairsFootZ) * 0.5f);
        stairs.localRotation = Quaternion.Euler(-angle * Mathf.Rad2Deg, 0f, 0f);
        stairs.localPosition = topMid - stairs.localRotation * Vector3.up * (thickness * 0.5f);

        float railY = DeckTop + RailHeight * 0.5f;
        float frontRailLength = HouseHalfWidth - StairHalfWidth;
        float frontRailX = (HouseHalfWidth + StairHalfWidth) * 0.5f;
        float sideDepth = WallZ - DeckFrontZ;
        AddBox(collision, "RailFrontLeft", new Vector3(-frontRailX, railY, DeckFrontZ), new Vector3(frontRailLength, RailHeight, 0.15f));
        AddBox(collision, "RailFrontRight", new Vector3(frontRailX, railY, DeckFrontZ), new Vector3(frontRailLength, RailHeight, 0.15f));
        AddBox(collision, "RailSideLeft", new Vector3(-HouseHalfWidth, railY, (DeckFrontZ + WallZ) * 0.5f), new Vector3(0.15f, RailHeight, sideDepth));
        AddBox(collision, "RailSideRight", new Vector3(HouseHalfWidth, railY, (DeckFrontZ + WallZ) * 0.5f), new Vector3(0.15f, RailHeight, sideDepth));
        float stairRailDepth = DeckFrontZ - StairsFootZ;
        float stairRailHeight = DeckTop + RailHeight;
        foreach (float x in new[] { -StairHalfWidth, StairHalfWidth })
        {
            AddBox(collision, x < 0f ? "RailStairLeft" : "RailStairRight",
                new Vector3(x, stairRailHeight * 0.5f, (DeckFrontZ + StairsFootZ) * 0.5f), new Vector3(0.15f, stairRailHeight, stairRailDepth));
        }

        AddVines(houseRoot);
    }

    static void AddVines(GameObject houseRoot)
    {
        Mesh vines = null;
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(GroundsModelPath))
        {
            if (asset is Mesh mesh && mesh.name == "CreelHouse_Vines") vines = mesh;
        }
        LODGroup lodGroup = houseRoot.GetComponentInChildren<LODGroup>();
        if (vines == null || lodGroup == null)
        {
            Debug.LogWarning("[VecnaCurse] Vines skipped: CreelGrounds.fbx or the house LODGroup is missing.");
            return;
        }

        // The vines were generated in the house model's space: give them the same parent and local pose as LOD0.
        Renderer lod0 = lodGroup.GetLODs()[0].renderers[0];
        Transform anchor = lod0.transform;
        RemoveChild(anchor.parent, VinesName);
        var go = new GameObject(VinesName);
        go.transform.SetParent(anchor.parent, false);
        go.transform.SetLocalPositionAndRotation(anchor.localPosition, anchor.localRotation);
        go.transform.localScale = anchor.localScale;
        go.AddComponent<MeshFilter>().sharedMesh = vines;
        go.AddComponent<MeshRenderer>().sharedMaterial = VineMaterial();
    }

    static Material VineMaterial()
    {
        Material material = HB.ColourMaterial("VC_Creel_VineFlesh", new Color(0.16f, 0.035f, 0.04f));
        material.SetColor("_EmissionColor", new Color(0.22f, 0.015f, 0.02f));
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(material);
        return material;
    }

    // ---------- Grounds ----------

    static void BuildFence(Transform parent, Dictionary<string, Mesh> meshes)
    {
        Transform group = Group(parent, "VC_IronFence");
        var segments = new List<CombineInstance>();
        float l = LotHalfWidth;
        // Each run goes from a to b; the front is split by the gate.
        AddFenceRun(segments, meshes["FenceSegment"], new Vector3(-l, 0f, LotFrontZ), new Vector3(-GateHalfWidth, 0f, LotFrontZ));
        AddFenceRun(segments, meshes["FenceSegment"], new Vector3(GateHalfWidth, 0f, LotFrontZ), new Vector3(l, 0f, LotFrontZ));
        AddFenceRun(segments, meshes["FenceSegment"], new Vector3(l, 0f, LotFrontZ), new Vector3(l, 0f, LotBackZ));
        AddFenceRun(segments, meshes["FenceSegment"], new Vector3(l, 0f, LotBackZ), new Vector3(-l, 0f, LotBackZ));
        AddFenceRun(segments, meshes["FenceSegment"], new Vector3(-l, 0f, LotBackZ), new Vector3(-l, 0f, LotFrontZ));
        AddCombined(group, "VC_FenceBars", segments, "VC_Creel_FenceIron", HB.ColourMaterial("VC_Creel_FenceIron", new Color(0.035f, 0.035f, 0.04f)));

        var pillars = new List<CombineInstance>();
        foreach (Vector3 p in new[]
                 {
                     new Vector3(-GateHalfWidth, 0f, LotFrontZ), new Vector3(GateHalfWidth, 0f, LotFrontZ),
                     new Vector3(-l, 0f, LotFrontZ), new Vector3(l, 0f, LotFrontZ),
                     new Vector3(-l, 0f, LotBackZ), new Vector3(l, 0f, LotBackZ)
                 })
        {
            pillars.Add(new CombineInstance { mesh = meshes["FencePillar"], transform = Matrix4x4.Translate(p) });
        }
        AddCombined(group, "VC_FencePillars", pillars, "VC_Creel_PillarStone", HB.ColourMaterial("VC_Creel_PillarStone", new Color(0.22f, 0.21f, 0.2f)));

        // Invisible walls along each run.
        float frontLength = l - GateHalfWidth;
        float depth = LotBackZ - LotFrontZ;
        AddBox(group, "FenceFrontLeft", new Vector3(-(l + GateHalfWidth) * 0.5f, 1f, LotFrontZ), new Vector3(frontLength, 2f, 0.3f));
        AddBox(group, "FenceFrontRight", new Vector3((l + GateHalfWidth) * 0.5f, 1f, LotFrontZ), new Vector3(frontLength, 2f, 0.3f));
        AddBox(group, "FenceLeft", new Vector3(-l, 1f, (LotFrontZ + LotBackZ) * 0.5f), new Vector3(0.3f, 2f, depth));
        AddBox(group, "FenceRight", new Vector3(l, 1f, (LotFrontZ + LotBackZ) * 0.5f), new Vector3(0.3f, 2f, depth));
        AddBox(group, "FenceBack", new Vector3(0f, 1f, LotBackZ), new Vector3(l * 2f, 2f, 0.3f));
    }

    static void AddFenceRun(List<CombineInstance> into, Mesh segment, Vector3 a, Vector3 b)
    {
        float length = Vector3.Distance(a, b);
        int count = Mathf.Max(1, Mathf.RoundToInt(length / 2.5f));
        float stretch = length / (count * 2.5f);
        Quaternion rotation = Quaternion.FromToRotation(Vector3.right, (b - a).normalized);
        for (int i = 0; i < count; i++)
        {
            Vector3 start = Vector3.Lerp(a, b, (float)i / count);
            into.Add(new CombineInstance { mesh = segment, transform = Matrix4x4.TRS(start, rotation, new Vector3(stretch, 1f, 1f)) });
        }
    }

    static void BuildVegetation(Transform parent, Dictionary<string, Mesh> meshes)
    {
        Transform group = Group(parent, "VC_Overgrowth");
        var random = new System.Random(321);
        var shrubs = new List<CombineInstance>();
        var grass = new List<CombineInstance>();
        Mesh[] shrubMeshes = { meshes["Shrub_0"], meshes.ContainsKey("Shrub_1") ? meshes["Shrub_1"] : meshes["Shrub_0"], meshes.ContainsKey("Shrub_2") ? meshes["Shrub_2"] : meshes["Shrub_0"] };

        for (int attempt = 0; attempt < 600 && (shrubs.Count < 46 || grass.Count < 90); attempt++)
        {
            float x = Mathf.Lerp(-LotHalfWidth + 0.6f, LotHalfWidth - 0.6f, (float)random.NextDouble());
            float z = Mathf.Lerp(LotFrontZ + 0.6f, LotBackZ - 0.6f, (float)random.NextDouble());
            if (!InLotGround(x, z)) continue;

            float yaw = (float)random.NextDouble() * 360f;
            float scale = Mathf.Lerp(0.7f, 1.6f, (float)random.NextDouble());
            Matrix4x4 trs = Matrix4x4.TRS(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale);
            if (shrubs.Count < 46 && random.NextDouble() < 0.4)
                shrubs.Add(new CombineInstance { mesh = shrubMeshes[shrubs.Count % shrubMeshes.Length], transform = trs });
            else if (grass.Count < 90)
                grass.Add(new CombineInstance { mesh = meshes["GrassClump"], transform = trs });
        }

        AddCombined(group, "VC_DeadShrubs", shrubs, "VC_Creel_ShrubTwig", HB.ColourMaterial("VC_Creel_ShrubTwig", new Color(0.09f, 0.07f, 0.05f)));
        AddCombined(group, "VC_DryGrass", grass, "VC_Creel_DryGrass", HB.ColourMaterial("VC_Creel_DryGrass", new Color(0.36f, 0.3f, 0.17f)));
    }

    /// <summary>Lot ground that is not under the house, porch, stairs or the path to them.</summary>
    static bool InLotGround(float x, float z)
    {
        Vector3 local = new Vector3(x, 0f, z) - HousePosition;
        bool underHouse = Mathf.Abs(local.x) < HouseHalfWidth + 0.8f && local.z > StairsFootZ - 0.8f && local.z < BackZ + 1.2f;
        bool onPath = Mathf.Abs(x) < 2.6f && local.z < StairsFootZ + 0.5f;
        return !underHouse && !onPath;
    }

    static void PlaceTrees(Transform parent)
    {
        Transform group = Group(parent, "VC_LotTrees");
        Vector4[] trees =
        {
            new Vector4(-12f, 126f, 1.4f, 20f), new Vector4(11.5f, 128f, 1.55f, 140f), new Vector4(-11.5f, 139f, 1.3f, 75f),
            new Vector4(12f, 143f, 1.6f, 210f), new Vector4(-13f, 152f, 1.45f, 300f), new Vector4(9.5f, 153f, 1.35f, 10f)
        };
        for (int i = 0; i < trees.Length; i++)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{TreePrefabFolder}VC_Env_DeadTree_{i % 3}.prefab");
            if (prefab == null)
            {
                Debug.LogWarning("[VecnaCurse] Dead tree prefabs missing. Run the Milestone 4 build.");
                return;
            }
            var tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
            tree.transform.SetLocalPositionAndRotation(new Vector3(trees[i].x, -0.05f, trees[i].y), Quaternion.Euler(0f, trees[i].w, 0f));
            tree.transform.localScale = Vector3.one * trees[i].z;
        }
    }

    static void BuildDebris(Transform parent, Dictionary<string, Mesh> meshes)
    {
        Transform field = Group(parent, "VC_FloatingDebris");
        field.gameObject.AddComponent<FloatingDebrisField>();
        Material wood = HB.ColourMaterial("VC_Creel_RottenWood", new Color(0.13f, 0.09f, 0.06f));
        Material rock = HB.ColourMaterial("VC_Creel_DebrisRock", new Color(0.15f, 0.13f, 0.13f));
        var random = new System.Random(13);
        Vector3[] spots =
        {
            new Vector3(-4.5f, 5.2f, 128f), new Vector3(3.8f, 6.1f, 127.5f), new Vector3(-1.2f, 7.4f, 129f),
            new Vector3(5.5f, 4.6f, 131f), new Vector3(-6.2f, 6.8f, 132f), new Vector3(1.6f, 5.3f, 126f),
            new Vector3(-3f, 3.8f, 125f), new Vector3(7f, 7.6f, 134f), new Vector3(-7.5f, 4.9f, 135f), new Vector3(0.4f, 8.6f, 131.5f)
        };
        for (int i = 0; i < spots.Length; i++)
        {
            bool plank = i % 2 == 0;
            var piece = new GameObject(plank ? "Plank" : "Rock");
            piece.transform.SetParent(field, false);
            piece.transform.localPosition = spots[i];
            piece.transform.localRotation = Quaternion.Euler((float)random.NextDouble() * 360f, (float)random.NextDouble() * 360f, (float)random.NextDouble() * 360f);
            piece.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.3f, (float)random.NextDouble());
            piece.AddComponent<MeshFilter>().sharedMesh = plank ? meshes["DebrisPlank"] : meshes["DebrisRock"];
            piece.AddComponent<MeshRenderer>().sharedMaterial = plank ? wood : rock;
        }
    }

    // ---------- Helpers ----------

    static void AddCombined(Transform parent, string name, List<CombineInstance> parts, string meshName, Material material)
    {
        if (parts.Count == 0) return;
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.CombineMeshes(parts.ToArray(), true, true);
        mesh.RecalculateBounds();
        Mesh saved = HB.SaveMesh(mesh, meshName + "Mesh");

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = saved;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        go.isStatic = true;
    }

    static Transform AddBox(Transform parent, string name, Vector3 centre, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.AddComponent<BoxCollider>().size = size;
        return go.transform;
    }

    static Transform Group(Transform parent, string name)
    {
        var group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    static void RemoveChild(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);
    }
}
