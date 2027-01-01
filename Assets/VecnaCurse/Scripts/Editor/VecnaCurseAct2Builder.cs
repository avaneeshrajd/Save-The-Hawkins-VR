using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using IB = VecnaCurseIntroBuilder;
using RK = VecnaCurseRealmKit;

/// <summary>
/// Act 2, milestone A: the Creel House search. Places the owner's furniture (reduced and split in Blender:
/// <c>Models/Furniture/VC_*.fbx</c>) with doors and drawers the player opens by hand (<see cref="VCOpenable"/>),
/// the grandfather clock (its trunk door stays locked until the clock puzzle in milestone B), a couple of
/// batteries hidden in drawers, and the locked basement door with red light leaking around its edges
/// (<see cref="VCLockedDoor"/>). Run after the Milestone 7/10 interior build.
/// </summary>
public static class VecnaCurseAct2Builder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string Models = "Assets/VecnaCurse/Models/Furniture/";
    const string Src = Models + "Source/";
    const string MatDir = "Assets/VecnaCurse/Materials/Furniture";
    const float X = 400f; // the interior sits 400 m along X

    [MenuItem("Save The Hawkins/Vecna Curse/Run Act 2 Creel House Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_Act2");
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("VC_Act2").transform;
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/VecnaCurse/Materials", "Furniture");

        AudioClip creak = IB.LoadClip("VC_Intro_Snap.wav");
        AudioClip thunk = IB.LoadClip("VC_Intro_Click.wav");

        // Grandfather clock in the foyer, facing the front door side of the room.
        Transform clock = Place(root, "VC_GrandfatherClock", new Vector3(X + 2.6f, 0f, 1.8f), -90f, new Dictionary<string, Material>
        {
            { "", Lit("VC_Clock", Src + "vintage-grandfather-clock/textures/diffuse.jpg", Src + "vintage-grandfather-clock/textures/normal.jpg", 0.35f) },
        });
        // The trunk door is a single-sided panel: seen from behind once it swings open it vanished. Give it a
        // proper back: a copy of every face turned round with flipped normals, so the back shows lit wood too.
        TwoSided(clock.Find("Trunk_Door").GetComponent<MeshFilter>(), "VC_ClockDoorTwoSided");
        VCOpenable trunkDoor = Openable(clock.Find("Trunk_Door"), VCOpenable.Kind.Hinge, false, 0f, creak, thunk, locked: true);
        var tdo = new SerializedObject(trunkDoor);
        tdo.FindProperty("lockedNote").stringValue = "The clock's case is locked. Its hands feel loose: grab them and turn them. The right time might open it.";
        tdo.ApplyModifiedPropertiesWithoutUndo();

        // Cupboard (glass-fronted hutch) against the dining-room back wall; its four upper doors open.
        // table_3 is the glazed door: wood frame plus panes, told apart by its opacity map.
        Material glass = Glass("VC_Cupboard_Glass", CombineAlpha(Src + "cupboard/textures/table_3_Base_Color.jpg", Src + "cupboard/textures/table_3_Opacity.jpg", Models + "Textures/VC_Cupboard_GlassDoor.png"));
        glass.SetTexture("_BumpMap", Tex(Src + "cupboard/textures/table_3_Normal_OpenGL.jpg", true));
        glass.EnableKeyword("_NORMALMAP");
        Transform cupboard = Place(root, "VC_Cupboard", new Vector3(X + 6f, 0f, 8f - 0.12f - 0.7f), -90f, new Dictionary<string, Material>
        {
            { "table_1", Lit("VC_Cupboard_Wood", Src + "cupboard/textures/table_1_Base_Color.jpg", Src + "cupboard/textures/table_1_Normal_OpenGL.jpg", 0.3f) },
            { "table_2", Lit("VC_Cupboard_Trim", Src + "cupboard/textures/table_2_Base_Color.jpg", Src + "cupboard/textures/3table_2_Normal_OpenGL.jpg", 0.3f) },
            { "table_3", glass },
        });
        // The cupboard's maps are a pale grey wood; tint them to the house's dark walnut.
        foreach (string n in new[] { "VC_Cupboard_Wood", "VC_Cupboard_Trim", "VC_Cupboard_Glass" })
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + n + ".mat");
            if (m == null) continue;
            Color c = new Color(0.95f, 0.6f, 0.4f, m.GetColor("_BaseColor").a) /* the map is a dark grey-brown: push it to warm walnut */;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.12f);
            EditorUtility.SetDirty(m);
        }
        foreach (string d in new[] { "Door_CL", "Door_CR", "Door_OL", "Door_OR" })
            Openable(cupboard.Find(d), VCOpenable.Kind.Hinge, false, 0f, creak, thunk); // hinge on each door's outer edge

        // Dresser in the clock room under the big round wall clock; five drawers and two side doors. Its own
        // texture is only a mask, so it uses the cupboard's wood map, tinted walnut.
        Material dresserWood = Lit("VC_Dresser", Src + "cupboard/textures/table_1_Base_Color.jpg", Src + "cupboard/textures/table_1_Normal_OpenGL.jpg", 0.25f);
        dresserWood.SetColor("_BaseColor", new Color(0.9f, 0.56f, 0.37f));
        EditorUtility.SetDirty(dresserWood);
        Transform dresser = Place(root, "VC_Dresser", new Vector3(X + 4f, 0f, 16f - 0.12f - 0.36f), 180f, new Dictionary<string, Material>
        {
            { "", dresserWood },
        });
        for (int i = 1; i <= 5; i++) Openable(dresser.Find("Drawer_" + i), VCOpenable.Kind.Drawer, false, 0.3f, creak, thunk);
        Openable(dresser.Find("Door_L"), VCOpenable.Kind.Hinge, false, 0f, creak, thunk);
        Openable(dresser.Find("Door_R"), VCOpenable.Kind.Hinge, false, 0f, creak, thunk);

        // Wardrobe in the bedroom (its doors are part of the model, so it stays closed).
        Place(root, "VC_Wardrobe", new Vector3(X - 7f + 0.12f + 0.43f, 0f, 11.2f), -90f, new Dictionary<string, Material>
        {
            { "", Lit("VC_Wardrobe", Src + "wardrobe-antique/textures/armoire low poly_DefaultMaterial_BaseColor.png", Src + "wardrobe-antique/textures/armoire low poly_DefaultMaterial_Normal.png", 0.3f) },
        });

        // Batteries hidden in two drawers (yellow marker shrunk inside the drawer, no light column).
        HideInDrawer(dresser.Find("Drawer_3_Pivot/Drawer_3"), "ch1_battery_drawer1");
        HideInDrawer(dresser.Find("Drawer_4_Pivot/Drawer_4"), "ch1_battery_drawer2");

        BuildLockedDoor(root);
        BuildMilestoneB(root, clock, cupboard, dresser);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[VecnaCurse] Act 2A: furniture, openables, hidden batteries and the locked basement door built.");
    }

    // ---------- Furniture ----------

    internal static Transform Place(Transform root, string model, Vector3 position, float yaw, Dictionary<string, Material> mats)
    {
        string path = Models + model + ".fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        if (importer.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription || importer.importAnimation)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.importAnimation = false;
            importer.SaveAndReimport();
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), root);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = model;
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f) * go.transform.rotation);
        foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>())
        {
            Material[] slots = r.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                string key = slots[i] != null && mats.ContainsKey(slots[i].name) ? slots[i].name : "";
                if (!mats.ContainsKey(key)) foreach (var kv in mats) { key = kv.Key; break; }
                slots[i] = mats[key];
            }
            r.sharedMaterials = slots;
        }
        // Solid body for the player and the flashlight.
        Transform body = go.transform.Find("Body");
        if (body == null) body = go.transform;
        var mf = body.GetComponent<MeshFilter>();
        if (mf != null)
        {
            var box = body.gameObject.AddComponent<BoxCollider>();
            box.center = mf.sharedMesh.bounds.center;
            box.size = mf.sharedMesh.bounds.size;
        }
        return go.transform;
    }

    /// <summary>
    /// Wraps a moving part in a pivot at its hinge (the outer edge, on the front face) or in place for a
    /// drawer, and adds the grab-to-open behaviour. The swing direction is worked out so it opens outward.
    /// </summary>
    internal static VCOpenable Openable(Transform part, VCOpenable.Kind kind, bool hingeAtPivot, float slide, AudioClip openClip, AudioClip lockedClip, bool locked = false)
    {
        Transform model = part.parent;
        Bounds b = WorldBounds(part);
        Bounds all = WorldBounds(model);
        Vector3 forward = FrontOf(model);

        var pivot = new GameObject(part.name + "_Pivot").transform;
        pivot.SetParent(model, false);
        Vector3 hinge = b.center;
        if (kind == VCOpenable.Kind.Hinge)
        {
            if (hingeAtPivot) hinge = part.position;
            else
            {
                // Outer vertical edge: the side further from the furniture's centre.
                Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
                float s = Mathf.Sign(Vector3.Dot(b.center - all.center, side));
                if (s == 0f) s = 1f;
                hinge = b.center + side * s * Vector3.Dot(b.extents, new Vector3(Mathf.Abs(side.x), 0f, Mathf.Abs(side.z)));
            }
        }
        pivot.position = new Vector3(hinge.x, b.center.y, hinge.z);
        pivot.rotation = Quaternion.LookRotation(forward, Vector3.up);
        part.SetParent(pivot, true);

        float limit = slide;
        if (kind == VCOpenable.Kind.Hinge)
        {
            // Positive yaw moves the door centre along (c.z, -c.x) in pivot space; open toward the front (+Z).
            Vector3 c = pivot.InverseTransformPoint(b.center);
            limit = c.x >= 0f ? -105f : 105f;
        }

        var col = part.gameObject.AddComponent<BoxCollider>();
        var mf = part.GetComponent<MeshFilter>();
        col.center = mf.sharedMesh.bounds.center;
        col.size = mf.sharedMesh.bounds.size + Vector3.one * 0.01f;
        if (kind == VCOpenable.Kind.Drawer)
        {
            // Only the drawer's front panel grabs, so things lying inside it can be picked up.
            Vector3 f = part.InverseTransformDirection(forward);
            int axis = Mathf.Abs(f.x) > Mathf.Abs(f.y) ? (Mathf.Abs(f.x) > Mathf.Abs(f.z) ? 0 : 2) : (Mathf.Abs(f.y) > Mathf.Abs(f.z) ? 1 : 2);
            Vector3 size = col.size, centre = col.center;
            float depth = Mathf.Min(0.06f / Mathf.Max(part.lossyScale[axis], 1e-4f), size[axis]);
            centre[axis] += Mathf.Sign(f[axis]) * (size[axis] - depth) * 0.5f;
            size[axis] = depth;
            col.size = size;
            col.center = centre;
        }
        var simple = pivot.gameObject.AddComponent<XRSimpleInteractable>();
        simple.colliders.Clear();
        simple.colliders.Add(col);
        AudioSource sound = IB.AudioChild(pivot, "Sound");
        sound.playOnAwake = false;
        sound.spatialBlend = 1f;
        sound.maxDistance = 8f;
        var open = pivot.gameObject.AddComponent<VCOpenable>();
        var so = new SerializedObject(open);
        so.FindProperty("kind").enumValueIndex = (int)kind;
        so.FindProperty("limit").floatValue = limit;
        so.FindProperty("slideAxis").vector3Value = Vector3.forward;
        so.FindProperty("locked").boolValue = locked;
        so.FindProperty("sound").objectReferenceValue = sound;
        so.FindProperty("openClip").objectReferenceValue = openClip;
        so.FindProperty("lockedClip").objectReferenceValue = lockedClip;
        so.ApplyModifiedPropertiesWithoutUndo();
        return open;
    }

    /// <summary>The direction the furniture faces: from its body centre toward its moving parts.</summary>
    static Vector3 FrontOf(Transform model)
    {
        // The exported clock and dresser face the model's +Z; the cupboard faces its -X.
        Quaternion yaw = Quaternion.Euler(0f, model.eulerAngles.y, 0f);
        return yaw * (model.name == "VC_Cupboard" ? Vector3.left : Vector3.forward);
    }

    internal static Bounds WorldBounds(Transform t)
    {
        Renderer[] rs = t.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void HideInDrawer(Transform drawer, string id)
    {
        Bounds b = WorldBounds(drawer);
        Transform pivot = drawer.parent;
        Transform battery = VecnaCurseFlashlightBuilder.MakeBattery(pivot, b.center + Vector3.up * (-b.extents.y + 0.06f), "Battery_" + id, id, 0.12f);
        Transform marker = battery.Find("CollectMarker");
        if (marker != null)
        {
            marker.position = battery.position - Vector3.up * 0.045f;
            Transform beam = marker.Find("Beam");
            if (beam != null) Object.DestroyImmediate(beam.gameObject);
            RevealWith(marker.GetComponent<VCCollectableMarker>(), pivot.GetComponent<VCOpenable>());
        }
    }

    // ---------- Locked basement door ----------

    static void BuildLockedDoor(Transform root)
    {
        // The basement doorway sits in the hall's east wall (local x = 1), centred on z = 9, 1.1 m x 2.3 m.
        const float wallX = X + 1f, z = 9f, w = 1.1f, h = 2.3f;
        var door = new GameObject("VC_LockedBasementDoor").transform;
        door.SetParent(root, false);
        door.position = new Vector3(wallX - 0.05f, 0f, z);

        // Leaf: hinge on the south edge, swings into the hall when unlocked.
        var hinge = new GameObject("Hinge").transform;
        hinge.SetParent(door, false);
        hinge.localPosition = new Vector3(0f, 0f, -w * 0.5f + 0.02f);
        // Same wood as the rest of the house's doors and trim.
        GameObject trim = GameObject.Find("VC_Interior_Int_Wood");
        Material wood = trim != null ? trim.GetComponent<Renderer>().sharedMaterial : Lit("VC_BasementDoorWood", null, null, 0.1f);
        Material brass = Lit("VC_BasementDoorBrass", null, null, 0.6f);
        brass.SetColor("_BaseColor", new Color(0.55f, 0.42f, 0.2f));
        brass.SetFloat("_Metallic", 0.8f);
        EditorUtility.SetDirty(brass);
        Box(hinge, "Leaf", new Vector3(0f, h * 0.5f - 0.01f, w * 0.5f - 0.02f), new Vector3(0.05f, h - 0.04f, w - 0.06f), wood);
        Box(hinge, "PanelTop", new Vector3(-0.03f, 1.6f, w * 0.5f - 0.02f), new Vector3(0.02f, 0.85f, 0.78f), wood);
        Box(hinge, "PanelBottom", new Vector3(-0.03f, 0.6f, w * 0.5f - 0.02f), new Vector3(0.02f, 0.8f, 0.78f), wood);
        var knob = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
        Object.DestroyImmediate(knob.GetComponent<Collider>());
        knob.name = "Knob";
        knob.SetParent(hinge, false);
        knob.localPosition = new Vector3(-0.06f, 1.0f, w - 0.16f);
        knob.localScale = Vector3.one * 0.065f;
        knob.GetComponent<Renderer>().sharedMaterial = brass;
        // Keyhole plate glints red.
        Box(hinge, "Keyhole", new Vector3(-0.035f, 0.9f, w - 0.16f), new Vector3(0.01f, 0.07f, 0.035f), brass);

        // Red light leaking from the gaps: thin glowing edges plus soft shafts reaching into the hall.
        Material edge = RK.PoolMaterial("VC_DoorLeakEdge", Color.white);
        edge.SetTexture("_BaseMap", null);
        edge.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(edge);
        Material shaft = RK.PoolMaterial("VC_DoorLeakShaft", Color.white);
        shaft.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/VecnaCurse/Textures/VC_CheckpointBeam.png"));
        shaft.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(shaft);
        var leaks = new List<Renderer>
        {
            Quad(door, "EdgeTop", new Vector3(-0.03f, h, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector2(w + 0.06f, 0.06f), edge),
            Quad(door, "EdgeLeft", new Vector3(-0.03f, h * 0.5f, -w * 0.5f), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.05f, h), edge),
            Quad(door, "EdgeRight", new Vector3(-0.03f, h * 0.5f, w * 0.5f), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.05f, h), edge),
            Quad(door, "EdgeBottom", new Vector3(-0.03f, 0.015f, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector2(w, 0.03f), edge),
            // Shafts: bright at the door, fading 1.4 m into the hall.
            Quad(door, "ShaftTop", new Vector3(-0.7f, h, 0f), Quaternion.LookRotation(Vector3.up, Vector3.left), new Vector2(w, 1.4f), shaft),
            Quad(door, "ShaftLeft", new Vector3(-0.7f, h * 0.5f, -w * 0.5f), Quaternion.LookRotation(Vector3.forward, Vector3.left), new Vector2(h, 1.4f), shaft),
            Quad(door, "ShaftRight", new Vector3(-0.7f, h * 0.5f, w * 0.5f), Quaternion.LookRotation(Vector3.forward, Vector3.left), new Vector2(h, 1.4f), shaft),
            Quad(door, "ShaftBottom", new Vector3(-0.7f, 0.01f, 0f), Quaternion.LookRotation(Vector3.up, Vector3.left), new Vector2(w, 1.4f), shaft),
            RK.AddPool(door, "FloorGlow", new Vector3(-0.9f, 0.02f, 0f), 2.2f, RK.PoolMaterial("VC_DoorLeakPool", new Color(1f, 0.1f, 0.06f, 0.8f))),
        };
        foreach (Renderer r in leaks) r.transform.SetParent(door, true);

        var lightGo = new GameObject("RedGlow");
        lightGo.transform.SetParent(door, false);
        lightGo.transform.localPosition = new Vector3(-1.1f, 2.1f, 0f);
        var glow = lightGo.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.12f, 0.06f);
        glow.range = 4.5f;
        glow.intensity = 2f;
        glow.shadows = LightShadows.None;

        // Grab target and blocker (the doorway's own wall collider already blocks the player).
        var grabBox = door.gameObject.AddComponent<BoxCollider>();
        grabBox.center = new Vector3(-0.05f, h * 0.5f, 0f);
        grabBox.size = new Vector3(0.12f, h, w);
        var simple = door.gameObject.AddComponent<XRSimpleInteractable>();
        simple.colliders.Clear();
        simple.colliders.Add(grabBox);

        AudioSource hum = IB.AudioChild(door, "Hum");
        hum.clip = IB.LoadClip("VC_Intro_Drone.wav");
        hum.loop = true;
        hum.playOnAwake = true;
        hum.spatialBlend = 1f;
        hum.maxDistance = 10f;
        hum.volume = 0.2f;
        AudioSource rattle = IB.AudioChild(door, "Rattle");
        rattle.playOnAwake = false;
        rattle.spatialBlend = 1f;

        GameObject portal = GameObject.Find("VC_Portal_BasementDown");
        var locked = door.gameObject.AddComponent<VCLockedDoor>();
        var so = new SerializedObject(locked);
        so.FindProperty("leaf").objectReferenceValue = hinge;
        SerializedProperty list = so.FindProperty("leaks");
        list.arraySize = leaks.Count;
        for (int i = 0; i < leaks.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = leaks[i];
        so.FindProperty("glow").objectReferenceValue = glow;
        // The stairwell lies open behind the doorway, so a wall of collision stops the player until it unlocks.
        var blockGo = new GameObject("Blocker");
        blockGo.transform.SetParent(door, false);
        blockGo.transform.localPosition = new Vector3(0.12f, h * 0.5f, 0f);
        var block = blockGo.AddComponent<BoxCollider>();
        block.size = new Vector3(0.1f, h, w);
        so.FindProperty("blocker").objectReferenceValue = block;
        so.FindProperty("portal").objectReferenceValue = portal != null ? portal.GetComponent<VCDoorPortal>() : null;
        so.FindProperty("hum").objectReferenceValue = hum;
        so.FindProperty("rattleSource").objectReferenceValue = rattle;
        so.FindProperty("rattleClip").objectReferenceValue = IB.LoadClip("VC_Intro_Snap.wav");
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Milestone B: memories, the clock puzzle, keys, scares ----------

    const string PhotoDir = "Assets/sprites/";

    static void BuildMilestoneB(Transform root, Transform clock, Transform cupboard, Transform dresser)
    {
        AudioClip paper = IB.LoadClip("VC_Intro_Snap.wav");
        AudioClip chimeClip = ChimeClip();

        // Red memory flash on the camera (reuses the damage vignette's soft red edges).
        Camera cam = Camera.main;
        Transform oldFlash = cam.transform.Find("VC_MemoryFlash");
        if (oldFlash != null) Object.DestroyImmediate(oldFlash.gameObject);
        Transform vignette = cam.transform.Find("VC_DamageVignette");
        var flashQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        flashQuad.name = "VC_MemoryFlash";
        Object.DestroyImmediate(flashQuad.GetComponent<Collider>());
        flashQuad.transform.SetParent(cam.transform, false);
        flashQuad.transform.localPosition = new Vector3(0f, 0f, 0.065f);
        flashQuad.transform.localScale = new Vector3(0.22f, 0.22f, 1f);
        var fr = flashQuad.GetComponent<MeshRenderer>();
        fr.sharedMaterial = vignette != null ? vignette.GetComponent<Renderer>().sharedMaterial : RK.PoolMaterial("VC_MemoryFlashMat", Color.red);
        fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var flashGo = new GameObject("VC_MemoryFlashFx");
        flashGo.transform.SetParent(root, false);
        AudioSource flashAudio = IB.AudioChild(flashGo.transform, "Drone");
        flashAudio.playOnAwake = false;
        flashAudio.spatialBlend = 0f;
        var flash = flashGo.AddComponent<VCMemoryFlash>();
        var fso = new SerializedObject(flash);
        fso.FindProperty("quad").objectReferenceValue = fr;
        fso.FindProperty("source").objectReferenceValue = flashAudio;
        fso.FindProperty("drone").objectReferenceValue = IB.LoadClip("VC_Intro_Drone.wav");
        fso.ApplyModifiedPropertiesWithoutUndo();

        // Memory photo 1: hanging on the hall's west wall.
        Photo(root, 1, "Family_posing", new Vector3(X - 1f + 0.12f + 0.02f, 1.5f, 12.2f), Quaternion.Euler(0f, 90f, 0f), null,
            "Summer, 1959. The Creels move into the house on the hill: a father, a mother, a daughter and a quiet son. Everyone smiles for the camera. Everyone but him.",
            "", paper);

        // Memory photo 2: lying face up in the dresser's top-left drawer; the time is written on its back.
        Transform drawer1 = dresser.Find("Drawer_1_Pivot/Drawer_1");
        Bounds d1 = WorldBounds(drawer1);
        Photo(drawer1.parent, 2, "Teenage_son", new Vector3(d1.center.x, d1.min.y + 0.06f, d1.center.z), Quaternion.LookRotation(Vector3.up, drawer1.parent.forward), "7:15\nhe says the clock talks\nto him at quarter past seven\n- Mother",
            "He sat by the grandfather clock for hours, listening. It always called him at the same time. His mother wrote it down on the back of this photo. Turn it over.",
            "Set the grandfather clock to the time written on the back of the photo.", paper);

        // Memory photo 3: on the basement table.
        Vector3 table = new Vector3(X + 15f, -2f, 17.2f);
        if (Physics.Raycast(table, Vector3.down, out RaycastHit hit, 3f)) table = hit.point;
        Photo(root, 3, "Police_investigating", table + Vector3.up * 0.012f, Quaternion.LookRotation(Vector3.up, Vector3.back), null,
            "November, 1959. The police found the Creel family dead and blamed the son. But the neighbours swore the house glowed red that night, and the grandfather clock never stopped ticking.",
            "Something is ticking behind the basement walls. Find where it comes from.", paper);

        // Clock puzzle: grab the hands and turn them to 7:15.
        Transform hourHand = clock.Find("Hand_Hour"), minuteHand = clock.Find("Hand_Minute");
        XRSimpleInteractable hourGrab = HandGrab(hourHand), minuteGrab = HandGrab(minuteHand);
        AudioSource chime = IB.AudioChild(clock, "Chime");
        chime.clip = chimeClip;
        chime.playOnAwake = false;
        chime.spatialBlend = 0.6f; // heard across the house
        chime.maxDistance = 40f;
        chime.volume = 1f;
        chime.transform.localPosition = new Vector3(0f, 1.7f, 0f);
        AudioSource tick = IB.AudioChild(clock, "Tick");
        tick.clip = IB.LoadClip("VC_Intro_Tick.wav");
        tick.playOnAwake = false;
        tick.spatialBlend = 1f;
        tick.transform.localPosition = new Vector3(0f, 1.7f, 0f);
        var puzzle = clock.gameObject.AddComponent<VCClockPuzzle>();
        var pso = new SerializedObject(puzzle);
        pso.FindProperty("hourHand").objectReferenceValue = hourHand;
        pso.FindProperty("minuteHand").objectReferenceValue = minuteHand;
        pso.FindProperty("hourGrab").objectReferenceValue = hourGrab;
        pso.FindProperty("minuteGrab").objectReferenceValue = minuteGrab;
        pso.FindProperty("trunkDoor").objectReferenceValue = clock.Find("Trunk_Door_Pivot").GetComponent<VCOpenable>();
        pso.FindProperty("chime").objectReferenceValue = chime;
        pso.FindProperty("tick").objectReferenceValue = tick;
        pso.ApplyModifiedPropertiesWithoutUndo();

        // The real key hangs inside the clock's trunk.
        Transform trunk = clock.Find("Trunk_Door_Pivot/Trunk_Door");
        Bounds tb = WorldBounds(trunk);
        Vector3 keyPos = tb.center - clock.forward * 0.1f + Vector3.up * 0.05f;
        Key(root, "VC_BasementKey", "ch1_key_basement", "key.basement", keyPos, clock.rotation,
            new Color(0.62f, 0.47f, 0.2f), "A heavy brass key, warm to the touch. The basement door.", "Unlock the basement door in the hall.",
            new Vector3(keyPos.x, tb.min.y + 0.02f, keyPos.z), clock.Find("Trunk_Door_Pivot").GetComponent<VCOpenable>());

        // A decoy: an old iron key behind the cupboard's outer-left glass door.
        Transform doorOL = cupboard.Find("Door_OL_Pivot/Door_OL");
        Bounds ob = WorldBounds(doorOL);
        Vector3 cupFront = Quaternion.Euler(0f, cupboard.eulerAngles.y, 0f) * Vector3.left;
        Vector3 oldPos = new Vector3(ob.center.x, ob.min.y + 0.03f, ob.center.z) - cupFront * 0.18f;
        Key(root, "VC_OldKey", "ch1_key_old", "key.old", oldPos, Quaternion.Euler(90f, 30f, 0f),
            new Color(0.2f, 0.2f, 0.21f), "An old iron key. It might fit something.", "",
            oldPos - Vector3.up * 0.012f, cupboard.Find("Door_OL_Pivot").GetComponent<VCOpenable>());

        // Scares: the clock chimes across the house when photo 2's drawer is opened; glass rattles in the
        // cupboard when its centre door opens.
        Scare(root, dresser.Find("Drawer_1_Pivot").GetComponent<VCOpenable>(), chime, 0.6f, 0.3f, "");
        AudioSource rattle = IB.AudioChild(cupboard, "GlassRattle");
        rattle.clip = IB.LoadClip("VC_Intro_Crackle.wav");
        rattle.playOnAwake = false;
        rattle.spatialBlend = 1f;
        rattle.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        Scare(root, cupboard.Find("Door_CR_Pivot").GetComponent<VCOpenable>(), rattle, 0.2f, 0.25f, "Something moved behind the glass.");

        // The locked door uses the keys.
        var door = root.GetComponentInChildren<VCLockedDoor>();
        var dso = new SerializedObject(door);
        dso.FindProperty("unlockClip").objectReferenceValue = IB.LoadClip("VC_Intro_Click.wav");
        dso.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void Photo(Transform parent, int number, string filePrefix, Vector3 position, Quaternion rotation, string backText, string memory, string objective, AudioClip pickClip)
    {
        string file = null;
        foreach (string f in System.IO.Directory.GetFiles(PhotoDir, filePrefix + "*.png")) { file = f.Replace('\\', '/'); break; }
        var photo = new GameObject("VC_MemoryPhoto" + number, typeof(Rigidbody), typeof(BoxCollider)).transform;
        photo.SetParent(parent, true);
        photo.SetPositionAndRotation(position, rotation);
        var rb = photo.GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        const float w = 0.24f, h = 0.17f;
        var box = photo.GetComponent<BoxCollider>();
        box.size = new Vector3(w + 0.02f, h + 0.02f, 0.03f);

        Material frame = Lit("VC_PhotoFrame", null, null, 0.3f);
        frame.SetColor("_BaseColor", new Color(0.16f, 0.1f, 0.06f));
        EditorUtility.SetDirty(frame);
        Box(photo, "Frame", new Vector3(0f, 0f, -0.006f), new Vector3(w + 0.03f, h + 0.03f, 0.012f), frame);
        Material picture = Lit("VC_MemoryPhoto" + number, file, null, 0.1f);
        Quad(photo, "Picture", new Vector3(0f, 0f, 0.0005f), Quaternion.Euler(0f, 180f, 0f), new Vector2(w, h), picture);
        Material back = Lit("VC_PhotoBack", null, null, 0.05f);
        back.SetColor("_BaseColor", new Color(0.78f, 0.72f, 0.6f));
        EditorUtility.SetDirty(back);
        Quad(photo, "Back", new Vector3(0f, 0f, -0.0125f), Quaternion.identity, new Vector2(w, h), back);
        if (!string.IsNullOrEmpty(backText))
        {
            var textGo = new GameObject("BackText");
            textGo.transform.SetParent(photo, false);
            textGo.transform.localPosition = new Vector3(0f, 0f, -0.0135f);
            textGo.transform.localRotation = Quaternion.identity;
            var tmp = textGo.AddComponent<TMPro.TextMeshPro>();
            tmp.text = backText;
            tmp.fontSize = 0.22f;
            tmp.color = new Color(0.15f, 0.12f, 0.1f);
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(w - 0.02f, h - 0.02f);
            // TextMeshPro reads toward -Z; the back faces -Z, so flip it to read from behind.
            textGo.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
        }

        var grab = photo.gameObject.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.throwOnDetach = false;
        grab.useDynamicAttach = true;
        var mp = photo.gameObject.AddComponent<VCMemoryPhoto>();
        var so = new SerializedObject(mp);
        so.FindProperty("number").intValue = number;
        so.FindProperty("memory").stringValue = memory;
        so.FindProperty("objective").stringValue = objective;
        so.FindProperty("backText").stringValue = backText ?? "";
        string unlitPath = MatDir + "/VC_MemoryPanelPhoto" + number + ".mat";
        var unlit = AssetDatabase.LoadAssetAtPath<Material>(unlitPath);
        if (unlit == null) { unlit = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(unlit, unlitPath); }
        if (file != null) unlit.SetTexture("_BaseMap", Tex(file, false));
        unlit.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(unlit);
        so.FindProperty("panelPicture").objectReferenceValue = unlit;
        so.FindProperty("pickClip").objectReferenceValue = pickClip;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void TwoSided(MeshFilter filter, string assetName)
    {
        Mesh src = filter.sharedMesh;
        if (src.name == assetName) return;
        string path = "Assets/VecnaCurse/Models/Furniture/" + assetName + ".asset";
        int n = src.vertexCount;
        Vector3[] v = src.vertices, nr = src.normals;
        Vector4[] tg = src.tangents;
        Vector2[] uv = src.uv;
        var verts = new Vector3[n * 2];
        var norms = new Vector3[n * 2];
        var tans = new Vector4[n * 2];
        var uvs = new Vector2[n * 2];
        for (int i = 0; i < n; i++)
        {
            verts[i] = verts[n + i] = v[i];
            norms[i] = nr[i];
            norms[n + i] = -nr[i];
            if (tg.Length == n) { tans[i] = tg[i]; tans[n + i] = new Vector4(-tg[i].x, -tg[i].y, -tg[i].z, tg[i].w); }
            if (uv.Length == n) uvs[i] = uvs[n + i] = uv[i];
        }
        int[] t = src.triangles;
        var tris = new int[t.Length * 2];
        for (int i = 0; i < t.Length; i += 3)
        {
            tris[i] = t[i]; tris[i + 1] = t[i + 1]; tris[i + 2] = t[i + 2];
            tris[t.Length + i] = t[i] + n; tris[t.Length + i + 1] = t[i + 2] + n; tris[t.Length + i + 2] = t[i + 1] + n;
        }
        var mesh = new Mesh { name = assetName };
        mesh.vertices = verts;
        mesh.normals = norms;
        mesh.tangents = tans;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        filter.sharedMesh = mesh;
    }

    static XRSimpleInteractable HandGrab(Transform hand)
    {
        var mf = hand.GetComponent<MeshFilter>();
        var col = hand.gameObject.AddComponent<BoxCollider>();
        col.center = mf.sharedMesh.bounds.center;
        col.size = mf.sharedMesh.bounds.size + Vector3.one * 0.035f;
        var simple = hand.gameObject.AddComponent<XRSimpleInteractable>();
        simple.colliders.Clear();
        simple.colliders.Add(col);
        return simple;
    }

    static void RevealWith(VCCollectableMarker marker, VCOpenable container)
    {
        if (marker == null || container == null) return;
        var so = new SerializedObject(marker);
        so.FindProperty("revealWith").objectReferenceValue = container;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Key(Transform root, string name, string id, string item, Vector3 position, Quaternion rotation, Color metal, string note, string objective, Vector3 ringAt, VCOpenable container)
    {
        var key = new GameObject(name, typeof(Rigidbody), typeof(BoxCollider)).transform;
        key.SetParent(root, false);
        key.SetPositionAndRotation(position, rotation);
        var rb = key.GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        key.GetComponent<BoxCollider>().size = new Vector3(0.08f, 0.17f, 0.05f);
        var visual = new GameObject("Visual").transform;
        visual.SetParent(key, false);
        Material m = Lit("VC_" + item.Replace('.', '_'), null, null, 0.6f);
        m.SetColor("_BaseColor", metal);
        m.SetFloat("_Metallic", 0.85f);
        EditorUtility.SetDirty(m);
        // Bow (ring), shaft and teeth, about 13 cm long so it reads in VR.
        var bow = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
        Object.DestroyImmediate(bow.GetComponent<Collider>());
        bow.name = "Bow"; bow.SetParent(visual, false);
        bow.localPosition = new Vector3(0f, 0.05f, 0f); bow.localRotation = Quaternion.Euler(90f, 0f, 0f);
        bow.localScale = new Vector3(0.045f, 0.006f, 0.045f);
        bow.GetComponent<Renderer>().sharedMaterial = m;
        Box(visual, "Shaft", new Vector3(0f, -0.015f, 0f), new Vector3(0.01f, 0.09f, 0.01f), m);
        Box(visual, "Tooth1", new Vector3(0.012f, -0.05f, 0f), new Vector3(0.016f, 0.012f, 0.008f), m);
        Box(visual, "Tooth2", new Vector3(0.01f, -0.032f, 0f), new Vector3(0.012f, 0.01f, 0.008f), m);
        foreach (Collider c in visual.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

        var grab = key.gameObject.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.throwOnDetach = false;
        VCCollectableMarker marker = VecnaCurseCheckpointBuilder.AddCollectableMarker(key, ringAt, 0.1f);
        Transform beam = marker.transform.Find("Beam");
        if (beam != null) Object.DestroyImmediate(beam.gameObject);
        RevealWith(marker, container);
        var pick = key.gameObject.AddComponent<VCPickup>();
        var so = new SerializedObject(pick);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("item").stringValue = item;
        so.FindProperty("visual").objectReferenceValue = visual;
        so.FindProperty("marker").objectReferenceValue = marker;
        so.FindProperty("pickClip").objectReferenceValue = IB.LoadClip("VC_Intro_Tick.wav");
        so.FindProperty("note").stringValue = note;
        so.FindProperty("noteTag").stringValue = "FOUND";
        so.FindProperty("objective").stringValue = objective;
        so.FindProperty("animate").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void Scare(Transform root, VCOpenable trigger, AudioSource source, float delay, float flash, string note)
    {
        var go = new GameObject("Scare_" + trigger.name);
        go.transform.SetParent(root, false);
        var scare = go.AddComponent<VCScare>();
        var so = new SerializedObject(scare);
        so.FindProperty("trigger").objectReferenceValue = trigger;
        so.FindProperty("source").objectReferenceValue = source;
        so.FindProperty("delay").floatValue = delay;
        so.FindProperty("flash").floatValue = flash;
        so.FindProperty("note").stringValue = note;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>A deep grandfather-clock bong, made once and saved as a WAV.</summary>
    static AudioClip ChimeClip()
    {
        const string path = "Assets/VecnaCurse/Audio/VC_ClockChime.wav";
        if (!System.IO.File.Exists(path))
        {
            const int rate = 44100;
            int n = rate * 5;
            var data = new float[n];
            float[] partials = { 1f, 2.01f, 2.76f, 4.07f, 5.43f };
            float[] gains = { 1f, 0.55f, 0.35f, 0.22f, 0.12f };
            for (int strike = 0; strike < 3; strike++)
            {
                int start = strike * rate * 3 / 2;
                for (int i = start; i < n; i++)
                {
                    float t = (i - start) / (float)rate;
                    float v = 0f;
                    for (int p = 0; p < partials.Length; p++)
                        v += gains[p] * Mathf.Sin(2f * Mathf.PI * 146.8f * partials[p] * t) * Mathf.Exp(-t * (0.9f + p * 0.7f));
                    data[i] += v * Mathf.Min(1f, t * 400f) * 0.32f;
                }
            }
            using (var f = new System.IO.FileStream(path, System.IO.FileMode.Create))
            using (var wr = new System.IO.BinaryWriter(f))
            {
                wr.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); wr.Write(36 + n * 2);
                wr.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); wr.Write(16); wr.Write((short)1); wr.Write((short)1);
                wr.Write(rate); wr.Write(rate * 2); wr.Write((short)2); wr.Write((short)16);
                wr.Write(System.Text.Encoding.ASCII.GetBytes("data")); wr.Write(n * 2);
                foreach (float v in data) wr.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32000f));
            }
            AssetDatabase.ImportAsset(path);
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    // ---------- Helpers ----------

    static Transform Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    static Renderer Quad(Transform parent, string name, Vector3 localPos, Quaternion rot, Vector2 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = rot;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    internal static Material Lit(string name, string baseMap, string normalMap, float smooth)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        if (baseMap != null) m.SetTexture("_BaseMap", Tex(baseMap, false));
        if (normalMap != null)
        {
            m.SetTexture("_BumpMap", Tex(normalMap, true));
            m.EnableKeyword("_NORMALMAP");
        }
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    internal static Material Glass(string name, string baseMap)
    {
        Material m = Lit(name, baseMap, null, 0.85f);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Writes base colour RGB plus an opacity map as alpha into one PNG and returns its path.</summary>
    static string CombineAlpha(string basePath, string opacityPath, string outPath)
    {
        string dir = System.IO.Path.GetDirectoryName(outPath);
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(dir), System.IO.Path.GetFileName(dir));
        var a = new Texture2D(2, 2); a.LoadImage(System.IO.File.ReadAllBytes(basePath));
        var o = new Texture2D(2, 2); o.LoadImage(System.IO.File.ReadAllBytes(opacityPath));
        const int size = 1024;
        var outTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                Color c = a.GetPixelBilinear(u, v);
                // Panes stay faintly visible; frames are solid.
                c.a = Mathf.Lerp(0.22f, 1f, o.GetPixelBilinear(u, v).grayscale);
                px[y * size + x] = c;
            }
        outTex.SetPixels(px);
        System.IO.File.WriteAllBytes(outPath, outTex.EncodeToPNG());
        Object.DestroyImmediate(a); Object.DestroyImmediate(o); Object.DestroyImmediate(outTex);
        AssetDatabase.ImportAsset(outPath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(outPath);
        ti.alphaIsTransparency = true;
        ti.SaveAndReimport();
        return outPath;
    }

    static Texture2D Tex(string path, bool normal)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        if (ti != null && (ti.maxTextureSize != 1024 || (normal && ti.textureType != TextureImporterType.NormalMap)))
        {
            ti.maxTextureSize = 1024;
            if (normal) ti.textureType = TextureImporterType.NormalMap;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
