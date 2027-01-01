using System.Collections.Generic;
using System.IO;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using HB = VecnaCurseHawkinsBuilder;

/// <summary>
/// Shared editor code for the modular kits and the areas built from them (Milestones 7 to 10):
/// - loading a Blender kit FBX as named modules, with the axis check
/// - merging placed modules into one mesh per material
/// - generated skies, atmosphere zones, rift gates and door portals
/// - linking the portals between areas, and Play Mode jump menus for testing
/// </summary>
internal static class VecnaCurseRealmKit
{
    internal const string VecnaSceneGuid = "1a6c1a3dc077547c782db1ad2f309ed5";
    internal const string RealmsModelPath = "Assets/VecnaCurse/Environments/Realms/RealmsKit.fbx";
    internal const string MaterialFolder = "Assets/VecnaCurse/Materials/Realms";
    internal const string TextureFolder = "Assets/VecnaCurse/Textures";
    internal const string VineMaterialPath = "Assets/VecnaCurse/Materials/Hawkins/VC_Creel_VineFlesh.mat";
    internal const string SimpleLit = "Universal Render Pipeline/Simple Lit";
    internal const string Unlit = "Universal Render Pipeline/Unlit";

    // Area origins in world space. The camera far clip is 200 m, so areas this far apart never draw together.
    internal static readonly Vector3 UpsideDownOrigin = new Vector3(0f, 0f, -700f);
    internal static readonly Vector3 MindscapeOrigin = new Vector3(-700f, 0f, 0f);

    internal const string HawkinsZoneName = "VC_Atmosphere_Hawkins";
    internal const string UpsideDownZoneName = "VC_Atmosphere_UpsideDown";
    internal const string MindscapeZoneName = "VC_Atmosphere_Mindscape";

    /// <summary>Portals that lead from one area to another: portal, arrival marker, zone applied on arrival.</summary>
    static readonly (string portal, string arrival, string zone)[] Links =
    {
        ("VC_Portal_MemoryGate", "VC_Arrival_UpsideDown", UpsideDownZoneName),
        ("VC_Portal_UD_Return", "VC_Arrival_MemoryRoom", HawkinsZoneName),
        ("VC_Portal_UD_Rift", "VC_Arrival_Mindscape", MindscapeZoneName),
        ("VC_Portal_MS_Exit", "VC_Arrival_UpsideDownRift", UpsideDownZoneName),
    };

    internal class Module
    {
        public string Name;
        public Mesh Mesh;
        public Material[] Materials;
        public Matrix4x4 ToLocal;   // model space to the intended Unity module space
        public Bounds LocalBounds;
    }

    // ---------- Build bracket ----------

    /// <summary>Runs the three builds in order. Each links the portals it can; the last one links them all.</summary>
    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestones 8, 9 and 10 (all three)")]
    static void RunAll()
    {
        VecnaCurseCreelInteriorBuilder.RunRooms();
        VecnaCurseUpsideDownBuilder.Run();
        VecnaCurseMindscapeBuilder.Run();
    }

