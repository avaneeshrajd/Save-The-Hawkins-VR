using System.Collections.Generic;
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
using Module = VecnaCurseRealmKit.Module;

/// <summary>
/// Milestone 12: the Home scene, a 1986 teen bedroom at night. A CRT TV shows the menu
/// (Start, Guide, Settings), Christmas lights flicker, and red lightning shows through the window.
/// The previous Home scene is kept as Home_Legacy.unity (out of the build).
/// </summary>
public static class VecnaCurseHomeBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Home.unity";
    const string LegacyPath = "Assets/Save The Hawkins/Scenes/Home_Legacy.unity";
    const string MaterialFolder = "Assets/VecnaCurse/Materials/Home";
    const string MeshFolder = "Assets/VecnaCurse/Environments/Home";
    const string PropFolder = "Assets/VecnaCurse/Prefabs/Props/";
    const string ClickClipPath = "Assets/Audio/Audio/ButtonClick.wav";
    const string TitleFontPath = "Assets/Fonts/Benguiat Bold SDF.asset";
    const string BodyFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    // Room: 4 m x 4 m, walls in 2 m kit segments, the player stands in the middle facing +Z (the TV).
    const float Half = 2f;
    const float Seg = 2f;
    static readonly Vector3 TvPosition = new Vector3(0f, 0f, 1.45f);

    static TMP_FontAsset titleFont, bodyFont;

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

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        XROrigin origin = IB.AddRig(scene, hideRays: false);
        if (origin == null) return;
        origin.gameObject.AddComponent<VCComfortSettings>();
        origin.transform.position = new Vector3(0f, 0f, 0.15f);
        IB.SetUpRendering(origin.Camera);
        Lighting();

        var root = new GameObject("VC_HomeBedroom").transform;
        BuildRoom(root);
        Transform tv = PlaceFurniture(root);
        AddWindowSky(root);
        AddChristmasLights(root);
        var lightning = IB.AddLightning(root, origin.Camera);
        var lso = new SerializedObject(lightning);
        lso.FindProperty("firstStrikeDelay").floatValue = 4f;
        lso.ApplyModifiedPropertiesWithoutUndo();

        AudioSource room = IB.AudioChild(root, "RoomTone");
        room.clip = IB.LoadClip("VC_Intro_Drone.wav");
        room.loop = true;
        room.playOnAwake = true;
        room.volume = 0.18f;

        IB.AddFader();
        BuildMenu(tv);
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<XRUIInputModule>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        UpdateBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log($"[VecnaCurse] Milestone 12 Home build finished: {ScenePath}.");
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

    static void Lighting()
    {
        // Cool moonlight; the TV, Christmas lights and lightning add colour.
        RenderSettings.ambientLight = new Color(0.3f, 0.28f, 0.38f);
        RenderSettings.fogStartDistance = 8f;
        RenderSettings.fogEndDistance = 40f;
        Light sun = Object.FindFirstObjectByType<Light>();
        if (sun != null)
        {
            sun.color = new Color(0.55f, 0.6f, 0.9f);
            sun.intensity = 0.45f;
            sun.transform.rotation = Quaternion.Euler(50f, 200f, 0f);
        }
    }

    static Matrix4x4 WallFrame(Vector2 mid, Vector3 inward)
    {
        Quaternion rotation = Quaternion.LookRotation(inward, Vector3.up);
        Vector3 start = new Vector3(mid.x, 0f, mid.y) - rotation * Vector3.right * (Seg * 0.5f);
        return Matrix4x4.TRS(start, rotation, Vector3.one);
    }

    static void BuildRoom(Transform root)
    {
        Dictionary<string, Module> kit = VecnaCurseCreelInteriorBuilder.PrepareKit();
        var parts = new Dictionary<Material, List<CombineInstance>>();
        for (float x = -Half; x < Half - 0.01f; x += Seg)
            for (float z = -Half; z < Half - 0.01f; z += Seg)
            {
                Matrix4x4 at = Matrix4x4.Translate(new Vector3(x, 0f, z));
                RK.Add(parts, kit["Floor_Tile"], at);
                RK.Add(parts, kit["Ceiling_Tile"], at);
            }
        for (float a = -Half; a < Half - 0.01f; a += Seg)
        {
            float mid = a + Seg * 0.5f;
            // Front wall (behind the TV): window on the right.
            RK.Add(parts, kit[mid > 0f ? "Wall_Window" : "Wall_Plain"], WallFrame(new Vector2(mid, Half), Vector3.back));
            // Back wall: the door on the left.
            RK.Add(parts, kit[mid < 0f ? "Wall_Door" : "Wall_Plain"], WallFrame(new Vector2(mid, -Half), Vector3.forward));
            RK.Add(parts, kit["Wall_Plain"], WallFrame(new Vector2(-Half, mid), Vector3.right));
            RK.Add(parts, kit["Wall_Plain"], WallFrame(new Vector2(Half, mid), Vector3.left));
        }
        RK.Add(parts, kit["DoorLeaf"], WallFrame(new Vector2(-1f, -Half), Vector3.forward) * Matrix4x4.Translate(new Vector3(Seg * 0.5f - 0.53f, 0f, 0.035f)));
        RK.WriteCombined(RK.Group(root, "VC_HomeShell"), parts, MeshFolder, "VC_Home_");
        RK.AddBox(root, "VC_HomeFloorCollider", new Vector3(0f, -0.1f, 0f), Quaternion.identity, new Vector3(4f, 0.2f, 4f));

        Transform furniture = RK.Group(root, "VC_HomeFurniture");
        Fit(RK.Instance(furniture, "Bed", kit["Bed"], RK.Place(Vector3.zero, 90f)), new Vector2(-1.35f, 0.5f), alongZ: true);
        Fit(RK.Instance(furniture, "Wardrobe", kit["Wardrobe"], RK.Place(Vector3.zero, -90f)), new Vector2(1.55f, -1.2f), alongZ: true);
        Fit(RK.Instance(furniture, "Shelf", kit["Shelf"], RK.Place(Vector3.zero, -90f)), new Vector2(1.6f, 0.75f), alongZ: true);
        Fit(RK.Instance(furniture, "TvStand", kit["Crate"], RK.Place(Vector3.zero, 180f)), new Vector2(TvPosition.x, TvPosition.z), alongZ: false);
    }

    static Bounds BoundsOf(GameObject go)
    {
        Renderer[] all = go.GetComponentsInChildren<Renderer>();
        Bounds b = all[0].bounds;
        foreach (Renderer r in all) b.Encapsulate(r.bounds);
        return b;
    }

    /// <summary>Turns a piece so its long side runs along Z (or X), then centres it on the target.</summary>
    static void Fit(GameObject go, Vector2 centre, bool alongZ)
    {
        Bounds b = BoundsOf(go);
        if ((b.size.x > b.size.z) == alongZ && Mathf.Abs(b.size.x - b.size.z) > 0.1f)
        {
            go.transform.Rotate(0f, 90f, 0f, Space.World);
            b = BoundsOf(go);
        }
        go.transform.position += new Vector3(centre.x - b.center.x, -b.min.y, centre.y - b.center.z);
    }

    /// <summary>The CRT TV on its stand, screen toward the player. Returns the TV.</summary>
    static Transform PlaceFurniture(Transform root)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PropFolder + "VC_Prop_CRTTelevision.prefab");
        if (prefab == null) { Debug.LogError("[VecnaCurse] VC_Prop_CRTTelevision missing. Run the Milestone 2 build."); return root; }
        var tv = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
        Bounds stand = root.Find("VC_HomeFurniture/TvStand").GetComponentInChildren<Renderer>().bounds;
        tv.transform.SetPositionAndRotation(new Vector3(TvPosition.x, stand.max.y, TvPosition.z), Quaternion.Euler(0f, 180f, 0f));
        tv.transform.localScale = Vector3.one * 1.8f; // big console TV, readable menu
        tv.transform.position += Vector3.up * (stand.max.y - BoundsOf(tv).min.y);
        // TV glow on the floor and the wall behind.
        Material glow = RK.PoolMaterial("VC_Home_TvGlow", new Color(0.25f, 0.35f, 0.6f));
        RK.AddPool(root, "VC_TvFloorGlow", new Vector3(0f, 0.012f, 0.6f), 2.2f, glow);
        return tv.transform;
    }

    static void AddWindowSky(Transform root)
    {
        Material sky = IB.UnlitMaterial("VC_Home_WindowSky", new Color(0.25f, 0.03f, 0.04f), false);
        Renderer quad = IB.Quad(root, "VC_WindowSky", new Vector3(1f, 1.6f, Half + 1.2f), new Vector2(4f, 3f), sky);
        quad.transform.rotation = Quaternion.LookRotation(Vector3.forward);
    }

    /// <summary>A string of coloured bulbs along the top of the left and front walls, flickering.</summary>
    static void AddChristmasLights(Transform root)
    {
        Transform group = RK.Group(root, "VC_ChristmasLights");
        Color[] colours = { new Color(1f, 0.15f, 0.1f), new Color(0.2f, 1f, 0.3f), new Color(0.25f, 0.45f, 1f), new Color(1f, 0.85f, 0.2f), new Color(1f, 0.45f, 0.1f) };
        var materials = colours.Select((c, i) => IB.UnlitMaterial($"VC_Home_Xmas{i}", c * 1.4f, false)).ToArray();
        var odd = new List<Renderer>();
        var even = new List<Renderer>();
        int n = 0;
        void Bulb(Vector3 p)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = $"Bulb{n}";
            go.transform.SetParent(group, false);
            go.transform.localPosition = p;
            go.transform.localScale = Vector3.one * 0.045f;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = materials[n % materials.Length];
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            (n % 2 == 0 ? even : odd).Add(r);
            n++;
        }
        // Gentle sag between pins.
        for (float z = -1.8f; z <= 1.8f; z += 0.25f) Bulb(new Vector3(-Half + 0.2f, 2.75f - 0.06f * Mathf.Abs(Mathf.Sin(z * 2.2f)), z));
        for (float x = -1.6f; x <= 1.8f; x += 0.25f) Bulb(new Vector3(x, 2.75f - 0.06f * Mathf.Abs(Mathf.Sin(x * 2.2f)), Half - 0.2f));
        var a = new GameObject("FlickerA"); a.transform.SetParent(group, false);
        var b = new GameObject("FlickerB"); b.transform.SetParent(group, false);
        RK.AddFlicker(a, even, EmissiveFlicker.Pattern.Pulse, 0.35f);
        RK.AddFlicker(b, odd, EmissiveFlicker.Pattern.Flicker, 0.3f);
        // Soft coloured wash on the walls under the lights.
        RK.AddPool(root, "VC_XmasWashLeft", new Vector3(-Half + 0.3f, 0.013f, 0f), 2f, RK.PoolMaterial("VC_Home_XmasWash", new Color(0.35f, 0.12f, 0.1f)));
    }

    // ---------- TV menu ----------

    static void BuildMenu(Transform tv)
    {
        // The canvas sits on the TV's screen side; the TV faces -Z (toward the player).
        Bounds b = new Bounds(tv.position, Vector3.zero);
        foreach (Renderer r in tv.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);

        var canvasGo = new GameObject("VC_TvMenu", typeof(RectTransform));
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGo.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;
        canvasGo.AddComponent<TrackedDeviceGraphicRaycaster>();
        var rect = (RectTransform)canvasGo.transform;
        rect.sizeDelta = new Vector2(800f, 600f);
        rect.localScale = Vector3.one * 0.00068f;
        // The tube is left of the knobs: about 40% across the cabinet from the left.
        rect.SetPositionAndRotation(new Vector3(b.min.x + b.size.x * 0.4f, b.center.y + 0.01f, b.min.z - 0.02f), Quaternion.identity);

        Image screen = Panel(rect, "Screen", new Color(0.02f, 0.03f, 0.08f, 0.96f), Vector2.zero, new Vector2(800f, 600f));
        screen.raycastTarget = false;

        var menu = canvasGo.AddComponent<VCHomeMenu>();
        GameObject main = Group(rect, "Main");
        Label(main.transform, "Title", "SAVE THE HAWKINS", titleFont, 64f, new Color(1f, 0.2f, 0.15f), new Vector2(0f, 200f), new Vector2(760f, 90f));
        Label(main.transform, "Chapter", "CHAPTER ONE: VECNA'S CURSE", bodyFont, 26f, new Color(0.85f, 0.85f, 0.9f), new Vector2(0f, 135f), new Vector2(760f, 40f));
        Button(main.transform, "Start", "START", new Vector2(0f, 40f));
        Button(main.transform, "Guide", "GUIDE", new Vector2(0f, -60f));
        Button(main.transform, "Settings", "SETTINGS", new Vector2(0f, -160f));

        GameObject guide = Group(rect, "GuidePanel");
        Label(guide.transform, "Heading", "GUIDE", titleFont, 48f, new Color(1f, 0.2f, 0.15f), new Vector2(0f, 230f), new Vector2(760f, 70f));
        Label(guide.transform, "Body",
            "<b>CONTROLS</b>\nLeft stick: walk     Right stick: turn\nTrigger: select / use     Grip: grab\n\n" +
            "<b>YOUR GOAL</b>\nA curse is spreading through Hawkins.\nFind the Creel House, follow the clues\nand break Vecna's curse.",
            bodyFont, 31f, new Color(0.9f, 0.9f, 0.95f), new Vector2(0f, 15f), new Vector2(780f, 360f));
        Button(guide.transform, "Back", "BACK", new Vector2(0f, -230f));

        GameObject settings = Group(rect, "SettingsPanel");
        Label(settings.transform, "Heading", "SETTINGS", titleFont, 48f, new Color(1f, 0.2f, 0.15f), new Vector2(0f, 230f), new Vector2(760f, 70f));
        TMP_Text volume = Label(settings.transform, "VolumeLabel", "Volume: 100%", bodyFont, 32f, Color.white, new Vector2(0f, 140f), new Vector2(400f, 50f));
        Button(settings.transform, "VolumeDown", "-", new Vector2(-280f, 140f), 90f);
        Button(settings.transform, "VolumeUp", "+", new Vector2(280f, 140f), 90f);
        Button(settings.transform, "Turn", "", new Vector2(0f, 40f), 420f);
        TMP_Text turn = settings.transform.Find("Turn").GetComponentInChildren<TMP_Text>();
        Button(settings.transform, "ReplayIntro", "REPLAY INTRO", new Vector2(0f, -60f), 420f);
        Button(settings.transform, "Back", "BACK", new Vector2(0f, -230f));

        AudioSource click = IB.AudioChild(canvasGo.transform, "Click");
        click.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickClipPath);
        click.playOnAwake = false;
        click.spatialBlend = 0.5f;

        var so = new SerializedObject(menu);
        so.FindProperty("mainPanel").objectReferenceValue = main;
        so.FindProperty("guidePanel").objectReferenceValue = guide;
        so.FindProperty("settingsPanel").objectReferenceValue = settings;
        so.FindProperty("volumeLabel").objectReferenceValue = volume;
        so.FindProperty("turnLabel").objectReferenceValue = turn;
        so.FindProperty("clickSource").objectReferenceValue = click;
        so.ApplyModifiedPropertiesWithoutUndo();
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

    static void Button(Transform parent, string name, string text, Vector2 position, float width = 340f)
    {
        Image image = Panel(parent, name, new Color(0.35f, 0.05f, 0.05f, 0.9f), position, new Vector2(width, 76f));
        var button = image.gameObject.AddComponent<Button>();
        ColorBlock colours = button.colors;
        colours.normalColor = Color.white;
        colours.highlightedColor = new Color(1.6f, 1.3f, 1.3f);
        colours.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        button.colors = colours;
        Label(image.transform, "Text", text, titleFont, 36f, new Color(1f, 0.92f, 0.88f), Vector2.zero, new Vector2(width, 76f));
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
