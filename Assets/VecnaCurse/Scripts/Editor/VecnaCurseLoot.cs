using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using IB = VecnaCurseIntroBuilder;
using AB = VecnaCurseAmbienceBuilder;

/// <summary>
/// Milestone 25: the search system. A loot kit every act builder can use: <see cref="Place"/> puts any pickup
/// kind at a point, and <see cref="Fill"/> fills a container with seeded random loot from a table, at a
/// scarcity level, with its rings hidden until the container is opened. Also builds medkits (pickups, the live
/// kit and the pouch behind the left hip) and reusable cardboard search boxes, and fills the Creel House's
/// empty drawers and cupboards plus three basement boxes. Run after the milestone 24 setup.
/// </summary>
public static class VecnaCurseLoot
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string MedkitModel = "Assets/VecnaCurse/Prefabs/Chapter1/VC_FirstAid.prefab";
    const string MedkitLivePath = "Assets/VecnaCurse/Prefabs/Chapter1/VC_MedkitLive.prefab";
    const string MatDir = "Assets/VecnaCurse/Materials/Furniture";

    public enum Kind { Nothing, Battery, Ammo, Flares, Pebbles, Medkit }

    /// <summary>Weights per kind. Scarcity 0 is generous; 1 halves batteries, ammo and medkits and adds empties.</summary>
    public static readonly Dictionary<Kind, float> HouseTable = new Dictionary<Kind, float>
    {
        { Kind.Battery, 3f }, { Kind.Pebbles, 2f }, { Kind.Flares, 1f }, { Kind.Medkit, 1f }, { Kind.Ammo, 0f } /* Session 30: ammo is not random loot, only the one box */, { Kind.Nothing, 2f },
    };

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 25 Search Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_SearchSetup");
        if (old != null) Object.DestroyImmediate(old);
        foreach (VCOpenable o in Object.FindObjectsByType<VCOpenable>(FindObjectsSortMode.None))
        {
            // Only the Act 2 dresser and cupboard are filled here; other builders own their containers' loot.
            string ownerName = o.transform.parent != null ? o.transform.parent.name : "";
            if (ownerName != "VC_Dresser" && ownerName != "VC_Cupboard") continue;
            Transform loot = o.transform.parent != null ? o.transform.parent.Find("Loot_" + o.name) : null;
            if (loot != null) Object.DestroyImmediate(loot.gameObject);
            Transform inner = o.transform.Find("Loot_" + o.name);
            if (inner != null) Object.DestroyImmediate(inner.gameObject);
        }
        var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        Transform oldPouch = origin.transform.Find("VC_MedPouch");
        if (oldPouch != null) Object.DestroyImmediate(oldPouch.gameObject);
        var root = new GameObject("VC_SearchSetup").transform;

        GameObject live = MedkitLive();
        MedPouch(origin.transform, live);

        // ---- Creel House: the empty drawers and cupboards ----
        int filled = 0;
        foreach (VCOpenable o in Object.FindObjectsByType<VCOpenable>(FindObjectsSortMode.None))
        {
            if (o.Locked || o.GetComponentsInChildren<VCPickup>(true).Length > 0 || o.GetComponentsInChildren<VCMemoryPhoto>(true).Length > 0) continue;
            string owner = o.transform.parent != null ? o.transform.parent.name : "";
            if (owner != "VC_Dresser" && owner != "VC_Cupboard") continue;
            if (!Interior(o, out Vector3 spot, out Transform parent)) continue;
            // One medkit is promised in the kitchen cupboard.
            Kind? force = o.name == "Door_CL_Pivot" ? Kind.Medkit : (Kind?)null;
            if (Fill(parent, o, "loot_" + owner + "_" + o.name, spot, HouseTable, 0f, force) != Kind.Nothing) filled++;
        }

        // ---- Basement: cardboard search boxes ----
        Vector3[] boxes = { new Vector3(419.3f, -4f, 17.3f), new Vector3(417.2f, -4f, 10.7f), new Vector3(412.8f, -4f, 13.6f) };
        float[] yaws = { 0f, 180f, 270f }; // hinge (local +z) against the nearest wall, so the lid opens toward the player
        int made = 0;
        for (int i = 0; i < boxes.Length; i++)
        {
            if (Physics.CheckBox(boxes[i] + Vector3.up * 0.25f, new Vector3(0.24f, 0.2f, 0.2f))) continue;
            SearchBox(root, "VC_SearchBox" + (i + 1), "loot_basementbox" + (i + 1), boxes[i], yaws[i], HouseTable, 0.3f);
            made++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[VecnaCurse] Milestone 25: med pouch, {filled} house containers with loot, {made} basement search boxes.");
    }

    // ---------- Loot kit ----------

    /// <summary>Rolls a container's loot from its id (same every build) and places it at spot, riding with parent.</summary>
    public static Kind Fill(Transform parent, VCOpenable container, string id, Vector3 spot, Dictionary<Kind, float> table, float scarcity, Kind? force = null, float ringScale = 1f)
    {
        Kind kind = force ?? Roll(id, table, scarcity);
        if (kind == Kind.Nothing) return kind;
        Transform pickup = Place(kind, parent, id, spot);
        if (pickup == null) return kind;
        pickup.name = "Loot_" + (container != null ? container.name : id);
        foreach (VCCollectableMarker m in pickup.GetComponentsInChildren<VCCollectableMarker>(true))
        {
            var so = new SerializedObject(m);
            so.FindProperty("revealWith").objectReferenceValue = container;
            so.ApplyModifiedPropertiesWithoutUndo();
            m.transform.localScale *= ringScale;
        }
        return kind;
    }

    public static Kind Roll(string id, Dictionary<Kind, float> table, float scarcity)
    {
        var weights = new List<KeyValuePair<Kind, float>>();
        float total = 0f;
        foreach (var kv in table)
        {
            float w = kv.Value;
            if (kv.Key == Kind.Battery || kv.Key == Kind.Ammo || kv.Key == Kind.Medkit) w *= 1f - 0.5f * scarcity;
            if (kv.Key == Kind.Nothing) w *= 1f + 2f * scarcity;
            weights.Add(new KeyValuePair<Kind, float>(kv.Key, w));
            total += w;
        }
        var rnd = new System.Random(Animator.StringToHash(id));
        float pick = (float)rnd.NextDouble() * total;
        foreach (var kv in weights)
        {
            pick -= kv.Value;
            if (pick <= 0f) return kv.Key;
        }
        return Kind.Nothing;
    }

    /// <summary>Builds one pickup of this kind standing on spot, parented to parent.</summary>
    public static Transform Place(Kind kind, Transform parent, string id, Vector3 spot)
    {
        var temp = new GameObject("_LootTemp").transform;
        string name = "Loot_" + id;
        switch (kind)
        {
            case Kind.Battery: VecnaCurseFlashlightBuilder.MakeBattery(temp, spot, name, id, 0.18f); break;
            case Kind.Ammo: VecnaCurseRevolverBuilder.AmmoBox(temp, name, id, spot); break;
            case Kind.Flares: VecnaCurseFlareBuilder.Box(temp, name, id, spot, AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/VC_FlareBox.mat")); break;
            case Kind.Pebbles:
                VecnaCurseSlingshotBuilder.Pouch(temp, name, id, spot, AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/VC_SlingPouch.mat"),
                    AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/VC_Pebble.mat"));
                break;
            case Kind.Medkit: MedkitPickup(temp, name, id, spot); break;
        }
        Transform made = temp.childCount > 0 ? temp.GetChild(0) : null;
        if (made != null)
        {
            made.SetParent(parent, true);
            foreach (Transform beam in made.GetComponentsInChildren<Transform>(true))
                if (beam.name == "Beam") { Object.DestroyImmediate(beam.gameObject); break; }
        }
        Object.DestroyImmediate(temp.gameObject);
        return made;
    }

    /// <summary>The floor of a drawer, or the shelf behind a door, and what the loot should ride with.</summary>
    internal static bool Interior(VCOpenable o, out Vector3 spot, out Transform parent)
    {
        Bounds b = new Bounds(o.transform.position, Vector3.zero);
        foreach (Renderer r in o.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        Transform furniture = o.transform.parent;
        Bounds all = new Bounds(furniture.position, Vector3.zero);
        foreach (Renderer r in furniture.GetComponentsInChildren<Renderer>()) all.Encapsulate(r.bounds);
        // The inside is along the furniture's depth (its shorter horizontal side), toward its centre.
        Vector3 toCentre = all.center - b.center;
        Vector3 inward = all.size.x < all.size.z ? new Vector3(Mathf.Sign(toCentre.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(toCentre.z));
        if (b.size.y < 0.3f && Mathf.Min(b.size.x, b.size.z) > 0.2f)
        {
            // Drawer: lie on its bottom, a little in from the front.
            spot = new Vector3(b.center.x, b.min.y + 0.015f, b.center.z) + inward * 0.03f;
            parent = o.transform;
            return true;
        }
        Vector3 probe = new Vector3(b.center.x, b.center.y + b.extents.y * 0.6f, b.center.z) + inward * 0.18f;
        spot = VecnaCurseSlingshotBuilder.TopAt(probe, b.min.y - 0.05f);
        parent = furniture;
        return spot.y > b.min.y - 0.06f;
    }

    // ---------- Medkits ----------

    static GameObject MedkitModelIn(Transform parent, float width)
    {
        var m = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MedkitModel), parent);
        PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        m.name = "Model";
        foreach (Collider c in m.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        Bounds b = new Bounds(m.transform.position, Vector3.zero);
        bool first = true;
        foreach (Renderer r in m.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
        float k = width / Mathf.Max(0.001f, Mathf.Max(b.size.x, b.size.z));
        m.transform.localScale *= k;
        b = new Bounds(m.transform.position, Vector3.zero);
        first = true;
        foreach (Renderer r in m.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
        m.transform.position += parent.position - new Vector3(b.center.x, b.min.y, b.center.z);
        return m;
    }

    internal static void MedkitPickup(Transform root, string name, string id, Vector3 at)
    {
        var pick = new GameObject(name, typeof(Rigidbody), typeof(BoxCollider)).transform;
        pick.SetParent(root, false);
        pick.position = at;
        pick.rotation = Quaternion.Euler(0f, 25f, 0f);
        var visual = new GameObject("Visual").transform;
        visual.SetParent(pick, false);
        GameObject model = MedkitModelIn(visual, 0.16f);
        Bounds b = new Bounds(pick.position, Vector3.zero);
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        var col = pick.GetComponent<BoxCollider>();
        col.center = pick.InverseTransformPoint(b.center);
        col.size = new Vector3(0.17f, Mathf.Max(0.05f, b.size.y), 0.12f);
        pick.GetComponent<Rigidbody>().isKinematic = true;
        var grab = pick.gameObject.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.throwOnDetach = false;
        var pu = pick.gameObject.AddComponent<VCPickup>();
        var so = new SerializedObject(pu);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("item").stringValue = VCMedkit.Item;
        so.FindProperty("amount").intValue = 1;
        so.FindProperty("visual").objectReferenceValue = visual;
        so.FindProperty("noteTag").stringValue = "MEDKIT";
        so.FindProperty("note").stringValue = "A first-aid kit. Reach behind your left hip to take it out, then squeeze the trigger to patch yourself up (+40).";
        so.FindProperty("pickClip").objectReferenceValue = IB.LoadClip("VC_Intro_Tick.wav");
        VCCollectableMarker marker = VecnaCurseCheckpointBuilder.AddCollectableMarker(pick, at + Vector3.up * 0.003f, 0.22f);
        so.FindProperty("marker").objectReferenceValue = marker;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject MedkitLive()
    {
        var go = new GameObject("VC_MedkitLive", typeof(Rigidbody), typeof(BoxCollider));
        GameObject model = MedkitModelIn(go.transform, 0.15f);
        Bounds b = new Bounds(go.transform.position, Vector3.zero);
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        model.transform.position -= new Vector3(0f, b.size.y * 0.5f, 0f);
        var col = go.GetComponent<BoxCollider>();
        col.size = new Vector3(0.16f, Mathf.Max(0.05f, b.size.y), 0.11f);
        var rb = go.GetComponent<Rigidbody>();
        rb.isKinematic = true;
        var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(glow.GetComponent<Collider>());
        glow.name = "Glow";
        glow.transform.SetParent(go.transform, false);
        glow.transform.localScale = new Vector3(0.2f, 0.1f, 0.15f);
        glow.GetComponent<Renderer>().sharedMaterial = IB.UnlitMaterial("VC_MedkitGlow", new Color(0.3f, 1f, 0.5f, 0.35f), true);
        AudioSource audio = IB.AudioChild(go.transform, "Audio");
        audio.spatialBlend = 0.4f;
        var grab = go.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.throwOnDetach = false;
        grab.colliders.Clear();
        grab.colliders.Add(col);
        var kit = go.AddComponent<VCMedkit>();
        var so = new SerializedObject(kit);
        so.FindProperty("source").objectReferenceValue = audio;
        so.FindProperty("useClip").objectReferenceValue = AB.Clip("VC_Medkit_Use", MedkitSound);
        so.FindProperty("glow").objectReferenceValue = glow.GetComponent<Renderer>();
        so.ApplyModifiedPropertiesWithoutUndo();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, MedkitLivePath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static void MedPouch(Transform origin, GameObject live)
    {
        var pouch = new GameObject("VC_MedPouch", typeof(Rigidbody), typeof(BoxCollider)).transform;
        pouch.SetParent(origin, false);
        pouch.GetComponent<Rigidbody>().isKinematic = true;
        var reach = pouch.GetComponent<BoxCollider>();
        reach.size = new Vector3(0.14f, 0.12f, 0.12f);
        var visual = new GameObject("Visual").transform;
        visual.SetParent(pouch, false);
        Material white = IB.UnlitMaterial("VC_MedPouchWhite", new Color(0.8f, 0.78f, 0.72f), false);
        Material red = IB.UnlitMaterial("VC_MedPouchCross", new Color(0.75f, 0.08f, 0.06f), false);
        Cube(visual, new Vector3(0f, 0f, 0f), new Vector3(0.1f, 0.08f, 0.04f), white);
        Cube(visual, new Vector3(0f, 0f, -0.021f), new Vector3(0.05f, 0.014f, 0.002f), red);
        Cube(visual, new Vector3(0f, 0f, -0.021f), new Vector3(0.014f, 0.05f, 0.002f), red);
        var grab = pouch.gameObject.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.trackPosition = false;
        grab.trackRotation = false;
        grab.throwOnDetach = false;
        grab.colliders.Clear();
        grab.colliders.Add(reach);
        var ip = pouch.gameObject.AddComponent<VCItemPouch>();
        var so = new SerializedObject(ip);
        so.FindProperty("item").stringValue = VCMedkit.Item;
        so.FindProperty("unlockItem").stringValue = "";
        so.FindProperty("prefab").objectReferenceValue = live;
        so.FindProperty("visual").objectReferenceValue = visual.gameObject;
        so.FindProperty("reach").objectReferenceValue = reach;
        so.FindProperty("offset").vector3Value = new Vector3(-0.17f, -0.62f, -0.12f); // behind the left hip
        so.FindProperty("hideWhenEmpty").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Search boxes ----------

    /// <summary>A cardboard box with a lid that lifts by hand (a hinge along its back edge), loot inside.</summary>
    public static Transform SearchBox(Transform root, string name, string id, Vector3 floor, float yaw, Dictionary<Kind, float> table, float scarcity,
        Material body = null, Material band = null, Vector3? size = null, Kind? force = null, AudioClip openClip = null)
    {
        Vector3 dims = size ?? new Vector3(0.46f, 0.32f, 0.36f);
        float w = dims.x, h = dims.y, d = dims.z;
        float t = body != null ? 0.025f : 0.012f;
        Material card = body ?? Lit("VC_Cardboard", new Color(0.55f, 0.42f, 0.27f));
        Material tape = band ?? Lit("VC_CardboardTape", new Color(0.62f, 0.55f, 0.4f));
        var box = new GameObject(name).transform;
        box.SetParent(root, false);
        box.SetPositionAndRotation(floor, Quaternion.Euler(0f, yaw, 0f));
        // Walls and floor, each with collision so loot sits inside and the box can't be walked through.
        Wall(box, new Vector3(0f, t / 2f, 0f), new Vector3(w, t, d), card);
        Wall(box, new Vector3(0f, h / 2f, -d / 2f), new Vector3(w, h, t), card);
        Wall(box, new Vector3(0f, h / 2f, d / 2f), new Vector3(w, h, t), card);
        Wall(box, new Vector3(-w / 2f, h / 2f, 0f), new Vector3(t, h, d), card);
        Wall(box, new Vector3(w / 2f, h / 2f, 0f), new Vector3(t, h, d), card);

        // Lid pivot on the back top edge; local Y along the box's width so VCOpenable's hinge lifts it.
        var pivot = new GameObject("Lid_Pivot", typeof(BoxCollider)).transform;
        pivot.SetParent(box, false);
        pivot.localPosition = new Vector3(0f, h, d / 2f);
        pivot.localRotation = Quaternion.Euler(0f, 0f, -90f);
        var lid = Cube(pivot, Vector3.zero, Vector3.one, card);
        lid.position = box.TransformPoint(new Vector3(0f, h + t / 2f, 0f));
        lid.rotation = box.rotation;
        lid.localScale = Vector3.one;
        lid.SetParent(null, true);
        lid.localScale = new Vector3(w + 0.01f, t, d + 0.01f);
        lid.SetParent(pivot, true);
        var strip = Cube(pivot, Vector3.zero, Vector3.one, tape);
        strip.SetParent(null, true);
        strip.SetPositionAndRotation(box.TransformPoint(new Vector3(0f, h + t + 0.001f, 0f)), box.rotation);
        strip.localScale = new Vector3(0.06f, 0.002f, d + 0.012f);
        strip.SetParent(pivot, true);
        var lidCol = pivot.GetComponent<BoxCollider>();
        lidCol.center = pivot.InverseTransformPoint(lid.position);
        lidCol.size = new Vector3(t + 0.04f, w, d); // in pivot space: x is up, y is along the width
        var simple = pivot.gameObject.AddComponent<XRSimpleInteractable>();
        simple.colliders.Clear();
        simple.colliders.Add(lidCol);
        AudioSource audio = IB.AudioChild(box, "Audio");
        audio.spatialBlend = 1f;
        var open = pivot.gameObject.AddComponent<VCOpenable>();
        var so = new SerializedObject(open);
        so.FindProperty("kind").enumValueIndex = (int)VCOpenable.Kind.Hinge;
        so.FindProperty("limit").floatValue = 110f;
        so.FindProperty("sound").objectReferenceValue = audio;
        so.FindProperty("openClip").objectReferenceValue = openClip != null ? openClip : AB.Clip("VC_Cardboard_Open", CardboardSound);
        so.ApplyModifiedPropertiesWithoutUndo();

        if (table != null || force != null)
            Fill(box, open, id, box.TransformPoint(new Vector3(0f, t, -0.02f)), table, scarcity, force, 0.6f); // ring fits inside the box
        return box;
    }

    static void Wall(Transform parent, Vector3 pos, Vector3 size, Material mat)
    {
        Transform c = Cube(parent, pos, size, mat);
        c.gameObject.AddComponent<BoxCollider>();
    }

    static Transform Cube(Transform parent, Vector3 pos, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    internal static Material Lit(string name, Color colour)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Sounds ----------

    /// <summary>Velcro rip, then a soft rising tone.</summary>
    static float[] MedkitSound()
    {
        var rnd = new System.Random(81);
        int n = (int)(AB.Rate * 1.2f);
        var dd = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            float rip = t < 0.35f ? noise * (0.6f + 0.4f * Mathf.Sin(t * 400f)) * 0.5f : 0f;
            float tone = t > 0.3f ? Mathf.Sin(2f * Mathf.PI * (440f + 300f * (t - 0.3f)) * t) * Mathf.Exp(-(t - 0.3f) * 3f) * 0.3f : 0f;
            dd[i] = rip + tone;
        }
        return dd;
    }

    /// <summary>A cardboard flap scraping open.</summary>
    static float[] CardboardSound()
    {
        var rnd = new System.Random(82);
        int n = (int)(AB.Rate * 0.5f);
        var dd = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            lp += (((float)rnd.NextDouble() * 2f - 1f) - lp) * 0.2f;
            dd[i] = lp * Mathf.Sin(Mathf.PI * t / 0.5f) * 0.8f;
        }
        return dd;
    }
}
