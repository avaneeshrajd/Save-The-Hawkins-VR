using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using AB = VecnaCurseAmbienceBuilder;
using DB = VecnaCurseDemodogBuilder;
using IB = VecnaCurseIntroBuilder;
using Loot = VecnaCurseLoot;

/// <summary>
/// Milestones 30 to 32: Chapter 1 Acts 1, 2 and 3 content. One menu item per act, each safe to run again.
/// - Act 1: the friend's walkie on a porch crate (message cut off mid-sentence, static that leads to the house) and
///   the look-back scare on the street.
/// - Act 2: the wall phone that calls in the player's own voice, a fake checkpoint ring upstairs, and rings 5 and
///   6 that lead out of the house and back down the path.
/// - Act 3: three broken tape pieces down the street that make tape 4, the revolver and an ammo box moved into
///   town, the Christmas-lights wall that spells where the gate is, a two-demodog storm pack on a street NavMesh,
///   and rings 7 to 9 (ring 9 unlocks Push).
/// </summary>
public static class VecnaCurseActsBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string Chapter1 = "Assets/VecnaCurse/Prefabs/Chapter1/";

    // ================= Act 1 =================

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 30 Act 1 Setup")]
    public static void Act1()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        Transform root = Fresh("VC_Act1");

        // Friend's porch: a crate on the lawn in front of the first house on the right, the walkie on it.
        Vector3 crateTop = Crate(root, "VC_FriendCrate", new Vector3(8.6f, 0f, 25f));
        var walkie = new GameObject("VC_Walkie", typeof(Rigidbody), typeof(BoxCollider)).transform;
        walkie.SetParent(root, false);
        walkie.position = crateTop;
        walkie.rotation = Quaternion.Euler(0f, -70f, 0f);
        var visual = new GameObject("Visual").transform;
        visual.SetParent(walkie, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Chapter1 + "VC_WalkieTalkie.prefab"), visual);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        visual.localRotation = Quaternion.Euler(-80f, 0f, 0f); // lying on its back on the crate
        visual.localPosition = new Vector3(0f, 0.035f, 0.12f);
        var box = walkie.GetComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.035f, 0f);
        box.size = new Vector3(0.09f, 0.07f, 0.26f);
        walkie.GetComponent<Rigidbody>().isKinematic = true;
        Grab(walkie.gameObject);
        VCCollectableMarker marker = VecnaCurseCheckpointBuilder.AddCollectableMarker(walkie, crateTop, 0.3f);
        AudioSource loop = IB.AudioChild(walkie, "Static");
        loop.clip = AB.Clip("VC_Walkie_Static", () => Static(4f, 81, 0.5f));
        loop.loop = true;
        loop.playOnAwake = false;
        loop.spatialBlend = 0f;
        AudioSource clicks = IB.AudioChild(walkie, "Clicks");
        clicks.playOnAwake = false;
        clicks.spatialBlend = 0f;
        var wk = walkie.gameObject.AddComponent<VCWalkie>();
        var so = new SerializedObject(wk);
        so.FindProperty("visual").objectReferenceValue = visual;
        so.FindProperty("marker").objectReferenceValue = marker;
        so.FindProperty("staticLoop").objectReferenceValue = loop;
        so.FindProperty("clicks").objectReferenceValue = clicks;
        so.FindProperty("keyClip").objectReferenceValue = AB.Clip("VC_Walkie_Key", () => Static(0.25f, 82, 1f));
        so.FindProperty("burstClip").objectReferenceValue = AB.Clip("VC_Walkie_Burst", () => Static(0.9f, 83, 1f));
        so.FindProperty("beacon").objectReferenceValue = GameObject.Find("Checkpoint3").transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Look back down the street once past the third house: it is the Upside Down for two seconds.
        var scare = new GameObject("VC_LookBackScare").transform;
        scare.SetParent(root, false);
        AudioSource rumble = IB.AudioChild(scare, "Rumble");
        rumble.clip = AB.Clip("VC_LookBack_Rumble", Rumble);
        rumble.playOnAwake = false;
        rumble.spatialBlend = 0f;
        var lb = scare.gameObject.AddComponent<VCLookBackScare>();
        var lso = new SerializedObject(lb);
        lso.FindProperty("lightsRoot").objectReferenceValue = GameObject.Find("VC_StreetLights").transform;
        lso.FindProperty("rumble").objectReferenceValue = rumble;
        lso.ApplyModifiedPropertiesWithoutUndo();

        Save(scene, "Milestone 30: Act 1 walkie on the friend's crate, static beacon, look-back scare.");
    }

    // ================= Act 2 =================

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 31 Act 2 Setup")]
    public static void Act2()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        Transform root = Fresh("VC_Act2Scares");

        // The wall phone in the ground-floor hall (east wall), rings after photo 3.
        var phone = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Chapter1 + "VC_WallPhone.prefab"), root);
        phone.name = "VC_HallPhone";
        phone.transform.SetPositionAndRotation(new Vector3(400.8f, 1.35f, 10.3f), Quaternion.Euler(0f, -90f, 0f));
        phone.transform.localScale = Vector3.one * 1.4f;
        AudioSource ringer = IB.AudioChild(phone.transform, "Ringer");
        ringer.clip = AB.Clip("VC_Phone_Ring", Ring);
        ringer.loop = true;
        ringer.playOnAwake = false;
        ringer.spatialBlend = 1f;
        ringer.maxDistance = 25f;
        AudioSource line = IB.AudioChild(phone.transform, "Line");
        line.playOnAwake = false;
        line.spatialBlend = 0f;
        var call = phone.AddComponent<VCPhoneCall>();
        var cso = new SerializedObject(call);
        cso.FindProperty("ringer").objectReferenceValue = ringer;
        cso.FindProperty("line").objectReferenceValue = line;
        cso.FindProperty("breathClip").objectReferenceValue = AB.Clip("VC_Phone_Breath", Breath);
        cso.FindProperty("deadClip").objectReferenceValue = AB.Clip("VC_Phone_Dead", DeadTone);
        var hands = cso.FindProperty("hands");
        var handList = Hands();
        hands.arraySize = handList.Count;
        for (int i = 0; i < handList.Count; i++) hands.GetArrayElementAtIndex(i).objectReferenceValue = handList[i];
        cso.ApplyModifiedPropertiesWithoutUndo();

        // A fake checkpoint ring in the upper hall: a copy of ring 1's look, with the trap script instead.
        GameObject template = GameObject.Find("Checkpoint1");
        var fake = Object.Instantiate(template, root);
        fake.name = "VC_FakeRing";
        Object.DestroyImmediate(fake.GetComponent<VCCheckpointRing>());
        fake.transform.position = Ground(new Vector3(401.6f, 4.5f, 6.4f), 3f);
        AudioSource scream = IB.AudioChild(fake.transform, "Scream");
        scream.clip = AB.Clip("VC_FakeRing_Scream", () => DB.Screech(98, 1.8f, 1800f, 500f));
        scream.playOnAwake = false;
        scream.spatialBlend = 0f;
        var fr = fake.AddComponent<VCFakeRing>();
        var fso = new SerializedObject(fr);
        var glows = new List<Renderer>(fake.GetComponentsInChildren<Renderer>());
        var gp = fso.FindProperty("glows");
        gp.arraySize = glows.Count;
        for (int i = 0; i < glows.Count; i++) gp.GetArrayElementAtIndex(i).objectReferenceValue = glows[i];
        fso.FindProperty("spin").objectReferenceValue = fake.transform.Find("Spin");
        fso.FindProperty("scream").objectReferenceValue = scream;
        var near = new List<Light>();
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type != LightType.Directional && Vector3.Distance(l.transform.position, fake.transform.position) < 7f) near.Add(l);
        var lp = fso.FindProperty("lights");
        lp.arraySize = near.Count;
        for (int i = 0; i < near.Count; i++) lp.GetArrayElementAtIndex(i).objectReferenceValue = near[i];
        fso.ApplyModifiedPropertiesWithoutUndo();

        // Rings 5 and 6: out of the house, then back down the path to the street.
        AddRing(5, new Vector3(400.6f, 0f, 2.4f), 2f, "Get out of the Creel House.");
        AddRing(6, new Vector3(0f, 0f, 112f), 20f, "Walk back down to the street.");

        Save(scene, "Milestone 31: Act 2 hall phone, fake ring upstairs, rings 5 and 6.");
    }

    // ================= Act 3 =================

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 32 Act 3 Setup")]
    public static void Act3()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        Transform root = Fresh("VC_Act3");
        root.gameObject.AddComponent<VCActDirector>();

        // Three broken tape pieces down the street.
        var cassette = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter1 + "VC_Cassette.prefab");
        Vector3[] parts = { new Vector3(-8.4f, 0f, 84f), new Vector3(8.8f, 0f, 57f), new Vector3(-8.6f, 0f, 31f) };
        for (int i = 0; i < parts.Length; i++)
            Pickup(root, "VC_TapePart" + (i + 1), "tapepart" + (i + 1), "tapepart", Ground(parts[i], 5f), cassette, 1.3f,
                $"A piece of a smashed cassette ({i + 1} of 3). The label says \"...GATE...\".", "TAPE PIECE");

        // Tape 4 on the Walkman.
        var walkman = Object.FindFirstObjectByType<VCWalkman>(FindObjectsInactive.Include);
        var wso = new SerializedObject(walkman);
        AudioClip song = VecnaCurseWalkmanBuilder.Song("VC_Tape4_TheGate", 76f, 16, 74,
            new[] { new[] { 52, 55, 59 }, new[] { 48, 52, 55 }, new[] { 50, 53, 57 }, new[] { 47, 50, 54 } }, new[] { 0, 2, 1, 2, 1, 0, 2, 1 }, false);
        AB.Stream(AssetDatabase.GetAssetPath(song));
        var tapes = wso.FindProperty("tapes");
        tapes.arraySize = 4;
        tapes.GetArrayElementAtIndex(3).objectReferenceValue = song;
        var names = wso.FindProperty("tapeNames");
        names.arraySize = 4;
        names.GetArrayElementAtIndex(3).stringValue = "THE GATE";
        wso.ApplyModifiedPropertiesWithoutUndo();

        // The revolver and one ammo box move into town, on a crate by the lights wall (design: found in Act 3).
        Vector3 gunTop = Crate(root, "VC_GunCrate", new Vector3(-6.4f, 0f, 93.5f));
        MoveTo("VC_Revolver", gunTop + new Vector3(0f, 0.03f, 0f), Quaternion.Euler(0f, 90f, 90f));
        MoveTo("VC_AmmoBox1", gunTop + new Vector3(0.2f, 0f, 0.18f), Quaternion.Euler(0f, 20f, 0f));

        LightsWall(root, new Vector3(-9.2f, 0f, 100f));

        // Storm pack: two demodogs that wake when the lights finish, on a NavMesh over the street.
        GameObject old = GameObject.Find("VC_NavMesh_Hawkins");
        if (old != null) Object.DestroyImmediate(old);
        DB.Bake("VC_NavMesh_Hawkins", new Vector3(0f, 2f, 70f), new Vector3(52f, 12f, 150f));
        var live = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter1 + "VC_DemodogLive.prefab");
        var pack = new[] { (new Vector3(-15f, 0f, 104f), "storm_pack_a"), (new Vector3(-13f, 0f, 90f), "storm_pack_b") };
        foreach (var (at, id) in pack)
        {
            var dog = (GameObject)PrefabUtility.InstantiatePrefab(live, root);
            dog.name = "VC_Demodog_" + id;
            Vector3 p = UnityEngine.AI.NavMesh.SamplePosition(at, out UnityEngine.AI.NavMeshHit h, 4f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : at;
            dog.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 90f, 0f));
            var dso = new SerializedObject(dog.GetComponent<VCDemodog>());
            dso.FindProperty("id").stringValue = id;
            dso.FindProperty("wakeItem").stringValue = "lights.spelled";
            dso.FindProperty("wakeRange").floatValue = 35f;
            dso.FindProperty("wakeDelay").floatValue = 0.8f;
            dso.ApplyModifiedPropertiesWithoutUndo();
        }

        AddRing(7, new Vector3(0f, 0f, 44f), 20f, "Three pieces of a broken tape are lying down the street. Find them.");
        AddRing(8, new Vector3(-5.5f, 0f, 99f), 20f, "Find the flickering Christmas lights.");
        AddRing(9, new Vector3(1.5f, 0f, 121f), 20f, "Go back to the Creel porch.");
        var cp = Object.FindFirstObjectByType<VCCheckpoints>();
        var cpso = new SerializedObject(cp);
        cpso.FindProperty("pendingObjective").stringValue = "Go down to the Creel basement. The gate is in the secret room.";
        cpso.ApplyModifiedPropertiesWithoutUndo();

        StoryLocks(root);
        Save(scene, "Milestone 32: Act 3 tape pieces, tape 4, revolver in town, lights wall, storm pack, rings 7 to 9.");
    }

    /// <summary>
    /// Keeps the story in order. The basement gate stays shut until checkpoint 9 (the lights have named it); before, it could
    /// be crossed in Act 2, which skipped Act 3 and left every later checkpoint unreachable. The revolver, its ammo and the
    /// tape pieces appear with Act 3 (checkpoint 6), instead of lying on the street from the first minute.
    /// </summary>
    internal static void StoryLocks(Transform root)
    {
        foreach (string old in new[] { "VC_MemoryGateLock", "VC_Act3Finds" })
        {
            Transform t = root.Find(old);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }
        AudioClip open = AB.Clip("VC_Rift_Open", () => DB.Screech(108, 2.5f, 120f, 600f));
        Lock(root, "VC_MemoryGateLock", 9, "", new[] { "VC_Portal_MemoryGate", "VC_Portal_MemoryGate_Gate", "VC_Portal_MemoryGate_Glow" }, open,
            "Something tears open deep under the Creel House.\nThe gate is in the secret room, in the basement.");
        Lock(root, "VC_Act3Finds", 6, VCRevolver.Item, new[] { "VC_Revolver", "VC_AmmoBox1", "VC_TapePart1", "VC_TapePart2", "VC_TapePart3" }, null, "");
    }

    static void Lock(Transform root, string name, int checkpoint, string orItem, string[] parts, AudioClip clip, string note)
    {
        var g = new GameObject(name);
        g.transform.SetParent(root, false);
        var so = new SerializedObject(g.AddComponent<VCPortalGate>());
        var found = new List<GameObject>();
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (System.Array.IndexOf(parts, t.name) >= 0 && (t.parent == null || t.parent.name != t.name)) found.Add(t.gameObject); // not a model child of the same name
        if (found.Count != parts.Length) Debug.LogWarning($"[VecnaCurse] {name}: found {found.Count} of {parts.Length} parts.");
        var list = so.FindProperty("parts");
        list.arraySize = found.Count;
        for (int i = 0; i < found.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = found[i];
        so.FindProperty("item").stringValue = orItem;
        so.FindProperty("needCount").intValue = 1;
        so.FindProperty("needCheckpoint").intValue = checkpoint;
        so.FindProperty("openNote").stringValue = note;
        if (clip != null)
        {
            AudioSource source = IB.AudioChild(g.transform, "Open");
            source.clip = clip;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            so.FindProperty("openSound").objectReferenceValue = source;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ================= Helpers =================

    internal static Transform Fresh(string name)
    {
        GameObject old = GameObject.Find(name);
        if (old != null) Object.DestroyImmediate(old);
        return new GameObject(name).transform;
    }

    internal static void Save(UnityEngine.SceneManagement.Scene scene, string log)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[VecnaCurse] " + log);
    }

    internal static Vector3 Ground(Vector3 p, float castFrom)
    {
        return Physics.Raycast(new Vector3(p.x, p.y + castFrom, p.z), Vector3.down, out RaycastHit hit, castFrom + 4f, ~0, QueryTriggerInteraction.Ignore)
            ? hit.point : p;
    }

    static void Grab(GameObject g)
    {
        var grab = g.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.throwOnDetach = false;
    }

    /// <summary>A slatted wooden crate standing on the ground; returns the middle of its top.</summary>
    internal static Vector3 Crate(Transform root, string name, Vector3 at)
    {
        Vector3 g = Ground(at, 5f);
        var kit = VecnaCurseCreelInteriorBuilder.PrepareKit();
        var holder = new GameObject(name, typeof(BoxCollider)).transform;
        holder.SetParent(root, false);
        holder.position = g;
        var box = holder.GetComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.3f, 0f);
        box.size = new Vector3(0.7f, 0.6f, 0.6f);
        VecnaCurseRealmKit.Instance(holder, "Mesh", kit["Crate"], Matrix4x4.Scale(new Vector3(1.13f, 1f, 1f)));
        return g + Vector3.up * 0.6f;
    }

    internal static void Pickup(Transform root, string name, string id, string item, Vector3 at, GameObject model, float scale, string note, string tag)
    {
        var pick = new GameObject(name, typeof(Rigidbody), typeof(BoxCollider)).transform;
        pick.SetParent(root, false);
        pick.position = at + Vector3.up * 0.03f;
        pick.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        var visual = new GameObject("Visual").transform;
        visual.SetParent(pick, false);
        var m = (GameObject)PrefabUtility.InstantiatePrefab(model, visual);
        PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        m.transform.localScale *= scale;
        var col = pick.GetComponent<BoxCollider>();
        col.size = new Vector3(0.16f, 0.05f, 0.11f);
        pick.GetComponent<Rigidbody>().isKinematic = true;
        Grab(pick.gameObject);
        var pu = pick.gameObject.AddComponent<VCPickup>();
        var so = new SerializedObject(pu);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("item").stringValue = item;
        so.FindProperty("amount").intValue = 1;
        so.FindProperty("visual").objectReferenceValue = visual;
        so.FindProperty("note").stringValue = note;
        so.FindProperty("noteTag").stringValue = tag;
        so.FindProperty("pickClip").objectReferenceValue = IB.LoadClip("VC_Intro_Tick.wav");
        so.FindProperty("marker").objectReferenceValue = VecnaCurseCheckpointBuilder.AddCollectableMarker(pick, at + Vector3.up * 0.003f, 0.3f);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void MoveTo(string name, Vector3 pos, Quaternion rot)
    {
        GameObject g = GameObject.Find(name);
        if (g == null) { Debug.LogWarning("[VecnaCurse] Not found to move: " + name); return; }
        g.transform.SetPositionAndRotation(pos, rot);
        // Its pickup marker should still sit on the ground under it.
        var marker = g.GetComponentInChildren<VCCollectableMarker>(true);
        if (marker != null) marker.transform.SetPositionAndRotation(new Vector3(pos.x, pos.y - 0.02f, pos.z), Quaternion.identity);
    }

    static List<Transform> Hands()
    {
        var list = new List<Transform>();
        foreach (Transform t in Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>().GetComponentsInChildren<Transform>(true))
            if (t.name == "Left Controller" || t.name == "Right Controller") list.Add(t);
        return list;
    }

    /// <summary>Adds (or replaces) checkpoint ring N by copying ring 1, then re-orders the chapter's ring list.</summary>
    internal static void AddRing(int number, Vector3 at, float castFrom, string objective)
    {
        Transform parent = GameObject.Find("VC_Checkpoints").transform;
        Transform old = parent.Find("Checkpoint" + number);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var ring = Object.Instantiate(GameObject.Find("Checkpoint1"), parent);
        ring.name = "Checkpoint" + number;
        ring.transform.position = Ground(at, castFrom);
        var rso = new SerializedObject(ring.GetComponent<VCCheckpointRing>());
        rso.FindProperty("objective").stringValue = objective;
        rso.ApplyModifiedPropertiesWithoutUndo();

        var rings = new SortedDictionary<int, VCCheckpointRing>();
        foreach (Transform c in parent)
        {
            Match m = Regex.Match(c.name, @"^Checkpoint(\d+)$");
            if (m.Success && c.GetComponent<VCCheckpointRing>() != null) rings[int.Parse(m.Groups[1].Value)] = c.GetComponent<VCCheckpointRing>();
        }
        var cso = new SerializedObject(parent.GetComponent<VCCheckpoints>());
        var list = cso.FindProperty("rings");
        list.arraySize = rings.Count;
        int i = 0;
        foreach (var kv in rings) list.GetArrayElementAtIndex(i++).objectReferenceValue = kv.Value;
        cso.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>A painted alphabet wall with a coloured bulb over each letter, facing the road (+X).</summary>
    static void LightsWall(Transform root, Vector3 at)
    {
        Vector3 g = Ground(at, 5f);
        var wall = new GameObject("VC_LightsWall").transform;
        wall.SetParent(root, false);
        wall.SetPositionAndRotation(g, Quaternion.Euler(0f, 90f, 0f)); // local +Z faces the road
        var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "Board";
        board.transform.SetParent(wall, false);
        board.transform.localPosition = new Vector3(0f, 1.4f, -0.08f);
        board.transform.localScale = new Vector3(5.6f, 2.6f, 0.12f);
        board.GetComponent<Renderer>().sharedMaterial = Loot.Lit("VC_LightsWallPaint", new Color(0.62f, 0.58f, 0.5f));
        Material wire = Loot.Lit("VC_LightsWire", new Color(0.05f, 0.08f, 0.05f));
        var bulbs = new Renderer[26];
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        for (int i = 0; i < 26; i++)
        {
            int row = i < 9 ? 0 : i < 18 ? 1 : 2;
            int col = row == 0 ? i : row == 1 ? i - 9 : i - 18;
            int perRow = row == 2 ? 8 : 9;
            float x = -(col - (perRow - 1) / 2f) * 0.58f; // local +X points left as seen from the road
            float y = 2.25f - row * 0.8f;
            var letter = new GameObject("Letter_" + (char)('A' + i), typeof(TextMeshPro));
            letter.transform.SetParent(wall, false);
            letter.transform.localPosition = new Vector3(x, y - 0.32f, 0.0f);
            letter.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var tmp = letter.GetComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = ((char)('A' + i)).ToString();
            tmp.fontSize = 3.2f;
            tmp.color = new Color(0.08f, 0.06f, 0.05f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(0.5f, 0.5f);
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "Bulb_" + (char)('A' + i);
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.transform.SetParent(wall, false);
            bulb.transform.localPosition = new Vector3(x, y + 0.02f, 0.03f);
            bulb.transform.localScale = new Vector3(0.07f, 0.1f, 0.07f);
            bulb.GetComponent<Renderer>().sharedMaterial = IB.UnlitMaterial("VC_LightsBulb", Color.white, false);
            bulbs[i] = bulb.GetComponent<Renderer>();
        }
        for (int row = 0; row < 3; row++)
        {
            var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = "Wire" + row;
            Object.DestroyImmediate(w.GetComponent<Collider>());
            w.transform.SetParent(wall, false);
            w.transform.localPosition = new Vector3(0f, 2.33f - row * 0.8f, 0.02f);
            w.transform.localScale = new Vector3(5.3f, 0.012f, 0.012f);
            w.GetComponent<Renderer>().sharedMaterial = wire;
        }
        var lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(wall, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.6f, 1.2f);
        var glow = lightGo.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.range = 7f;
        glow.intensity = 0f;
        AudioSource buzz = IB.AudioChild(wall, "Buzz");
        buzz.clip = AB.Clip("VC_Lights_Buzz", Buzz);
        buzz.playOnAwake = false;
        buzz.spatialBlend = 1f;
        var lw = wall.gameObject.AddComponent<VCLightsWall>();
        var so = new SerializedObject(lw);
        var bp = so.FindProperty("bulbs");
        bp.arraySize = 26;
        for (int i = 0; i < 26; i++) bp.GetArrayElementAtIndex(i).objectReferenceValue = bulbs[i];
        so.FindProperty("glow").objectReferenceValue = glow;
        so.FindProperty("buzz").objectReferenceValue = buzz;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ================= Sounds =================

    /// <summary>Radio static: band-limited noise with crackle; loops cleanly enough at its length.</summary>
    internal static float[] Static(float seconds, int seed, float level)
    {
        var rnd = new System.Random(seed);
        int n = (int)(AB.Rate * seconds);
        var d = new float[n];
        float lp = 0f, hp = 0f;
        for (int i = 0; i < n; i++)
        {
            float x = (float)rnd.NextDouble() * 2f - 1f;
            lp += (x - lp) * 0.45f;
            hp = lp - hp * 0.2f;
            float crackle = rnd.NextDouble() < 0.002 ? ((float)rnd.NextDouble() * 2f - 1f) * 3f : 0f;
            float edge = Mathf.Min(1f, i / 200f) * Mathf.Min(1f, (n - i) / 200f);
            d[i] = Mathf.Clamp((hp * 0.35f + crackle) * level * edge, -0.95f, 0.95f);
        }
        return d;
    }

    /// <summary>An old bell telephone: two seconds of a 20 Hz-warbled double bell, then four of silence.</summary>
    static float[] Ring()
    {
        int n = AB.Rate * 6;
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            if (t > 2f) break;
            float clap = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 20f * t));
            float bell = Mathf.Sin(2f * Mathf.PI * 1250f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 1630f * t);
            d[i] = bell * (0.6f + 0.4f * clap) * 0.3f * Mathf.Min(1f, (2f - t) * 20f);
        }
        return d;
    }

    static float[] Breath()
    {
        var rnd = new System.Random(84);
        int n = (int)(AB.Rate * 1.8f);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            lp += (((float)rnd.NextDouble() * 2f - 1f) - lp) * 0.06f;
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.8f));
            d[i] = lp * env * 2.2f;
        }
        return d;
    }

    static float[] DeadTone()
    {
        int n = (int)(AB.Rate * 2.5f);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            d[i] = (Mathf.Sin(2f * Mathf.PI * 480f * t) + Mathf.Sin(2f * Mathf.PI * 620f * t)) * 0.12f * (Mathf.Repeat(t, 0.5f) < 0.25f ? 1f : 0f);
        }
        return d;
    }

    internal static float[] Rumble()
    {
        var rnd = new System.Random(85);
        int n = (int)(AB.Rate * 2.4f);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            lp += (((float)rnd.NextDouble() * 2f - 1f) - lp) * 0.01f;
            float env = Mathf.Min(1f, t * 2f) * Mathf.Min(1f, (2.4f - t) * 3f);
            d[i] = Mathf.Clamp((lp * 8f + Mathf.Sin(2f * Mathf.PI * 38f * t) * 0.3f) * env, -0.9f, 0.9f);
        }
        return d;
    }

    internal static float[] Buzz()
    {
        int n = (int)(AB.Rate * 0.7f);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float saw = 2f * Mathf.Repeat(120f * t, 1f) - 1f;
            d[i] = saw * 0.12f * Mathf.Min(1f, t * 50f) * Mathf.Min(1f, (0.7f - t) * 30f);
        }
        return d;
    }
}
