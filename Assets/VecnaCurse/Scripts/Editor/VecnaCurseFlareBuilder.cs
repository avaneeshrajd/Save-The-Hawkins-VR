using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using IB = VecnaCurseIntroBuilder;
using AB = VecnaCurseAmbienceBuilder;

/// <summary>
/// Milestone 21: road flares. Builds the live flare prefab (cap, red light, sparks, smoke, hiss, fire zone),
/// the flare belt on the left of the player's chest, and two flare boxes (dining table, basement shelf).
/// Run after the Act 2 setup.
/// </summary>
public static class VecnaCurseFlareBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string FlareModel = "Assets/VecnaCurse/Prefabs/Chapter1/VC_Flare.prefab";
    const string LivePrefab = "Assets/VecnaCurse/Prefabs/Chapter1/VC_FlareLive.prefab";
    const string MatDir = "Assets/VecnaCurse/Materials/Furniture";
    const float TipY = 0.27f;

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 21 Flares Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_FlaresSetup");
        if (old != null) Object.DestroyImmediate(old);
        var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        Transform oldBelt = origin.transform.Find("VC_FlareBelt");
        if (oldBelt != null) Object.DestroyImmediate(oldBelt.gameObject);
        var root = new GameObject("VC_FlaresSetup").transform;

        Texture2D soft = SoftDot();
        Material sparkMat = ParticleMat("VC_FlareSpark", soft, new Color(1f, 0.55f, 0.3f), true);
        Material smokeMat = ParticleMat("VC_FlareSmoke", soft, new Color(0.55f, 0.5f, 0.5f, 0.35f), false);
        Material tipMat = IB.UnlitMaterial("VC_FlareTip", new Color(1f, 0.35f, 0.25f), false);
        AudioClip hiss = AB.Clip("VC_Flare_Hiss", Hiss);
        AudioClip ignite = AB.Clip("VC_Flare_Ignite", Ignite);
        VCFlare live = BuildLiveFlare(sparkMat, smokeMat, tipMat, hiss, ignite);

        // ---- Belt on the left of the chest ----
        var belt = new GameObject("VC_FlareBelt", typeof(Rigidbody), typeof(BoxCollider)).transform;
        belt.SetParent(origin.transform, false);
        belt.GetComponent<Rigidbody>().isKinematic = true;
        var reach = belt.GetComponent<BoxCollider>();
        reach.size = new Vector3(0.09f, 0.16f, 0.09f);
        var strapped = Model(belt, "Strapped");
        strapped.transform.localPosition = new Vector3(0f, -0.08f, 0f);
        strapped.transform.localRotation = Quaternion.Euler(0f, 0f, -25f);
        var beltGrab = belt.gameObject.AddComponent<XRGrabInteractable>();
        beltGrab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        beltGrab.trackPosition = false;
        beltGrab.trackRotation = false;
        beltGrab.throwOnDetach = false;
        beltGrab.colliders.Clear();
        beltGrab.colliders.Add(reach);
        var vb = belt.gameObject.AddComponent<VCFlareBelt>();
        var bso = new SerializedObject(vb);
        bso.FindProperty("flarePrefab").objectReferenceValue = live;
        bso.FindProperty("strapped").objectReferenceValue = strapped;
        bso.FindProperty("reach").objectReferenceValue = reach;
        bso.ApplyModifiedPropertiesWithoutUndo();

        // ---- Flare boxes ----
        Material red = Lit("VC_FlareBox", new Color(0.55f, 0.08f, 0.06f));
        Box(root, "VC_FlareBox1", "ch1_flares1", VecnaCurseSlingshotBuilder.TopAt(new Vector3(405.9f, 2f, 4.9f), 0f), red);
        Box(root, "VC_FlareBox2", "ch1_flares2", VecnaCurseSlingshotBuilder.TopAt(new Vector3(412.45f, -1.2f, 16f), -4f), red);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[VecnaCurse] Milestone 21: flare belt, live flare prefab and 2 flare boxes built.");
    }


    static GameObject Model(Transform parent, string name)
    {
        var m = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FlareModel), parent);
        PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        m.name = name;
        foreach (Collider c in m.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        return m;
    }

    static VCFlare BuildLiveFlare(Material sparkMat, Material smokeMat, Material tipMat, AudioClip hiss, AudioClip ignite)
    {
        var go = new GameObject("VC_FlareLive", typeof(Rigidbody), typeof(CapsuleCollider));
        var rb = go.GetComponent<Rigidbody>();
        rb.mass = 0.25f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var body = go.GetComponent<CapsuleCollider>();
        body.direction = 1;
        body.center = new Vector3(0f, 0.11f, 0f);
        body.height = 0.22f;
        body.radius = 0.018f;

        GameObject model = Model(go.transform, "Model");
        // The cap is the model's short top cylinder; it becomes its own grabbable part.
        Transform capMesh = model.transform.Find("VC_Flare/Cylinder.001");
        var cap = new GameObject("Cap", typeof(SphereCollider)).transform;
        cap.SetParent(go.transform, false);
        cap.localPosition = new Vector3(0f, 0.279f, 0f);
        if (capMesh != null) capMesh.SetParent(cap, true);
        var capCol = cap.GetComponent<SphereCollider>();
        capCol.radius = 0.035f;
        var capGrab = cap.gameObject.AddComponent<XRSimpleInteractable>();
        capGrab.colliders.Clear();
        capGrab.colliders.Add(capCol);

        var tip = new GameObject("Tip").transform;
        tip.SetParent(go.transform, false);
        tip.localPosition = new Vector3(0f, TipY, 0f);
        var glowBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(glowBall.GetComponent<Collider>());
        glowBall.name = "Burn";
        glowBall.transform.SetParent(tip, false);
        glowBall.transform.localScale = Vector3.one * 0.03f;
        glowBall.GetComponent<Renderer>().sharedMaterial = tipMat;
        glowBall.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var light = new GameObject("Light").AddComponent<Light>();
        light.transform.SetParent(tip, false);
        light.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        light.type = LightType.Point;
        light.color = new Color(1f, 0.28f, 0.18f);
        light.range = 8f;
        light.intensity = 3.5f;
        light.shadows = LightShadows.None;

        ParticleSystem sparks = Sparks(tip, sparkMat);
        ParticleSystem smoke = Smoke(tip, smokeMat);

        AudioSource audio = IB.AudioChild(tip, "Hiss");
        audio.clip = hiss;
        audio.loop = true;
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.maxDistance = 14f;
        audio.volume = 0.7f;

        var zone = go.AddComponent<VCFireZone>();

        var attach = new GameObject("Attach").transform;
        attach.SetParent(go.transform, false);
        attach.localPosition = new Vector3(0f, 0.06f, 0f);
        attach.localRotation = Quaternion.Euler(-90f, 0f, 0f); // flare points along the hand's forward
        var grab = go.AddComponent<XRGrabInteractable>();
        grab.attachTransform = attach;
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.throwOnDetach = true;
        grab.throwVelocityScale = 1.4f;
        grab.useDynamicAttach = false;
        grab.colliders.Clear();
        grab.colliders.Add(body);
        go.AddComponent<VCSingleHolder>();

        var flare = go.AddComponent<VCFlare>();
        var so = new SerializedObject(flare);
        so.FindProperty("cap").objectReferenceValue = cap;
        so.FindProperty("capGrab").objectReferenceValue = capGrab;
        so.FindProperty("glow").objectReferenceValue = light;
        so.FindProperty("sparks").objectReferenceValue = sparks;
        so.FindProperty("smoke").objectReferenceValue = smoke;
        so.FindProperty("tipGlow").objectReferenceValue = glowBall.GetComponent<Renderer>();
        so.FindProperty("hiss").objectReferenceValue = audio;
        so.FindProperty("igniteClip").objectReferenceValue = ignite;
        so.FindProperty("fireZone").objectReferenceValue = zone;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, LivePrefab);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<VCFlare>();
    }

    static ParticleSystem Sparks(Transform parent, Material mat)
    {
        var ps = NewSystem(parent, "Sparks", mat);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.02f);
        main.startColor = new Color(1f, 0.6f, 0.3f);
        main.gravityModifier = 0.9f;
        main.maxParticles = 150;
        var emission = ps.emission;
        emission.rateOverTime = 70f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = 0.005f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        return ps;
    }

    static ParticleSystem Smoke(Transform parent, Material mat)
    {
        var ps = NewSystem(parent, "Smoke", mat);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = -0.05f;
        main.maxParticles = 40;
        var emission = ps.emission;
        emission.rateOverTime = 10f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.02f;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.5f));
        var colour = ps.colorOverLifetime;
        colour.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(0.9f, 0.5f, 0.45f), 0f), new GradientColorKey(new Color(0.45f, 0.42f, 0.42f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.5f, 0.15f), new GradientAlphaKey(0f, 1f) });
        colour.color = g;
        return ps;
    }

    static ParticleSystem NewSystem(Transform parent, string name, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    internal static void Box(Transform root, string name, string id, Vector3 at, Material red)
    {
        var pick = new GameObject(name, typeof(Rigidbody), typeof(BoxCollider)).transform;
        pick.SetParent(root, false);
        pick.position = at + Vector3.up * 0.035f;
        pick.rotation = Quaternion.Euler(0f, 20f, 0f);
        var visual = new GameObject("Visual").transform;
        visual.SetParent(pick, false);
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(box.GetComponent<Collider>());
        box.name = "Box";
        box.transform.SetParent(visual, false);
        box.transform.localScale = new Vector3(0.2f, 0.06f, 0.1f);
        box.GetComponent<Renderer>().sharedMaterial = red;
        for (int i = 0; i < 2; i++)
        {
            GameObject f = Model(visual, "Flare" + i);
            f.transform.localPosition = new Vector3(-0.12f, 0.045f, -0.02f + i * 0.04f);
            f.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            f.transform.localScale = Vector3.one * 0.85f;
        }
        var col = pick.GetComponent<BoxCollider>();
        col.size = new Vector3(0.24f, 0.1f, 0.14f);
        pick.GetComponent<Rigidbody>().isKinematic = true;
        var grab = pick.gameObject.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.throwOnDetach = false;
        var pu = pick.gameObject.AddComponent<VCPickup>();
        var so = new SerializedObject(pu);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("item").stringValue = VCFlare.Item;
        so.FindProperty("amount").intValue = 2;
        so.FindProperty("visual").objectReferenceValue = visual;
        so.FindProperty("noteTag").stringValue = "FLARES";
        so.FindProperty("note").stringValue =
            "+2 road flares. Grab one from the left of your chest.\nPull the cap off with your other hand (or squeeze the trigger) to light it, then throw it.\nThey burn for 30 seconds, and monsters hate fire.";
        so.FindProperty("pickClip").objectReferenceValue = IB.LoadClip("VC_Intro_Tick.wav");
        VCCollectableMarker marker = VecnaCurseCheckpointBuilder.AddCollectableMarker(pick, at + Vector3.up * 0.005f, 0.25f);
        Transform beam = marker.transform.Find("Beam");
        if (beam != null) Object.DestroyImmediate(beam.gameObject);
        so.FindProperty("marker").objectReferenceValue = marker;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Texture2D SoftDot()
    {
        const string path = "Assets/VecnaCurse/Textures/VC_SoftDot.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = new Vector2(x - n / 2f + 0.5f, y - n / 2f + 0.5f).magnitude / (n / 2f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material ParticleMat(string name, Texture2D tex, Color colour, bool additive)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Lit(string name, Color colour)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", 0.3f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Synthesised sounds ----------

    /// <summary>A steady burning hiss with crackle, loopable.</summary>
    static float[] Hiss()
    {
        var rnd = new System.Random(41);
        int n = AB.Rate * 2;
        var d = new float[n];
        float lp = 0f, hp = 0f, prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            hp = 0.85f * (hp + noise - prev);
            prev = noise;
            lp += (hp - lp) * 0.5f;
            float crackle = rnd.NextDouble() < 0.0015 ? ((float)rnd.NextDouble() * 2f - 1f) * 1.5f : 0f;
            d[i] = (lp * 0.45f + crackle) * (0.85f + 0.15f * Mathf.Sin(i * 0.0021f));
        }
        // Cross-fade the ends so the loop has no click.
        int fade = AB.Rate / 10;
        for (int i = 0; i < fade; i++)
        {
            float t = i / (float)fade;
            d[i] = d[i] * t + d[n - fade + i] * (1f - t);
        }
        System.Array.Resize(ref d, n - fade);
        return d;
    }

    /// <summary>The strike: a scratch, a pop, then a flaring roar.</summary>
    static float[] Ignite()
    {
        var rnd = new System.Random(42);
        int n = (int)(AB.Rate * 0.9f);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            lp += (noise - lp) * 0.3f;
            float scratch = t < 0.12f ? noise * 0.5f * (t / 0.12f) : 0f;
            float roar = t >= 0.12f ? lp * Mathf.Exp(-(t - 0.12f) * 3f) * 0.9f : 0f;
            float pop = t >= 0.12f ? Mathf.Sin(2f * Mathf.PI * 110f * t) * Mathf.Exp(-(t - 0.12f) * 30f) * 0.6f : 0f;
            d[i] = scratch + roar + pop;
        }
        return d;
    }
}
