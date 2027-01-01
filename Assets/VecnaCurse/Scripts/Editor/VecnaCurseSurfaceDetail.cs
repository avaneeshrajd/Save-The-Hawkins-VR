using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using HB = VecnaCurseHawkinsBuilder;

/// <summary>
/// Gives Chapter 1's plain-colour materials real surfaces: wood grain, woven fabric, brick, rust, flesh and so on
/// (colour and normal maps from Tools/Textures/make_pbr.py). The tint is worked out so each material keeps the average
/// colour it was designed with. Builders reset the tint to the plain colour, so run this after any of them.
/// </summary>
public static class VecnaCurseSurfaceDetail
{
    const string Folder = "Assets/VecnaCurse/Textures/Surfaces/";

    /// <summary>Average colour of each map, as printed by make_pbr.py.</summary>
    static readonly Dictionary<string, Color> Mean = new Dictionary<string, Color>
    {
        ["Wood"] = new Color(0.59f, 0.46f, 0.34f), ["Boards"] = new Color(0.51f, 0.45f, 0.39f), ["Panel"] = new Color(0.58f, 0.46f, 0.34f),
        ["Plaster"] = new Color(0.65f, 0.61f, 0.55f), ["Ceramic"] = new Color(0.72f, 0.7f, 0.66f), ["Brick"] = new Color(0.53f, 0.32f, 0.25f),
        ["Stone"] = new Color(0.56f, 0.54f, 0.49f), ["Concrete"] = new Color(0.57f, 0.55f, 0.53f), ["Fabric"] = new Color(0.64f, 0.64f, 0.64f),
        ["Linen"] = new Color(0.61f, 0.61f, 0.61f), ["Metal"] = new Color(0.63f, 0.55f, 0.51f), ["Brass"] = new Color(0.79f, 0.66f, 0.39f),
        ["PaintWood"] = new Color(0.74f, 0.71f, 0.66f), ["PaintIron"] = new Color(0.75f, 0.73f, 0.68f), ["Cardboard"] = new Color(0.72f, 0.6f, 0.44f),
        ["Flesh"] = new Color(0.65f, 0.39f, 0.37f), ["Bark"] = new Color(0.56f, 0.49f, 0.43f), ["Rock"] = new Color(0.59f, 0.54f, 0.51f),
        ["Ground"] = new Color(0.59f, 0.53f, 0.51f), ["FleshGlow"] = new Color(0.55f, 0.17f, 0.1f), ["Rug"] = new Color(0.43f, 0.25f, 0.24f),
    };

    struct Look
    {
        public string Material, Surface;
        public Color Colour;
        public float Tile, Bump, Gloss, Shine;
        public Look(string material, string surface, float r, float g, float b, float tile = 1f, float bump = 1f, float gloss = 0.3f, float shine = 0.06f)
        { Material = material; Surface = surface; Colour = new Color(r, g, b); Tile = tile; Bump = bump; Gloss = gloss; Shine = shine; }
    }

