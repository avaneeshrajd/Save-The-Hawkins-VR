using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds one prefab per Chapter 1 model: URP Lit materials matched to the model's textures by name,
/// and a root that scales the model to real-world size with its base on the ground and centred.
/// Prefabs go to Assets/VecnaCurse/Prefabs/Chapter1, materials to Models/Chapter1/Materials.
/// </summary>
public static class VecnaCurseChapter1Prefabs
{
    const string Models = VecnaCurseChapter1Models.Folder;
    const string Out = "Assets/VecnaCurse/Prefabs/Chapter1";

    // name, real size in metres, true = size is the height, false = size is the longest side
    static readonly (string name, float size, bool height)[] Sizes =
    {
        ("VC_Demogorgon", 2.4f, true), ("VC_Demodog", 1.7f, false), ("VC_Vecna", 2.2f, true),
        ("VC_NailBat", 0.86f, false), ("VC_Revolver", 0.28f, false), ("VC_Slingshot", 0.22f, false),
        ("VC_Flare", 0.3f, false), ("VC_Walkman", 0.14f, false), ("VC_Cassette", 0.1f, false),
        ("VC_Battery", 0.05f, false), ("VC_AmmoBox", 0.12f, false), ("VC_FirstAid", 0.35f, false),
        ("VC_WallPhone", 0.25f, false), ("VC_Mirror", 1.7f, true), ("VC_WalkieTalkie", 0.25f, false),
        ("VC_BMX", 1.7f, false), ("VC_Car_Hudson", 5.2f, false), ("VC_Car_Rusty", 4.6f, false),
        ("VC_Truck_Abandoned", 5.6f, false),
    };

    static readonly string[] NormalWords = { "normal", "_n.", "_nm", "norm" };
    static readonly string[] SkipWords = { "metal", "rough", "_r.", "ao", "specular", "__x", "gloss", "emission", "other" };

    [MenuItem("Save The Hawkins/Vecna Curse/Build Chapter 1 Prefabs")]
    public static void Build()
    {
        Directory.CreateDirectory(Out);
        Directory.CreateDirectory(Models + "/Materials");
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        var report = new List<string>();
        foreach (var (name, size, useHeight) in Sizes)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{name}.fbx");
            if (model == null) { Debug.LogError("[VecnaCurse] Missing model " + name); continue; }
            Texture2D[] textures = AssetDatabase.FindAssets("t:Texture2D", new[] { $"{Models}/Textures/{name}" })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            foreach (Texture2D t in textures) FixImport(t);
            Texture2D[] normals = textures.Where(t => Has(t, NormalWords)).ToArray();
            Texture2D[] bases = textures.Where(t => !Has(t, NormalWords) && !Has(t, SkipWords)).ToArray();

            var root = new GameObject(name);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            var materials = new Dictionary<string, Material>();
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string key = mats[i] != null ? mats[i].name : "default";
                    if (!materials.TryGetValue(key, out Material m))
                    {
                        m = MakeMaterial(lit, name, key, Pick(bases, key), Pick(normals, key));
                        materials[key] = m;
                    }
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
            }

            Bounds b = Bounds(inst);
            float measure = useHeight ? b.size.y : Mathf.Max(b.size.x, b.size.y, b.size.z);
            float k = measure > 0f ? size / measure : 1f;
            inst.transform.localScale *= k;
            b = Bounds(inst);
            inst.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);

            PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/{name}.prefab");
            Object.DestroyImmediate(root);
            report.Add($"{name} x{k:0.####} mats {materials.Count} tex {bases.Length}/{normals.Length}");
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[VecnaCurse] Chapter 1 prefabs: " + string.Join("; ", report));
    }

    static bool Has(Object t, string[] words)
    {
        string n = Path.GetFileName(AssetDatabase.GetAssetPath(t)).ToLowerInvariant();
        return words.Any(n.Contains);
    }

    // Picks the texture sharing the most name tokens with the material, else the first one.
    static Texture2D Pick(Texture2D[] list, string material)
    {
        if (list.Length == 0) return null;
        string[] tokens = material.ToLowerInvariant().Replace("mat", " ").Replace("mi_qk_", " ").Replace("00", " ")
            .Split(' ', '_', '.', '#', '-').Where(s => s.Length > 2).ToArray();
        Texture2D best = list[0]; int score = 0;
        foreach (Texture2D t in list)
        {
            string n = t.name.ToLowerInvariant();
            int s = tokens.Count(n.Contains);
            if (s > score) { score = s; best = t; }
        }
        return best;
    }

    static Material MakeMaterial(Shader lit, string model, string key, Texture2D baseMap, Texture2D normal)
    {
        string path = $"{Models}/Materials/{model}_{string.Concat(key.Where(char.IsLetterOrDigit))}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
        m.shader = lit;
        m.SetTexture("_BaseMap", baseMap);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.25f);
        m.SetFloat("_Metallic", 0f);
        if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
        else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
        bool clear = key.ToLowerInvariant().Contains("clear") || key.ToLowerInvariant().Contains("glass");
        if (clear)
        {
            m.SetFloat("_Surface", 1f);
            m.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.35f));
            m.renderQueue = 3000;
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static void FixImport(Texture2D t)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t));
        bool normal = Has(t, NormalWords);
        if (ti.maxTextureSize == 1024 && (ti.textureType == TextureImporterType.NormalMap) == normal) return;
        ti.maxTextureSize = 1024;
        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.SaveAndReimport();
    }

    static Bounds Bounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
