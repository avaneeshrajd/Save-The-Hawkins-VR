using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using IB = VecnaCurseIntroBuilder;
using RK = VecnaCurseRealmKit;

/// <summary>
/// Milestone 12a: the Home scene as an abandoned lab gate room. The player stands in a dark
/// observation booth and looks through the glass into a concrete test hall, where a red gate tear
/// pulses on the far wall with vines spreading from it. Broken tubes flicker, siren lights turn,
/// and the menu floats in front of the player (lazy-follow). Start makes the gate surge.
/// The previous Home scene is kept as Home_Legacy.unity (out of the build).
/// </summary>
public static partial class VecnaCurseHomeBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Home.unity";
    const string LegacyPath = "Assets/Save The Hawkins/Scenes/Home_Legacy.unity";
    const string MaterialFolder = "Assets/VecnaCurse/Materials/Home";
    const string MeshFolder = "Assets/VecnaCurse/Environments/Home";
    const string PropFolder = "Assets/VecnaCurse/Prefabs/Props/";
    const string TextureFolder = "Assets/VecnaCurse/Textures";
    const string TearTexturePath = TextureFolder + "/VC_Home_GateTear.png";
    const string FontFolder = "Assets/VecnaCurse/Fonts";
    const string ClickClipPath = "Assets/Audio/Audio/ButtonClick.wav";
    const string TitleFontPath = "Assets/Fonts/Benguiat Bold SDF.asset";
    const string BodyFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    // Booth: x -3..3, z -2.5..2.4, floor y 0, ceiling 2.7. The player stands near the middle facing +Z.
    // Hall: x -10..10, z 2.6..16, floor y -3.5, ceiling y 8. The gate is on the far wall (z 16).
    const float BoothHalf = 3f, BoothBack = -2.5f, BoothFront = 2.4f, BoothTop = 2.7f, Sill = 1.0f, Lintel = 2.45f;
    const float HallHalf = 10f, HallNear = 2.6f, HallFar = 16f, HallFloor = -3.5f, HallTop = 8f;
    static readonly Vector3 GateCentre = new Vector3(0f, 1.9f, HallFar - 0.12f);

    static TMP_FontAsset titleFont, bodyFont, crtFont, stencilFont, monoFont, markerFont, handFont;
    static Mesh cube, cylinder;
    static Dictionary<Material, List<CombineInstance>> parts;

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 12 Home Build")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[VecnaCurse] Exit Play Mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        KeepLegacyHome();
        RK.CreateFolder("Assets/VecnaCurse/Materials", "Home");
        RK.CreateFolder("Assets/VecnaCurse/Environments", "Home");
        titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
        bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);
        cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        cylinder = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        crtFont = MakeFont("VT323-Regular.ttf", "VT323");
        stencilFont = MakeFont("BlackOpsOne-Regular.ttf", "BlackOpsOne");
        monoFont = MakeFont("ShareTechMono-Regular.ttf", "ShareTechMono");
        markerFont = MakeFont("PermanentMarker-Regular.ttf", "PermanentMarker");
        handFont = MakeFont("PatrickHand-Regular.ttf", "PatrickHand");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        XROrigin origin = IB.AddRig(scene, hideRays: false);
        if (origin == null) return;
        origin.gameObject.AddComponent<VCComfortSettings>();
        origin.transform.position = new Vector3(0f, 0f, 0.2f);
        IB.SetUpRendering(origin.Camera);
        IB.AddFader();
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<XRUIInputModule>();

        Transform lab = BuildLab();
        Transform basement = BuildBasement(origin.Camera);
        Transform mall = BuildMall(origin.Camera);
        Transform gym = BuildGym(origin.Camera);

        // Environment switcher. forceIndex -1 rotates the environment on each visit; the room also changes every 30 s while Home is open.
        var switcher = new GameObject("VC_HomeEnvironments").AddComponent<VCHomeEnvironments>();
        var so = new SerializedObject(switcher);
        SerializedProperty list = so.FindProperty("environments");
        list.arraySize = 4;
        void Look(int i, string label, Transform root, Color ambient, Color fog, float fogStart, float fogEnd, Color background,
            Color light, float intensity, Vector3 euler)
        {
            SerializedProperty e = list.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("name").stringValue = label;
            e.FindPropertyRelative("root").objectReferenceValue = root.gameObject;
            e.FindPropertyRelative("ambient").colorValue = ambient;
            e.FindPropertyRelative("fog").colorValue = fog;
            e.FindPropertyRelative("fogStart").floatValue = fogStart;
            e.FindPropertyRelative("fogEnd").floatValue = fogEnd;
            e.FindPropertyRelative("cameraBackground").colorValue = background;
            e.FindPropertyRelative("lightColour").colorValue = light;
            e.FindPropertyRelative("lightIntensity").floatValue = intensity;
            e.FindPropertyRelative("lightEuler").vector3Value = euler;
        }
        Look(0, "Lab gate room", lab, new Color(0.2f, 0.13f, 0.14f), new Color(0.02f, 0.008f, 0.01f), 10f, 42f,
            new Color(0.008f, 0.002f, 0.004f), new Color(1f, 0.4f, 0.34f), 0.7f, new Vector3(28f, 200f, 0f));
        Look(1, "Basement game table", basement, new Color(0.3f, 0.22f, 0.17f), new Color(0.03f, 0.02f, 0.015f), 6f, 20f,
            new Color(0.01f, 0.006f, 0.004f), new Color(1f, 0.75f, 0.5f), 0.35f, new Vector3(60f, 150f, 0f));
        Look(2, "Mall after hours", mall, new Color(0.24f, 0.18f, 0.28f), new Color(0.05f, 0.02f, 0.06f), 10f, 45f,
            new Color(0.01f, 0.004f, 0.012f), new Color(0.8f, 0.5f, 0.9f), 0.35f, new Vector3(65f, 160f, 0f));
        Look(3, "School gym", gym, new Color(0.26f, 0.22f, 0.2f), new Color(0.04f, 0.03f, 0.03f), 10f, 40f,
            new Color(0.01f, 0.008f, 0.008f), new Color(1f, 0.8f, 0.6f), 0.4f, new Vector3(70f, 170f, 0f));
        so.FindProperty("keyLight").objectReferenceValue = Object.FindFirstObjectByType<Light>();
        so.FindProperty("viewCamera").objectReferenceValue = origin.Camera;
        so.FindProperty("forceIndex").intValue = -1;
        so.FindProperty("switchSeconds").floatValue = 30f;
        AudioSource switchAudio = IB.AudioChild(switcher.transform, "SwitchAudio");
        switchAudio.playOnAwake = false;
        switchAudio.volume = 0.6f;
        so.FindProperty("switchSource").objectReferenceValue = switchAudio;
        // Home music: one looping 2D track for all four environments, on the switcher so it carries on through room changes.
        const string musicPath = "Assets/Audio/Home_Scene_Audio.mp3";
        if (AssetImporter.GetAtPath(musicPath) is AudioImporter music)
        {
            AudioImporterSampleSettings ms = music.defaultSampleSettings;
            if (ms.loadType != AudioClipLoadType.Streaming)
            {
                ms.loadType = AudioClipLoadType.Streaming;
                ms.compressionFormat = AudioCompressionFormat.Vorbis;
                ms.quality = 0.6f;
                music.defaultSampleSettings = ms;
                music.SaveAndReimport();
            }
        }
        AudioSource musicSource = IB.AudioChild(switcher.transform, "Music");
        musicSource.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(musicPath);
        musicSource.loop = true;
        musicSource.playOnAwake = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = 0.5f;
        if (musicSource.clip == null) Debug.LogError("[VecnaCurse] Home music missing: " + musicPath);
        SetArray(so.FindProperty("switchClips"), new List<Object> { IB.LoadClip("VC_Intro_Crackle.wav"), IB.LoadClip("VC_Intro_Buzz.wav") });
        so.ApplyModifiedPropertiesWithoutUndo();
        lab.gameObject.SetActive(false);
        basement.gameObject.SetActive(false);
        mall.gameObject.SetActive(false);
        gym.gameObject.SetActive(false);
        switcher.Activate(0);

        RK.LogStats(lab, "Home lab");
        RK.LogStats(basement, "Home basement");
        RK.LogStats(mall, "Home mall");
        RK.LogStats(gym, "Home gym");
        EditorSceneManager.SaveScene(scene, ScenePath);
        UpdateBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log($"[VecnaCurse] Milestone 12 Home build finished (lab, basement, mall and gym): {ScenePath}.");
    }

    /// <summary>Milestone 12a: the lab gate room, under its own root.</summary>
    static Transform BuildLab()
    {
        var root = new GameObject("VC_HomeLab").transform;
        parts = new Dictionary<Material, List<CombineInstance>>();
        BuildBooth();
        BuildHall();
        BuildProps();
        BuildMachines();
        Transform shell = RK.Group(root, "Shell");
        RK.WriteCombined(shell, parts, MeshFolder, "VC_Lab_");
        RK.AddBox(shell, "BoothFloorCollider", new Vector3(0f, -0.05f, 0f), Quaternion.identity, new Vector3(6f, 0.1f, 5f));

        AddGlassCrack(root);
        AddMonitors(root);
        AddFluorescents(root);
        AddSirens(root);
        AddSign(root);
        GateParts gate = AddGate(root);
        AddMachineLights(root, gate);
        AddScientists(root);
        AddVines(root);
        Transform air = RK.Group(root, "Air");
        air.position = new Vector3(0f, -1.5f, 8f);
        IB.AddSpores(air);

        AudioSource room = IB.AudioChild(root, "RoomTone");
        room.clip = IB.LoadClip("VC_Intro_Drone.wav");
        room.loop = true;
        room.playOnAwake = true;
        room.volume = 0.22f;
        AudioSource rumble = IB.AudioChild(root, "SurgeRumble");
        rumble.playOnAwake = false;

        CanvasGroup menuGroup = BuildMenu(root, out VCHomeMenu menu);
        var surge = root.gameObject.AddComponent<VCGateSurge>();
        var so = new SerializedObject(surge);
        so.FindProperty("tear").objectReferenceValue = gate.tear;
        SetArray(so.FindProperty("glows"), gate.glows.Cast<Object>().ToList());
        SetArray(so.FindProperty("stopDuring"), gate.flickers.Cast<Object>().ToList());
        so.FindProperty("menu").objectReferenceValue = menuGroup;
        so.FindProperty("rumble").objectReferenceValue = rumble;
        SetArray(so.FindProperty("rumbleClips"), new List<Object> { IB.LoadClip("VC_Intro_ThunderClap2.wav"), IB.LoadClip("VC_Intro_Hit.wav") });
        so.ApplyModifiedPropertiesWithoutUndo();
        var mso = new SerializedObject(menu);
        mso.FindProperty("startEffect").objectReferenceValue = surge;
        mso.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    /// <summary>Moves the old Home scene (and its lighting folder) aside once, so nothing is lost.</summary>
    static void KeepLegacyHome()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LegacyPath) != null) return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) return;
        string error = AssetDatabase.MoveAsset(ScenePath, LegacyPath);
        if (!string.IsNullOrEmpty(error)) Debug.LogError("[VecnaCurse] Could not keep old Home: " + error);
        else Debug.Log("[VecnaCurse] Old Home scene kept as " + LegacyPath);
        if (AssetDatabase.IsValidFolder("Assets/Save The Hawkins/Scenes/Home"))
            AssetDatabase.MoveAsset("Assets/Save The Hawkins/Scenes/Home", "Assets/Save The Hawkins/Scenes/Home_Legacy");
    }

    // ---------- Materials ----------

    static Material Lit(string name, Color colour) => RK.ColourMaterial("VC_Lab_" + name, colour, RK.SimpleLit, MaterialFolder);
    static Material Glow(string name, Color colour) => RK.ColourMaterial("VC_Lab_" + name, colour, RK.Unlit, MaterialFolder);

    static Material Transparent(string name, Color colour, Texture texture = null)
    {
        Material m = Glow(name, colour);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        if (texture != null) m.SetTexture("_BaseMap", texture);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Merged shell ----------

    static void Box(Material m, Vector3 centre, Vector3 size, Vector3 euler = default)
    {
        BoxM(m, Matrix4x4.TRS(centre, Quaternion.Euler(euler), size));
    }

    static void BoxM(Material m, Matrix4x4 matrix)
    {
        if (!parts.TryGetValue(m, out List<CombineInstance> list)) parts[m] = list = new List<CombineInstance>();
        list.Add(new CombineInstance { mesh = cube, transform = matrix });
    }

    /// <summary>Box from min and max corners.</summary>
    static void Span(Material m, Vector3 min, Vector3 max) => Box(m, (min + max) * 0.5f, max - min);

    static void BuildBooth()
    {
        Material floor = Lit("BoothFloor", new Color(0.16f, 0.17f, 0.17f));
        Material wall = Lit("BoothWall", new Color(0.36f, 0.37f, 0.34f));
        Material trim = Lit("Trim", new Color(0.12f, 0.12f, 0.13f));
        Material ceiling = Lit("Ceiling", new Color(0.22f, 0.22f, 0.22f));

        Span(floor, new Vector3(-BoothHalf, -0.1f, BoothBack), new Vector3(BoothHalf, 0f, BoothFront + 0.2f));
        Span(ceiling, new Vector3(-BoothHalf, BoothTop, BoothBack), new Vector3(BoothHalf, BoothTop + 0.1f, BoothFront + 0.2f));
        Span(wall, new Vector3(-BoothHalf, 0f, BoothBack - 0.15f), new Vector3(BoothHalf, BoothTop, BoothBack));
        Span(wall, new Vector3(-BoothHalf - 0.15f, 0f, BoothBack), new Vector3(-BoothHalf, BoothTop, BoothFront + 0.2f));
        Span(wall, new Vector3(BoothHalf, 0f, BoothBack), new Vector3(BoothHalf + 0.15f, BoothTop, BoothFront + 0.2f));
        // Front: wall under the sill, header above the glass, thin frames between the panes.
        Span(wall, new Vector3(-BoothHalf, HallFloor, BoothFront), new Vector3(BoothHalf, Sill, BoothFront + 0.2f));
        Span(wall, new Vector3(-BoothHalf, Lintel, BoothFront), new Vector3(BoothHalf, BoothTop, BoothFront + 0.2f));
        foreach (float x in new[] { -BoothHalf + 0.04f, -1.6f, 1.6f, BoothHalf - 0.04f })
            Span(trim, new Vector3(x - 0.05f, Sill, BoothFront + 0.05f), new Vector3(x + 0.05f, Lintel, BoothFront + 0.15f));
        Span(trim, new Vector3(-BoothHalf, Sill - 0.05f, BoothFront - 0.05f), new Vector3(BoothHalf, Sill, BoothFront + 0.2f));
        // Skirting and a dark stain band along the walls.
        Span(trim, new Vector3(-BoothHalf, 0f, BoothBack), new Vector3(BoothHalf, 0.12f, BoothBack + 0.02f));
        Span(trim, new Vector3(-BoothHalf, 0f, BoothBack), new Vector3(-BoothHalf + 0.02f, 0.12f, BoothFront));
        Span(trim, new Vector3(BoothHalf - 0.02f, 0f, BoothBack), new Vector3(BoothHalf, 0.12f, BoothFront));
        // Back door and its frame.
        Span(trim, new Vector3(-0.55f, 0f, BoothBack), new Vector3(0.55f, 2.15f, BoothBack + 0.04f));
        Span(Lit("Door", new Color(0.2f, 0.24f, 0.22f)), new Vector3(-0.47f, 0f, BoothBack), new Vector3(0.47f, 2.08f, BoothBack + 0.06f));
        Span(Glow("ExitSign", new Color(0.8f, 0.08f, 0.05f)), new Vector3(-0.22f, 2.22f, BoothBack + 0.02f), new Vector3(0.22f, 2.38f, BoothBack + 0.08f));

        // Control desk across the window.
        Material desk = Lit("Desk", new Color(0.28f, 0.27f, 0.24f));
        Span(desk, new Vector3(-2.7f, 0.78f, 1.7f), new Vector3(2.7f, 0.84f, 2.38f));
        Span(trim, new Vector3(-2.7f, 0f, 2.25f), new Vector3(2.7f, 0.78f, 2.38f));
        Span(desk, new Vector3(-2.7f, 0.84f, 2.1f), new Vector3(2.7f, 0.98f, 2.38f));
        // Knobs and switches along the back of the desk.
        Material knob = Lit("Knob", new Color(0.06f, 0.06f, 0.06f));
        for (float x = -2.5f; x <= 2.5f; x += 0.18f)
            if (Mathf.Abs(x) > 0.5f) Box(knob, new Vector3(x, 1.0f, 2.2f), new Vector3(0.04f, 0.04f, 0.04f));
    }

    static void BuildHall()
    {
        Material floor = Lit("HallFloor", new Color(0.2f, 0.2f, 0.2f));
        Material wall = Lit("HallWall", new Color(0.33f, 0.33f, 0.31f));
        Material seam = Lit("Seam", new Color(0.16f, 0.16f, 0.16f));
        Material stain = Lit("Stain", new Color(0.13f, 0.11f, 0.1f));
        Material beam = Lit("Beam", new Color(0.14f, 0.14f, 0.15f));

        Span(floor, new Vector3(-HallHalf, HallFloor - 0.2f, HallNear), new Vector3(HallHalf, HallFloor, HallFar));
        Span(wall, new Vector3(-HallHalf, HallFloor, HallFar), new Vector3(HallHalf, HallTop, HallFar + 0.3f));
        Span(wall, new Vector3(-HallHalf - 0.3f, HallFloor, HallNear), new Vector3(-HallHalf, HallTop, HallFar));
        Span(wall, new Vector3(HallHalf, HallFloor, HallNear), new Vector3(HallHalf + 0.3f, HallTop, HallFar));
        // Near wall around the booth opening.
        Span(wall, new Vector3(-HallHalf, HallFloor, HallNear - 0.3f), new Vector3(-BoothHalf - 0.15f, HallTop, HallNear));
        Span(wall, new Vector3(BoothHalf + 0.15f, HallFloor, HallNear - 0.3f), new Vector3(HallHalf, HallTop, HallNear));
        Span(wall, new Vector3(-BoothHalf - 0.15f, BoothTop + 0.1f, HallNear - 0.3f), new Vector3(BoothHalf + 0.15f, HallTop, HallNear));
        Span(Lit("HallCeiling", new Color(0.12f, 0.12f, 0.12f)), new Vector3(-HallHalf, HallTop, HallNear), new Vector3(HallHalf, HallTop + 0.3f, HallFar));

        // Panel seams every 2.5 m and a dark damp band near the floor.
        for (float x = -HallHalf + 2.5f; x < HallHalf; x += 2.5f)
            Span(seam, new Vector3(x - 0.03f, HallFloor, HallFar - 0.02f), new Vector3(x + 0.03f, HallTop, HallFar));
        for (float z = HallNear + 2.5f; z < HallFar; z += 2.5f)
        {
            Span(seam, new Vector3(-HallHalf, HallFloor, z - 0.03f), new Vector3(-HallHalf + 0.02f, HallTop, z + 0.03f));
            Span(seam, new Vector3(HallHalf - 0.02f, HallFloor, z - 0.03f), new Vector3(HallHalf, HallTop, z + 0.03f));
        }
        Span(stain, new Vector3(-HallHalf, HallFloor, HallFar - 0.03f), new Vector3(HallHalf, HallFloor + 0.9f, HallFar));
        Span(stain, new Vector3(-HallHalf, HallFloor, HallNear), new Vector3(-HallHalf + 0.03f, HallFloor + 0.9f, HallFar));
        Span(stain, new Vector3(HallHalf - 0.03f, HallFloor, HallNear), new Vector3(HallHalf, HallFloor + 0.9f, HallFar));
        // Floor grid lines.
        for (float x = -8f; x <= 8f; x += 4f)
            Span(seam, new Vector3(x - 0.02f, HallFloor, HallNear), new Vector3(x + 0.02f, HallFloor + 0.005f, HallFar));
        // Ceiling beams.
        for (float z = HallNear + 1.5f; z < HallFar; z += 3f)
            Span(beam, new Vector3(-HallHalf, HallTop - 0.5f, z - 0.15f), new Vector3(HallHalf, HallTop, z + 0.15f));
    }

    static void BuildProps()
    {
        var rng = new System.Random(1983);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        Material metal = Lit("ChairMetal", new Color(0.1f, 0.1f, 0.11f));
        Material seat = Lit("ChairSeat", new Color(0.22f, 0.1f, 0.08f));
        // Overturned chair on the booth floor, and one pushed back from the desk.
        Chair(Matrix4x4.TRS(new Vector3(-1.0f, 0.24f, 0.2f), Quaternion.Euler(0f, 35f, 90f), Vector3.one), metal, seat);
        Chair(Matrix4x4.TRS(new Vector3(2.6f, 0f, 0.3f), Quaternion.Euler(0f, 200f, 0f), Vector3.one), metal, seat);

        // Papers on the floors and the desk.
        Material paper = Lit("Paper", new Color(0.62f, 0.6f, 0.53f));
        for (int i = 0; i < 26; i++)
        {
            Vector3 p = new Vector3(R(-2.7f, 2.7f), 0.003f, R(-2.2f, 1.6f));
            if (new Vector2(p.x, p.z - 0.2f).magnitude < 0.6f) continue;
            Box(paper, p, new Vector3(0.21f, 0.002f, 0.29f), new Vector3(R(-2f, 2f), R(0f, 360f), 0f));
        }
        for (int i = 0; i < 6; i++)
            Box(paper, new Vector3(R(-2.4f, 2.4f), 0.843f, R(1.75f, 2.05f)), new Vector3(0.21f, 0.002f, 0.29f), new Vector3(0f, R(0f, 360f), 0f));
        for (int i = 0; i < 22; i++)
            Box(paper, new Vector3(R(-7f, 7f), HallFloor + 0.003f, R(4f, 13f)), new Vector3(0.21f, 0.002f, 0.29f), new Vector3(0f, R(0f, 360f), 0f));

        // Crates, a fallen cabinet and broken concrete near the gate.
        Material crate = Lit("Crate", new Color(0.24f, 0.25f, 0.18f));
        foreach (Vector4 c in new[] { new Vector4(-7.5f, 8.5f, 1.2f, 10f), new Vector4(-6.2f, 9.2f, 1f, -20f), new Vector4(-7.2f, 9.6f, 0.8f, 40f), new Vector4(7f, 6f, 1.2f, 5f), new Vector4(6.4f, 7.3f, 0.9f, 30f) })
            Box(crate, new Vector3(c.x, HallFloor + c.z * 0.5f, c.y), Vector3.one * c.z, new Vector3(0f, c.w, 0f));
        Box(Lit("Cabinet", new Color(0.3f, 0.32f, 0.33f)), new Vector3(4.5f, HallFloor + 0.3f, 11.5f), new Vector3(0.9f, 0.6f, 2f), new Vector3(0f, 25f, 0f));
        Material rubble = Lit("Rubble", new Color(0.26f, 0.25f, 0.24f));
        for (int i = 0; i < 28; i++)
        {
            float s = R(0.12f, 0.5f);
            Box(rubble, new Vector3(R(-3.5f, 3.5f), HallFloor + s * 0.3f, R(13.2f, 15.7f)), new Vector3(s, s * 0.6f, s * R(0.7f, 1.3f)), new Vector3(R(-20f, 20f), R(0f, 360f), R(-20f, 20f)));
        }
        // Cables snaking across the floor from the walls toward the gate.
        Material cable = Lit("Cable", new Color(0.04f, 0.04f, 0.04f));
        foreach (float x0 in new[] { -9.8f, 9.8f })
        {
            Vector3 a = new Vector3(x0, HallFloor + 0.03f, 6f);
            for (int k = 0; k < 6; k++)
            {
                Vector3 b = Vector3.Lerp(new Vector3(x0, HallFloor + 0.03f, 6f), new Vector3(x0 * 0.2f, HallFloor + 0.03f, 14.5f), (k + 1) / 6f) + new Vector3(0f, 0f, R(-0.6f, 0.6f));
                Box(cable, (a + b) * 0.5f, new Vector3(0.05f, 0.05f, Vector3.Distance(a, b)), Quaternion.LookRotation(b - a).eulerAngles);
                a = b;
            }
        }
    }

    static void Chair(Matrix4x4 place, Material metal, Material seat)
    {
        void Part(Material m, Vector3 c, Vector3 s) => BoxM(m, place * Matrix4x4.TRS(c, Quaternion.identity, s));
        Part(seat, new Vector3(0f, 0.46f, 0f), new Vector3(0.46f, 0.06f, 0.44f));
        Part(seat, new Vector3(0f, 0.78f, -0.2f), new Vector3(0.44f, 0.4f, 0.05f));
        Part(metal, new Vector3(0f, 0.22f, 0f), new Vector3(0.05f, 0.44f, 0.05f));
        Part(metal, new Vector3(0f, 0.03f, 0f), new Vector3(0.6f, 0.04f, 0.06f));
        Part(metal, new Vector3(0f, 0.03f, 0f), new Vector3(0.06f, 0.04f, 0.6f));
    }

    // ---------- Separate renderers ----------

    static MeshRenderer Piece(Transform parent, string name, Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetLocalPositionAndRotation(position, rotation);
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    static MeshRenderer Quad(Transform parent, string name, Vector3 position, Quaternion rotation, Vector2 size, Material material)
        => Piece(parent, name, Resources.GetBuiltinResource<Mesh>("Quad.fbx"), position, rotation, new Vector3(size.x, size.y, 1f), material);

    static void AddGlassCrack(Transform root)
    {
        // No full glass pane: a tinted quad over the whole view washed the hall out grey.
        // The crack lines alone read as glass. A crack spreading from one corner of the centre pane.
        Material crack = Transparent("Crack", new Color(0.9f, 0.92f, 0.95f, 0.16f));
        var rng = new System.Random(6);
        Transform group = RK.Group(root, "VC_Lab_Crack");
        for (int line = 0; line < 7; line++)
        {
            Vector3 p = new Vector3(1.9f, 2.25f, BoothFront + 0.09f);
            float angle = 180f + line * 22f + (float)rng.NextDouble() * 12f;
            for (int k = 0; k < 4; k++)
            {
                float len = 0.08f + (float)rng.NextDouble() * 0.14f;
                angle += (float)rng.NextDouble() * 30f - 15f;
                Vector3 d = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
                Quad(group, "Crack", p + d * len * 0.5f, Quaternion.Euler(0f, 0f, angle), new Vector2(len, 0.004f), crack);
                p += d * len;
            }
        }
    }

    static void AddMonitors(Transform root)
    {
        Transform group = RK.Group(root, "VC_Lab_Monitors");
        Material casing = Lit("Monitor", new Color(0.55f, 0.53f, 0.47f));
        Material green = Glow("ScreenGreen", new Color(0.02f, 0.1f, 0.05f));
        Material red = Glow("ScreenRed", new Color(0.35f, 0.02f, 0.01f));
        Material scan = Transparent("Scanlines", Color.white, MakeTexture("VC_Home_Scanlines", 8, 64, (x, y) =>
            new Color(0f, 0f, 0f, y % 4 < 2 ? 0.55f : 0f), false));
        scan.SetTextureScale("_BaseMap", new Vector2(1f, 2f));
        Material terminal = TextMaterial(crtFont, "VC_Lab_TextTerminal", new Color(0.35f, 1f, 0.45f), new Color(0.1f, 1f, 0.3f, 0.5f), null);
        Material alarmText = TextMaterial(crtFont, "VC_Lab_TextAlarm", new Color(1f, 0.85f, 0.8f), new Color(1f, 0.1f, 0.05f, 0.7f), null);

        // Terminal readouts. All wording is generic lab jargon.
        string[] screens =
        {
            "GATE FIELD\n<size=75%>FLUX  9.81 >>\nSEAL  <color=#FF5040>FAIL</color>\nTEMP  -41 C</size>",
            "SUBJECT LINK\n<size=75%>SIGNAL  LOST\nT+ 03:14:07\n> RETRY_</size>",
            "CONTAINMENT\nBREACH",
            "CORE POWER\n<size=75%>[########--]\nOUTPUT  87%\nRELAY 4  OK</size>",
        };
        float[] xs = { -2.25f, -1.5f, 1.5f, 2.25f };
        for (int i = 0; i < xs.Length; i++)
        {
            Vector3 p = new Vector3(xs[i], 1.0f, 1.95f);
            Quaternion yaw = Quaternion.Euler(0f, xs[i] * -6f, 0f);
            bool alarm = i == 2;
            Piece(group, "Casing" + i, cube, p, yaw, new Vector3(0.42f, 0.32f, 0.36f), casing);
            MeshRenderer screen = Quad(group, "Screen" + i, p + yaw * new Vector3(0f, 0.01f, -0.181f), yaw, new Vector2(0.32f, 0.23f), alarm ? red : green);
            Quad(group, "Scan" + i, p + yaw * new Vector3(0f, 0.01f, -0.186f), yaw, new Vector2(0.32f, 0.23f), scan);
            TextMeshPro text = WorldText(group, "Text" + i, crtFont, alarm ? alarmText : terminal, screens[i], alarm ? 0.62f : 0.42f,
                p + yaw * new Vector3(0f, 0.01f, -0.184f), yaw, new Vector2(0.29f, 0.21f));
            text.alignment = alarm ? TextAlignmentOptions.Center : TextAlignmentOptions.TopLeft;
            text.lineSpacing = alarm ? -20f : -10f;
            if (alarm)
            {
                var blink = screen.gameObject.AddComponent<VCBlink>();
                var so = new SerializedObject(blink);
                SetArray(so.FindProperty("targets"), new List<Object> { text.GetComponent<MeshRenderer>() });
                so.FindProperty("onSeconds").floatValue = 0.7f;
                so.FindProperty("offSeconds").floatValue = 0.35f;
                so.FindProperty("randomPhase").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                RK.AddFlicker(group.gameObject, new List<Renderer> { screen }, EmissiveFlicker.Pattern.Pulse, 0.4f);
            }
        }
    }

    static void AddFluorescents(Transform root)
    {
        Transform group = RK.Group(root, "VC_Lab_Tubes");
        Material housing = Lit("TubeHousing", new Color(0.2f, 0.2f, 0.2f));
        Material tube = Glow("Tube", new Color(0.85f, 0.92f, 0.95f));
        Material dead = Lit("TubeDead", new Color(0.3f, 0.3f, 0.3f));
        Material pool = RK.PoolMaterial("VC_Lab_TubePool", new Color(0.16f, 0.18f, 0.2f));
        int n = 0;
        foreach (float z in new[] { 5.5f, 9.5f, 13.5f })
        {
            foreach (float x in new[] { -5.5f, 0f, 5.5f })
            {
                bool isDead = n == 4 || n == 6;
                bool flicker = n == 1 || n == 5 || n == 8;
                bool hanging = n == 3;
                Vector3 p = new Vector3(x, HallTop - 1.4f, z);
                Quaternion tilt = hanging ? Quaternion.Euler(0f, 0f, 28f) : Quaternion.identity;
                Transform fixture = RK.Group(group, "Fixture" + n);
                fixture.SetLocalPositionAndRotation(p, tilt);
                Piece(fixture, "Housing", cube, Vector3.zero, Quaternion.identity, new Vector3(1.5f, 0.1f, 0.32f), housing);
                Piece(fixture, "Chain", cube, new Vector3(-0.6f, 0.7f, 0f), Quaternion.identity, new Vector3(0.02f, 1.4f, 0.02f), housing);
                if (!hanging) Piece(fixture, "Chain2", cube, new Vector3(0.6f, 0.7f, 0f), Quaternion.identity, new Vector3(0.02f, 1.4f, 0.02f), housing);
                var glows = new List<Renderer>
                {
                    Piece(fixture, "TubeA", cube, new Vector3(0f, -0.07f, -0.07f), Quaternion.identity, new Vector3(1.4f, 0.04f, 0.04f), isDead ? dead : tube),
                    Piece(fixture, "TubeB", cube, new Vector3(0f, -0.07f, 0.07f), Quaternion.identity, new Vector3(1.4f, 0.04f, 0.04f), isDead ? dead : tube),
                };
                if (isDead) { n++; continue; }
                glows.Add(RK.AddPool(group, "Pool" + n, new Vector3(x, HallFloor + 0.02f, z), 4.5f, pool));
                if (flicker) RK.AddFlicker(fixture.gameObject, glows, EmissiveFlicker.Pattern.Flicker, 0.05f);
                n++;
            }
        }
        // One tube in the booth, buzzing and flickering now and then.
        Transform booth = RK.Group(group, "BoothFixture");
        booth.localPosition = new Vector3(0f, BoothTop - 0.06f, 0.6f);
        Piece(booth, "Housing", cube, Vector3.zero, Quaternion.identity, new Vector3(1.3f, 0.08f, 0.3f), housing);
        var boothGlows = new List<Renderer>
        {
            Piece(booth, "Tube", cube, new Vector3(0f, -0.06f, 0f), Quaternion.identity, new Vector3(1.2f, 0.035f, 0.035f), tube),
            RK.AddPool(group, "BoothPool", new Vector3(0f, 0.015f, 0.6f), 3.2f, RK.PoolMaterial("VC_Lab_BoothPool", new Color(0.13f, 0.14f, 0.15f))),
        };
        RK.AddFlicker(booth.gameObject, boothGlows, EmissiveFlicker.Pattern.Flicker, 0.15f);
        AudioSource buzz = IB.AudioChild(booth, "Buzz");
        buzz.clip = IB.LoadClip("VC_Intro_Buzz.wav");
        buzz.loop = true;
        buzz.playOnAwake = true;
        buzz.volume = 0.08f;
        buzz.spatialBlend = 1f;
    }

    static void AddSirens(Transform root)
    {
        Material casing = Lit("SirenBase", new Color(0.12f, 0.12f, 0.12f));
        Material bulb = Glow("SirenBulb", new Color(1f, 0.12f, 0.06f));
        Material beam = RK.PoolMaterial("VC_Lab_SirenBeam", new Color(0.55f, 0.06f, 0.03f));
        Material sweep = RK.PoolMaterial("VC_Lab_SirenSweep", new Color(0.3f, 0.03f, 0.02f));
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 p = new Vector3(side * (HallHalf - 0.25f), 4.6f, side < 0 ? 9f : 11f);
            Transform siren = RK.Group(root, side < 0 ? "VC_Lab_SirenLeft" : "VC_Lab_SirenRight");
            siren.localPosition = p;
            Piece(siren, "Base", cube, new Vector3(side * 0.12f, 0f, 0f), Quaternion.identity, new Vector3(0.25f, 0.35f, 0.35f), casing);
            Piece(siren, "Bulb", Resources.GetBuiltinResource<Mesh>("Sphere.fbx"), new Vector3(0f, 0.2f, 0f), Quaternion.identity, new Vector3(0.24f, 0.3f, 0.24f), bulb);
            Transform pivot = RK.Group(siren, "Pivot");
            pivot.localPosition = new Vector3(0f, 0.2f, 0f);
            pivot.localRotation = Quaternion.Euler(0f, side < 0 ? 0f : 90f, 0f);
            var spin = pivot.gameObject.AddComponent<VCSpin>();
            var so = new SerializedObject(spin);
            so.FindProperty("degreesPerSecond").floatValue = side < 0 ? 140f : -120f;
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach (float dir in new[] { 1f, -1f })
            {
                Vector3 c = new Vector3(0f, 0f, dir * 3f);
                Quad(pivot, "BeamFlat", c, Quaternion.Euler(90f, 0f, 0f), new Vector2(1.2f, 6.5f), beam);
                Quad(pivot, "BeamUp", c, Quaternion.Euler(0f, 90f, 0f), new Vector2(6.5f, 1.2f), beam);
                RK.AddPool(pivot, "FloorSweep", new Vector3(0f, HallFloor - p.y - 0.2f + 0.03f, dir * 5f), 3.5f, sweep);
            }
        }
    }

    static void AddSign(Transform root)
    {
        // Worn stencilled paint on the right wall over a hazard band. Generic wording only.
        Material paint = TextMaterial(stencilFont, "VC_Lab_TextPaint", new Color(0.85f, 0.65f, 0.15f, 0.85f), Color.clear, Grunge());
        Quaternion faceIn = Quaternion.Euler(0f, 90f, 0f);
        TextMeshPro sign = WorldText(root, "VC_Lab_Sign", stencilFont, paint, "TEST CHAMBER 4\n<size=45%>AUTHORISED PERSONNEL ONLY</size>", 7f,
            new Vector3(HallHalf - 0.03f, 3.2f, 7.5f), faceIn, new Vector2(8f, 2.4f));
        sign.characterSpacing = 6f;
        sign.alignment = TextAlignmentOptions.Center;
        Quad(root, "VC_Lab_SignStripe", new Vector3(HallHalf - 0.03f, 1.6f, 7.5f), faceIn, new Vector2(7f, 0.35f), HazardMaterial(new Vector2(14f, 1f)));

        // Warning placard on the gate frame: white board, red header.
        Transform placard = RK.Group(root, "VC_Lab_Placard");
        placard.localPosition = new Vector3(-4.7f, -1.0f, HallFar - 0.04f);
        Piece(placard, "Board", cube, Vector3.zero, Quaternion.identity, new Vector3(1.4f, 1f, 0.04f), Lit("PlacardBoard", new Color(0.06f, 0.06f, 0.06f)));
        Piece(placard, "Header", cube, new Vector3(0f, 0.32f, -0.005f), Quaternion.identity, new Vector3(1.36f, 0.3f, 0.04f), Lit("PlacardRed", new Color(0.55f, 0.05f, 0.04f)));
        Material white = TextMaterial(stencilFont, "VC_Lab_TextPlacardWhite", new Color(0.95f, 0.92f, 0.88f), Color.clear, Grunge());
        Material black = TextMaterial(stencilFont, "VC_Lab_TextPlacardBody", new Color(0.95f, 0.75f, 0.2f), Color.clear, Grunge());
        WorldText(placard, "HeaderText", stencilFont, white, "DANGER", 2.2f, new Vector3(0f, 0.32f, -0.03f), Quaternion.identity, new Vector2(1.3f, 0.3f)).alignment = TextAlignmentOptions.Center;
        WorldText(placard, "BodyText", stencilFont, black, "HIGH ENERGY FIELD\n<size=70%>DO NOT CROSS LINE</size>", 1.3f, new Vector3(0f, -0.15f, -0.03f), Quaternion.identity, new Vector2(1.3f, 0.6f)).alignment = TextAlignmentOptions.Center;
        // Hazard line on the floor in front of the gate.
        Quad(root, "VC_Lab_FloorStripe", new Vector3(0f, HallFloor + 0.01f, 12.2f), Quaternion.Euler(90f, 0f, 0f), new Vector2(9f, 0.4f), HazardMaterial(new Vector2(18f, 1f)));
    }

    // ---------- Text and textures ----------

    static TextMeshPro WorldText(Transform parent, string name, TMP_FontAsset font, Material material, string content, float size,
        Vector3 position, Quaternion rotation, Vector2 box)
    {
        var text = new GameObject(name).AddComponent<TextMeshPro>();
        text.transform.SetParent(parent, false);
        text.transform.SetLocalPositionAndRotation(position, rotation);
        text.rectTransform.sizeDelta = box;
        if (font != null) text.font = font;
        if (material != null) text.fontSharedMaterial = material;
        text.fontSize = size;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.color = Color.white;
        text.text = content;
        text.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return text;
    }

    /// <summary>A saved copy of the font's material with a face colour, optional glow and optional face texture.</summary>
    static Material TextMaterial(TMP_FontAsset font, string name, Color face, Color glow, Texture faceTexture)
    {
        if (font == null) return null;
        string path = $"{MaterialFolder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(font.material); AssetDatabase.CreateAsset(m, path); }
        else { m.shader = font.material.shader; m.CopyPropertiesFromMaterial(font.material); }
        m.SetColor(ShaderUtilities.ID_FaceColor, face);
        if (glow.a > 0f)
        {
            m.EnableKeyword(ShaderUtilities.Keyword_Glow);
            m.SetColor(ShaderUtilities.ID_GlowColor, glow);
            m.SetFloat(ShaderUtilities.ID_GlowOuter, 0.35f);
            m.SetFloat(ShaderUtilities.ID_GlowPower, 1f);
        }
        if (faceTexture != null)
        {
            m.SetTexture(ShaderUtilities.ID_FaceTex, faceTexture);
            m.SetTextureScale(ShaderUtilities.ID_FaceTex, new Vector2(3f, 3f));
        }
        ShaderUtilities.UpdateShaderRatios(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Makes (once) a static TMP font asset with the printable ASCII set from a bundled OFL font.</summary>
    static TMP_FontAsset MakeFont(string ttf, string name)
    {
        string path = $"{FontFolder}/{name} SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (existing != null) return existing;
        var source = AssetDatabase.LoadAssetAtPath<Font>($"{FontFolder}/{ttf}");
        if (source == null) { Debug.LogError($"[VecnaCurse] Font missing: {FontFolder}/{ttf}"); return null; }
        TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 64, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, false);
        font.name = name + " SDF";
        AssetDatabase.CreateAsset(font, path);
        var chars = new System.Text.StringBuilder();
        for (char c = ' '; c <= '~'; c++) chars.Append(c);
        font.TryAddCharacters(chars.ToString(), out string missing);
        font.atlasTextures[0].name = name + " Atlas";
        AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
        font.material.name = name + " Material";
        AssetDatabase.AddObjectToAsset(font.material, font);
        font.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
    }

    /// <summary>Writes a generated texture to a PNG asset and returns it.</summary>
    static Texture2D MakeTexture(string name, int w, int h, System.Func<int, int, Color> pixel, bool repeat = true)
    {
        string assetPath = $"{TextureFolder}/{name}.png";
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, pixel(x, y));
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), assetPath), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
        importer.alphaIsTransparency = true;
        importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        if (!repeat)
        {
            // UI and decal textures: thin ink lines do not survive block compression or resizing.
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
        }
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    /// <summary>Worn paint: mostly white with flaked-off dark patches and fine grain.</summary>
    static Texture2D Grunge() => MakeTexture("VC_Home_Grunge", 128, 128, (x, y) =>
    {
        float u = x / 128f, v = y / 128f;
        float flake = Mathf.PerlinNoise(u * 9f + 3f, v * 9f + 7f) * 0.7f + Mathf.PerlinNoise(u * 31f, v * 31f) * 0.3f;
        float g = Mathf.Lerp(0.15f, 1f, Mathf.SmoothStep(0.32f, 0.5f, flake)) * (0.85f + 0.15f * Mathf.PerlinNoise(u * 80f, v * 80f));
        return new Color(g, g, g, 1f);
    });

    static Material HazardMaterial(Vector2 tiling)
    {
        Texture2D stripes = MakeTexture("VC_Home_Hazard", 64, 64, (x, y) =>
        {
            bool yellow = ((x + y) / 16) % 2 == 0;
            float wear = 0.75f + 0.25f * Mathf.PerlinNoise(x * 0.2f, y * 0.2f);
            Color c = yellow ? new Color(0.75f, 0.58f, 0.08f) : new Color(0.06f, 0.06f, 0.05f);
            return c * wear;
        });
        Material m = Lit("Hazard", Color.white);
        m.SetTexture("_BaseMap", stripes);
        m.SetTextureScale("_BaseMap", tiling);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Frozen scientists ----------
    // Two lab staff in hazmat suits (the owner's imported model), caught mid-task when the gate opened and
    // frozen in place: vines creep up their legs and spores drift around them. The model is unrigged, so
    // VecnaCurseHazmatPoser bakes each pose by bending the mesh around estimated joints.

    static Matrix4x4 figure;

    static void FBox(Material m, Vector3 c, Vector3 size, Vector3 euler = default)
        => Add(m, cube, figure * Matrix4x4.TRS(c, Quaternion.Euler(euler), size));

    static void Add(Material m, Mesh mesh, Matrix4x4 matrix)
    {
        if (!parts.TryGetValue(m, out List<CombineInstance> list)) parts[m] = list = new List<CombineInstance>();
        list.Add(new CombineInstance { mesh = mesh, transform = matrix });
    }

    struct LegPose { public Vector3 hip, lKnee, lFoot, rKnee, rFoot; }

    static void AddScientists(Transform root)
    {
        // Left: standing, head over a clipboard held in both hands, writing. Turned toward the player.
        var writer = new VecnaCurseHazmatPoser.Pose
        {
            leanDegrees = 6f,
            left = new VecnaCurseHazmatPoser.ArmPose { upper = new Vector3(-0.2f, -0.92f, 0.25f), forearm = new Vector3(0.45f, 0.2f, 0.87f) },
            right = new VecnaCurseHazmatPoser.ArmPose { upper = new Vector3(0.2f, -0.92f, 0.2f), forearm = new Vector3(-0.5f, 0.3f, 0.81f) },
        };
        // Right: leaning over the desk, left hand flat on it, right hand reaching to the console knobs.
        var operatorPose = new VecnaCurseHazmatPoser.Pose
        {
            leanDegrees = 22f,
            left = new VecnaCurseHazmatPoser.ArmPose { upper = new Vector3(-0.15f, -0.75f, 0.64f), forearm = new Vector3(0.05f, -0.7f, 0.71f) },
            right = new VecnaCurseHazmatPoser.ArmPose { upper = new Vector3(0.1f, -0.6f, 0.8f), forearm = new Vector3(-0.1f, -0.3f, 0.95f) },
        };
        PlaceScientist(root, "VC_Lab_ScientistWriter", new Vector3(-2.2f, 0f, 1.05f), 125f, writer, true);
        PlaceScientist(root, "VC_Lab_ScientistOperator", new Vector3(1.88f, 0f, 1.2f), 0f, operatorPose, false);
    }

    static void PlaceScientist(Transform root, string name, Vector3 position, float yaw, VecnaCurseHazmatPoser.Pose pose, bool writer)
    {
        VecnaCurseHazmatPoser.Result r = VecnaCurseHazmatPoser.Bake(pose, $"{MeshFolder}/{name}_Mesh.asset");
        if (r == null) return;
        Transform group = RK.Group(root, name);
        group.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        var body = new GameObject("Body");
        body.transform.SetParent(group, false);
        body.AddComponent<MeshFilter>().sharedMesh = r.mesh;
        var renderer = body.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = r.materials;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Debug.Log($"[VecnaCurse] {name}: hands {r.leftHand} {r.rightHand}.");

        if (writer)
        {
            // Clipboard with a page held between the hands, and a pen in the right hand.
            var saved = parts;
            parts = new Dictionary<Material, List<CombineInstance>>();
            figure = Matrix4x4.identity;
            Material dark = Lit("SciDark", new Color(0.06f, 0.06f, 0.06f));
            // The gloves are open with palms facing each other, so the clipboard is held by its sides:
            // sized to span palm to palm, tipped up toward the face. The pen comes out of the right glove onto the page.
            Vector3 across = r.rightHand - r.leftHand;
            float width = Mathf.Clamp(across.magnitude - 0.02f, 0.2f, 0.34f);
            Quaternion q = Quaternion.FromToRotation(Vector3.right, across.normalized) * Quaternion.Euler(-58f, 0f, 0f);
            Vector3 tilt = q.eulerAngles;
            Vector3 clip = (r.leftHand + r.rightHand) * 0.5f + q * new Vector3(0f, 0.04f, 0f);
            FBox(Lit("SciBoard", new Color(0.35f, 0.24f, 0.14f)), clip, new Vector3(width, 0.31f, 0.012f), tilt);
            FBox(Lit("Paper", new Color(0.62f, 0.6f, 0.53f)), clip + q * new Vector3(0f, -0.01f, -0.008f), new Vector3(width - 0.03f, 0.27f, 0.003f), tilt);
            FBox(dark, clip + q * new Vector3(0f, 0.14f, -0.012f), new Vector3(0.08f, 0.03f, 0.01f), tilt);
            Vector3 penTip = clip + q * new Vector3(width * 0.15f, 0.02f, -0.012f);
            Vector3 penDir = (r.rightHand + Vector3.up * 0.03f - penTip).normalized;
            FBox(dark, penTip + penDir * 0.075f, new Vector3(0.011f, 0.011f, 0.15f), Quaternion.LookRotation(penDir).eulerAngles);
            RK.WriteCombined(group, parts, MeshFolder, name.Replace("VC_Lab_", "VC_") + "_");
            parts = saved;
        }

        AddLegVines(group, new LegPose { hip = r.hip, lKnee = r.leftKnee, lFoot = r.leftFoot, rKnee = r.rightKnee, rFoot = r.rightFoot });
        Transform air = RK.Group(group, "Spores");
        IB.AddSpores(air);
        var spores = air.GetComponentInChildren<ParticleSystem>();
        spores.transform.localPosition = new Vector3(0f, 1f, 0.1f);
        ParticleSystem.ShapeModule shape = spores.shape;
        shape.scale = new Vector3(1f, 1.8f, 1f);
        ParticleSystem.EmissionModule emission = spores.emission;
        emission.rateOverTime = 3f;
        ParticleSystem.MainModule main = spores.main;
        main.maxParticles = 40;
        main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.03f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
    }

    /// <summary>Thin vines spiralling up both shins from tendrils on the floor.</summary>
    static void AddLegVines(Transform group, LegPose p)
    {
        var rng = new System.Random(group.name.Length * 31);
        var list = new List<CombineInstance>();
        var temp = new List<Mesh>();
        int n = 0;
        foreach (var (knee, foot) in new[] { (p.lKnee, p.lFoot), (p.rKnee, p.rFoot) })
        {
            for (int v = 0; v < 2; v++)
            {
                var path = new List<Vector3>();
                float start = (float)rng.NextDouble() * 360f;
                Vector3 outward = Quaternion.Euler(0f, start + 180f, 0f) * Vector3.forward;
                // Floor tendril leading in.
                for (int k = 3; k >= 1; k--) path.Add(new Vector3(foot.x, 0.02f, foot.z) + outward * (0.12f * k + 0.08f) + Vector3.right * (float)(rng.NextDouble() - 0.5) * 0.05f);
                for (int k = 0; k <= 14; k++)
                {
                    float t = k / 14f;
                    Vector3 axis = Vector3.Lerp(foot, Vector3.Lerp(knee, p.hip, 0.25f), t * (v == 0 ? 1f : 0.7f));
                    float a = (start + t * 540f * (v == 0 ? 1f : -1f)) * Mathf.Deg2Rad;
                    path.Add(axis + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.11f);
                }
                Mesh m = Tube(path, 0.022f, 0.005f, 5);
                temp.Add(m);
                list.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity });
                n++;
            }
        }
        RK.WriteCombined(group, new Dictionary<Material, List<CombineInstance>> { { Lit("Vine", new Color(0.13f, 0.035f, 0.04f)), list } }, MeshFolder,
            group.name.Replace("VC_Lab_", "VC_") + "_");
        foreach (Mesh m in temp) Object.DestroyImmediate(m);
    }

    // ---------- Gate machines ----------
    // Original heavy equipment, in the spirit of an 80s lab rig: a truss frame that holds the tear with
    // emitter arms, two containment towers with glowing coils, heavy pipes, control cabinets and a gantry crane.

    const float FrameX = 3.1f, TowerX = 6.3f, TowerZ = 13.4f, TowerTop = 3.6f;
    static readonly float FrameZ = HallFar - 0.7f;
    static readonly float[] EmitterHeights = { -0.6f, 4.4f };
    static readonly float[] CabinetZs = { 11.4f, 12.7f, 14.0f, 15.3f };

    // The built-in cylinder resource is 2 m tall and 2 m across, so both axes are halved.
    static void Cyl(Material m, Vector3 centre, float diameter, float length, Quaternion rotation)
        => BoxCylinder(m, Matrix4x4.TRS(centre, rotation, new Vector3(diameter * 0.5f, length * 0.5f, diameter * 0.5f)));

    static void BoxCylinder(Material m, Matrix4x4 matrix)
    {
        if (!parts.TryGetValue(m, out List<CombineInstance> list)) parts[m] = list = new List<CombineInstance>();
        list.Add(new CombineInstance { mesh = cylinder, transform = matrix });
    }

    static readonly Quaternion AlongX = Quaternion.Euler(0f, 0f, 90f);
    static readonly Quaternion AlongZ = Quaternion.Euler(90f, 0f, 0f);

    static void BuildMachines()
    {
        Material steel = Lit("MachineSteel", new Color(0.36f, 0.38f, 0.38f));
        Material dark = Lit("MachineDark", new Color(0.08f, 0.08f, 0.09f));
        Material rust = Lit("MachineRust", new Color(0.32f, 0.15f, 0.08f));
        Material paint = Lit("MachineYellow", new Color(0.55f, 0.42f, 0.08f));
        Material pipe = Lit("Pipe", new Color(0.36f, 0.34f, 0.31f));
        Material cabinet = Lit("Cabinet", new Color(0.3f, 0.32f, 0.33f));
        float top = HallTop - 0.8f;

        // Truss frame around the tear: two square columns of four posts, rungs and braces, and a top beam.
        foreach (float side in new[] { -1f, 1f })
        {
            float x = side * FrameX;
            foreach (float dx in new[] { -0.35f, 0.35f })
                foreach (float dz in new[] { -0.35f, 0.35f })
                    Span(paint, new Vector3(x + dx - 0.07f, HallFloor, FrameZ + dz - 0.07f), new Vector3(x + dx + 0.07f, top, FrameZ + dz + 0.07f));
            for (float y = HallFloor + 1.2f; y < top; y += 1.2f)
            {
                Box(paint, new Vector3(x, y, FrameZ - 0.35f), new Vector3(0.7f, 0.06f, 0.06f));
                Box(paint, new Vector3(x - side * 0.35f, y, FrameZ), new Vector3(0.06f, 0.06f, 0.7f));
                float a = Mathf.Atan2(0.7f, 1.2f) * Mathf.Rad2Deg * (((int)((y - HallFloor) / 1.2f) % 2 == 0) ? 1f : -1f);
                Box(paint, new Vector3(x, y + 0.6f, FrameZ - 0.35f), new Vector3(0.05f, 1.39f, 0.05f), new Vector3(0f, 0f, a));
                Box(paint, new Vector3(x - side * 0.35f, y + 0.6f, FrameZ), new Vector3(0.05f, 1.39f, 0.05f), new Vector3(a, 0f, 0f));
            }
            Span(dark, new Vector3(x - 0.7f, HallFloor, FrameZ - 0.7f), new Vector3(x + 0.7f, HallFloor + 0.4f, FrameZ + 0.7f));
            // Emitter arms aimed at the tear.
            foreach (float y in EmitterHeights)
            {
                Box(dark, new Vector3(x - side * 0.6f, y, FrameZ - 0.2f), new Vector3(0.5f, 0.7f, 0.7f));
                Cyl(steel, new Vector3(x - side * 1.2f, y, FrameZ - 0.2f), 0.3f, 0.9f, AlongX);
                Cyl(dark, new Vector3(x - side * 1.62f, y, FrameZ - 0.2f), 0.44f, 0.16f, AlongX);
                for (int k = 0; k < 3; k++) Cyl(rust, new Vector3(x - side * (0.95f + k * 0.18f), y, FrameZ - 0.2f), 0.38f, 0.05f, AlongX);
            }
        }
        Span(paint, new Vector3(-FrameX - 0.35f, top, FrameZ - 0.35f), new Vector3(FrameX + 0.35f, top + 0.5f, FrameZ + 0.35f));
        Span(dark, new Vector3(-FrameX + 0.4f, top - 0.25f, FrameZ - 0.2f), new Vector3(FrameX - 0.4f, top, FrameZ + 0.2f));
        Box(dark, new Vector3(0f, top - 0.5f, FrameZ - 0.2f), new Vector3(0.7f, 0.5f, 0.6f));
        Cyl(steel, new Vector3(0f, top - 1.1f, FrameZ - 0.2f), 0.3f, 0.8f, Quaternion.identity);
        Cyl(dark, new Vector3(0f, top - 1.55f, FrameZ - 0.2f), 0.44f, 0.16f, Quaternion.identity);

        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 c = new Vector3(side * TowerX, 0f, TowerZ);
            float bottom = HallFloor + 0.5f;
            // Containment tower: plinth, drum, rusty bands, cap and insulator stack.
            Span(dark, new Vector3(c.x - 1.6f, HallFloor, c.z - 1.6f), new Vector3(c.x + 1.6f, bottom, c.z + 1.6f));
            Cyl(steel, new Vector3(c.x, (bottom + TowerTop) * 0.5f, c.z), 2.4f, TowerTop - bottom, Quaternion.identity);
            for (float y = bottom + 0.7f; y < TowerTop - 0.2f; y += 1.3f)
                Cyl(rust, new Vector3(c.x, y, c.z), 2.56f, 0.2f, Quaternion.identity);
            Cyl(dark, new Vector3(c.x, TowerTop + 0.15f, c.z), 2.1f, 0.3f, Quaternion.identity);
            for (int i = 0; i < 4; i++)
                Cyl(i % 2 == 0 ? dark : rust, new Vector3(c.x, TowerTop + 0.4f + i * 0.22f, c.z), 1.1f - i * 0.18f, 0.12f, Quaternion.identity);
            Cyl(steel, new Vector3(c.x, TowerTop + 1.5f, c.z), 0.2f, 1.2f, Quaternion.identity);
            // Ladder up the outer side.
            float lx = c.x + side * 1.28f;
            foreach (float dz in new[] { -0.22f, 0.22f })
                Span(dark, new Vector3(lx - 0.025f, bottom, c.z + dz - 0.025f), new Vector3(lx + 0.025f, TowerTop + 0.3f, c.z + dz + 0.025f));
            for (float y = bottom + 0.3f; y < TowerTop; y += 0.3f)
                Box(dark, new Vector3(lx, y, c.z), new Vector3(0.03f, 0.03f, 0.44f));
            // Heavy pipe from the tower to the frame: out along x, then along z, with flanges.
            float py = 2.9f, px = side * (FrameX + 0.75f);
            float x0 = c.x - side * 1.2f;
            Cyl(pipe, new Vector3((x0 + px) * 0.5f, py, c.z), 0.5f, Mathf.Abs(px - x0), AlongX);
            Cyl(pipe, new Vector3(px, py, (c.z + FrameZ - 0.35f) * 0.5f), 0.5f, FrameZ - 0.35f - c.z + 0.25f, AlongZ);
            Cyl(dark, new Vector3(px, py, c.z), 0.7f, 0.7f, Quaternion.identity);
            foreach (float f in new[] { 0.3f, 0.7f }) Cyl(dark, new Vector3(Mathf.Lerp(x0, px, f), py, c.z), 0.64f, 0.08f, AlongX);
            // Floor pipes running back into the wall.
            foreach (float dx in new[] { -0.5f, 0.5f })
            {
                float d = dx < 0 ? 0.55f : 0.38f;
                Cyl(pipe, new Vector3(c.x + dx, HallFloor + d * 0.5f + 0.05f, (c.z + 1.2f + HallFar) * 0.5f), d, HallFar - c.z - 1.2f, AlongZ);
            }
            // Control cabinets against the side wall.
            foreach (float z in CabinetZs)
            {
                Box(cabinet, new Vector3(side * (HallHalf - 0.5f), HallFloor + 1.1f, z), new Vector3(0.9f, 2.2f, 1.15f));
                Box(dark, new Vector3(side * (HallHalf - 0.96f), HallFloor + 1.3f, z), new Vector3(0.03f, 1.3f, 0.95f));
                Box(dark, new Vector3(side * (HallHalf - 0.5f), HallFloor + 2.3f, z), new Vector3(0.95f, 0.2f, 1.2f));
            }
        }
        // Gantry crane across the hall, with a hook hanging over the gate area.
        Span(paint, new Vector3(-HallHalf, 6.6f, 11.8f), new Vector3(HallHalf, 7.1f, 12.2f));
        Span(dark, new Vector3(-HallHalf, 7.1f, 11.6f), new Vector3(-HallHalf + 0.8f, 7.5f, 12.4f));
        Span(dark, new Vector3(HallHalf - 0.8f, 7.1f, 11.6f), new Vector3(HallHalf, 7.5f, 12.4f));
        Span(dark, new Vector3(0.9f, 6.3f, 11.6f), new Vector3(2.1f, 6.6f, 12.4f));
        Span(dark, new Vector3(1.48f, 3.0f, 11.98f), new Vector3(1.52f, 6.3f, 12.02f));
        Span(paint, new Vector3(1.3f, 2.5f, 11.85f), new Vector3(1.7f, 3.0f, 12.15f));
        Cyl(dark, new Vector3(1.5f, 2.25f, 12f), 0.25f, 0.06f, AlongZ);
    }

    /// <summary>Glowing parts of the machines. They join the gate's glows so the surge brightens them too.</summary>
    static void AddMachineLights(Transform root, GateParts gate)
    {
        Transform group = RK.Group(root, "VC_Lab_MachineLights");
        Material coil = Glow("Coil", new Color(0.6f, 0.07f, 0.03f));
        Material nozzle = Glow("Nozzle", new Color(1f, 0.4f, 0.25f));
        Material beam = RK.PoolMaterial("VC_Lab_EmitterBeam", new Color(0.6f, 0.1f, 0.05f));
        Mesh sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        var coils = new List<Renderer>();
        var nozzles = new List<Renderer>();

        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 c = new Vector3(side * TowerX, 0f, TowerZ);
            float bottom = HallFloor + 0.5f, mid = (bottom + TowerTop) * 0.5f;
            // Coil windows: vertical strips on the tower face that looks toward the booth.
            float facing = Mathf.Atan2(-c.x, -c.z) * Mathf.Rad2Deg;
            for (int k = -1; k <= 1; k++)
            {
                float a = facing + k * 28f;
                Vector3 outward = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                coils.Add(Piece(group, "Coil", cube, c + outward * 1.2f + Vector3.up * mid, Quaternion.LookRotation(outward), new Vector3(0.16f, TowerTop - bottom - 0.6f, 0.04f), coil));
            }
            // Emitter nozzles and their beams into the tear.
            foreach (float y in EmitterHeights)
            {
                Vector3 tip = new Vector3(side * (FrameX - 1.72f), y, FrameZ - 0.2f);
                nozzles.Add(Piece(group, "Nozzle", sphere, tip, Quaternion.identity, Vector3.one * 0.26f, nozzle));
                float len = Mathf.Abs(tip.x) - 0.6f;
                Vector3 centre = tip - new Vector3(side * len * 0.5f, 0f, 0f);
                nozzles.Add(Quad(group, "Beam", centre, Quaternion.identity, new Vector2(len + 0.6f, 0.35f), beam));
                nozzles.Add(Quad(group, "BeamFlat", centre, Quaternion.Euler(90f, 0f, 0f), new Vector2(len + 0.6f, 0.35f), beam));
            }
            // Warning beacon on each tower top.
            Renderer beacon = Piece(group, "Beacon", sphere, new Vector3(c.x, TowerTop + 2.15f, c.z), Quaternion.identity, Vector3.one * 0.2f, Glow("Beacon", new Color(1f, 0.1f, 0.05f)));
            AddBlink(beacon.gameObject, new List<Renderer> { beacon }, 0.25f, 0.9f);
            // Cabinet indicator lights: a static green row and blinking amber and red rows.
            foreach (float z in CabinetZs)
            {
                float fx = side * (HallHalf - 0.98f);
                Quaternion face = Quaternion.Euler(0f, side * -90f, 0f);
                Quad(group, "LedGreen", new Vector3(fx, HallFloor + 1.75f, z), face, new Vector2(0.7f, 0.06f), LedMaterial("LedGreen", new Color(0.2f, 1f, 0.3f)));
                Renderer amber = Quad(group, "LedAmber", new Vector3(fx, HallFloor + 1.6f, z), face, new Vector2(0.5f, 0.06f), LedMaterial("LedAmber", new Color(1f, 0.65f, 0.1f)));
                Renderer red = Quad(group, "LedRed", new Vector3(fx, HallFloor + 1.45f, z), face, new Vector2(0.3f, 0.06f), LedMaterial("LedRed", new Color(1f, 0.12f, 0.06f)));
                AddBlink(amber.gameObject, new List<Renderer> { amber }, 0.5f, 0.3f);
                AddBlink(red.gameObject, new List<Renderer> { red }, 0.15f, 0.6f);
            }
        }
        RK.AddFlicker(group.gameObject, coils, EmissiveFlicker.Pattern.Smoulder, 0.45f);
        var pulse = new GameObject("NozzlePulse");
        pulse.transform.SetParent(group, false);
        RK.AddFlicker(pulse, nozzles, EmissiveFlicker.Pattern.Pulse, 0.5f);
        gate.glows.AddRange(coils);
        gate.glows.AddRange(nozzles);
        gate.flickers.Add(group.GetComponent<EmissiveFlicker>());
        gate.flickers.Add(pulse.GetComponent<EmissiveFlicker>());
    }

    static void AddBlink(GameObject host, List<Renderer> targets, float on, float off)
    {
        var blink = host.AddComponent<VCBlink>();
        var so = new SerializedObject(blink);
        SetArray(so.FindProperty("targets"), targets.Cast<Object>().ToList());
        so.FindProperty("onSeconds").floatValue = on;
        so.FindProperty("offSeconds").floatValue = off;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>A row of round LEDs: a dot texture tiled along the strip, tinted per colour.</summary>
    static Material LedMaterial(string name, Color colour)
    {
        Texture2D dots = MakeTexture("VC_Home_LedDots", 32, 32, (x, y) =>
        {
            float d = new Vector2(x - 15.5f, y - 15.5f).magnitude / 11f;
            float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1f, d));
            return new Color(1f, 1f, 1f, a);
        });
        Material m = Transparent(name, colour, dots);
        m.SetTextureScale("_BaseMap", new Vector2(8f, 1f));
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Gate ----------

    struct GateParts { public Transform tear; public List<Renderer> glows; public List<Behaviour> flickers; }

    static GateParts AddGate(Transform root)
    {
        Transform gate = RK.Group(root, "VC_Lab_Gate");
        gate.localPosition = GateCentre;
        Material tearMat = Transparent("GateTear", new Color(1f, 0.6f, 0.48f), TearTexture());
        Material halo = RK.PoolMaterial("VC_Lab_GateHalo", new Color(0.75f, 0.09f, 0.04f));
        Material floorGlow = RK.PoolMaterial("VC_Lab_GateFloor", new Color(0.5f, 0.07f, 0.03f));
        Material wallGlow = RK.PoolMaterial("VC_Lab_GateWall", new Color(0.25f, 0.035f, 0.02f));

        var tear = Quad(gate, "Tear", Vector3.zero, Quaternion.identity, new Vector2(4.6f, 10.6f), tearMat);
        var glows = new List<Renderer>
        {
            tear,
            Quad(gate, "Halo", new Vector3(0f, 0f, 0.04f), Quaternion.identity, new Vector2(13f, 13f), halo),
            RK.AddPool(gate, "FloorGlow", new Vector3(0f, HallFloor - GateCentre.y + 0.025f, -3.5f), 10f, floorGlow),
            Quad(gate, "WallWashLeft", new Vector3(-HallHalf + 0.05f, -1f, -5f), Quaternion.Euler(0f, -90f, 0f), new Vector2(14f, 9f), wallGlow),
            Quad(gate, "WallWashRight", new Vector3(HallHalf - 0.05f, -1f, -5f), Quaternion.Euler(0f, 90f, 0f), new Vector2(14f, 9f), wallGlow),
        };
        RK.AddFlicker(gate.gameObject, glows, EmissiveFlicker.Pattern.Smoulder, 0.55f);
        return new GateParts { tear = tear.transform, glows = glows, flickers = new List<Behaviour> { gate.GetComponent<EmissiveFlicker>() } };
    }

    /// <summary>Jagged vertical tear: white-hot core fading through orange to a ragged red edge.</summary>
    static Texture2D TearTexture()
    {
        const int w = 128, h = 512;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var hot = new Color(1f, 0.86f, 0.72f);
        var mid = new Color(1f, 0.32f, 0.12f);
        var edge = new Color(0.7f, 0.04f, 0.03f);
        for (int y = 0; y < h; y++)
        {
            float v = y / (h - 1f);
            float centre = 0.5f + 0.2f * (Mathf.PerlinNoise(v * 5f, 1.3f) - 0.5f) + 0.08f * (Mathf.PerlinNoise(v * 23f, 4.1f) - 0.5f);
            float width = 0.3f * Mathf.Pow(Mathf.Sin(Mathf.PI * v), 0.7f) * (0.7f + 0.6f * Mathf.PerlinNoise(v * 8f, 7.7f));
            for (int x = 0; x < w; x++)
            {
                float u = x / (w - 1f);
                float d = Mathf.Abs(u - centre) / Mathf.Max(width, 0.0001f);
                d += 0.35f * (Mathf.PerlinNoise(u * 18f, v * 60f) - 0.5f);
                float core = 1f - Mathf.SmoothStep(0f, 0.45f, d);
                float body = 1f - Mathf.SmoothStep(0.7f, 1f, d);
                float glow = 0.35f * (1f - Mathf.SmoothStep(0.8f, 1.8f, d));
                Color c = Color.Lerp(Color.Lerp(edge, mid, body), hot, core);
                c.a = Mathf.Clamp01(Mathf.Max(body, glow));
                tex.SetPixel(x, y, c);
            }
        }
        string full = Path.Combine(Directory.GetCurrentDirectory(), TearTexturePath);
        File.WriteAllBytes(full, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(TearTexturePath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(TearTexturePath);
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(TearTexturePath);
    }

    /// <summary>Vines creeping out of the tear across the far wall, the floor and up to the ceiling.</summary>
    static void AddVines(Transform root)
    {
        var rng = new System.Random(1986);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        Material vine = Lit("Vine", new Color(0.13f, 0.035f, 0.04f));
        var list = new List<CombineInstance>();
        var temp = new List<Mesh>();
        void Add(List<Vector3> path, float r0, float r1)
        {
            Mesh m = Tube(path, r0, r1, 6);
            temp.Add(m);
            list.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity });
        }

        float wallZ = HallFar - 0.08f;
        // Across the far wall, out from the tear's edge in every direction.
        for (int i = 0; i < 18; i++)
        {
            float a = i / 18f * 360f + R(-8f, 8f);
            Vector2 dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
            Vector2 p = new Vector2(GateCentre.x + dir.x * 1.2f, GateCentre.y + dir.y * 4f);
            var path = new List<Vector3>();
            float len = R(3f, 8f), heading = a;
            for (int k = 0; k <= 16; k++)
            {
                path.Add(new Vector3(p.x, Mathf.Max(p.y, HallFloor + 0.1f), wallZ - 0.06f - 0.12f * Mathf.Sin(k / 16f * Mathf.PI)));
                heading += R(-25f, 25f);
                p += new Vector2(Mathf.Cos(heading * Mathf.Deg2Rad), Mathf.Sin(heading * Mathf.Deg2Rad)) * (len / 16f);
            }
            Add(path, R(0.1f, 0.18f), 0.015f);
        }
        // Along the floor toward the booth.
        for (int i = 0; i < 9; i++)
        {
            Vector3 p = new Vector3(R(-1.6f, 1.6f), HallFloor, wallZ - 0.2f);
            var path = new List<Vector3>();
            float len = R(5f, 11f), heading = 180f + R(-40f, 40f);
            for (int k = 0; k <= 18; k++)
            {
                path.Add(p + Vector3.up * 0.08f);
                heading += R(-18f, 18f);
                p += new Vector3(Mathf.Sin(heading * Mathf.Deg2Rad), 0f, Mathf.Cos(heading * Mathf.Deg2Rad)) * (len / 18f);
            }
            Add(path, R(0.12f, 0.2f), 0.02f);
        }
        // A few up over the ceiling.
        for (int i = 0; i < 4; i++)
        {
            float x = R(-2.5f, 2.5f);
            var path = new List<Vector3>();
            for (int k = 0; k <= 14; k++)
            {
                float t = k / 14f;
                path.Add(new Vector3(x + Mathf.Sin(t * 7f + i) * 0.6f, HallTop - 0.1f - 0.15f * Mathf.Sin(t * Mathf.PI), wallZ - t * R(4f, 6f)));
            }
            Add(path, 0.14f, 0.02f);
        }
        RK.WriteCombined(RK.Group(root, "VC_Lab_Vines"), new Dictionary<Material, List<CombineInstance>> { { vine, list } }, MeshFolder, "VC_Lab_");
        foreach (Mesh m in temp) Object.DestroyImmediate(m);
    }

    static Mesh Tube(List<Vector3> path, float r0, float r1, int sides)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 t = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 n = Vector3.Cross(t, Mathf.Abs(t.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 b = Vector3.Cross(t, n);
            float r = Mathf.Lerp(r0, r1, i / (path.Count - 1f)) * (0.85f + 0.3f * Mathf.PerlinNoise(i * 0.7f, r0 * 50f));
            for (int s = 0; s < sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                vertices.Add(path[i] + (n * Mathf.Cos(a) + b * Mathf.Sin(a)) * r);
            }
            if (i == 0) continue;
            int row = i * sides, prev = row - sides;
            for (int s = 0; s < sides; s++)
            {
                int s1 = (s + 1) % sides;
                triangles.AddRange(new[] { prev + s, row + s, row + s1, prev + s, row + s1, prev + s1 });
            }
        }
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    // ---------- Floating menu ----------

    static CanvasGroup BuildMenu(Transform parent, out VCHomeMenu menu)
    {
        var canvasGo = new GameObject("VC_HomeMenu", typeof(RectTransform));
        canvasGo.transform.SetParent(parent, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGo.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;
        canvasGo.AddComponent<TrackedDeviceGraphicRaycaster>();
        var group = canvasGo.AddComponent<CanvasGroup>();
        var rect = (RectTransform)canvasGo.transform;
        rect.sizeDelta = new Vector2(900f, 700f);
        // 1.45 m away keeps the whole panel in front of the desk (front edge at z 1.7).
        rect.localScale = Vector3.one * MenuScale;
        rect.SetPositionAndRotation(new Vector3(0f, 1.45f, 1.65f), Quaternion.identity);
        var follow = canvasGo.AddComponent<VCLazyFollow>();
        var fso = new SerializedObject(follow);
        fso.FindProperty("distance").floatValue = 1.45f;
        fso.FindProperty("heightOffset").floatValue = -0.18f;
        fso.FindProperty("minHeight").floatValue = 1.3f;
        fso.ApplyModifiedPropertiesWithoutUndo();

        // Lab terminal screen: dark glass, scanlines, corner brackets, header and footer lines.
        Panel(rect, "Backing", new Color(0.012f, 0.02f, 0.02f, 0.9f), Vector2.zero, new Vector2(900f, 700f)).raycastTarget = false;
        var scan = new GameObject("Scanlines", typeof(RectTransform), typeof(RawImage));
        var scanRect = (RectTransform)scan.transform;
        scanRect.SetParent(rect, false);
        scanRect.sizeDelta = new Vector2(900f, 700f);
        var scanImage = scan.GetComponent<RawImage>();
        scanImage.texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/VC_Home_Scanlines.png");
        scanImage.uvRect = new Rect(0f, 0f, 1f, 700f / 16f);
        scanImage.color = new Color(1f, 1f, 1f, 0.35f);
        scanImage.raycastTarget = false;
        var red = new Color(0.9f, 0.14f, 0.07f, 0.95f);
        foreach (Vector2 corner in new[] { new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f) })
        {
            Vector2 c = new Vector2(corner.x * 446f, corner.y * 346f);
            Panel(rect, "Bracket", red, c - new Vector2(corner.x * 35f, 0f), new Vector2(74f, 5f)).raycastTarget = false;
            Panel(rect, "Bracket", red, c - new Vector2(0f, corner.y * 35f), new Vector2(5f, 74f)).raycastTarget = false;
        }
        var green = new Color(0.35f, 1f, 0.45f);
        var dimGreen = new Color(0.2f, 0.55f, 0.28f, 0.7f);
        Material greenGlow = TextMaterial(crtFont, "VC_Lab_TextMenuGreen", Color.white, new Color(0.1f, 1f, 0.3f, 0.35f), null);
        TMP_Text header = Label(rect, "Header", "TERMINAL 04 // ACCESS GRANTED", crtFont, 30f, green, new Vector2(-30f, 312f), new Vector2(780f, 40f));
        header.alignment = TextAlignmentOptions.Left;
        header.fontSharedMaterial = greenGlow;
        TMP_Text status = Label(rect, "Status", "SYS OK", crtFont, 30f, green, new Vector2(330f, 312f), new Vector2(160f, 40f));
        status.alignment = TextAlignmentOptions.Right;
        status.fontSharedMaterial = greenGlow;
        Panel(rect, "HeaderRule", dimGreen, new Vector2(0f, 290f), new Vector2(820f, 2f)).raycastTarget = false;
        Panel(rect, "FooterRule", dimGreen, new Vector2(0f, -290f), new Vector2(820f, 2f)).raycastTarget = false;
        TMP_Text footer = Label(rect, "Footer", "> POINT AND PULL TRIGGER TO SELECT", crtFont, 28f, green, new Vector2(0f, -315f), new Vector2(820f, 40f));
        footer.alignment = TextAlignmentOptions.Left;
        footer.fontSharedMaterial = greenGlow;
        AddTerminalFx(footer.gameObject, VCTerminalFx.Mode.Cursor, 1f);

        menu = canvasGo.AddComponent<VCHomeMenu>();
        AudioSource hover = IB.AudioChild(canvasGo.transform, "Hover");
        hover.clip = IB.LoadClip("VC_Intro_Click.wav");
        hover.playOnAwake = false;
        hover.volume = 0.35f;
        hover.spatialBlend = 0.5f;
        Material neon = TextMaterial(titleFont, "VC_Lab_TextMenuNeon", new Color(1f, 0.42f, 0.34f), new Color(1f, 0.08f, 0.04f, 0.5f), null);
        Material neonSmall = TextMaterial(titleFont, "VC_Lab_TextMenuNeonSmall", new Color(1f, 0.42f, 0.34f), new Color(1f, 0.08f, 0.04f, 0.4f), null);

        GameObject main = Group(rect, "Main");
        TMP_Text title = Label(main.transform, "Title", "HAWKINS : UPSIDE DOWN", titleFont, 78f, Color.white, new Vector2(0f, 215f), new Vector2(860f, 110f));
        title.enableAutoSizing = true;
        title.fontSizeMin = 30f;
        title.fontSizeMax = 78f;
        title.fontSharedMaterial = neon;
        AddTerminalFx(title.gameObject, VCTerminalFx.Mode.Neon, 1f);
        Button(main.transform, "Start", "START", new Vector2(0f, 55f), hover, 400f);
        Button(main.transform, "Guide", "GUIDE", new Vector2(0f, -25f), hover, 400f);
        Button(main.transform, "Settings", "SETTINGS", new Vector2(0f, -105f), hover, 400f);
        Button(main.transform, "Quit", "QUIT", new Vector2(0f, -185f), hover, 400f);

        GameObject guide = Group(rect, "GuidePanel");
        Label(guide.transform, "Heading", "GUIDE", titleFont, 56f, Color.white, new Vector2(0f, 235f), new Vector2(860f, 80f)).fontSharedMaterial = neonSmall;
        TMP_Text body = Label(guide.transform, "Body",
            "<color=#FF6A50>CONTROLS</color>\nLEFT STICK ...... WALK\nRIGHT STICK ..... TURN\nTRIGGER ......... SELECT / USE\nGRIP ............ GRAB\nLEFT WRIST ...... RAISE TO SEE YOUR WATCH:\n                  OBJECTIVE, HEALTH, CURSE, ITEMS\nTAP WATCH ....... REREAD THE CASE FILE\n\n" +
            "<color=#FF6A50>OBJECTIVE</color>\nA CURSE IS SPREADING THROUGH HAWKINS.\nFIND THE CREEL HOUSE, FOLLOW THE CLUES\nAND BREAK VECNA'S CURSE.",
            monoFont, 30f, new Color(0.8f, 0.95f, 0.82f), new Vector2(0f, 10f), new Vector2(760f, 380f));
        body.alignment = TextAlignmentOptions.Left;
        ScrollBody(body, new Vector2(0f, 0f), new Vector2(780f, 340f), new Color(0.8f, 0.95f, 0.82f));
        Button(guide.transform, "Back", "BACK", new Vector2(0f, -230f), hover, 300f);

        GameObject settings = Group(rect, "SettingsPanel");
        Label(settings.transform, "Heading", "SETTINGS", titleFont, 56f, Color.white, new Vector2(0f, 235f), new Vector2(860f, 80f)).fontSharedMaterial = neonSmall;
        TMP_Text volume = Label(settings.transform, "VolumeLabel", "VOLUME", crtFont, 40f, green, new Vector2(0f, 140f), new Vector2(520f, 54f));
        volume.fontSharedMaterial = greenGlow;
        Button(settings.transform, "VolumeDown", "-", new Vector2(-320f, 140f), hover, 90f);
        Button(settings.transform, "VolumeUp", "+", new Vector2(320f, 140f), hover, 90f);
        Button(settings.transform, "Turn", "", new Vector2(0f, 40f), hover, 520f);
        TMP_Text turn = settings.transform.Find("Turn/Label").GetComponent<TMP_Text>();
        Button(settings.transform, "ReplayIntro", "REPLAY INTRO", new Vector2(0f, -60f), hover, 520f);
        Button(settings.transform, "Back", "BACK", new Vector2(0f, -230f), hover, 300f);
        GameObject chapters = Group(rect, "ChaptersPanel");
        Label(chapters.transform, "Heading", "SELECT CHAPTER", titleFont, 46f, Color.white, new Vector2(0f, 245f), new Vector2(860f, 60f)).fontSharedMaterial = neonSmall;
        ChapterCards(chapters.transform, crtFont, 26f, new Color(1f, 0.78f, 0.72f), Color.white, new Color(0.8f, 0.12f, 0.06f, 0.8f), new Color(0.35f, 1f, 0.95f), new Color(1f, 0.3f, 0.2f), hover);
        Button(chapters.transform, "Back", "BACK", new Vector2(0f, -238f), hover, 300f);
        foreach (GameObject panel in new[] { main, guide, settings, chapters }) panel.AddComponent<CanvasGroup>();

        AudioSource click = IB.AudioChild(canvasGo.transform, "Click");
        click.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickClipPath);
        click.playOnAwake = false;
        click.spatialBlend = 0.5f;

        var so = new SerializedObject(menu);
        so.FindProperty("mainPanel").objectReferenceValue = main;
        so.FindProperty("guidePanel").objectReferenceValue = guide;
        so.FindProperty("settingsPanel").objectReferenceValue = settings;
        so.FindProperty("chaptersPanel").objectReferenceValue = chapters;
        so.FindProperty("volumeLabel").objectReferenceValue = volume;
        so.FindProperty("turnLabel").objectReferenceValue = turn;
        so.FindProperty("clickSource").objectReferenceValue = click;
        so.ApplyModifiedPropertiesWithoutUndo();
        return group;
    }

    static void AddTerminalFx(GameObject host, VCTerminalFx.Mode mode, float period)
    {
        var fx = host.AddComponent<VCTerminalFx>();
        var so = new SerializedObject(fx);
        so.FindProperty("mode").enumValueIndex = (int)mode;
        so.FindProperty("target").objectReferenceValue = host.GetComponent<Graphic>();
        so.FindProperty("period").floatValue = period;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray(SerializedProperty array, List<Object> items)
    {
        array.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    static GameObject Group(RectTransform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.sizeDelta = parent.sizeDelta;
        return go;
    }

    static Image Panel(Transform parent, string name, Color colour, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchoredPosition = position;
        r.sizeDelta = size;
        var image = go.GetComponent<Image>();
        image.color = colour;
        return image;
    }

    static TMP_Text Label(Transform parent, string name, string text, TMP_FontAsset font, float size, Color colour, Vector2 position, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchoredPosition = position;
        r.sizeDelta = box;
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = colour;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>Outlined terminal button: faint fill, four edge strips, "[ TEXT ]" label, hover marker and effects.</summary>
    static void Button(Transform parent, string name, string text, Vector2 position, AudioSource hover, float width = 340f)
    {
        const float h = 66f;
        Image fill = Panel(parent, name, new Color(0.85f, 0.1f, 0.05f, 0.06f), position, new Vector2(width, h));
        var button = fill.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        var edges = new List<Object>
        {
            Panel(fill.transform, "EdgeTop", Color.white, new Vector2(0f, h * 0.5f - 1f), new Vector2(width, 2f)),
            Panel(fill.transform, "EdgeBottom", Color.white, new Vector2(0f, -h * 0.5f + 1f), new Vector2(width, 2f)),
            Panel(fill.transform, "EdgeLeft", Color.white, new Vector2(-width * 0.5f + 1f, 0f), new Vector2(2f, h)),
            Panel(fill.transform, "EdgeRight", Color.white, new Vector2(width * 0.5f - 1f, 0f), new Vector2(2f, h)),
        };
        foreach (Object e in edges) ((Image)e).raycastTarget = false;
        string shown = text.Length > 1 ? $"[ {text} ]" : text;
        TMP_Text label = Label(fill.transform, "Label", shown, crtFont, 42f, new Color(1f, 0.78f, 0.72f), Vector2.zero, new Vector2(width, h));
        label.characterSpacing = 4f;
        TMP_Text marker = Label(fill.transform, "Marker", ">", crtFont, 42f, Color.white, new Vector2(-width * 0.5f + 24f, 0f), new Vector2(30f, h));
        marker.gameObject.SetActive(false);

        var fx = fill.gameObject.AddComponent<VCMenuButtonFx>();
        var so = new SerializedObject(fx);
        so.FindProperty("fill").objectReferenceValue = fill;
        SetArray(so.FindProperty("edges"), edges);
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("marker").objectReferenceValue = marker.gameObject;
        so.FindProperty("hoverSource").objectReferenceValue = hover;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Build order: Intro, Home (this scene), then the rest; the legacy Home is left out.</summary>
    static void UpdateBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes
            .Where(s => s.path != ScenePath && s.path != LegacyPath && s.path != "Assets/Save The Hawkins/Scenes/Intro.unity")
            .ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        scenes.Insert(0, new EditorBuildSettingsScene("Assets/Save The Hawkins/Scenes/Intro.unity", true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