    // Colours are the builders' own, a little brighter where the plain colour was so dark that no grain could show.
    static readonly Look[] Looks =
    {
        // Creel House
        new Look("VC_Int_Wood", "Wood", 0.2f, 0.115f, 0.065f, 1f, 0.8f, 0.5f, 0.12f),
        new Look("VC_Int_Trim", "Wood", 0.145f, 0.08f, 0.045f, 1f, 0.8f, 0.5f, 0.1f),
        new Look("VC_Int_Wainscot", "Panel", 0.19f, 0.108f, 0.06f, 1f, 0.9f, 0.45f, 0.08f),
        new Look("VC_Int_Boards", "Boards", 0.27f, 0.2f, 0.135f, 1f, 1f, 0.2f, 0.03f),
        new Look("VC_Int_Fabric", "Fabric", 0.32f, 0.075f, 0.07f, 1.6f, 1f, 0.15f, 0.02f),
        new Look("VC_Int_Linen", "Linen", 0.45f, 0.41f, 0.34f, 1.6f, 0.8f, 0.1f, 0.02f),
        new Look("VC_Int_Plaster", "Plaster", 0.3f, 0.28f, 0.25f, 0.5f),
        new Look("VC_Int_Ceiling", "Plaster", 0.3f, 0.28f, 0.25f, 0.5f),
        new Look("VC_Int_Brick", "Brick", 0.33f, 0.15f, 0.105f, 1.2f, 1.2f, 0.15f, 0.03f),
        new Look("VC_Int_Stone", "Stone", 0.25f, 0.225f, 0.2f, 0.7f, 1.2f, 0.3f, 0.06f),
        new Look("VC_Int_Concrete", "Concrete", 0.22f, 0.205f, 0.19f, 0.5f, 1f, 0.55f, 0.1f),
        new Look("VC_Int_MemoryWall", "Plaster", 0.24f, 0.055f, 0.055f, 0.5f, 1.2f),
        new Look("VC_Int_Metal", "Metal", 0.16f, 0.15f, 0.15f, 1f, 1f, 0.55f, 0.25f),
        new Look("VC_Int_Brass", "Brass", 0.48f, 0.37f, 0.16f, 1f, 0.6f, 0.65f, 0.45f),
        new Look("VC_Int_Rug", "Rug", 0.27f, 0.13f, 0.12f, 1f, 1f, 0.05f, 0f),
        new Look("VC_BasementDoorWood", "Wood", 0.2f, 0.12f, 0.07f), new Look("VC_MusicBoxWood", "Wood", 0.3f, 0.15f, 0.08f, 1f, 0.5f, 0.6f, 0.15f),
        new Look("VC_ToyChestWood", "Boards", 0.34f, 0.22f, 0.14f), new Look("VC_CabinetWood", "PaintWood", 0.72f, 0.7f, 0.64f, 1f, 0.8f, 0.4f, 0.08f),
        new Look("VC_Enamel", "Ceramic", 0.72f, 0.7f, 0.64f, 1f, 0.5f, 0.85f, 0.35f), new Look("VC_CastIron", "Metal", 0.14f, 0.125f, 0.115f),
        new Look("VC_ToiletSeat", "Wood", 0.28f, 0.17f, 0.095f, 1.5f, 0.6f, 0.6f, 0.15f), new Look("VC_ToiletTank", "Wood", 0.28f, 0.17f, 0.1f, 1f, 0.7f, 0.6f, 0.12f),
        new Look("VC_Cardboard", "Cardboard", 0.5f, 0.38f, 0.25f, 1f, 0.8f, 0.1f, 0.01f), new Look("VC_CrateWood", "Boards", 0.36f, 0.25f, 0.15f),
        new Look("VC_Creel_RottenWood", "Boards", 0.2f, 0.15f, 0.11f), new Look("VC_Creel_PillarStone", "Stone", 0.3f, 0.28f, 0.26f),
        new Look("VC_Creel_DebrisRock", "Rock", 0.27f, 0.25f, 0.23f), new Look("VC_Creel_FenceIron", "Metal", 0.1f, 0.095f, 0.095f, 1f, 1f, 0.4f, 0.15f),
        // Street
        new Look("VC_Dressing_BarrierWhite", "PaintWood", 0.68f, 0.67f, 0.62f), new Look("VC_Dressing_BarrierRed", "PaintWood", 0.55f, 0.07f, 0.055f),
        new Look("VC_Dressing_PoleWood", "Bark", 0.19f, 0.135f, 0.095f), new Look("VC_TrashCanMetal", "Metal", 0.3f, 0.3f, 0.31f, 1f, 1f, 0.5f, 0.25f),
        new Look("VC_LightsWallPaint", "Ceramic", 0.58f, 0.54f, 0.46f), new Look("VC_ClockPost", "Wood", 0.16f, 0.1f, 0.07f),
        // Upside Down and Mindscape
        new Look("VC_Creel_VineFlesh", "Flesh", 0.22f, 0.065f, 0.065f, 1f, 1.3f, 0.75f, 0.28f), new Look("VC_UD_CreelVineFlesh", "Flesh", 0.22f, 0.065f, 0.065f, 1f, 1.3f, 0.75f, 0.28f),
        new Look("VC_Realm_Bark", "Bark", 0.15f, 0.105f, 0.1f, 0.5f, 1.4f, 0.4f, 0.1f), new Look("VC_Realm_Rock", "Rock", 0.23f, 0.195f, 0.185f, 1f, 1.3f),
        new Look("VC_Realm_RockTop", "Ground", 0.29f, 0.225f, 0.205f, 1f, 1.2f), new Look("VC_Realm_Planks", "Boards", 0.21f, 0.145f, 0.11f),
        new Look("VC_Realm_Brass", "Brass", 0.45f, 0.33f, 0.14f, 1f, 0.6f, 0.65f, 0.45f), new Look("VC_Realm_ClockFace", "Plaster", 0.5f, 0.45f, 0.36f, 0.8f, 0.5f),
    };