    internal static bool BeginBuild(string label)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError($"[VecnaCurse] Exit Play Mode before running the {label} build.");
            return false;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.LogWarning($"[VecnaCurse] {label} build cancelled. Nothing changed.");
            return false;
        }
        return true;
    }

    internal static Scene OpenVecnaScene()
    {
        return EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(VecnaSceneGuid), OpenSceneMode.Single);
    }

    internal static void FinishBuild(Scene scene)
    {
        LinkRealms(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    // ---------- Kits ----------

    /// <summary>Loads every mesh object of a kit FBX as a module, correcting a half-turn axis conversion.</summary>
    internal static Dictionary<string, Module> LoadKit(string modelPath, params string[] required)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model == null)
        {
            Debug.LogError($"[VecnaCurse] {modelPath} missing. Run its Tools/Blender script.");
            return null;
        }

        var raw = new Dictionary<string, (Mesh mesh, Material[] mats, Matrix4x4 m)>();
        foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
        {
            var renderer = filter.GetComponent<MeshRenderer>();
            raw[filter.name] = (filter.sharedMesh, renderer.sharedMaterials,
                model.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix);
        }
        if (!raw.TryGetValue("AxisMarker", out var marker))
        {
            Debug.LogError($"[VecnaCurse] AxisMarker missing from {modelPath}. Re-run its Blender script.");
            return null;
        }

        // Kits are authored in Unity axes. Check the export, and turn it if it arrived rotated half a turn.
        Vector3 markerAt = marker.m.MultiplyPoint3x4(marker.mesh.bounds.center);
        Matrix4x4 fix;
        if (Vector3.Distance(markerAt, new Vector3(1f, 2f, 3f)) < 0.05f) fix = Matrix4x4.identity;
        else if (Vector3.Distance(markerAt, new Vector3(-1f, 2f, -3f)) < 0.05f) fix = Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f));
        else
        {
            Debug.LogError($"[VecnaCurse] Unexpected axes in {modelPath}: AxisMarker at {markerAt:F3}, expected (1, 2, 3).");
            return null;
        }

        var kit = new Dictionary<string, Module>();
        foreach (var pair in raw)
        {
            if (pair.Key == "AxisMarker") continue;
            Matrix4x4 toLocal = fix * pair.Value.m;
            kit[pair.Key] = new Module
            {
                Name = pair.Key,
                Mesh = pair.Value.mesh,
                Materials = pair.Value.mats,
                ToLocal = toLocal,
                LocalBounds = TransformBounds(pair.Value.mesh.bounds, toLocal)
            };
        }

        foreach (string name in required)
        {
            if (!kit.ContainsKey(name))
            {
                Debug.LogError($"[VecnaCurse] Module {name} missing from {modelPath}. Re-run its Blender script.");
                return null;
            }
        }
        Debug.Log($"[VecnaCurse] Kit {Path.GetFileName(modelPath)} loaded: {kit.Count} modules, axis fix {(fix == Matrix4x4.identity ? "none" : "180 degrees")}.");
        return kit;
    }

    /// <summary>Materials for RealmsKit.fbx, keyed by the Blender material name.</summary>
    internal static Dictionary<string, Material> RealmMaterials()
    {
        CreateFolder("Assets/VecnaCurse/Materials", "Realms");
        var m = new Dictionary<string, Material>
        {
            ["VC_Realm_Rock"] = ColourMaterial("VC_Realm_Rock", new Color(0.2f, 0.17f, 0.16f)),
            ["VC_Realm_RockTop"] = ColourMaterial("VC_Realm_RockTop", new Color(0.27f, 0.21f, 0.19f)),
            ["VC_Realm_Bark"] = ColourMaterial("VC_Realm_Bark", new Color(0.09f, 0.06f, 0.06f)),
            ["VC_Realm_Planks"] = ColourMaterial("VC_Realm_Planks", new Color(0.18f, 0.12f, 0.09f)),
            ["VC_Realm_ClockFace"] = ColourMaterial("VC_Realm_ClockFace", new Color(0.52f, 0.47f, 0.38f)),
            ["VC_Realm_Brass"] = ColourMaterial("VC_Realm_Brass", new Color(0.42f, 0.31f, 0.13f)),
            ["VC_Realm_Dark"] = ColourMaterial("VC_Realm_Dark", new Color(0.03f, 0.02f, 0.02f)),
            ["VC_Realm_Crack"] = ColourMaterial("VC_Realm_Crack", new Color(1f, 0.2f, 0.1f), Unlit),
            ["VC_Realm_GateCore"] = ColourMaterial("VC_Realm_GateCore", new Color(1f, 0.42f, 0.26f), Unlit),
        };
        m["VC_Realm_GateCore"].SetFloat("_Cull", 0f);   // one-sided membrane, seen from both sides
        EditorUtility.SetDirty(m["VC_Realm_GateCore"]);
        Material vine = AssetDatabase.LoadAssetAtPath<Material>(VineMaterialPath);
        if (vine == null)
        {
            Debug.LogWarning("[VecnaCurse] Vine material missing (run the Milestone 6 build). Using a plain colour.");
            vine = ColourMaterial("VC_Realm_VineFallback", new Color(0.16f, 0.035f, 0.04f));
        }
        m["VC_Creel_VineFlesh"] = vine;
        return m;
    }

    /// <summary>Configures RealmsKit.fbx with its materials and loads it.</summary>
    internal static Dictionary<string, Module> PrepareRealmKit()
    {
        if (!HB.ConfigureModel(RealmsModelPath, RealmMaterials())) return null;
        return LoadKit(RealmsModelPath, "Gate", "ClockFace", "Platform_Arena", "Platform_Small", "Bridge_Root", "Bridge_Planks",
            "GiantTree_A", "GiantTree_B", "RootArch", "VineCarpet", "VeinPatch", "CrackGlow", "Pedestal", "Rock_A", "Rock_B", "Plank", "TrapPatch", "TrapVine");
    }

    internal static Matrix4x4 Place(Vector3 position, float yaw, float scale = 1f)
    {
        return Matrix4x4.TRS(position, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale);
    }

    /// <summary>Queues a module for merging. remap swaps materials (room themes, corrupted variants).</summary>
    internal static void Add(Dictionary<Material, List<CombineInstance>> parts, Module module, Matrix4x4 place,
        System.Func<Material, Material> remap = null)
    {
        Matrix4x4 m = place * module.ToLocal;
        for (int i = 0; i < module.Mesh.subMeshCount && i < module.Materials.Length; i++)
        {
            if (module.Mesh.GetSubMesh(i).indexCount == 0) continue;
            Material material = module.Materials[i];
            if (remap != null) material = remap(material);
            if (!parts.TryGetValue(material, out List<CombineInstance> list))
                parts[material] = list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = module.Mesh, subMeshIndex = i, transform = m });
        }
    }

    /// <summary>Writes one merged mesh asset and renderer per material. Unlit materials cast no shadows and stay non-static.</summary>
    internal static Dictionary<Material, MeshRenderer> WriteCombined(Transform parent, Dictionary<Material, List<CombineInstance>> parts,
        string meshFolder, string prefix)
    {
        var renderers = new Dictionary<Material, MeshRenderer>();
        foreach (var pair in parts)
        {
            string name = prefix + pair.Key.name.Replace("VC_", "");
            // Pick the index format before combining: changing it afterwards drops the triangles.
            int vertices = 0;
            foreach (CombineInstance part in pair.Value) vertices += part.mesh.vertexCount;
            var mesh = new Mesh
            {
                indexFormat = vertices < 65000 ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32
            };
            mesh.CombineMeshes(pair.Value.ToArray(), true, true);
            mesh.RecalculateBounds();
            if (mesh.GetIndexCount(0) == 0)
                Debug.LogError($"[VecnaCurse] Combined mesh {name} has no triangles.");
            mesh.name = name + "Mesh";
            string path = $"{meshFolder}/{mesh.name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = pair.Key;
            bool emissive = pair.Key.shader != null && pair.Key.shader.name == Unlit;
            if (emissive) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.isStatic = !emissive;
            renderers[pair.Key] = renderer;
        }
        return renderers;
    }

    /// <summary>
    /// Rewrites the merged meshes of an area in place after its kit changed: same assets, so every renderer in the scene
    /// keeps its links. Materials that are new to the area get a renderer under <paramref name="group"/>.
    /// </summary>
    internal static void RefreshCombined(Transform group, Dictionary<Material, List<CombineInstance>> parts, string meshFolder, string prefix)
    {
        long triangles = 0;
        foreach (var pair in parts)
        {
            string name = prefix + pair.Key.name.Replace("VC_", "");
            string path = $"{meshFolder}/{name}Mesh.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                WriteCombined(group, new Dictionary<Material, List<CombineInstance>> { [pair.Key] = pair.Value }, meshFolder, prefix);
                Debug.Log($"[Rebuild] {name}: new surface");
                continue;
            }
            int vertices = 0;
            foreach (CombineInstance part in pair.Value) vertices += part.mesh.vertexCount;
            var mesh = new Mesh { indexFormat = vertices < 65000 ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(pair.Value.ToArray(), true, true);
            mesh.RecalculateBounds();
            mesh.name = name + "Mesh";
            triangles += mesh.GetIndexCount(0) / 3;
            EditorUtility.CopySerialized(mesh, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
        }
        Debug.Log($"[Rebuild] {prefix}: {parts.Count} merged meshes refreshed, {triangles:N0} triangles");
    }

    /// <summary>One module as its own renderer (for pieces that move, or need their own component).</summary>
    internal static GameObject Instance(Transform parent, string name, Module module, Matrix4x4 localPlace,
        System.Func<Material, Material> remap = null)
    {
        Matrix4x4 m = localPlace * module.ToLocal;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetLocalPositionAndRotation(m.GetPosition(), m.rotation);
        go.transform.localScale = m.lossyScale;
        go.AddComponent<MeshFilter>().sharedMesh = module.Mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        var materials = (Material[])module.Materials.Clone();
        if (remap != null)
        {
            for (int i = 0; i < materials.Length; i++) materials[i] = remap(materials[i]);
        }
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    // ---------- Sky, zones, pools ----------

    /// <summary>Generates a 2:1 lat-long sky (u around, v bottom to top) and returns a cubemap skybox material.</summary>
    internal static Material MakeSky(string name, System.Func<float, float, Color> pixel)
    {
        string path = $"{TextureFolder}/{name}.png";
        if (!File.Exists(path))
        {
            const int width = 1024, height = 512;
            var colours = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                    colours[y * width + x] = pixel((x + 0.5f) / width, (y + 0.5f) / height);
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(colours);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
        }
        if (AssetImporter.GetAtPath(path) is TextureImporter importer)
        {
            importer.textureShape = TextureImporterShape.TextureCube;
            importer.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            HB.SetAndroidFormat(importer, 1024, TextureImporterFormat.ASTC_6x6);
            importer.SaveAndReimport();
        }
        Material material = HB.GetMaterial($"{MaterialFolder}/{name}.mat", "Skybox/Cubemap");
        material.SetTexture("_Tex", AssetDatabase.LoadAssetAtPath<Cubemap>(path));
        EditorUtility.SetDirty(material);
        return material;
    }

    /// <summary>Fractal noise that wraps round u (so the sky has no seam). Roughly 0..1.</summary>
    internal static float WrapNoise(float u, float v, float scale, int octaves, float seed)
    {
        float total = 0f, amplitude = 0.5f, frequency = scale;
        for (int o = 0; o < octaves; o++)
        {
            float a = Mathf.PerlinNoise(u * frequency + seed, v * frequency + seed * 0.37f);
            float b = Mathf.PerlinNoise((u - 1f) * frequency + seed, v * frequency + seed * 0.37f);
            total += Mathf.Lerp(a, b, u) * amplitude;
            amplitude *= 0.5f;
            frequency *= 2f;
        }
        return total / (1f - Mathf.Pow(0.5f, octaves));
    }

    internal struct Atmosphere
    {
        public Material Sky;
        public Color Ambient, Fog, Key, AshA, AshB;
        public float FogStart, FogEnd, KeyIntensity, AshRate;
        public Vector3 KeyEuler;
    }

    internal static VCAtmosphereZone AddZone(Transform parent, string name, Scene scene, Atmosphere a)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var zone = go.AddComponent<VCAtmosphereZone>();
        var so = new SerializedObject(zone);
        so.FindProperty("skybox").objectReferenceValue = a.Sky;
        so.FindProperty("ambient").colorValue = a.Ambient;
        so.FindProperty("fogColour").colorValue = a.Fog;
        so.FindProperty("fogStart").floatValue = a.FogStart;
        so.FindProperty("fogEnd").floatValue = a.FogEnd;
        so.FindProperty("keyLight").objectReferenceValue = FindKeyLight(scene);
        so.FindProperty("keyColour").colorValue = a.Key;
        so.FindProperty("keyIntensity").floatValue = a.KeyIntensity;
        so.FindProperty("keyEuler").vector3Value = a.KeyEuler;
        so.FindProperty("ash").objectReferenceValue = FindAsh(scene);
        so.FindProperty("ashRate").floatValue = a.AshRate;
        so.FindProperty("ashColourA").colorValue = a.AshA;
        so.FindProperty("ashColourB").colorValue = a.AshB;
        so.ApplyModifiedPropertiesWithoutUndo();
        return zone;
    }

    internal static Light FindKeyLight(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Light light in root.GetComponentsInChildren<Light>(true))
            {
                if (light.type == LightType.Directional) return light;
            }
        }
        return null;
    }

    internal static ParticleSystem FindAsh(Scene scene)
    {
        Transform t = FindInScene(scene, "VC_AshParticles");
        return t != null ? t.GetComponent<ParticleSystem>() : null;
    }

    /// <summary>Soft additive glow quad on the ground, tinted per use.</summary>
    internal static Material PoolMaterial(string name, Color colour)
    {
        Material source = HB.LightPoolMaterial();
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
        material.SetColor("_BaseColor", colour);
        EditorUtility.SetDirty(material);
        return material;
    }

    internal static Renderer AddPool(Transform parent, string name, Vector3 localPosition, float size, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = new Vector3(size, size, 1f);
        go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    internal static void AddFlicker(GameObject host, IList<Renderer> targets, EmissiveFlicker.Pattern pattern, float offBrightness)
    {
        var flicker = host.AddComponent<EmissiveFlicker>();
        var so = new SerializedObject(flicker);
        so.FindProperty("pattern").enumValueIndex = (int)pattern;
        so.FindProperty("offBrightness").floatValue = offBrightness;
        SerializedProperty list = so.FindProperty("targets");
        list.arraySize = targets.Count;
        for (int i = 0; i < targets.Count; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("renderer").objectReferenceValue = targets[i];
            element.FindPropertyRelative("materialIndex").intValue = -1;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Gates and portals ----------

    /// <summary>
    /// Rift gate (visual, red glow on the ground and a portal trigger in the membrane).
    /// The destination is filled in by LinkRealms, or passed directly for portals inside one area.
    /// </summary>
    internal static VCDoorPortal AddGate(Transform parent, Dictionary<string, Module> realmKit, string portalName,
        Vector3 localPosition, float yaw, float scale, Transform destination = null, VCAtmosphereZone zone = null)
    {
        Matrix4x4 place = Place(localPosition, yaw, scale);
        GameObject gate = Instance(parent, portalName + "_Gate", realmKit["Gate"], place);
        var pulse = new List<Renderer> { gate.GetComponent<MeshRenderer>() };
        Renderer glow = AddPool(parent, portalName + "_Glow", localPosition + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0.03f, 0.9f * scale),
            3.6f * scale, PoolMaterial("VC_Realm_PoolRift", new Color(0.6f, 0.12f, 0.06f)));
        pulse.Add(glow);
        AddFlicker(glow.gameObject, pulse, EmissiveFlicker.Pattern.Smoulder, 0.6f);

        Vector3 centre = place.MultiplyPoint3x4(new Vector3(0f, 1.6f, 0.05f));
        return AddPortal(parent, portalName, parent.TransformPoint(centre), parent.rotation * Quaternion.Euler(0f, yaw, 0f),
            new Vector3(2.0f * scale, 2.8f * scale, 0.7f), destination, zone);
    }

    internal static VCDoorPortal AddPortal(Transform parent, string name, Vector3 worldPosition, Quaternion worldRotation, Vector3 size,
        Transform destination, VCAtmosphereZone zone = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(worldPosition, worldRotation);
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;
        var portal = go.AddComponent<VCDoorPortal>();
        var so = new SerializedObject(portal);
        so.FindProperty("destination").objectReferenceValue = destination;
        so.FindProperty("atmosphere").objectReferenceValue = zone;
        so.ApplyModifiedPropertiesWithoutUndo();
        return portal;
    }

    internal static Transform Marker(Transform parent, string name, Vector3 localPosition, float yaw)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetLocalPositionAndRotation(localPosition, Quaternion.Euler(0f, yaw, 0f));
        return go.transform;
    }

    /// <summary>Connects the portals between areas, and makes the Hawkins zone if it is missing.</summary>
    internal static void LinkRealms(Scene scene)
    {
        if (FindInScene(scene, HawkinsZoneName) == null) CaptureHawkinsZone(scene);

        foreach (var link in Links)
        {
            Transform portal = FindInScene(scene, link.portal);
            if (portal == null) continue;
            Transform arrival = FindInScene(scene, link.arrival);
            Transform zone = FindInScene(scene, link.zone);
            var so = new SerializedObject(portal.GetComponent<VCDoorPortal>());
            so.FindProperty("destination").objectReferenceValue = arrival;
            so.FindProperty("atmosphere").objectReferenceValue = zone != null ? zone.GetComponent<VCAtmosphereZone>() : null;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (arrival == null || zone == null)
                Debug.LogWarning($"[VecnaCurse] {link.portal} is not connected yet: {(arrival == null ? link.arrival : link.zone)} not found. " +
                                 "Run the Milestone 8, 9 and 10 builds (any order); each one links what exists.");
        }
    }

    /// <summary>Records the street's current sky, fog and light as the Hawkins zone (used when returning from a rift).</summary>
    static void CaptureHawkinsZone(Scene scene)
    {
        var root = new GameObject("VC_Atmospheres");
        SceneManager.MoveGameObjectToScene(root, scene);
        Light key = FindKeyLight(scene);
        ParticleSystem ash = FindAsh(scene);
        var a = new Atmosphere
        {
            Sky = RenderSettings.skybox,
            Ambient = RenderSettings.ambientLight,
            Fog = RenderSettings.fogColor,
            FogStart = RenderSettings.fogStartDistance,
            FogEnd = RenderSettings.fogEndDistance,
            Key = key != null ? key.color : Color.white,
            KeyIntensity = key != null ? key.intensity : 1f,
            KeyEuler = key != null ? key.transform.eulerAngles : new Vector3(50f, -30f, 0f),
            AshRate = 20f,
            AshA = new Color(0.55f, 0.45f, 0.4f, 0.6f),
            AshB = new Color(0.75f, 0.35f, 0.25f, 0.6f),
        };
        if (ash != null)
        {
            a.AshRate = ash.emission.rateOverTime.constant;
            a.AshA = ash.main.startColor.colorMin;
            a.AshB = ash.main.startColor.colorMax;
        }
        AddZone(root.transform, HawkinsZoneName, scene, a);
        Debug.Log("[VecnaCurse] Hawkins atmosphere zone recorded from the scene's current sky, fog and light.");
    }

    internal static Transform FindInScene(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root.transform;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name) return t;
            }
        }
        return null;
    }

    // ---------- Play Mode test jumps ----------

    [MenuItem("Save The Hawkins/Vecna Curse/Test Jump (Play Mode)/Hawkins Street")]
    static void JumpHawkins() => Jump("VC_PlayerSpawn", HawkinsZoneName);

    [MenuItem("Save The Hawkins/Vecna Curse/Test Jump (Play Mode)/Creel Foyer")]
    static void JumpFoyer() => Jump("VC_Arrival_Inside", HawkinsZoneName);

    [MenuItem("Save The Hawkins/Vecna Curse/Test Jump (Play Mode)/Creel Memory Room")]
    static void JumpMemoryRoom() => Jump("VC_Arrival_MemoryRoom", HawkinsZoneName);

    [MenuItem("Save The Hawkins/Vecna Curse/Test Jump (Play Mode)/Upside Down")]
    static void JumpUpsideDown() => Jump("VC_Arrival_UpsideDown", UpsideDownZoneName);

    [MenuItem("Save The Hawkins/Vecna Curse/Test Jump (Play Mode)/Mindscape")]
    static void JumpMindscape() => Jump("VC_Arrival_Mindscape", MindscapeZoneName);

    [MenuItem("Save The Hawkins/Vecna Curse/Test Jump (Play Mode)/Hawkins Street", true)]
    [MenuItem("Save The Hawkins/Vecna Curse/Test Jump (Play Mode)/Creel Foyer", true)]
    [MenuItem("Save The Hawkins/Vecna Curse/Test Jump (Play Mode)/Creel Memory Room", true)]
    [MenuItem("Save The Hawkins/Vecna Curse/Test Jump (Play Mode)/Upside Down", true)]
    [MenuItem("Save The Hawkins/Vecna Curse/Test Jump (Play Mode)/Mindscape", true)]
    static bool JumpValid() => EditorApplication.isPlaying;

    static void Jump(string arrivalName, string zoneName)
    {
        var origin = Object.FindFirstObjectByType<XROrigin>();
        Scene scene = SceneManager.GetActiveScene();
        Transform arrival = FindInScene(scene, arrivalName);
        if (origin == null || arrival == null)
        {
            Debug.LogError($"[VecnaCurse] Jump failed: {(origin == null ? "no XR Origin" : arrivalName + " not found; run its build")}.");
            return;
        }
        VCDoorPortal.MoveRig(origin, arrival.position, arrival.eulerAngles.y);
        Transform zone = FindInScene(scene, zoneName);
        if (zone != null && zone.TryGetComponent(out VCAtmosphereZone z)) z.Apply();
        Debug.Log($"[VecnaCurse] Jumped to {arrivalName}.");
    }

    // ---------- Small helpers ----------

    internal static Material ColourMaterial(string name, Color colour, string shader = SimpleLit, string folder = MaterialFolder)
    {
        Material material = HB.GetMaterial($"{folder}/{name}.mat", shader);
        if (material.shader == null || material.shader.name != shader) material.shader = Shader.Find(shader);
        material.SetColor("_BaseColor", colour);
        EditorUtility.SetDirty(material);
        return material;
    }

    internal static Bounds TransformBounds(Bounds b, Matrix4x4 m)
    {
        var result = new Bounds(m.MultiplyPoint3x4(b.min), Vector3.zero);
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            result.Encapsulate(m.MultiplyPoint3x4(corner));
        }
        return result;
    }

    internal static GameObject AddBox(Transform parent, string name, Vector3 localCentre, Quaternion localRotation, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetLocalPositionAndRotation(localCentre, localRotation);
        go.AddComponent<BoxCollider>().size = size;
        go.isStatic = true;
        return go;
    }

    /// <summary>Box collider around a placed module's bounds.</summary>
    internal static void AddModuleBox(Transform parent, Module module, Matrix4x4 place, float yaw, Vector3 scale)
    {
        Bounds b = module.LocalBounds;
        AddBox(parent, module.Name, place.MultiplyPoint3x4(b.center), Quaternion.Euler(0f, yaw, 0f), Vector3.Scale(b.size, scale));
    }

    internal static Transform Group(Transform parent, string name)
    {
        var group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    internal static void CreateFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }

    internal static Mesh SaveMesh(Mesh mesh, string folder, string name)
    {
        string path = $"{folder}/{name}.asset";
        mesh.name = name;
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return AssetDatabase.LoadAssetAtPath<Mesh>(path);
    }

    /// <summary>Flat polygon (walkable collider surface) at y 0, centred on the origin.</summary>
    internal static Mesh DiscMesh(float radius, int sides)
    {
        var vertices = new Vector3[sides + 1];
        var triangles = new int[sides * 3];
        vertices[0] = Vector3.zero;
        for (int k = 0; k < sides; k++)
        {
            float a = 2f * Mathf.PI * k / sides;
            vertices[k + 1] = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            triangles[k * 3] = 0;
            triangles[k * 3 + 1] = (k + 1) % sides + 1;
            triangles[k * 3 + 2] = k + 1;
        }
        var mesh = new Mesh { vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    internal static void LogStats(Transform root, string label)
    {
        int tris = 0, renderers = 0;
        foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.sharedMesh == null || f.GetComponent<MeshRenderer>() == null) continue;
            renderers++;
            for (int i = 0; i < f.sharedMesh.subMeshCount; i++) tris += (int)f.sharedMesh.GetIndexCount(i) / 3;
        }
        int colliders = root.GetComponentsInChildren<Collider>(true).Length;
        Debug.Log($"[VecnaCurse] {label} stats: {renderers} mesh renderers, {tris} triangles, {colliders} colliders.");
    }
}
