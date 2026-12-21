using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using HB = VecnaCurseHawkinsBuilder;
using RK = VecnaCurseRealmKit;
using Module = VecnaCurseRealmKit.Module;

/// <summary>
/// Milestone 11: the game entry story intro, a world-locked "memory slideshow" in its own scene.
/// Rebuilds Assets/Save The Hawkins/Scenes/Intro.unity from scratch each run and makes it the
/// first scene in Build Settings, so the game opens on it. The intro then loads Home.
/// </summary>
public static class VecnaCurseIntroBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Intro.unity";
    const string XrRigPrefabGuid = "f6336ac4ac8b4d34bc5072418cdc62a0";
    const string MaterialFolder = "Assets/VecnaCurse/Materials/Intro";
    const string AudioFolder = "Assets/VecnaCurse/Audio/Intro";
    const string FadeMaterialPath = "Assets/VecnaCurse/Materials/Interior/VC_ScreenFade.mat";
    const string AshMaterialPath = "Assets/VecnaCurse/Materials/Hawkins/VC_Dressing_Ash.mat";
    const string TitleFontPath = "Assets/Fonts/Benguiat Bold SDF.asset";
    const string BodyFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    const string Unlit = "Universal Render Pipeline/Unlit";

    // Panel layout, in metres, in the panel's local space. The player looks along the panel's +Z.
    const float ImageHeight = 1.1f;
    const float ImageCentreX = -0.58f;
    const float TextLeft = 0.1f;
    const float TextWidth = 1.22f;

    // Welcome card shown before the story slides (owner chose option A, Session 12), in neon.
    // TextMeshPro rich text sets the layout: wide letter spacing for the place name, the year on its
    // own line, and natural line breaks. The last line is red and lights up like a neon sign.
    static readonly string[] WelcomeLines =
    {
        "<size=120%><cspace=0.12em>HAWKINS, INDIANA</cspace></size>\n<size=85%><cspace=0.6em>1986</cspace></size>",
        "A quiet town.\nNothing ever happens here.",
        "Until the night\nthe walls between worlds\nbegan to tear.",
        "Before you step into the dark...\n<size=115%>learn how it began.</size>",
    };

    const string StaticTexturePath = "Assets/VecnaCurse/Textures/VC_Intro_Static.png";

    struct Effects
    {
        public VCLightningFlash Lightning;
        public VCFlickerBulb Bulb;
        public VCVineGrowth Vines;
        public Transform Overhead;
    }

    struct SlideData
    {
        public string Image, Title, Body;
        public SlideData(string image, string title, string body) { Image = image; Title = title; Body = body; }
    }

    // Storyline supplied by the owner (DEVELOPMENT_PROGRESS.md, Session 10). Text kept as written.
    // Slide 4 uses IntroImg5 and slide 5 uses IntroImg4; the owner confirmed this order.
    static readonly SlideData[] Slides =
    {
        new SlideData("Assets/sprites/IntroImg1.png",
            "First Opening (1979): Henry Creel's Banishment",
            "While not the main gate, Eleven previously sent Henry Creel (Vecna) to the brink of the Upside Down (the \"Abyss\") in a 1979 flashback in the Rainbow Room."),
        new SlideData("Assets/sprites/IntroImg2.png",
            "Original Gate (1983): Eleven's Accidental Opening",
            "Eleven (Jane Ives/El) was the first to open the gate to the Upside Down at Hawkins Lab, doing so unintentionally on November 6, 1983. While using her powers in a sensory deprivation tank to make contact with a Demogorgon, she tore the fabric of reality, creating the \"Mothergate\". Dr. Brenner forced Eleven to make mental contact with the creature."),
        new SlideData("Assets/sprites/IntroImg3.png",
            "Will's Abduction (1983): The Demogorgon's First Strike",
            "After Eleven created the Mothergate in 1983, the Upside Down's influence grew rapidly, leading to the abduction of Will Byers by a Demogorgon. Eleven escaped, met Mike, Lucas, and Dustin, and helped them find Will, revealing the existence of the dark dimension."),
        new SlideData("Assets/sprites/IntroImg5.png",
            "Will's Possession & The Tunnels (1984): The Mind Flayer's Control",
            "Will, rescued but possessed by the Mind Flayer (under Vecna’s control), heavily traumatized and mentally controlled by Vecna (Henry Creel), became a conduit for the Hive Mind, allowing Vecna to map out underground tunnels to expand his reach across Hawkins. Will's visions guided the creation of underground, vine-covered tunnels beneath Hawkins, spreading the Upside Down's influence."),
        new SlideData("Assets/sprites/IntroImg4.png",
            "Growing Breaches (1984-1985): More Doors to the Upside Down",
            "These tunnels allow Vecna/Mind Flayer to begin creating more \"doors\" to the Upside Down, allowing the creatures to infiltrate the town more easily, increasing the threat to Hawkins."),
    };

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 11 Intro Build")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[VecnaCurse] Exit Play Mode before running the intro build.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.LogWarning("[VecnaCurse] Intro build cancelled. Nothing changed.");
            return;
        }

        RK.CreateFolder("Assets/VecnaCurse/Materials", "Intro");
        Texture2D[] images = PrepareImages();
        if (images == null) return;

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        XROrigin origin = AddRig(scene);
        if (origin == null) return;
        SetUpRendering(origin.Camera);
        Effects effects = AddEnvironment(origin.Camera);
        AddFader();
        BuildSlideshow(origin.Camera.transform, images, effects);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettingsFirst();
        AssetDatabase.SaveAssets();
        Debug.Log($"[VecnaCurse] Milestone 11 intro build finished: {ScenePath}, {images.Length} slides. It is now scene 0 in Build Settings.");
    }

    [MenuItem("Save The Hawkins/Vecna Curse/Reset Intro Seen Flag")]
    public static void ResetSeenFlag()
    {
        PlayerPrefs.DeleteKey(VCIntroSlideshow.SeenKey);
        PlayerPrefs.Save();
        Debug.Log("[VecnaCurse] Intro seen flag cleared. The intro plays on the next start.");
    }

    // ---------- Assets ----------

    static Texture2D[] PrepareImages()
    {
        var images = new Texture2D[Slides.Length];
        for (int i = 0; i < Slides.Length; i++)
        {
            string path = Slides[i].Image;
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                // Mipmaps and trilinear filtering keep the image from shimmering at 2.5 m in a headset.
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 4;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 1024;
                HB.SetAndroidFormat(importer, 1024, TextureImporterFormat.ASTC_6x6);
                importer.SaveAndReimport();
            }
            images[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (images[i] == null)
            {
                Debug.LogError($"[VecnaCurse] Intro image missing: {path}. Nothing built.");
                return null;
            }
        }
        return images;
    }

    internal static Material UnlitMaterial(string name, Color colour, bool transparent)
    {
        Material material = HB.GetMaterial($"{MaterialFolder}/{name}.mat", Unlit);
        material.SetColor("_BaseColor", colour);
        if (transparent)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        material.renderQueue = 3100; // above the intro's opening darkness
        EditorUtility.SetDirty(material);
        return material;
    }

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

    // ---------- Scene ----------

    internal static XROrigin AddRig(Scene scene, bool hideRays = true)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(XrRigPrefabGuid));
        if (prefab == null)
        {
            Debug.LogError("[VecnaCurse] XR Origin prefab not found by GUID. Nothing built.");
            return null;
        }
        var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var origin = rig.GetComponent<XROrigin>();
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;

        // The player stands still during the intro: no walking, teleporting, climbing or jumping.
        // Turning stays on so seated players can still face the panel.
        int disabled = 0;
        foreach (Behaviour behaviour in rig.GetComponentsInChildren<Behaviour>(true))
        {
            string type = behaviour.GetType().Name;
            if (type.Contains("MoveProvider") || type.Contains("Teleport") || type.Contains("Climb") || type.Contains("Jump"))
            {
                behaviour.enabled = false;
                disabled++;
            }
        }
        // Nothing to point at during the intro, so the controller pointer rays are hidden too.
        int rays = 0;
        foreach (Transform t in rig.GetComponentsInChildren<Transform>(true))
        {
            if (hideRays && t.name == "Near-Far Interactor")
            {
                t.gameObject.SetActive(false);
                rays++;
            }
        }
        Debug.Log($"[VecnaCurse] Intro rig: {disabled} locomotion components and {rays} pointer rays disabled.");

        new GameObject("XR Interaction Manager").AddComponent<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>();
        return origin;
    }

    internal static void SetUpRendering(Camera camera)
    {
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.008f, 0.002f, 0.004f);
        camera.farClipPlane = 60f;
        EditorUtility.SetDirty(camera);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.12f, 0.05f, 0.06f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.008f, 0.002f, 0.004f);
        RenderSettings.fogStartDistance = 5f;
        RenderSettings.fogEndDistance = 30f;

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(0.8f, 0.3f, 0.3f);
        light.intensity = 0.25f;
        light.shadows = LightShadows.None;
        lightGo.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
    }

    static Effects AddEnvironment(Camera camera)
    {
        var root = new GameObject("VC_IntroSpace").transform;

        // Dark floor so the player feels grounded, plus a collider in case gravity is on.
        var floor = new GameObject("VC_IntroFloor");
        floor.transform.SetParent(root, false);
        floor.AddComponent<MeshFilter>().sharedMesh = RK.DiscMesh(14f, 48);
        var floorRenderer = floor.AddComponent<MeshRenderer>();
        floorRenderer.sharedMaterial = UnlitMaterial("VC_Intro_Floor", new Color(0.035f, 0.012f, 0.015f), false);
        floorRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var collider = floor.AddComponent<BoxCollider>();
        collider.size = new Vector3(28f, 0.2f, 28f);
        collider.center = new Vector3(0f, -0.1f, 0f);

        // Faint red glow on the floor around the player and under the panel, smouldering slowly.
        Material glow = PoolMaterial("VC_Intro_FloorGlow", new Color(0.55f, 0.05f, 0.04f, 1f));
        Material farGlow = PoolMaterial("VC_Intro_FarGlow", new Color(0.3f, 0.02f, 0.03f, 1f));
        var pools = new List<Renderer>
        {
            RK.AddPool(root, "VC_Glow_Player", new Vector3(0f, 0.01f, 0f), 5f, glow),
            RK.AddPool(root, "VC_Glow_Panel", new Vector3(0f, 0.012f, 2.6f), 4f, glow),
            RK.AddPool(root, "VC_Glow_Far", new Vector3(0f, 0.008f, 0f), 22f, farGlow),
        };
        RK.AddFlicker(root.gameObject, pools, EmissiveFlicker.Pattern.Smoulder, 0.55f);

        AddAsh(root);
        AddSpores(root);
        AddMist(root);
        // The ceiling fragment and bulb sit on a pivot at the player that turns with the panel,
        // so the bulb always hangs (and falls) in front of the player.
        var overhead = new GameObject("VC_IntroOverhead").transform;
        overhead.SetParent(root, false);
        return new Effects
        {
            Lightning = AddLightning(root, camera),
            Bulb = AddBulb(overhead, AddCeilingFragment(overhead)),
            Vines = AddVines(root),
            Overhead = overhead,
        };
    }

    static void AddAsh(Transform parent)
    {
        var ash = new GameObject("VC_IntroEmbers");
        ash.transform.SetParent(parent, false);
        ash.transform.localPosition = new Vector3(0f, 2f, 1f);
        var particles = ash.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 14f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.045f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.9f, 0.18f, 0.08f, 0.7f), new Color(1f, 0.4f, 0.12f, 0.9f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 8f;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(12f, 5f, 12f);

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
        velocity.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.1f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);

        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        var renderer = ash.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        Material material = AssetDatabase.LoadAssetAtPath<Material>(AshMaterialPath);
        renderer.sharedMaterial = material != null ? material : HB.LightPoolMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    /// <summary>Upside Down spores: soft white-grey flakes drifting in every direction, some rising.</summary>
    internal static void AddSpores(Transform parent)
    {
        var go = new GameObject("VC_IntroSpores");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 2f, 1f);
        var particles = go.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 16f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.075f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.75f, 0.78f, 0.55f), new Color(0.95f, 0.93f, 0.92f, 0.9f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 320;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 22f;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(12f, 5f, 12f);

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
        velocity.y = new ParticleSystem.MinMaxCurve(-0.03f, 0.08f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);

        ParticleSystem.NoiseModule noise = particles.noise;
        noise.enabled = true;
        noise.strength = 0.08f;
        noise.frequency = 0.3f;
        noise.scrollSpeed = 0.1f;
        noise.quality = ParticleSystemNoiseQuality.Low;

        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        Material material = AssetDatabase.LoadAssetAtPath<Material>(AshMaterialPath);
        renderer.sharedMaterial = material != null ? material : HB.LightPoolMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    /// <summary>Low mist: large, faint, flat patches drifting and turning slowly just above the floor.</summary>
    static void AddMist(Transform parent)
    {
        var go = new GameObject("VC_IntroMist");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 0.2f, 1f);
        var particles = go.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(14f, 20f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.2f, 0.15f, 0.16f, 1f), new Color(0.26f, 0.12f, 0.12f, 1f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 70;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 4f;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(14f, 0.3f, 14f);

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
        velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);

        ParticleSystem.RotationOverLifetimeModule rotation = particles.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);

        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        renderer.sharedMaterial = PoolMaterial("VC_Intro_Mist", Color.white);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    /// <summary>Far red glows around the player; VCLightningFlash lights one per strike.</summary>
    internal static VCLightningFlash AddLightning(Transform parent, Camera camera)
    {
        var root = new GameObject("VC_IntroLightning");
        root.transform.SetParent(parent, false);
        Material glow = PoolMaterial("VC_Intro_SkyGlow", Color.white);
        float[] angles = { 0f, 55f, 140f, 220f, 305f };
        var glows = new Renderer[angles.Length];
        for (int i = 0; i < angles.Length; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, angles[i], 0f) * Vector3.forward;
            Renderer quad = Quad(root.transform, $"SkyGlow{i + 1}", direction * 16f + Vector3.up * 6f, new Vector2(30f, 18f), glow);
            // The quad's visible side faces -Z, so point +Z away from the player.
            quad.transform.rotation = Quaternion.LookRotation(direction);
            quad.enabled = false;
            glows[i] = quad;
        }

        var lightning = root.AddComponent<VCLightningFlash>();
        AudioSource thunder = AudioChild(root.transform, "Thunder");
        var so = new SerializedObject(lightning);
        so.FindProperty("targetCamera").objectReferenceValue = camera;
        SerializedProperty list = so.FindProperty("skyGlows");
        list.arraySize = glows.Length;
        for (int i = 0; i < glows.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = glows[i];
        so.FindProperty("thunderSource").objectReferenceValue = thunder;
        // Claps cut from Assets/Audio/Thunder_BGM.mp3 by Tools/Audio/intro_cut_samples.py.
        SerializedProperty clips = so.FindProperty("thunderClips");
        clips.arraySize = 4;
        for (int i = 0; i < 4; i++)
            clips.GetArrayElementAtIndex(i).objectReferenceValue = LoadClip($"VC_Intro_ThunderClap{i + 1}.wav");
        so.FindProperty("firstStrikeDelay").floatValue = 16f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return lightning;
    }

    /// <summary>A bare bulb hanging on a long cord above and in front of the player, swinging slightly.</summary>
    /// <summary>
    /// A broken piece of the Creel House ceiling floating above the player: two ceiling tiles (one
    /// sagging), wooden beams, a torn strip of wall, loose plaster and hanging vines. It drifts slowly.
    /// Returns the hook under the main beam that the bulb hangs from.
    /// </summary>
    static Transform AddCeilingFragment(Transform parent)
    {
        Dictionary<string, Module> kit = VecnaCurseCreelInteriorBuilder.PrepareKit();
        var root = new GameObject("VC_IntroCeilingFragment").transform;
        root.SetParent(parent, false);
        // Local y 0 is the ceiling's underside.
        root.localPosition = new Vector3(0.7f, 3.5f, 0.9f);
        root.localRotation = Quaternion.Euler(0f, 12f, 0f);
        root.gameObject.AddComponent<VCDrift>();

        const float tileHeight = 3.2f;   // Ceiling_Tile sits at the interior's ceiling height.
        if (kit != null)
        {
            RK.Instance(root, "Tile_A", kit["Ceiling_Tile"], Matrix4x4.Translate(new Vector3(-2f, -tileHeight, -1f)));
            // The second tile is cracked off and sags from the middle.
            RK.Instance(root, "Tile_B_Sagging", kit["Ceiling_Tile"],
                Matrix4x4.Rotate(Quaternion.Euler(4f, 0f, -8f)) * Matrix4x4.Scale(new Vector3(0.85f, 1f, 0.75f))
                * Matrix4x4.Translate(new Vector3(0f, -tileHeight, -1f)));
            // A torn strip of wallpapered wall still hangs from the left edge, facing the player.
            RK.Instance(root, "TornWall", kit["Wall_Plain"],
                Matrix4x4.Translate(new Vector3(-2f, -1.12f, 1f)) * Matrix4x4.Rotate(Quaternion.Euler(0f, 90f, 3f))
                * Matrix4x4.Scale(new Vector3(1f, 0.35f, 1f)));
            RK.Instance(root, "VineMass", kit["VineMass"],
                Matrix4x4.TRS(new Vector3(1.4f, -0.05f, 0.5f), Quaternion.Euler(180f, 30f, 0f), Vector3.one * 0.35f));
        }
        else
        {
            Debug.LogWarning("[VecnaCurse] Creel interior kit missing; the ceiling fragment has beams only.");
        }

        Material wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/VecnaCurse/Materials/Interior/VC_Int_Wood.mat");
        Material plaster = AssetDatabase.LoadAssetAtPath<Material>("Assets/VecnaCurse/Materials/Interior/VC_Int_Plaster.mat");
        Material vine = AssetDatabase.LoadAssetAtPath<Material>("Assets/VecnaCurse/Materials/Hawkins/VC_Creel_VineFlesh.mat");

        Box(root, "Beam_Main", new Vector3(0.1f, -0.1f, 0f), Vector3.zero, new Vector3(4.6f, 0.2f, 0.18f), wood);
        Box(root, "Beam_Cross", new Vector3(-1.3f, -0.09f, 0f), Vector3.zero, new Vector3(0.16f, 0.18f, 2.2f), wood);
        // The main beam is snapped at the sagging end.
        Box(root, "Beam_Broken", new Vector3(2.55f, -0.32f, 0.05f), new Vector3(0f, 8f, -28f), new Vector3(0.7f, 0.18f, 0.16f), wood);

        // Loose plaster chunks breaking away near the broken end.
        var rng = new System.Random(1983);
        for (int i = 0; i < 7; i++)
        {
            float size = 0.08f + (float)rng.NextDouble() * 0.2f;
            var at = new Vector3(1.6f + (float)rng.NextDouble() * 1.2f, -0.25f - (float)rng.NextDouble() * 0.6f, -0.8f + (float)rng.NextDouble() * 1.6f);
            var euler = new Vector3((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f);
            Box(root, $"Plaster{i + 1}", at, euler, new Vector3(size, size * 0.4f, size * 0.8f), plaster);
        }

        // Vine tendrils hanging from the underside, kept clear of the bulb.
        var tendrils = new (Vector3 at, float length, float radius)[]
        {
            (new Vector3(-1.5f, 0f, -0.6f), 1.1f, 0.03f),
            (new Vector3(-0.8f, 0f, 0.7f), 0.6f, 0.025f),
            (new Vector3(1.0f, -0.05f, -0.7f), 1.3f, 0.035f),
            (new Vector3(1.7f, -0.15f, 0.6f), 0.8f, 0.03f),
            (new Vector3(-1.9f, 0f, 0.2f), 0.5f, 0.02f),
        };
        foreach (var t in tendrils)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Tendril";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(root, false);
            go.transform.localPosition = t.at + Vector3.down * (t.length * 0.5f);
            go.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 10f - 5f, 0f, (float)rng.NextDouble() * 10f - 5f);
            go.transform.localScale = new Vector3(t.radius * 2f, t.length * 0.5f, t.radius * 2f);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = vine;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        var hook = new GameObject("BulbHook").transform;
        hook.SetParent(root, false);
        hook.localPosition = new Vector3(0f, -0.2f, 0f);
        return hook;
    }

    static void Box(Transform parent, string name, Vector3 position, Vector3 euler, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = size;
        var renderer = go.GetComponent<MeshRenderer>();
        if (material != null) renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static VCFlickerBulb AddBulb(Transform parent, Transform hook)
    {
        var root = new GameObject("VC_IntroBulb");
        root.transform.SetParent(parent, false);
        Vector3 hangPoint = hook.position;
        const float bulbHeight = 2.55f;

        // The swing pivot hangs from the fragment's beam, so the bulb moves with the floating fragment.
        var swing = new GameObject("Swing").transform;
        swing.SetParent(hook, false);
        swing.localPosition = Vector3.zero;
        float cordLength = hangPoint.y - bulbHeight - 0.08f;

        Material cordMaterial = UnlitMaterial("VC_Intro_Cord", new Color(0.03f, 0.02f, 0.02f), false);
        var cord = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cord.name = "Cord";
        Object.DestroyImmediate(cord.GetComponent<Collider>());
        cord.transform.SetParent(swing, false);
        cord.transform.localPosition = new Vector3(0f, -cordLength * 0.5f, 0f);
        cord.transform.localScale = new Vector3(0.012f, cordLength * 0.5f, 0.012f);
        cord.GetComponent<MeshRenderer>().sharedMaterial = cordMaterial;

        var socket = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        socket.name = "Socket";
        Object.DestroyImmediate(socket.GetComponent<Collider>());
        socket.transform.SetParent(swing, false);
        socket.transform.localPosition = new Vector3(0f, -cordLength - 0.025f, 0f);
        socket.transform.localScale = new Vector3(0.045f, 0.03f, 0.045f);
        socket.GetComponent<MeshRenderer>().sharedMaterial = cordMaterial;

        var bulbGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bulbGo.name = "Bulb";
        Object.DestroyImmediate(bulbGo.GetComponent<Collider>());
        bulbGo.transform.SetParent(swing, false);
        bulbGo.transform.localPosition = new Vector3(0f, -cordLength - 0.1f, 0f);
        bulbGo.transform.localScale = new Vector3(0.085f, 0.11f, 0.085f);
        var bulb = bulbGo.GetComponent<MeshRenderer>();
        bulb.sharedMaterial = UnlitMaterial("VC_Intro_Bulb", Color.white, false);
        bulb.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Soft halo around the bulb, turned towards where the player stands.
        Renderer halo = Quad(swing, "Halo", bulbGo.transform.localPosition, new Vector2(0.9f, 0.9f), PoolMaterial("VC_Intro_BulbHalo", Color.white));
        Vector3 haloWorld = swing.TransformPoint(bulbGo.transform.localPosition);
        halo.transform.rotation = Quaternion.LookRotation(haloWorld - new Vector3(0f, 1.6f, 0f));

        Renderer floorGlow = RK.AddPool(root.transform, "FloorGlow", new Vector3(hangPoint.x, 0.014f, hangPoint.z), 3.2f,
            PoolMaterial("VC_Intro_BulbFloor", Color.white));
        // Warm light on the fragment's underside, facing down; it flickers with the bulb.
        var ceilingGlowGo = new GameObject("CeilingGlow");
        ceilingGlowGo.transform.SetParent(hook.parent, false);
        ceilingGlowGo.transform.localPosition = new Vector3(0f, -0.21f, 0f);
        ceilingGlowGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ceilingGlowGo.transform.localScale = new Vector3(2.6f, 2.6f, 1f);
        ceilingGlowGo.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var ceilingGlow = ceilingGlowGo.AddComponent<MeshRenderer>();
        ceilingGlow.sharedMaterial = PoolMaterial("VC_Intro_BulbCeiling", Color.white);
        ceilingGlow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var buzz = AudioChild(root.transform, "Buzz");
        buzz.transform.localPosition = new Vector3(hangPoint.x, bulbHeight, hangPoint.z);
        buzz.spatialBlend = 0.8f;

        var flicker = root.AddComponent<VCFlickerBulb>();
        var so = new SerializedObject(flicker);
        so.FindProperty("bulb").objectReferenceValue = bulb;
        so.FindProperty("halo").objectReferenceValue = halo;
        so.FindProperty("floorGlow").objectReferenceValue = floorGlow;
        so.FindProperty("ceilingGlow").objectReferenceValue = ceilingGlow;
        so.FindProperty("buzzSource").objectReferenceValue = buzz;
        so.FindProperty("buzzClip").objectReferenceValue = LoadClip("VC_Intro_Buzz.wav");
        so.FindProperty("swing").objectReferenceValue = swing;
        so.FindProperty("bulbBody").objectReferenceValue = bulbGo.transform;
        so.FindProperty("socket").objectReferenceValue = socket.transform;
        so.FindProperty("cord").objectReferenceValue = cord.transform;
        so.FindProperty("breakBurst").objectReferenceValue = AddBreakBurst(root.transform);
        var impact = AudioChild(root.transform, "Impact");
        impact.spatialBlend = 0.7f;
        so.FindProperty("impactSource").objectReferenceValue = impact;
        so.FindProperty("snapClip").objectReferenceValue = LoadClip("VC_Intro_Snap.wav");
        so.FindProperty("breakClip").objectReferenceValue = LoadClip("VC_Intro_GlassBreak.wav");
        so.FindProperty("floorHeight").floatValue = 0f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return flicker;
    }

    /// <summary>One burst of glass bits and sparks for the shattering bulb; bounces off the floor plane.</summary>
    static ParticleSystem AddBreakBurst(Transform parent)
    {
        var go = new GameObject("BreakBurst");
        go.transform.SetParent(parent, false);
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.035f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.9f, 1f, 1f), new Color(1f, 0.6f, 0.2f, 1f));
        main.gravityModifier = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.05f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        ParticleSystem.CollisionModule collision = particles.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.Planes;
        var floorPlane = new GameObject("FloorPlane").transform;
        floorPlane.SetParent(parent, false);
        floorPlane.position = Vector3.zero;
        collision.SetPlane(0, floorPlane);
        collision.bounce = 0.3f;
        collision.dampen = 0.5f;

        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = PoolMaterial("VC_Intro_Spark", Color.white);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return particles;
    }

    /// <summary>
    /// Neon text material: the title font's SDF material with glow on. The font's 4-pixel padding
    /// keeps the glow tight; the wide soft part comes from the halo quad behind the line.
    /// </summary>
    static Material NeonMaterial(string name, TMP_FontAsset font, Color face, Color glow)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(font.material);
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.shader = font.material.shader;
            material.CopyPropertiesFromMaterial(font.material);
        }
        material.shader = Shader.Find("TextMeshPro/Distance Field");
        material.SetColor("_FaceColor", face);
        material.EnableKeyword("GLOW_ON");
        material.SetColor("_GlowColor", glow);
        material.SetFloat("_GlowOffset", 0f);
        material.SetFloat("_GlowInner", 0f);
        material.SetFloat("_GlowOuter", 0.3f);
        material.SetFloat("_GlowPower", 1f);
        material.SetFloat("_FaceDilate", 0f);
        ShaderUtilities.GetShaderPropertyIDs();
        ShaderUtilities.UpdateShaderRatios(material);
        EditorUtility.SetDirty(material);
        return material;
    }

    static VCVineGrowth AddVines(Transform parent)
    {
        var go = new GameObject("VC_IntroVines");
        go.transform.SetParent(parent, false);
        var vines = go.AddComponent<VCVineGrowth>();
        Material material = UnlitMaterial("VC_Intro_Vine", new Color(0.1f, 0.025f, 0.03f), false);
        material.SetFloat("_Cull", 0f);
        var so = new SerializedObject(vines);
        so.FindProperty("material").objectReferenceValue = material;
        so.ApplyModifiedPropertiesWithoutUndo();
        return vines;
    }

    /// <summary>Grey noise with darker scanlines, tiled and scrolled over the image during the glitch.</summary>
    static Material StaticMaterial()
    {
        if (!System.IO.File.Exists(StaticTexturePath))
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var rng = new System.Random(83);
            for (int y = 0; y < size; y++)
            {
                float line = (y % 4 < 2) ? 1f : 0.45f;
                float band = (y / 16) % 3 == 0 ? 1.3f : 1f;
                for (int x = 0; x < size; x++)
                {
                    float v = (float)rng.NextDouble() * line * band;
                    v = Mathf.Clamp01(v);
                    texture.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            }
            System.IO.File.WriteAllBytes(StaticTexturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(StaticTexturePath);
        }
        if (AssetImporter.GetAtPath(StaticTexturePath) is TextureImporter importer)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            HB.SetAndroidFormat(importer, 128, TextureImporterFormat.ASTC_6x6);
            importer.SaveAndReimport();
        }
        Material material = PoolMaterial("VC_Intro_Static", Color.white);
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(StaticTexturePath));
        EditorUtility.SetDirty(material);
        return material;
    }

    internal static void AddFader()
    {
        var go = new GameObject("VC_ScreenFader");
        var fader = go.AddComponent<VCScreenFader>();
        var so = new SerializedObject(fader);
        so.FindProperty("fadeMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(FadeMaterialPath);
        so.ApplyModifiedPropertiesWithoutUndo();
        if (so.FindProperty("fadeMaterial").objectReferenceValue == null)
            Debug.LogError($"[VecnaCurse] Fade material missing at {FadeMaterialPath}. Run the Milestone 7 build first.");
    }

    // ---------- Slideshow ----------

    static void BuildSlideshow(Transform head, Texture2D[] images, Effects fx)
    {
        var root = new GameObject("VC_IntroSlideshow");
        var show = root.AddComponent<VCIntroSlideshow>();

        // Default placement in front of the rig; at runtime the panel moves in front of the head.
        var panel = new GameObject("VC_IntroPanel").transform;
        panel.SetParent(root.transform, false);
        panel.localPosition = new Vector3(0f, 1.5f, 2.5f);

        Material imageMaterial = UnlitMaterial("VC_Intro_Image", Color.white, true);
        Material plate = UnlitMaterial("VC_Intro_Plate", new Color(0.02f, 0.008f, 0.01f, 0.82f), true);
        Material frameMaterial = UnlitMaterial("VC_Intro_Frame", new Color(0.35f, 0.03f, 0.03f), false);
        Material halo = PoolMaterial("VC_Intro_Halo", new Color(0.45f, 0.03f, 0.03f, 1f));
        Material dot = UnlitMaterial("VC_Intro_Dot", Color.white, false);
        Material barBack = UnlitMaterial("VC_Intro_BarBack", new Color(0.12f, 0.04f, 0.04f), false);
        Material barFill = UnlitMaterial("VC_Intro_BarFill", new Color(0.9f, 0.12f, 0.1f), false);

        // Square image window; each image is cropped to fill it (they are 0.93 to 1.05 wide to 1 tall).
        float imageWidth = ImageHeight;
        float left = ImageCentreX - imageWidth * 0.5f - 0.08f;
        float right = TextLeft + TextWidth + 0.08f;

        // Order from back to front: halo, plate, frame, images. Small z gaps avoid z-fighting.
        Quad(panel, "Halo", new Vector3((left + right) * 0.5f, 0f, 0.06f), new Vector2(right - left + 1.4f, 2.6f), halo);
        Quad(panel, "Plate", new Vector3((left + right) * 0.5f, -0.05f, 0.03f), new Vector2(right - left, 1.75f), plate);
        Renderer frame = Quad(panel, "Frame", new Vector3(ImageCentreX, 0.1f, 0.02f), new Vector2(imageWidth + 0.04f, ImageHeight + 0.04f), frameMaterial);
        Renderer staticOverlay = Quad(panel, "Static", new Vector3(ImageCentreX, 0.1f, 0.0f), new Vector2(imageWidth, ImageHeight), StaticMaterial());
        staticOverlay.enabled = false;
        Renderer imageA = Quad(panel, "ImageA", new Vector3(ImageCentreX, 0.1f, 0.01f), new Vector2(imageWidth, ImageHeight), imageMaterial);
        Renderer imageB = Quad(panel, "ImageB", new Vector3(ImageCentreX, 0.1f, 0.005f), new Vector2(imageWidth, ImageHeight), imageMaterial);

        var titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
        var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);
        float top = 0.1f + ImageHeight * 0.5f;

        TMP_Text title = Text(panel, "Title", titleFont, 0.7f, new Color(1f, 0.26f, 0.2f),
            new Vector3(TextLeft, top, 0f), new Vector2(TextWidth, 0.3f), TextAlignmentOptions.TopLeft);
        TMP_Text body = Text(panel, "Body", bodyFont, 0.54f, new Color(0.9f, 0.86f, 0.82f),
            new Vector3(TextLeft, top - 0.36f, 0f), new Vector2(TextWidth, ImageHeight - 0.3f), TextAlignmentOptions.TopLeft);
        body.lineSpacing = 6f;

        float footer = 0.1f - ImageHeight * 0.5f - 0.12f;
        var dotGroup = new GameObject("Dots").transform;
        dotGroup.SetParent(panel, false);
        var dots = new Renderer[images.Length];
        for (int i = 0; i < dots.Length; i++)
        {
            float x = (i - (dots.Length - 1) * 0.5f) * 0.07f + ImageCentreX;
            dots[i] = Quad(dotGroup, $"Dot{i + 1}", new Vector3(x, footer, 0f), new Vector2(0.035f, 0.035f), dot);
        }

        // Welcome card text, centred on the plate.
        float cardWidth = right - left - 0.3f;
        TMP_Text card = Text(panel, "WelcomeCard", titleFont, 1.25f, new Color(0.92f, 0.88f, 0.84f),
            new Vector3((left + right) * 0.5f - cardWidth * 0.5f, 0.6f, 0f), new Vector2(cardWidth, 1.15f), TextAlignmentOptions.Center);
        card.lineSpacing = 18f;
        Renderer cardHalo = Quad(panel, "WelcomeHalo", new Vector3((left + right) * 0.5f, 0.05f, 0.025f), Vector2.one,
            PoolMaterial("VC_Intro_NeonHalo", Color.white));
        cardHalo.enabled = false;

        TMP_Text hint = Text(panel, "Hint", bodyFont, 0.42f, new Color(0.55f, 0.45f, 0.45f),
            new Vector3(TextLeft, footer + 0.04f, 0f), new Vector2(TextWidth, 0.08f), TextAlignmentOptions.TopLeft);
        TMP_Text status = Text(panel, "Status", bodyFont, 0.36f, new Color(0.95f, 0.3f, 0.25f),
            new Vector3(TextLeft, footer - 0.06f, 0f), new Vector2(0.5f, 0.08f), TextAlignmentOptions.TopLeft);

        // Skip bar: the fill is scaled from its left edge by the slideshow.
        var skip = new GameObject("SkipBar");
        skip.transform.SetParent(panel, false);
        skip.transform.localPosition = new Vector3(TextLeft + TextWidth - 0.35f, footer - 0.08f, 0f);
        Quad(skip.transform, "Back", new Vector3(0f, 0f, 0.002f), new Vector2(0.7f, 0.03f), barBack);
        var fillPivot = new GameObject("FillPivot").transform;
        fillPivot.SetParent(skip.transform, false);
        fillPivot.localPosition = new Vector3(-0.35f, 0f, 0f);
        fillPivot.localScale = new Vector3(0f, 1f, 1f);
        Quad(fillPivot, "Fill", new Vector3(0.35f, 0f, 0f), new Vector2(0.7f, 0.03f), barFill);
        TMP_Text skipLabel = Text(skip.transform, "Label", bodyFont, 0.28f, new Color(0.8f, 0.5f, 0.45f),
            new Vector3(-0.35f, 0.075f, 0f), new Vector2(0.7f, 0.06f), TextAlignmentOptions.TopLeft);
        skipLabel.text = "Skipping intro...";
        skip.SetActive(false);

        // Audio: both 2D, so the sound does not pan as the head turns.
        AudioSource ambience = AudioChild(root.transform, "Ambience");
        AudioSource effects = AudioChild(root.transform, "Effects");
        AudioSource typing = AudioChild(root.transform, "Typing");

        var so = new SerializedObject(show);
        SerializedProperty list = so.FindProperty("slides");
        list.arraySize = Slides.Length;
        for (int i = 0; i < Slides.Length; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("image").objectReferenceValue = images[i];
            element.FindPropertyRelative("title").stringValue = Slides[i].Title;
            element.FindPropertyRelative("body").stringValue = Slides[i].Body;
        }
        so.FindProperty("nextScene").stringValue = "Home";
        so.FindProperty("head").objectReferenceValue = head;
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("imageA").objectReferenceValue = imageA;
        so.FindProperty("imageB").objectReferenceValue = imageB;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("bodyText").objectReferenceValue = body;
        so.FindProperty("hintText").objectReferenceValue = hint;
        so.FindProperty("statusText").objectReferenceValue = status;
        SerializedProperty dotList = so.FindProperty("progressDots");
        dotList.arraySize = dots.Length;
        for (int i = 0; i < dots.Length; i++) dotList.GetArrayElementAtIndex(i).objectReferenceValue = dots[i];
        so.FindProperty("skipBarFill").objectReferenceValue = fillPivot;
        so.FindProperty("skipBar").objectReferenceValue = skip;
        so.FindProperty("ambience").objectReferenceValue = ambience;
        so.FindProperty("effects").objectReferenceValue = effects;
        so.FindProperty("hitClip").objectReferenceValue = LoadClip("VC_Intro_Hit.wav");
        so.FindProperty("tickClip").objectReferenceValue = LoadClip("VC_Intro_Tick.wav");
        so.FindProperty("flashClip").objectReferenceValue = LoadClip("VC_Intro_Flash.wav");
        SerializedProperty lines = so.FindProperty("welcomeLines");
        lines.arraySize = WelcomeLines.Length;
        for (int i = 0; i < WelcomeLines.Length; i++) lines.GetArrayElementAtIndex(i).stringValue = WelcomeLines[i];
        so.FindProperty("cardText").objectReferenceValue = card;
        so.FindProperty("cardHalo").objectReferenceValue = cardHalo;
        so.FindProperty("haloWhite").colorValue = new Color(0.22f, 0.02f, 0.01f, 1f);
        so.FindProperty("haloRed").colorValue = new Color(0.1f, 0.1f, 0.1f, 1f);
        so.FindProperty("distantThunder").objectReferenceValue = LoadClip("VC_Intro_ThunderClap2.wav");
        so.FindProperty("darknessMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(FadeMaterialPath);
        var above = new List<Renderer> { cardHalo, hint.GetComponent<Renderer>() };
        if (status != null) above.Add(status.GetComponent<Renderer>());
        above.AddRange(skip.GetComponentsInChildren<Renderer>(true));
        GameObject spores = GameObject.Find("VC_IntroSpores");
        if (spores != null) above.Add(spores.GetComponent<Renderer>());
        SetArray(so.FindProperty("aboveDarkness"), above);
        so.FindProperty("neonWhite").objectReferenceValue = NeonMaterial("VC_Intro_NeonWhite", titleFont,
            new Color(1f, 0.98f, 0.95f), new Color(1f, 0.08f, 0.05f, 0.55f));
        so.FindProperty("neonRed").objectReferenceValue = NeonMaterial("VC_Intro_NeonRed", titleFont,
            new Color(1f, 0.16f, 0.1f), new Color(1f, 1f, 1f, 0.4f));
        so.FindProperty("neonBuzzClip").objectReferenceValue = LoadClip("VC_Intro_Buzz.wav");
        SerializedProperty parts = so.FindProperty("slideOnlyParts");
        parts.arraySize = 2;
        parts.GetArrayElementAtIndex(0).objectReferenceValue = frame.gameObject;
        parts.GetArrayElementAtIndex(1).objectReferenceValue = dotGroup.gameObject;
        so.FindProperty("staticOverlay").objectReferenceValue = staticOverlay;
        so.FindProperty("typing").objectReferenceValue = typing;
        so.FindProperty("clickClip").objectReferenceValue = LoadClip("VC_Intro_Click.wav");
        so.FindProperty("crackleClip").objectReferenceValue = LoadClip("VC_Intro_Crackle.wav");
        so.FindProperty("heartbeatClip").objectReferenceValue = LoadClip("VC_Intro_HeartbeatBeat.wav");
        so.FindProperty("lightning").objectReferenceValue = fx.Lightning;
        so.FindProperty("bulb").objectReferenceValue = fx.Bulb;
        so.FindProperty("overhead").objectReferenceValue = fx.Overhead;
        so.FindProperty("vines").objectReferenceValue = fx.Vines;
        so.ApplyModifiedPropertiesWithoutUndo();
        ambience.clip = LoadClip("VC_Intro_Drone.wav");
        SetupMusic(show);

        foreach (var slide in Slides)
        {
            if (titleFont != null && !titleFont.HasCharacters(slide.Title, out List<char> missing))
                Debug.LogWarning($"[VecnaCurse] Title font lacks characters '{new string(missing.ToArray())}' in \"{slide.Title}\".");
        }
    }

    internal static Renderer Quad(Transform parent, string name, Vector3 position, Vector2 size, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    /// <summary>World-space TextMeshPro, top-left pivot. fontSize is in TMP points; 10 points is about 1 world unit tall.</summary>
    internal static TMP_Text Text(Transform parent, string name, TMP_FontAsset font, float fontSize, Color colour,
        Vector3 topLeft, Vector2 size, TextAlignmentOptions alignment)
    {
        // A plain holder carries the position: a TextMeshPro RectTransform under a non-UI parent
        // lost its local position when set directly (seen in the first Milestone 11 build).
        var holder = new GameObject(name);
        holder.transform.SetParent(parent, false);
        holder.transform.localPosition = topLeft;
        var go = new GameObject("Text");
        go.transform.SetParent(holder.transform, false);
        var text = go.AddComponent<TextMeshPro>();
        if (font != null) text.font = font;
        text.rectTransform.pivot = new Vector2(0f, 1f);
        text.rectTransform.sizeDelta = size;
        text.rectTransform.anchoredPosition3D = Vector3.zero;
        text.fontSize = fontSize;
        text.color = colour;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        text.text = "";
        text.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return text;
    }

    internal static AudioSource AudioChild(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        return source;
    }

    const string MusicPath = "Assets/Audio/stranger_things.mp3";

    /// <summary>Gives the intro slideshow its story music: a 2D looping source with the owner's theme.</summary>
    static void SetupMusic(VCIntroSlideshow show)
    {
        Transform old = show.transform.Find("Music");
        AudioSource music = old != null ? old.GetComponent<AudioSource>() : AudioChild(show.transform, "Music");
        VecnaCurseAmbienceBuilder.Stream(MusicPath);
        music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
        music.loop = true;
        music.playOnAwake = false;
        music.spatialBlend = 0f;
        var so = new SerializedObject(show);
        so.FindProperty("music").objectReferenceValue = music;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Adds the story music to the existing Intro scene without rebuilding it.</summary>
    [MenuItem("Save The Hawkins/Vecna Curse/Add Intro Story Music")]
    public static void AddIntroMusic()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var show = Object.FindFirstObjectByType<VCIntroSlideshow>(FindObjectsInactive.Include);
        if (show == null) { Debug.LogError("[VecnaCurse] No VCIntroSlideshow in the Intro scene."); return; }
        SetupMusic(show);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[VecnaCurse] Intro story music added: " + MusicPath);
    }

    internal static AudioClip LoadClip(string file)
    {
        string path = $"{AudioFolder}/{file}";
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) Debug.LogError($"[VecnaCurse] Intro audio missing: {path}. Run Tools/Audio/intro_audio.py.");
        return clip;
    }

    static void AddToBuildSettingsFirst()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    static void SetArray(SerializedProperty array, List<Renderer> items)
    {
        array.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }
}