    [MenuItem("Save The Hawkins/Vecna Curse/Apply Surface Detail")]
    public static void Apply()
    {
        ImportTextures();
        int done = 0;
        foreach (Look look in Looks)
        {
            Material m = Find(look.Material);
            if (m == null) { Debug.LogWarning("[Rebuild] material not found: " + look.Material); continue; }
            Color mean = Mean[look.Surface];
            m.SetTexture("_BaseMap", Load(look.Surface, "C"));
            m.SetTexture("_BumpMap", Load(look.Surface, "N"));
            m.SetTextureScale("_BaseMap", Vector2.one * look.Tile);
            m.SetColor("_BaseColor", new Color(look.Colour.r / mean.r, look.Colour.g / mean.g, look.Colour.b / mean.b, 1f));
            m.SetFloat("_BumpScale", look.Bump);
            m.SetFloat("_Smoothness", look.Gloss);
            m.EnableKeyword("_NORMALMAP");
            if (m.shader.name.EndsWith("Simple Lit"))
            {
                m.SetColor("_SpecColor", new Color(look.Shine, look.Shine, look.Shine, look.Gloss));
                CoreKeyword(m, "_SPECULAR_COLOR", look.Shine > 0.001f);
                m.SetFloat("_SpecularHighlights", look.Shine > 0.001f ? 1f : 0f);
            }
            EditorUtility.SetDirty(m);
            done++;
        }

        // The owner's cupboard and dresser: walnut with grain, keeping the cupboard's own normal maps.
        Walnut("VC_Cupboard_Wood", "Cupboard1", false);
        Walnut("VC_Cupboard_Trim", "Cupboard2", false);
        Walnut("VC_Dresser", "Wood", true);

        // Glowing veins and cracks: still unlit (they must glow), but with strands instead of one flat red.
        Material crack = Find("VC_Realm_Crack");
        crack.SetTexture("_BaseMap", Load("FleshGlow", "C"));
        crack.SetTextureScale("_BaseMap", new Vector2(2f, 1f));
        crack.SetColor("_BaseColor", new Color(1.35f, 0.75f, 0.6f));
        EditorUtility.SetDirty(crack);

        Material core = Find("VC_Realm_GateCore");
        core.shader = Shader.Find("VecnaCurse/Rift Membrane");
        core.SetTexture("_BaseMap", Load("Rift", "C"));
        core.SetColor("_BaseColor", new Color(1f, 0.3f, 0.13f));
        EditorUtility.SetDirty(core);

        // Lit props mirrored the default bright sky even in a dark house, which turned dark wood pale grey.
        int matte = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/VecnaCurse/Materials", "Assets/VecnaCurse/Models" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (path.Contains("/Home/") || m == null || m.shader.name != "Universal Render Pipeline/Lit") continue;
            if (m.GetFloat("_Metallic") > 0.3f || m.GetTexture("_MetallicGlossMap") != null) continue;
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(m);
            matte++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[Rebuild] sky reflection removed from {matte} non-metal materials");
        Debug.Log($"[Rebuild] surface detail applied to {done + 2} materials");
    }

    static void Walnut(string material, string surface, bool withNormal)
    {
        Material m = Find(material);
        m.SetTexture("_BaseMap", Load(surface, "C"));
        if (withNormal) m.SetTexture("_BumpMap", Load(surface, "N"));
        m.SetColor("_BaseColor", new Color(0.62f, 0.46f, 0.38f));
        m.SetFloat("_Smoothness", 0.2f);
        EditorUtility.SetDirty(m);
    }

    static void CoreKeyword(Material m, string keyword, bool on) { if (on) m.EnableKeyword(keyword); else m.DisableKeyword(keyword); }

    static Texture2D Load(string surface, string map) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}VC_S_{surface}_{map}.png");

    static Material Find(string name)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Material", new[] { "Assets/VecnaCurse" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<Material>(path);
        }
        return null;
    }

    static void ImportTextures()
    {
        foreach (string guid in AssetDatabase.FindAssets("VC_S_ t:Texture2D", new[] { Folder.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
            bool normal = path.EndsWith("_N.png");
            TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType == type && importer.anisoLevel == 4 && importer.GetPlatformTextureSettings("Android").overridden) continue;
            importer.textureType = type;
            importer.sRGBTexture = !normal && !path.Contains("VC_S_Rift");
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 1024;
            HB.SetAndroidFormat(importer, 1024, TextureImporterFormat.ASTC_6x6);
            importer.SaveAndReimport();
        }
    }
}
