using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using IB = VecnaCurseIntroBuilder;
using AB = VecnaCurseAmbienceBuilder;

/// <summary>
/// Milestone 20: the son's slingshot on the bedroom bed, pebble pouches, and three glass bottles on the
/// basement table to practise on. Builds the pebble prefab and synthesises the band snap and pebble clack.
/// Run after the Act 2 setup.
/// </summary>
public static class VecnaCurseSlingshotBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string SlingPrefab = "Assets/VecnaCurse/Prefabs/Chapter1/VC_Slingshot.prefab";
    const string PebblePrefabPath = "Assets/VecnaCurse/Prefabs/Chapter1/VC_Pebble.prefab";
    const string MatDir = "Assets/VecnaCurse/Materials/Furniture";

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 20 Slingshot Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_SlingshotSetup");
        if (old != null) Object.DestroyImmediate(old);
        var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        Transform oldSlot = origin.transform.Find("VC_SlingHipSlot");
        if (oldSlot != null) Object.DestroyImmediate(oldSlot.gameObject);
        var root = new GameObject("VC_SlingshotSetup").transform;

        AudioClip snap = AB.Clip("VC_Sling_Snap", Snap);
        AudioClip clack = AB.Clip("VC_Pebble_Clack", Clack);
        AudioClip stretch = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/VecnaCurse/Audio/VC_Amb_Creak.wav");
        Material stone = Lit("VC_Pebble", new Color(0.42f, 0.4f, 0.37f), 0.2f);
        Material leather = Lit("VC_SlingPouch", new Color(0.28f, 0.16f, 0.09f), 0.25f);
        Material bandMat = Unlit("VC_SlingBand", new Color(0.18f, 0.1f, 0.06f));
        Rigidbody pebblePrefab = PebblePrefab(stone, clack);

        // ---- Slingshot: fork in local XY, fires along +Z, handle at the origin. ----
        var sling = new GameObject("VC_Slingshot", typeof(Rigidbody), typeof(CapsuleCollider)).transform;
        sling.SetParent(root, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SlingPrefab), sling);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Model";
        model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        model.transform.localPosition = new Vector3(0f, 0f, 0.089f);
        foreach (string loose in new[] { "Rubber", "Seat" }) // the model's own band hangs loose; a live band replaces it
        {
            Transform t = model.transform.Find("VC_Slingshot/" + loose);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }
        var handle = sling.GetComponent<CapsuleCollider>();
        handle.direction = 1;
        handle.center = new Vector3(0f, 0.07f, 0f);
        handle.height = 0.14f;
        handle.radius = 0.03f;
        var rb = sling.GetComponent<Rigidbody>();
        rb.mass = 0.25f;
        rb.isKinematic = true;
        var attach = new GameObject("Attach").transform;
        attach.SetParent(sling, false);
        attach.localPosition = new Vector3(0f, 0.05f, 0f);
        var tipL = Point(sling, "TipLeft", new Vector3(-0.057f, 0.181f, 0f));
        var tipR = Point(sling, "TipRight", new Vector3(0.057f, 0.181f, 0f));

        var pouch = new GameObject("Pouch", typeof(SphereCollider)).transform;
        pouch.SetParent(sling, false);
        pouch.localPosition = new Vector3(0f, 0.181f, -0.01f);
        Cube(pouch, "Leather", Vector3.zero, new Vector3(0.04f, 0.022f, 0.012f), leather);
        var loaded = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(loaded.GetComponent<Collider>());
        loaded.name = "LoadedPebble";
        loaded.transform.SetParent(pouch, false);
        loaded.transform.localPosition = new Vector3(0f, 0f, 0.012f);
        loaded.transform.localScale = Vector3.one * 0.022f;
        loaded.GetComponent<Renderer>().sharedMaterial = stone;
        var pouchCol = pouch.GetComponent<SphereCollider>();
        pouchCol.radius = 0.05f; // solid, not a trigger: the hands' near casters ignore triggers
        var pouchGrab = pouch.gameObject.AddComponent<XRSimpleInteractable>();
        pouchGrab.colliders.Clear();
        pouchGrab.colliders.Add(pouchCol);

        var band = sling.gameObject.AddComponent<LineRenderer>();
        band.positionCount = 3;
        band.widthMultiplier = 0.008f;
        band.useWorldSpace = true;
        band.sharedMaterial = bandMat;
        band.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        band.numCapVertices = 2;

        AudioSource audio = IB.AudioChild(sling, "Audio");
        audio.spatialBlend = 1f;
        audio.maxDistance = 12f;

        var grab = sling.gameObject.AddComponent<XRGrabInteractable>();
        grab.attachTransform = attach;
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.retainTransformParent = false;
        grab.throwOnDetach = false;
        grab.useDynamicAttach = false;
        grab.colliders.Clear();
        grab.colliders.Add(handle);
        sling.gameObject.AddComponent<VCSingleHolder>();

        var slot = new GameObject("VC_SlingHipSlot").transform;
        slot.SetParent(origin.transform, false);

        var ss = sling.gameObject.AddComponent<VCSlingshot>();
        var so = new SerializedObject(ss);
        so.FindProperty("tipLeft").objectReferenceValue = tipL;
        so.FindProperty("tipRight").objectReferenceValue = tipR;
        so.FindProperty("pouch").objectReferenceValue = pouch;
        so.FindProperty("pouchGrab").objectReferenceValue = pouchGrab;
        so.FindProperty("loadedPebble").objectReferenceValue = loaded;
        so.FindProperty("band").objectReferenceValue = band;
        so.FindProperty("pebblePrefab").objectReferenceValue = pebblePrefab;
        so.FindProperty("hipSlot").objectReferenceValue = slot;
        so.FindProperty("source").objectReferenceValue = audio;
        so.FindProperty("stretchClip").objectReferenceValue = stretch;
        so.FindProperty("snapClip").objectReferenceValue = snap;
        so.FindProperty("firstGrabNote").stringValue =
            "The son's slingshot, and a pocketful of pebbles.\nHold it in one hand. With the other, grab the pouch and pull back, then let go.\nPebbles sting, and the noise where they land draws attention away from you.";
        so.ApplyModifiedPropertiesWithoutUndo();

        // On the son's bed, lying flat.
        Vector3 bedTop = TopAt(new Vector3(396.3f, 2f, 14.3f), 0f);
        sling.SetPositionAndRotation(bedTop + Vector3.up * 0.035f, Quaternion.Euler(-90f, 25f, 0f));
        VecnaCurseCheckpointBuilder.AddCollectableMarker(sling, TopAt(new Vector3(396.3f, 2f, 13.2f), 0f) + Vector3.up * 0.02f, 0.4f);

        // ---- Pebble pouches: bedroom nightstand, basement shelf. ----
        Pouch(root, "VC_PebblePouch1", "ch1_pebbles1", TopAt(new Vector3(394.55f, 2f, 15.5f), 0f), leather, stone);
        Pouch(root, "VC_PebblePouch2", "ch1_pebbles2", TopAt(new Vector3(412.45f, -1.2f, 11f), -4f), leather, stone);

        // ---- Practice bottles on the basement table. ----
        Vector3 table = TopAt(new Vector3(415f, -2f, 17.2f), -4f);
        Material glass = Glass("VC_BottleGlass", new Color(0.25f, 0.45f, 0.22f, 0.75f));
        AudioClip shatter = IB.LoadClip("VC_Intro_GlassBreak.wav");
        float[] xs = { -0.55f, -0.3f, 0.5f };
        for (int i = 0; i < xs.Length; i++) Bottle(root, "VC_Bottle" + (i + 1), "ch1_bottle" + (i + 1), table + new Vector3(xs[i], 0f, 0.15f), glass, shatter);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[VecnaCurse] Milestone 20: slingshot on the bed at {bedTop}, 2 pebble pouches, 3 bottles.");
    }

    /// <summary>
    /// The highest visible surface under a point, at or above minY. Uses the meshes, not the colliders: furniture
    /// collision boxes are taller than the furniture (the bed's box reaches the headboard).
    /// </summary>
    internal static Vector3 TopAt(Vector3 from, float minY)
    {
        float best = minY;
        var ray = new Ray(from, Vector3.down);
        foreach (MeshFilter mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            var r = mf.GetComponent<MeshRenderer>();
            if (mf.sharedMesh == null || r == null || !r.enabled) continue;
            Bounds b = r.bounds;
            if (from.x < b.min.x || from.x > b.max.x || from.z < b.min.z || from.z > b.max.z || b.min.y > from.y) continue;
            var probe = new GameObject("_Probe");
            probe.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation);
            probe.transform.localScale = mf.transform.lossyScale;
            var mc = probe.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            if (mc.Raycast(ray, out RaycastHit h, 6f) && h.point.y > best) best = h.point.y;
            Object.DestroyImmediate(probe);
        }
        return new Vector3(from.x, best, from.z);
    }

    static Rigidbody PebblePrefab(Material stone, AudioClip clack)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "VC_Pebble";
        go.transform.localScale = Vector3.one * 0.022f;
        go.GetComponent<Renderer>().sharedMaterial = stone;
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.03f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var p = go.AddComponent<VCPebble>();
        var so = new SerializedObject(p);
        so.FindProperty("clack").objectReferenceValue = clack;
        so.ApplyModifiedPropertiesWithoutUndo();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PebblePrefabPath);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Rigidbody>();
    }

    internal static void Pouch(Transform root, string name, string id, Vector3 at, Material leather, Material stone)
    {
        var pick = new GameObject(name, typeof(Rigidbody), typeof(BoxCollider)).transform;
        pick.SetParent(root, false);
        pick.position = at + Vector3.up * 0.03f;
        var visual = new GameObject("Visual").transform;
        visual.SetParent(pick, false);
        var bag = Cube(visual, "Bag", Vector3.zero, new Vector3(0.08f, 0.05f, 0.06f), leather);
        bag.localRotation = Quaternion.Euler(0f, 30f, 8f);
        for (int i = 0; i < 3; i++)
        {
            var peb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(peb.GetComponent<Collider>());
            peb.transform.SetParent(visual, false);
            peb.transform.localPosition = new Vector3(-0.05f + i * 0.025f, -0.015f, 0.045f);
            peb.transform.localScale = Vector3.one * 0.022f;
            peb.GetComponent<Renderer>().sharedMaterial = stone;
        }
        var box = pick.GetComponent<BoxCollider>();
        box.size = new Vector3(0.14f, 0.07f, 0.12f);
        var rb = pick.GetComponent<Rigidbody>();
        rb.isKinematic = true;
        var grab = pick.gameObject.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.throwOnDetach = false;
        var pu = pick.gameObject.AddComponent<VCPickup>();
        var so = new SerializedObject(pu);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("item").stringValue = VCSlingshot.Ammo;
        so.FindProperty("amount").intValue = 5;
        so.FindProperty("visual").objectReferenceValue = visual;
        so.FindProperty("note").stringValue = "+5 pebbles for the slingshot.";
        so.FindProperty("pickClip").objectReferenceValue = IB.LoadClip("VC_Intro_Tick.wav");
        VCCollectableMarker marker = VecnaCurseCheckpointBuilder.AddCollectableMarker(pick, at + Vector3.up * 0.005f, 0.2f);
        Transform beam = marker.transform.Find("Beam");
        if (beam != null) Object.DestroyImmediate(beam.gameObject);
        so.FindProperty("marker").objectReferenceValue = marker;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Bottle(Transform root, string name, string id, Vector3 at, Material glass, AudioClip shatter)
    {
        var bottle = new GameObject(name, typeof(CapsuleCollider)).transform;
        bottle.SetParent(root, false);
        bottle.position = at;
        var col = bottle.GetComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 0.12f, 0f);
        col.height = 0.24f;
        col.radius = 0.04f;
        var intact = new GameObject("Intact").transform;
        intact.SetParent(bottle, false);
        Shape(intact, PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(0.065f, 0.08f, 0.065f), glass);
        Shape(intact, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.024f, 0.045f, 0.024f), glass);
        var shards = new Rigidbody[6];
        for (int i = 0; i < shards.Length; i++)
        {
            var s = Cube(bottle, "Shard" + i, new Vector3(Random.Range(-0.03f, 0.03f), 0.04f + i * 0.03f, Random.Range(-0.03f, 0.03f)),
                new Vector3(Random.Range(0.015f, 0.035f), Random.Range(0.02f, 0.05f), 0.004f), glass);
            s.localRotation = Random.rotation;
            s.gameObject.AddComponent<BoxCollider>();
            var srb = s.gameObject.AddComponent<Rigidbody>();
            srb.mass = 0.02f;
            shards[i] = srb;
        }
        AudioSource audio = IB.AudioChild(bottle, "Audio");
        audio.spatialBlend = 1f;
        audio.maxDistance = 14f;
        var dmg = bottle.gameObject.AddComponent<VCDamageable>();
        var dso = new SerializedObject(dmg);
        dso.FindProperty("maxHealth").floatValue = 1f;
        dso.ApplyModifiedPropertiesWithoutUndo();
        var br = bottle.gameObject.AddComponent<VCBreakable>();
        var so = new SerializedObject(br);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("intact").objectReferenceValue = intact.gameObject;
        SerializedProperty list = so.FindProperty("debris");
        list.arraySize = shards.Length;
        for (int i = 0; i < shards.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = shards[i];
        so.FindProperty("source").objectReferenceValue = audio;
        so.FindProperty("breakClip").objectReferenceValue = shatter;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Transform Point(Transform parent, string name, Vector3 local)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = local;
        return t;
    }

    static Transform Cube(Transform parent, string name, Vector3 pos, Vector3 size, Material mat) =>
        Shape(parent, PrimitiveType.Cube, pos, size, mat, name);

    static Transform Shape(Transform parent, PrimitiveType type, Vector3 pos, Vector3 size, Material mat, string name = "Part")
    {
        var go = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    static Material Lit(string name, Color colour, float smooth)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Unlit(string name, Color colour)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", colour);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Glass(string name, Color colour)
    {
        Material m = Lit(name, colour, 0.85f);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Synthesised sounds ----------

    /// <summary>The band snapping forward: a quick rubbery twang.</summary>
    static float[] Snap()
    {
        var rnd = new System.Random(31);
        int n = (int)(AB.Rate * 0.3f);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float f = 180f + 260f * Mathf.Exp(-t * 40f);
            d[i] = (Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 25f) + ((float)rnd.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 90f) * 0.5f) * 0.7f;
        }
        return d;
    }

    /// <summary>A small stone striking something hard.</summary>
    static float[] Clack()
    {
        var rnd = new System.Random(32);
        int n = (int)(AB.Rate * 0.25f);
        var d = new float[n];
        float hp = 0f, prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            hp = 0.7f * (hp + noise - prev);
            prev = noise;
            d[i] = (Mathf.Sin(2f * Mathf.PI * 2100f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 3400f * t) * 0.3f + hp * 0.5f) * Mathf.Exp(-t * 70f);
        }
        return d;
    }
}
