using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IB = VecnaCurseIntroBuilder;

/// <summary>
/// Milestone 13 (owner's simpler version): adds the Chapter One welcome to the Vecna Curse scene.
/// "CHAPTER 1" / "Vecna's Curse" in red neon on black, then a clear day that turns into the scene's dark, misty night.
/// Safe to run more than once: it replaces its own object. Uses the intro's Benguiat title font.
/// </summary>
public static class VecnaCurseChapterWelcome
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string TitleFontPath = "Assets/Fonts/Benguiat Bold SDF.asset";
    const string Folder = "Assets/VecnaCurse/Materials/Home";

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 13 Chapter Welcome Setup")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[VecnaCurse] Exit Play Mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_ChapterWelcome");
        if (old != null) Object.DestroyImmediate(old);
        GameObject oldDome = GameObject.Find("VC_DayDome");
        if (oldDome != null) Object.DestroyImmediate(oldDome);

        var root = new GameObject("VC_ChapterWelcome");
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
        Material neon = NeonMaterial(font);
        TMP_Text Line(string name, string text, float y)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            var t = go.AddComponent<TextMeshPro>();
            t.font = font;
            t.fontSharedMaterial = neon;
            t.fontSize = 3.6f;
            t.text = text;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(4f, 0.6f);
            t.color = Color.white;
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }
        TMP_Text chapter = Line("Chapter", "CHAPTER 1", 0.32f);
        TMP_Text title = Line("Title", "Vecna's Curse", -0.22f);

        // Day sky dome: a sphere seen from inside, following the camera, inside the far clip.
        Camera cam = Camera.main;
        var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dome.name = "VC_DayDome";
        Object.DestroyImmediate(dome.GetComponent<Collider>());
        if (cam != null)
        {
            dome.transform.SetParent(cam.transform, false);
            dome.transform.localScale = Vector3.one * cam.farClipPlane * 1.8f;
        }
        var domeRenderer = dome.GetComponent<MeshRenderer>();
        domeRenderer.sharedMaterial = DomeMaterial();
        domeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        domeRenderer.receiveShadows = false;

        AudioSource effects = IB.AudioChild(root.transform, "Effects");
        effects.playOnAwake = false;
        effects.spatialBlend = 0f;

        // White spores drifting around the welcome text, as in the game's entry intro. They live in the
        // welcome root's space (so they follow it to the player) and draw over the black fader.
        IB.AddSpores(root.transform);
        var spores = root.transform.Find("VC_IntroSpores").GetComponent<ParticleSystem>();
        spores.transform.localPosition = new Vector3(0f, 0f, -0.9f);
        ParticleSystem.MainModule sporeMain = spores.main;
        sporeMain.simulationSpace = ParticleSystemSimulationSpace.Local;
        sporeMain.maxParticles = 220;
        sporeMain.playOnAwake = true;
        ParticleSystem.EmissionModule sporeRate = spores.emission;
        sporeRate.rateOverTime = 28f;
        ParticleSystem.ShapeModule sporeShape = spores.shape;
        sporeShape.scale = new Vector3(5f, 3f, 3f);
        ParticleSystem.VelocityOverLifetimeModule sporeDrift = spores.velocityOverLifetime;
        sporeDrift.space = ParticleSystemSimulationSpace.Local;
        var sporeRenderer = spores.GetComponent<ParticleSystemRenderer>();
        const string sporeMatPath = "Assets/VecnaCurse/Materials/Intro/VC_Ch1_WelcomeSpores.mat";
        var sporeMat = new Material(sporeRenderer.sharedMaterial) { renderQueue = 4001 };
        AssetDatabase.DeleteAsset(sporeMatPath);
        AssetDatabase.CreateAsset(sporeMat, sporeMatPath);
        sporeMat.renderQueue = 4001; // after the black fader (Overlay queue)
        EditorUtility.SetDirty(sporeMat);
        sporeRenderer.sharedMaterial = sporeMat;

        var welcome = root.AddComponent<VCChapterWelcome>();
        var so = new SerializedObject(welcome);
        SerializedProperty list = so.FindProperty("lines");
        list.arraySize = 2;
        list.GetArrayElementAtIndex(0).objectReferenceValue = chapter;
        list.GetArrayElementAtIndex(1).objectReferenceValue = title;
        so.FindProperty("dayDome").objectReferenceValue = domeRenderer;
        so.FindProperty("keyLight").objectReferenceValue = RenderSettings.sun;
        so.FindProperty("effects").objectReferenceValue = effects;
        so.FindProperty("spores").objectReferenceValue = spores;
        GameObject lampsRoot = GameObject.Find("VC_StreetLights");
        so.FindProperty("streetLights").objectReferenceValue = lampsRoot != null ? lampsRoot.transform : null;
        if (lampsRoot == null) Debug.LogWarning("[VecnaCurse] VC_StreetLights not found; lamps will stay on in daytime.");
        so.FindProperty("typeClip").objectReferenceValue = IB.LoadClip("VC_Intro_Click.wav");
        so.FindProperty("hitClip").objectReferenceValue = IB.LoadClip("VC_Intro_Hit.wav");
        so.FindProperty("thunderClip").objectReferenceValue = IB.LoadClip("VC_Intro_ThunderClap2.wav");
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[VecnaCurse] Milestone 13 chapter welcome added to the Vecna Curse scene.");
    }

    /// <summary>Red neon face, white border, red glow; drawn over the screen fader (Overlay+1, no depth test).</summary>
    static Material NeonMaterial(TMP_FontAsset font)
    {
        string path = $"{Folder}/VC_Ch1_WelcomeNeon.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(font.material); AssetDatabase.CreateAsset(m, path); }
        else { m.shader = font.material.shader; m.CopyPropertiesFromMaterial(font.material); }
        m.SetColor(ShaderUtilities.ID_FaceColor, new Color(1f, 0.16f, 0.12f));
        m.EnableKeyword(ShaderUtilities.Keyword_Outline);
        m.SetColor(ShaderUtilities.ID_OutlineColor, new Color(1f, 0.95f, 0.92f));
        m.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.14f);
        m.SetFloat(ShaderUtilities.ID_FaceDilate, 0.1f);
        m.EnableKeyword(ShaderUtilities.Keyword_Glow);
        m.SetColor(ShaderUtilities.ID_GlowColor, new Color(1f, 0.1f, 0.05f, 0.75f));
        m.SetFloat(ShaderUtilities.ID_GlowOuter, 0.6f);
        m.SetFloat(ShaderUtilities.ID_GlowPower, 0.8f);
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Overlay + 1;
        m.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
        ShaderUtilities.UpdateShaderRatios(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Transparent unlit day-sky gradient (pale horizon to blue overhead), double-sided.</summary>
    static Material DomeMaterial()
    {
        string texPath = "Assets/VecnaCurse/Textures/VC_DaySky.png";
        var tex = new Texture2D(4, 128, TextureFormat.RGBA32, false);
        for (int y = 0; y < 128; y++)
        {
            float v = y / 127f;
            Color c = v < 0.5f ? new Color(0.78f, 0.84f, 0.88f) : Color.Lerp(new Color(0.78f, 0.84f, 0.88f), new Color(0.36f, 0.56f, 0.86f), Mathf.SmoothStep(0f, 1f, (v - 0.5f) / 0.4f));
            for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
        }
        System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(texPath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();

        string path = $"{Folder}/VC_DayDome.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_Cull", 0f);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 10;
        EditorUtility.SetDirty(m);
        return m;
    }
}
