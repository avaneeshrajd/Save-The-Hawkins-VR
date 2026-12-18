using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using HB = VecnaCurseHawkinsBuilder;

/// <summary>
/// Milestone 5: dresses the Hawkins street: abandoned cars, bicycles, telephone poles and wires,
/// missing posters, newspapers, dead leaves, road barriers with red flashers, flickering
/// streetlights and floating ash. Models come from Tools/Blender/hawkins_dressing.py.
/// Run after the Milestone 4 build; VC_HawkinsDressing is rebuilt each time.
/// </summary>
public static class VecnaCurseHawkinsDressingBuilder
{
    const string VecnaSceneGuid = "1a6c1a3dc077547c782db1ad2f309ed5";
    const string RootName = "VC_HawkinsDressing";
    const string AshName = "VC_AshParticles";
    const string ModelPath = "Assets/VecnaCurse/Environments/Hawkins/Dressing.fbx";
    const string MaterialFolder = "Assets/VecnaCurse/Materials/Hawkins";
    const string PrefabFolder = "Assets/VecnaCurse/Prefabs/Hawkins";
    const string TextureFolder = "Assets/VecnaCurse/Textures/";
    const string PropPrefabs = "Assets/VecnaCurse/Prefabs/Props/";

    const float PoleX = -7.6f;
    const float WireHeight = 8.79f;
    const float WireSag = 0.7f;
    static readonly float[] PoleRowsZ = { -12f, 10f, 32f, 54f, 76f, 98f, 116f };
    static readonly float[] WireOffsetsX = { -0.95f, 0f, 0.95f };
    static readonly int[] FlickeringStreetLights = { 1, 3 };

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 5 Hawkins Dressing Build")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[VecnaCurse] Exit Play Mode before dressing Hawkins.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.LogWarning("[VecnaCurse] Hawkins dressing cancelled. Nothing changed.");
            return;
        }

        Dictionary<string, Mesh> meshes = LoadMeshes();
        if (meshes == null) return;

        Prefabs prefabs = BuildPrefabs(meshes);

        Scene scene = EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(VecnaSceneGuid), OpenSceneMode.Single);
        if (GameObject.Find("VC_Hawkins") == null)
        {
            Debug.LogError("[VecnaCurse] VC_Hawkins is missing. Run the Milestone 4 Hawkins build first.");
            return;
        }
        HB.RemoveRoot(scene, RootName);
        var root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, scene);

        PlaceCars(root.transform, prefabs);
        // Owner (Session 27): no bicycles on the road in the normal-night street.
        PlacePolesAndWires(root.transform, prefabs);
        PlaceNewspapers(root.transform, prefabs.Newspaper);
        PlaceLeaves(root.transform, meshes["LeafCluster"]);
        PlaceBarriers(root.transform, prefabs.Barrier);
        // Owner (Session 27): the TV and cassette player on the road were removed.
        AddStreetLightFlicker();
        AddAsh(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[VecnaCurse] Milestone 5 Hawkins dressing build finished.");
    }

    class Prefabs
    {
        public GameObject SedanRed, SedanTeal, Bicycle, Pole, Barrier, Poster, Newspaper;
    }

    // ---------- Assets ----------

    static Dictionary<string, Mesh> LoadMeshes()
    {
        if (!HB.ConfigureModel(ModelPath, new Dictionary<string, Material>())) return null;

        var meshes = new Dictionary<string, Mesh>();
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
        {
            if (asset is Mesh mesh) meshes[mesh.name] = mesh;
        }

        foreach (string name in new[] { "Sedan", "Bicycle", "TelephonePole", "RoadBarrier", "FlasherLamp", "LeafCluster" })
        {
            if (!meshes.ContainsKey(name))
            {
                Debug.LogError($"[VecnaCurse] Mesh {name} missing from {ModelPath}. Run Tools/Blender/hawkins_dressing.py.");
                return null;
            }
        }
        return meshes;
    }

    static Prefabs BuildPrefabs(Dictionary<string, Mesh> meshes)
    {
        Material glass = HB.ColourMaterial("VC_Dressing_CarGlass", new Color(0.02f, 0.03f, 0.04f));
        Material rubber = HB.ColourMaterial("VC_Dressing_Rubber", new Color(0.02f, 0.02f, 0.02f));
        Material trim = HB.ColourMaterial("VC_Dressing_CarTrim", new Color(0.4f, 0.4f, 0.4f));
        Material red = HB.ColourMaterial("VC_Dressing_CarPaintRed", new Color(0.33f, 0.09f, 0.07f));
        Material teal = HB.ColourMaterial("VC_Dressing_CarPaintTeal", new Color(0.12f, 0.2f, 0.22f));
        Material bikeFrame = HB.ColourMaterial("VC_Dressing_BikeFrame", new Color(0.08f, 0.18f, 0.32f));
        Material wood = HB.ColourMaterial("VC_Dressing_PoleWood", new Color(0.16f, 0.11f, 0.07f));
        Material porcelain = HB.ColourMaterial("VC_Dressing_Insulator", new Color(0.5f, 0.5f, 0.48f));
        Material barrierWhite = HB.ColourMaterial("VC_Dressing_BarrierWhite", new Color(0.75f, 0.75f, 0.72f));
        Material barrierRed = HB.ColourMaterial("VC_Dressing_BarrierRed", new Color(0.6f, 0.06f, 0.05f));
        Material housing = HB.ColourMaterial("VC_Dressing_FlasherHousing", new Color(0.05f, 0.05f, 0.05f));
        Material lens = HB.UnlitMaterial("VC_Dressing_FlasherLens", new Color(1f, 0.08f, 0.05f));
        Material poster = HB.LitMaterial("VC_Dressing_Poster", TextureFolder + "VC_Poster_Missing.png", 512, new Color(0.85f, 0.85f, 0.85f));
        Material paper = HB.LitMaterial("VC_Dressing_Newspaper", TextureFolder + "VC_Newspaper.png", 512, new Color(0.8f, 0.8f, 0.8f));

        var prefabs = new Prefabs();
        Mesh sedan = meshes["Sedan"];
        prefabs.SedanRed = SaveMeshPrefab("VC_Env_SedanRed", sedan, new[] { red, glass, rubber, trim }, Collision.Box);
        prefabs.SedanTeal = SaveMeshPrefab("VC_Env_SedanTeal", sedan, new[] { teal, glass, rubber, trim }, Collision.Box);
        prefabs.Bicycle = SaveMeshPrefab("VC_Env_Bicycle", meshes["Bicycle"], new[] { bikeFrame, rubber }, Collision.None);
        prefabs.Pole = SaveMeshPrefab("VC_Env_TelephonePole", meshes["TelephonePole"], new[] { wood, porcelain }, Collision.Pole);
        prefabs.Poster = SaveQuadPrefab("VC_Env_MissingPoster", poster, new Vector3(0.45f, 0.6f, 1f));
        prefabs.Newspaper = SaveQuadPrefab("VC_Env_Newspaper", paper, new Vector3(0.55f, 0.55f, 1f));
        prefabs.Barrier = SaveBarrierPrefab(meshes, new[] { barrierWhite, barrierRed }, new[] { housing, lens });
        return prefabs;
    }

    enum Collision { None, Box, Pole }

    static GameObject SaveMeshPrefab(string name, Mesh mesh, Material[] materials, Collision collision)
    {
        var root = new GameObject(name);
        try
        {
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterials = materials;
            if (collision == Collision.Box)
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = mesh.bounds.center;
                box.size = mesh.bounds.size;
            }
            else if (collision == Collision.Pole)
            {
                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0f, 1.5f, 0f);
                capsule.radius = 0.18f;
                capsule.height = 3f;
            }
            return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{name}.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static GameObject SaveQuadPrefab(string name, Material material, Vector3 scale)
    {
        var root = GameObject.CreatePrimitive(PrimitiveType.Quad);
        try
        {
            root.name = name;
            Object.DestroyImmediate(root.GetComponent<Collider>());
            root.transform.localScale = scale;
            root.GetComponent<MeshRenderer>().sharedMaterial = material;
            return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{name}.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static GameObject SaveBarrierPrefab(Dictionary<string, Mesh> meshes, Material[] barrier, Material[] lamp)
    {
        var root = new GameObject("VC_Env_RoadBarrier");
        try
        {
            Mesh mesh = meshes["RoadBarrier"];
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterials = barrier;
            var box = root.AddComponent<BoxCollider>();
            box.center = mesh.bounds.center;
            box.size = mesh.bounds.size;

            var flasher = new GameObject("VC_RedFlasher");
            flasher.transform.SetParent(root.transform, false);
            flasher.transform.localPosition = new Vector3(0f, mesh.bounds.max.y, 0f);
            flasher.AddComponent<MeshFilter>().sharedMesh = meshes["FlasherLamp"];
            var lampRenderer = flasher.AddComponent<MeshRenderer>();
            lampRenderer.sharedMaterials = lamp;

            var pool = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(pool.GetComponent<Collider>());
            pool.name = "VC_RedGlow";
            pool.transform.SetParent(root.transform, false);
            pool.transform.localPosition = new Vector3(0f, 0.07f, 0f);
            pool.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            pool.transform.localScale = new Vector3(7f, 7f, 1f);
            var poolRenderer = pool.GetComponent<MeshRenderer>();
            poolRenderer.sharedMaterial = RedPoolMaterial();

            var blink = flasher.AddComponent<EmissiveFlicker>();
            var so = new SerializedObject(blink);
            so.FindProperty("pattern").enumValueIndex = (int)EmissiveFlicker.Pattern.Pulse;
            so.FindProperty("pulsePeriod").floatValue = 1.1f;
            so.FindProperty("offBrightness").floatValue = 0.05f;
            SetTargets(so, new[] { (Renderer)lampRenderer, poolRenderer }, new[] { 1, -1 });
            so.ApplyModifiedPropertiesWithoutUndo();

            return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/VC_Env_RoadBarrier.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static Material RedPoolMaterial()
    {
        string path = $"{MaterialFolder}/VC_Dressing_RedGlow.mat";
        Material source = HB.LightPoolMaterial();
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source);
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.CopyPropertiesFromMaterial(source);
        }
        material.SetColor("_BaseColor", new Color(0.8f, 0.05f, 0.03f, 1f));
        EditorUtility.SetDirty(material);
        return material;
    }

    static void SetTargets(SerializedObject so, Renderer[] renderers, int[] slots)
    {
        SerializedProperty targets = so.FindProperty("targets");
        targets.arraySize = renderers.Length;
        for (int i = 0; i < renderers.Length; i++)
        {
            SerializedProperty element = targets.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("renderer").objectReferenceValue = renderers[i];
            element.FindPropertyRelative("materialIndex").intValue = slots[i];
        }
    }

    // ---------- Placement ----------

    static void PlaceCars(Transform parent, Prefabs prefabs)
    {
        Transform group = Group(parent, "VC_AbandonedCars");
        // Owner-supplied car models (Chapter 1 prefabs) replace the old procedural sedans.
        var rusty = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VecnaCurse/Prefabs/Chapter1/VC_Car_Rusty.prefab");
        var hudson = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VecnaCurse/Prefabs/Chapter1/VC_Car_Hudson.prefab");
        // Owner (Session 27): no parked cars in normal Hawkins. The abandoned Hudson only appears in the
        // Upside Down, beside its road.
        if (hudson != null) Place(hudson, group, new Vector3(-6.5f, 0f, -668f), new Vector3(0f, 95f, 0f)).name = "VC_Car_Hudson_UpsideDown";
    }

    /// <summary>Gives one car its own copy of its material, multiplied by a paint colour.</summary>
    internal static void TintCar(GameObject car, string materialName, Color paint)
    {
        string path = "Assets/VecnaCurse/Models/Chapter1/Materials/" + materialName + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        foreach (Renderer r in car.GetComponentsInChildren<Renderer>(true))
        {
            if (mat == null)
            {
                mat = new Material(r.sharedMaterial);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", paint);
            EditorUtility.SetDirty(mat);
            r.sharedMaterial = mat;
        }
    }

    static void PlaceBicycles(Transform parent, GameObject bicycle)
    {
        Transform group = Group(parent, "VC_Bicycles");
        // Lying on their sides, as if dropped.
        Place(bicycle, group, new Vector3(7.6f, 0.03f, 29f), new Vector3(0f, 40f, 84f));
        Place(bicycle, group, new Vector3(0.6f, 0.05f, 41.5f), new Vector3(0f, -70f, -86f));
    }

    static void PlacePolesAndWires(Transform parent, Prefabs prefabs)
    {
        Transform group = Group(parent, "VC_TelephonePoles");
        for (int i = 0; i < PoleRowsZ.Length; i++)
        {
            var position = new Vector3(PoleX, 0f, PoleRowsZ[i]);
            Place(prefabs.Pole, group, position, Vector3.zero);
            if (i % 2 == 0)
            {
                // Poster on the road side of the pole.
                Place(prefabs.Poster, group, position + new Vector3(0.14f, 1.7f, 0f), new Vector3(0f, -90f, i * 1.7f - 4f));
            }
        }

        Mesh wires = HB.SaveMesh(BuildWireMesh(), "VC_TelephoneWiresMesh");
        var wireObject = new GameObject("VC_TelephoneWires");
        wireObject.transform.SetParent(group, false);
        wireObject.AddComponent<MeshFilter>().sharedMesh = wires;
        wireObject.AddComponent<MeshRenderer>().sharedMaterial = HB.ColourMaterial("VC_Dressing_Wire", new Color(0.01f, 0.01f, 0.01f));
        wireObject.isStatic = true;
    }

    /// <summary>One combined mesh of sagging three-sided tubes between neighbouring poles.</summary>
    static Mesh BuildWireMesh()
    {
        const int segments = 10;
        const int sides = 3;
        const float radius = 0.012f;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();

        for (int span = 0; span < PoleRowsZ.Length - 1; span++)
        {
            foreach (float offset in WireOffsetsX)
            {
                var a = new Vector3(PoleX + offset, WireHeight, PoleRowsZ[span]);
                var b = new Vector3(PoleX + offset, WireHeight, PoleRowsZ[span + 1]);
                int first = vertices.Count;
                for (int s = 0; s <= segments; s++)
                {
                    float t = (float)s / segments;
                    Vector3 centre = Vector3.Lerp(a, b, t) + Vector3.down * (WireSag * 4f * t * (1f - t));
                    for (int k = 0; k < sides; k++)
                    {
                        float angle = k * Mathf.PI * 2f / sides;
                        vertices.Add(centre + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
                    }
                }
                for (int s = 0; s < segments; s++)
                {
                    for (int k = 0; k < sides; k++)
                    {
                        int i0 = first + s * sides + k;
                        int i1 = first + s * sides + (k + 1) % sides;
                        int j0 = i0 + sides;
                        int j1 = i1 + sides;
                        triangles.AddRange(new[] { i0, j0, i1, i1, j0, j1 });
                    }
                }
            }
        }

        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void PlaceNewspapers(Transform parent, GameObject newspaper)
    {
        Transform group = Group(parent, "VC_Newspapers");
        var random = new System.Random(24);
        Vector2[] spots =
        {
            new Vector2(4.8f, 6f), new Vector2(-5.1f, 18f), new Vector2(1.4f, 27f), new Vector2(-2.8f, 44f),
            new Vector2(5.3f, 58f), new Vector2(-4.6f, 71f), new Vector2(2.9f, 88f), new Vector2(-1.2f, 109f)
        };
        foreach (Vector2 spot in spots)
        {
            float y = Mathf.Abs(spot.x) > 4f ? 0.045f : 0.035f; // Sidewalks sit above the road.
            Place(newspaper, group, new Vector3(spot.x, y, spot.y), new Vector3(90f, (float)random.NextDouble() * 360f, 0f));
        }
    }

    static void PlaceLeaves(Transform parent, Mesh cluster)
    {
        var random = new System.Random(77);
        var combine = new List<CombineInstance>();
        for (int i = 0; i < 44; i++)
        {
            float side = random.NextDouble() < 0.5 ? -1f : 1f;
            float x = side * Mathf.Lerp(3.2f, 11f, (float)random.NextDouble());
            float z = Mathf.Lerp(-15f, 120f, (float)random.NextDouble());
            float y = Mathf.Abs(x) < 6f ? 0.03f : HB.TerrainHeight(x, z) + 0.005f;
            combine.Add(new CombineInstance
            {
                mesh = cluster,
                transform = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f),
                    Vector3.one * Mathf.Lerp(0.8f, 1.5f, (float)random.NextDouble()))
            });
        }

        var mesh = new Mesh();
        mesh.CombineMeshes(combine.ToArray(), true, true);
        mesh.RecalculateBounds();
        Mesh saved = HB.SaveMesh(mesh, "VC_DeadLeavesMesh");

        var leaves = new GameObject("VC_DeadLeaves");
        leaves.transform.SetParent(parent, false);
        leaves.AddComponent<MeshFilter>().sharedMesh = saved;
        leaves.AddComponent<MeshRenderer>().sharedMaterial = HB.ColourMaterial("VC_Dressing_DeadLeaves", new Color(0.32f, 0.17f, 0.07f));
        leaves.isStatic = true;
    }

    static void PlaceBarriers(Transform parent, GameObject barrier)
    {
        Transform group = Group(parent, "VC_RoadBarriers");
        // A gap between them lets the player through to the Creel House.
        Place(barrier, group, new Vector3(-1.7f, 0.03f, 116.5f), new Vector3(0f, 8f, 0f));
        Place(barrier, group, new Vector3(2.6f, 0.03f, 117.2f), new Vector3(0f, -12f, 0f));
    }

    static void PlaceStoryProps(Transform parent)
    {
        Transform group = Group(parent, "VC_StoryProps");
        var tv = AssetDatabase.LoadAssetAtPath<GameObject>(PropPrefabs + "VC_Prop_CRTTelevision.prefab");
        var tape = AssetDatabase.LoadAssetAtPath<GameObject>(PropPrefabs + "VC_Prop_CassettePlayer.prefab");
        if (tv != null) Place(tv, group, new Vector3(5.4f, 0.03f, 63f), new Vector3(0f, -100f, 0f));
        if (tape != null) Place(tape, group, new Vector3(5.0f, 0.06f, 63.9f), new Vector3(0f, 30f, 0f));
    }

    static void AddStreetLightFlicker()
    {
        GameObject lights = GameObject.Find("VC_StreetLights");
        if (lights == null) return;

        foreach (int index in FlickeringStreetLights)
        {
            if (index >= lights.transform.childCount) continue;
            Transform light = lights.transform.GetChild(index);

            Renderer lamp = null;
            Renderer pool = null;
            foreach (Renderer r in light.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name == "VC_LightPool") pool = r;
                else if (r.sharedMaterials.Length > 1) lamp = r;
            }
            if (lamp == null || pool == null) continue;

            if (!light.TryGetComponent(out EmissiveFlicker flicker))
                flicker = light.gameObject.AddComponent<EmissiveFlicker>();
            var so = new SerializedObject(flicker);
            so.FindProperty("pattern").enumValueIndex = (int)EmissiveFlicker.Pattern.Flicker;
            SetTargets(so, new[] { lamp, pool }, new[] { 1, -1 });
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    /// <summary>Slow-falling ash around the player's head. World-space, so it stays put as the head moves.</summary>
    static void AddAsh(Scene scene)
    {
        Camera camera = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.GetComponent<Unity.XR.CoreUtils.XROrigin>() is Unity.XR.CoreUtils.XROrigin origin)
                camera = origin.Camera;
        }
        if (camera == null)
        {
            Debug.LogError("[VecnaCurse] XR camera not found; ash not added.");
            return;
        }

        Transform existing = camera.transform.Find(AshName);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var ash = new GameObject(AshName);
        ash.transform.SetParent(camera.transform, false);
        var particles = ash.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 12f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.45f, 0.4f, 0.6f), new Color(0.75f, 0.35f, 0.25f, 0.6f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 220;
        main.gravityModifier = 0f;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 20f;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(24f, 8f, 24f);

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
        velocity.y = new ParticleSystem.MinMaxCurve(-0.12f, 0.03f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);

        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        var renderer = ash.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = AshMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    static Material AshMaterial()
    {
        string path = $"{MaterialFolder}/VC_Dressing_Ash.mat";
        Material source = HB.LightPoolMaterial();
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source);
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.CopyPropertiesFromMaterial(source);
        }
        material.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(material);
        return material;
    }

    // ---------- Helpers ----------

    static GameObject Place(GameObject prefab, Transform parent, Vector3 position, Vector3 euler)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(euler));
        return instance;
    }

    static Transform Group(Transform parent, string name)
    {
        var group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }
}
