using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using IB = VecnaCurseIntroBuilder;
using AB = VecnaCurseAmbienceBuilder;
using A2 = VecnaCurseAct2Builder;
using Loot = VecnaCurseLoot;

/// <summary>
/// Creel House upper floor (Session 28). The rooms, walls, stairs and kit furniture come from the interior build
/// (<see cref="VecnaCurseCreelInteriorBuilder"/>, run it first); this adds what the player uses up there:
/// - Daughter's room: memory photo 4 on the bed, a doll, a toy chest holding tape 3, and the music box that
///   starts playing when the player comes upstairs or the basement door refuses to open.
/// - Master bedroom: a second dresser (drawers and doors with loot) and a wardrobe.
/// - Bathroom: clawfoot tub, sink, toilet, a medicine cabinet with a mirror door (medkit inside) and the
///   light scare: the bulb dies and a figure with red eyes shows in the mirror.
/// - Store room: shelves, crates and two search boxes. Landing: a flare box on the side table.
/// - Loose floorboards that creak, and the basement door now also needs memory 4.
/// Run after the Act 2 and milestone 25 setups.
/// </summary>
public static class VecnaCurseUpperFloorBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string MatDir = "Assets/VecnaCurse/Materials/Furniture";
    const float X = 400f;
    const float U = VecnaCurseCreelInteriorBuilder.U;
    const float WallT = 0.12f;

    [MenuItem("Save The Hawkins/Vecna Curse/Run Upper Floor Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_UpperFloor");
        if (old != null) Object.DestroyImmediate(old);
        if (GameObject.Find("VC_UpperStairs") == null)
        {
            Debug.LogError("[VecnaCurse] The upper floor shell is missing. Run the Milestone 10 Creel Rooms Build first.");
            return;
        }
        var root = new GameObject("VC_UpperFloor").transform;

        // The interior rebuild brings back the kit flashlight prop; the real flashlight replaced it.
        GameObject prop = GameObject.Find("VC_Prop_Flashlight");
        if (prop != null && GameObject.Find("VC_Flashlight") != null) prop.SetActive(false);

        AudioClip creak = IB.LoadClip("VC_Intro_Snap.wav");
        AudioClip thunk = IB.LoadClip("VC_Intro_Click.wav");

        DaughterRoom(root, creak);
        MasterBedroom(root, creak, thunk);
        Bathroom(root, creak);
        StoreRoom(root);
        Landing(root);
        Creaks(root);
        GateBasementDoor();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[VecnaCurse] Upper floor: daughter's room, master bedroom, bathroom, store room and landing built.");
    }

    // ---------- Daughter's room ----------

    static void DaughterRoom(Transform root, AudioClip creak)
    {
        var room = new GameObject("DaughterRoom").transform;
        room.SetParent(root, false);
        Material wood = Loot.Lit("VC_ToyChestWood", new Color(0.36f, 0.22f, 0.13f));
        Material band = Loot.Lit("VC_ToyChestBand", new Color(0.18f, 0.16f, 0.14f));

        // Toy chest at the foot of the bed; tape 3 waits inside.
        Transform chest = Loot.SearchBox(room, "VC_ToyChest", "upper_toychest", new Vector3(X - 6.3f, U, 5.6f), 0f, null, 0f,
            wood, band, new Vector3(0.72f, 0.42f, 0.42f), null, creak);
        VCOpenable chestLid = chest.Find("Lid_Pivot").GetComponent<VCOpenable>();
        VecnaCurseWalkmanBuilder.Tape(room, 3, chest.TransformPoint(new Vector3(0.12f, 0.025f, -0.04f)), "RUNNING UP");
        Transform tape = room.Find("VC_Tape3");
        foreach (VCCollectableMarker m in tape.GetComponentsInChildren<VCCollectableMarker>(true))
        {
            var mso = new SerializedObject(m);
            mso.FindProperty("revealWith").objectReferenceValue = chestLid;
            mso.ApplyModifiedPropertiesWithoutUndo();
            m.transform.localScale *= 0.6f;
        }

        // Memory photo 4 lies on the bed; the doll sits against the pillow.
        Vector3 bedTop = VecnaCurseSlingshotBuilder.TopAt(new Vector3(X - 6.3f, U + 1.2f, 6.75f), U);
        A2.Photo(room, 4, "Girl_and_mother", bedTop + Vector3.up * 0.014f, Quaternion.LookRotation(Vector3.up, Vector3.back) * Quaternion.Euler(0f, 0f, 12f),
            "He was standing there again last night.\nHe wasn't blinking.\n- M.",
            "Autumn, 1959. The lights flickered whenever he was angry. His little sister stopped sleeping in the dark. Mother kept her close, and kept watching the door.",
            "", creak);
        var photo = room.Find("VC_MemoryPhoto4").GetComponent<VCMemoryPhoto>();
        var pso = new SerializedObject(photo);
        pso.FindProperty("ifItem").stringValue = "key.basement";
        pso.FindProperty("objectiveWithItem").stringValue = "Unlock the basement door in the hall. Nothing holds it now.";
        pso.ApplyModifiedPropertiesWithoutUndo();
        Vector3 pillow = VecnaCurseSlingshotBuilder.TopAt(new Vector3(X - 6.0f, U + 1.2f, 7.45f), U);
        Doll(room, pillow, Quaternion.Euler(0f, 180f, 0f));

        // Music box on the nightstand.
        Vector3 table = VecnaCurseSlingshotBuilder.TopAt(new Vector3(X - 7.55f, U + 1.2f, 7.62f), U);
        MusicBox(room, table, Quaternion.Euler(0f, 160f, 0f));
    }

    const string DollModel = "Assets/Resources/squid-game-giant-doll/source/Enim Girl.fbx";
    const string DollTexture = "Assets/Resources/squid-game-giant-doll/textures/Mei_TEX3.png";
    const float DollHeight = 0.32f;

    static void Doll(Transform parent, Vector3 seat, Quaternion facing)
    {
        var doll = new GameObject("VC_Doll").transform;
        doll.SetParent(parent, false);
        doll.SetPositionAndRotation(seat, facing);
        if (ModelDoll(doll)) return;
        Material porcelain = Loot.Lit("VC_DollPorcelain", new Color(0.86f, 0.8f, 0.74f));
        Material dress = Loot.Lit("VC_DollDress", new Color(0.5f, 0.42f, 0.44f));
        Material hair = Loot.Lit("VC_DollHair", new Color(0.22f, 0.13f, 0.07f));
        Material eye = Loot.Lit("VC_DollEye", new Color(0.03f, 0.03f, 0.03f));
        Prim(doll, PrimitiveType.Cylinder, "Dress", new Vector3(0f, 0.06f, 0f), new Vector3(0.11f, 0.06f, 0.09f), dress);
        Prim(doll, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.13f, 0f), new Vector3(0.07f, 0.06f, 0.05f), dress);
        Prim(doll, PrimitiveType.Sphere, "Head", new Vector3(0f, 0.22f, 0f), new Vector3(0.075f, 0.08f, 0.075f), porcelain);
        Prim(doll, PrimitiveType.Sphere, "Hair", new Vector3(0f, 0.235f, -0.008f), new Vector3(0.082f, 0.07f, 0.08f), hair);
        Prim(doll, PrimitiveType.Sphere, "EyeL", new Vector3(-0.015f, 0.222f, 0.034f), Vector3.one * 0.012f, eye);
        Prim(doll, PrimitiveType.Sphere, "EyeR", new Vector3(0.015f, 0.222f, 0.034f), Vector3.one * 0.012f, eye);
        Prim(doll, PrimitiveType.Capsule, "LegL", new Vector3(-0.02f, 0.02f, 0.06f), new Vector3(0.025f, 0.04f, 0.025f), porcelain).localRotation = Quaternion.Euler(90f, 0f, 0f);
        Prim(doll, PrimitiveType.Capsule, "LegR", new Vector3(0.02f, 0.02f, 0.06f), new Vector3(0.025f, 0.04f, 0.025f), porcelain).localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    /// <summary>
    /// The owner's doll model, standing against the pillow. Its skinned meshes are baked once into static meshes
    /// (saved next to the other upper-floor assets) so the Quest does no skinning for a prop that never moves.
    /// Returns false if the model is missing, so the primitive doll is built instead.
    /// </summary>
    static bool ModelDoll(Transform doll)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(DollModel);
        if (source == null) return false;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(DollTexture);
        Material mat = Loot.Lit("VC_DollModel", Color.white);
        mat.SetTexture("_BaseMap", tex);
        mat.SetFloat("_Smoothness", 0.35f);
        EditorUtility.SetDirty(mat);

        var temp = (GameObject)Object.Instantiate(source);
        temp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        temp.transform.localScale = Vector3.one;
        // The model comes in a T-pose (Mixamo rig): drop both arms to the sides before baking.
        foreach (Transform bone in temp.GetComponentsInChildren<Transform>())
        {
            if (bone.name.EndsWith("LeftArm")) bone.rotation = Quaternion.AngleAxis(72f, Vector3.forward) * bone.rotation;
            else if (bone.name.EndsWith("RightArm")) bone.rotation = Quaternion.AngleAxis(-72f, Vector3.forward) * bone.rotation;
        }
        var model = new GameObject("Model").transform;
        model.SetParent(doll, false);
        const string folder = "Assets/VecnaCurse/Models/Chapter1/Doll";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/VecnaCurse/Models/Chapter1", "Doll");
        int i = 0;
        foreach (SkinnedMeshRenderer smr in temp.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var baked = new Mesh { name = "VC_Doll_" + i };
            smr.BakeMesh(baked, true);
            // BakeMesh gives vertices in the renderer's space: keep its world placement in the temp copy.
            string path = folder + "/VC_Doll_" + i + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(baked, path);
            var part = new GameObject("Part" + i, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(model, false);
            part.transform.localPosition = smr.transform.position;
            part.transform.localRotation = smr.transform.rotation;
            part.GetComponent<MeshFilter>().sharedMesh = baked;
            part.GetComponent<MeshRenderer>().sharedMaterial = mat;
            i++;
        }
        Object.DestroyImmediate(temp);
        if (i == 0) { Object.DestroyImmediate(model.gameObject); return false; }

        // Scale to doll size and stand the feet on the seat point.
        Bounds b = Bounds(model);
        float k = DollHeight / Mathf.Max(0.0001f, b.size.y);
        model.localScale = Vector3.one * k;
        b = Bounds(model);
        model.position += new Vector3(doll.position.x - b.center.x, doll.position.y - b.min.y, doll.position.z - b.center.z);
        return true;
    }

    static Bounds Bounds(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void MusicBox(Transform parent, Vector3 top, Quaternion facing)
    {
        var box = new GameObject("VC_MusicBox").transform;
        box.SetParent(parent, false);
        box.SetPositionAndRotation(top + new Vector3(-0.08f, 0f, 0f), facing);
        Material wood = Loot.Lit("VC_MusicBoxWood", new Color(0.3f, 0.12f, 0.08f));
        Material brass = Loot.Lit("VC_MusicBoxBrass", new Color(0.6f, 0.46f, 0.2f));
        Material velvet = Loot.Lit("VC_MusicBoxVelvet", new Color(0.35f, 0.05f, 0.08f));
        const float w = 0.16f, d = 0.11f, h = 0.07f;
        Prim(box, PrimitiveType.Cube, "Body", new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), wood);
        Prim(box, PrimitiveType.Cube, "Velvet", new Vector3(0f, h + 0.0005f, 0f), new Vector3(w - 0.02f, 0.001f, d - 0.02f), velvet);
        Prim(box, PrimitiveType.Cylinder, "Crank", new Vector3(w * 0.5f + 0.01f, h * 0.5f, 0f), new Vector3(0.01f, 0.01f, 0.01f), brass).localRotation = Quaternion.Euler(0f, 0f, 90f);
        // A tiny dancer that turns while it plays.
        Prim(box, PrimitiveType.Capsule, "Dancer", new Vector3(0f, h + 0.02f, 0f), new Vector3(0.012f, 0.02f, 0.012f), Loot.Lit("VC_DollPorcelain", new Color(0.86f, 0.8f, 0.74f)));
        var lid = new GameObject("Lid").transform;
        lid.SetParent(box, false);
        lid.localPosition = new Vector3(0f, h, d * 0.5f); // hinge on the back edge
        Prim(lid, PrimitiveType.Cube, "LidPanel", new Vector3(0f, 0.008f, -d * 0.5f), new Vector3(w + 0.006f, 0.016f, d + 0.006f), wood);
        Prim(lid, PrimitiveType.Cube, "Inlay", new Vector3(0f, 0.0165f, -d * 0.5f), new Vector3(0.06f, 0.001f, 0.04f), brass);

        AudioSource source = IB.AudioChild(box, "Tune");
        source.clip = AB.Clip("VC_MusicBox_Lullaby", Lullaby);
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.minDistance = 1.2f;
        source.maxDistance = 16f;
        source.rolloffMode = AudioRolloffMode.Linear;
        var mb = box.gameObject.AddComponent<VCMusicBox>();
        var so = new SerializedObject(mb);
        so.FindProperty("source").objectReferenceValue = source;
        so.FindProperty("lid").objectReferenceValue = lid;
        so.FindProperty("dancer").objectReferenceValue = box.Find("Dancer");
        // The upper floor, from the top few steps up.
        so.FindProperty("startZone").boundsValue = new Bounds(new Vector3(X, U + 1.6f, 8f), new Vector3(20f, 2.6f, 17f));
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Master bedroom ----------

    static void MasterBedroom(Transform root, AudioClip creak, AudioClip thunk)
    {
        var room = new GameObject("MasterBedroom").transform;
        room.SetParent(root, false);
        var dresserWood = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/VC_Dresser.mat");
        Transform dresser = A2.Place(room, "VC_Dresser", new Vector3(X + 3f + WallT + 0.36f, U, 1.9f), 90f, new Dictionary<string, Material> { { "", dresserWood } });
        var openables = new List<VCOpenable>();
        for (int i = 1; i <= 5; i++) openables.Add(A2.Openable(dresser.Find("Drawer_" + i), VCOpenable.Kind.Drawer, false, 0.3f, creak, thunk));
        openables.Add(A2.Openable(dresser.Find("Door_L"), VCOpenable.Kind.Hinge, false, 0f, creak, thunk));
        openables.Add(A2.Openable(dresser.Find("Door_R"), VCOpenable.Kind.Hinge, false, 0f, creak, thunk));
        dresser.name = "VC_UpperDresser"; // keeps the milestone 25 house fill to the Act 2 dresser
        foreach (VCOpenable o in openables)
        {
            if (!Loot.Interior(o, out Vector3 spot, out Transform parent)) continue;
            Loot.Kind? force = o.name == "Drawer_2_Pivot" ? Loot.Kind.Flares : (Loot.Kind?)null; // Session 30: flares, not rounds (ammo is kept scarce)
            Loot.Fill(parent, o, "upper_dresser_" + o.name, spot, Loot.HouseTable, 0.2f, force);
        }

        var wardrobeMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/VC_Wardrobe.mat");
        A2.Place(room, "VC_Wardrobe", new Vector3(X + 9f - WallT - 0.43f, U, 2.6f), 90f, new Dictionary<string, Material> { { "", wardrobeMat } }).name = "VC_UpperWardrobe";
    }

    // ---------- Bathroom ----------

    static void Bathroom(Transform root, AudioClip creak)
    {
        var room = new GameObject("Bathroom").transform;
        room.SetParent(root, false);
        Material enamel = Loot.Lit("VC_Enamel", new Color(0.78f, 0.76f, 0.7f));
        Material stain = Loot.Lit("VC_EnamelStain", new Color(0.42f, 0.33f, 0.22f));
        Material iron = Loot.Lit("VC_CastIron", new Color(0.12f, 0.11f, 0.1f));
        Material water = Loot.Lit("VC_TubWater", new Color(0.12f, 0.09f, 0.06f));
        Material chrome = Loot.Lit("VC_Chrome", new Color(0.55f, 0.55f, 0.56f));

        // Clawfoot tub along the back wall, half full of dark water.
        var tub = new GameObject("VC_Tub", typeof(BoxCollider)).transform;
        tub.SetParent(room, false);
        tub.position = new Vector3(X + 3f, U, 14f - WallT - 0.42f);
        const float tw = 1.6f, td = 0.72f, th = 0.6f, lift = 0.1f, t = 0.05f;
        Prim(tub, PrimitiveType.Cube, "Floor", new Vector3(0f, lift + t * 0.5f, 0f), new Vector3(tw - 0.1f, t, td - 0.1f), enamel);
        Prim(tub, PrimitiveType.Cube, "SideF", new Vector3(0f, lift + th * 0.5f, -td * 0.5f + t * 0.5f), new Vector3(tw, th, t), enamel);
        Prim(tub, PrimitiveType.Cube, "SideB", new Vector3(0f, lift + th * 0.5f, td * 0.5f - t * 0.5f), new Vector3(tw, th, t), enamel);
        Prim(tub, PrimitiveType.Cube, "EndL", new Vector3(-tw * 0.5f + t * 0.5f, lift + th * 0.5f, 0f), new Vector3(t, th, td), enamel);
        Prim(tub, PrimitiveType.Cube, "EndR", new Vector3(tw * 0.5f - t * 0.5f, lift + th * 0.5f, 0f), new Vector3(t, th, td), enamel);
        Prim(tub, PrimitiveType.Cube, "RimF", new Vector3(0f, lift + th, -td * 0.5f + t * 0.5f), new Vector3(tw + 0.04f, 0.03f, t + 0.03f), enamel);
        Prim(tub, PrimitiveType.Cube, "RimB", new Vector3(0f, lift + th, td * 0.5f - t * 0.5f), new Vector3(tw + 0.04f, 0.03f, t + 0.03f), enamel);
        Prim(tub, PrimitiveType.Cube, "Stain", new Vector3(0f, lift + th * 0.55f, -td * 0.5f + t - 0.0005f), new Vector3(tw * 0.6f, 0.08f, 0.001f), stain);
        Prim(tub, PrimitiveType.Cube, "Water", new Vector3(0f, lift + th * 0.45f, 0f), new Vector3(tw - 0.1f, 0.005f, td - 0.1f), water);
        foreach (Vector3 foot in new[] { new Vector3(-0.65f, 0f, -0.25f), new Vector3(0.65f, 0f, -0.25f), new Vector3(-0.65f, 0f, 0.25f), new Vector3(0.65f, 0f, 0.25f) })
            Prim(tub, PrimitiveType.Sphere, "Foot", foot + Vector3.up * 0.06f, new Vector3(0.08f, 0.12f, 0.08f), iron);
        Prim(tub, PrimitiveType.Cylinder, "Tap", new Vector3(tw * 0.5f - 0.12f, lift + th + 0.1f, td * 0.5f - 0.06f), new Vector3(0.03f, 0.08f, 0.03f), chrome);
        var tubCol = tub.GetComponent<BoxCollider>();
        tubCol.center = new Vector3(0f, (lift + th) * 0.5f, 0f);
        tubCol.size = new Vector3(tw, lift + th, td);

        // Pedestal sink under the medicine cabinet, on the wall by the door.
        var sink = new GameObject("VC_Sink", typeof(BoxCollider)).transform;
        sink.SetParent(room, false);
        sink.position = new Vector3(X + 3.4f, U, 10f + WallT + 0.25f);
        Prim(sink, PrimitiveType.Cylinder, "Pedestal", new Vector3(0f, 0.38f, 0f), new Vector3(0.14f, 0.38f, 0.14f), enamel);
        Prim(sink, PrimitiveType.Cube, "Basin", new Vector3(0f, 0.8f, 0f), new Vector3(0.55f, 0.12f, 0.42f), enamel);
        Prim(sink, PrimitiveType.Cube, "Bowl", new Vector3(0f, 0.861f, 0f), new Vector3(0.42f, 0.002f, 0.3f), stain);
        Prim(sink, PrimitiveType.Cylinder, "Tap", new Vector3(0f, 0.92f, -0.17f), new Vector3(0.025f, 0.06f, 0.025f), chrome);
        var sinkCol = sink.GetComponent<BoxCollider>();
        sinkCol.center = new Vector3(0f, 0.43f, 0f);
        sinkCol.size = new Vector3(0.55f, 0.86f, 0.42f);
        sink.rotation = Quaternion.identity; // faces +Z into the room

        // Toilet with a high tank, in the corner by the window.
        var toilet = new GameObject("VC_Toilet", typeof(BoxCollider)).transform;
        toilet.SetParent(room, false);
        toilet.SetPositionAndRotation(new Vector3(X + 5f - WallT - 0.32f, U, 12.85f), Quaternion.Euler(0f, -90f, 0f));
        Prim(toilet, PrimitiveType.Cylinder, "Base", new Vector3(0f, 0.2f, 0.05f), new Vector3(0.24f, 0.2f, 0.3f), enamel);
        Prim(toilet, PrimitiveType.Cylinder, "Seat", new Vector3(0f, 0.41f, 0.08f), new Vector3(0.36f, 0.015f, 0.44f), Loot.Lit("VC_ToiletSeat", new Color(0.25f, 0.15f, 0.08f)));
        Prim(toilet, PrimitiveType.Cube, "Tank", new Vector3(0f, 1.75f, -0.24f), new Vector3(0.42f, 0.24f, 0.18f), Loot.Lit("VC_ToiletTank", new Color(0.26f, 0.16f, 0.09f)));
        Prim(toilet, PrimitiveType.Cylinder, "Pipe", new Vector3(0f, 1.05f, -0.24f), new Vector3(0.035f, 0.62f, 0.035f), chrome);
        var toCol = toilet.GetComponent<BoxCollider>();
        toCol.center = new Vector3(0f, 0.22f, 0.05f);
        toCol.size = new Vector3(0.4f, 0.44f, 0.6f);

        // Medicine cabinet with a mirror door over the sink; a medkit inside.
        Material mirror = AssetDatabase.LoadAssetAtPath<Material>("Assets/VecnaCurse/Materials/Interior/VC_Int_Mirror.mat");
        Material cabinetWood = Loot.Lit("VC_CabinetWood", new Color(0.82f, 0.8f, 0.74f));
        var cabinet = new GameObject("VC_MedicineCabinet").transform;
        cabinet.SetParent(room, false);
        const float cw = 0.5f, ch = 0.6f, cd = 0.16f, ct = 0.015f;
        // Local -Z is the cabinet's front; turned round so the front faces into the room (+Z).
        cabinet.SetPositionAndRotation(new Vector3(X + 3.4f, U + 1.2f, 10f + WallT + cd * 0.5f), Quaternion.Euler(0f, 180f, 0f));
        Wall(cabinet, "Back", new Vector3(0f, ch * 0.5f, cd * 0.5f - ct * 0.5f), new Vector3(cw, ch, ct), cabinetWood);
        Wall(cabinet, "Bottom", new Vector3(0f, ct * 0.5f, 0f), new Vector3(cw, ct, cd), cabinetWood);
        Wall(cabinet, "Top", new Vector3(0f, ch - ct * 0.5f, 0f), new Vector3(cw, ct, cd), cabinetWood);
        Wall(cabinet, "Left", new Vector3(-cw * 0.5f + ct * 0.5f, ch * 0.5f, 0f), new Vector3(ct, ch, cd), cabinetWood);
        Wall(cabinet, "Right", new Vector3(cw * 0.5f - ct * 0.5f, ch * 0.5f, 0f), new Vector3(ct, ch, cd), cabinetWood);
        Prim(cabinet, PrimitiveType.Cube, "Shelf", new Vector3(0f, ch * 0.55f, 0.01f), new Vector3(cw - 0.03f, 0.01f, cd - 0.03f), cabinetWood);
        var pivot = new GameObject("Door_Pivot", typeof(BoxCollider)).transform;
        pivot.SetParent(cabinet, false);
        pivot.localPosition = new Vector3(-cw * 0.5f, 0f, -cd * 0.5f); // hinge on the left front edge
        Prim(pivot, PrimitiveType.Cube, "Frame", new Vector3(cw * 0.5f, ch * 0.5f, -0.01f), new Vector3(cw, ch, 0.02f), cabinetWood);
        Transform glass = Prim(pivot, PrimitiveType.Cube, "Mirror", new Vector3(cw * 0.5f, ch * 0.5f, -0.021f), new Vector3(cw - 0.06f, ch - 0.06f, 0.002f), mirror);
        Prim(pivot, PrimitiveType.Sphere, "Knob", new Vector3(cw - 0.04f, ch * 0.5f, -0.03f), Vector3.one * 0.018f, chrome);
        var doorCol = pivot.GetComponent<BoxCollider>();
        doorCol.center = new Vector3(cw * 0.5f, ch * 0.5f, -0.015f);
        doorCol.size = new Vector3(cw, ch, 0.05f);
        var simple = pivot.gameObject.AddComponent<XRSimpleInteractable>();
        simple.colliders.Clear();
        simple.colliders.Add(doorCol);
        AudioSource cabAudio = IB.AudioChild(cabinet, "Audio");
        cabAudio.spatialBlend = 1f;
        var door = pivot.gameObject.AddComponent<VCOpenable>();
        var dso = new SerializedObject(door);
        dso.FindProperty("kind").enumValueIndex = (int)VCOpenable.Kind.Hinge;
        dso.FindProperty("limit").floatValue = 105f;
        dso.FindProperty("sound").objectReferenceValue = cabAudio;
        dso.FindProperty("openClip").objectReferenceValue = creak;
        dso.ApplyModifiedPropertiesWithoutUndo();
        Loot.Fill(cabinet, door, "upper_medicine", cabinet.TransformPoint(new Vector3(0f, ct, 0f)), null, 0f, Loot.Kind.Medkit, 0.45f);

        // The figure seen in the mirror while the light is out: a dark head and shoulders with two red eyes.
        var figure = new GameObject("MirrorFigure").transform;
        figure.SetParent(glass.parent, false);
        figure.localPosition = new Vector3(cw * 0.5f + 0.05f, ch * 0.45f, -0.0235f);
        Material shadow = IB.UnlitMaterial("VC_MirrorShadow", new Color(0.01f, 0.01f, 0.012f), false);
        Material eyes = IB.UnlitMaterial("VC_MirrorEyes", new Color(1f, 0.1f, 0.05f), false);
        Prim(figure, PrimitiveType.Sphere, "Head", new Vector3(0f, 0.09f, 0f), new Vector3(0.1f, 0.13f, 0.001f), shadow);
        Prim(figure, PrimitiveType.Sphere, "Shoulders", new Vector3(0f, -0.05f, 0f), new Vector3(0.26f, 0.16f, 0.001f), shadow);
        Prim(figure, PrimitiveType.Sphere, "EyeL", new Vector3(-0.02f, 0.1f, -0.001f), new Vector3(0.012f, 0.007f, 0.001f), eyes);
        Prim(figure, PrimitiveType.Sphere, "EyeR", new Vector3(0.02f, 0.1f, -0.001f), new Vector3(0.012f, 0.007f, 0.001f), eyes);

        // Ceiling bulb and the scare.
        Material glow = AssetDatabase.LoadAssetAtPath<Material>("Assets/VecnaCurse/Materials/Interior/VC_Int_Glow.mat");
        Transform bulb = Prim(room, PrimitiveType.Sphere, "Bulb", new Vector3(X + 3f, U + 3.2f - 0.45f, 12f), new Vector3(0.08f, 0.1f, 0.08f), glow);
        Prim(room, PrimitiveType.Cylinder, "Cord", new Vector3(X + 3f, U + 3.2f - 0.2f, 12f), new Vector3(0.008f, 0.2f, 0.008f), iron);
        var lampGo = new GameObject("BathLight");
        lampGo.transform.SetParent(room, false);
        lampGo.transform.position = bulb.position - Vector3.up * 0.12f;
        var lamp = lampGo.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.color = new Color(1f, 0.78f, 0.5f);
        lamp.intensity = 1.1f;
        lamp.range = 4.5f;
        lamp.shadows = LightShadows.None;
        AudioSource whisper = IB.AudioChild(room, "Whisper");
        whisper.transform.position = new Vector3(X + 3.4f, U + 1.5f, 10.5f);
        whisper.spatialBlend = 1f;
        whisper.playOnAwake = false;
        var scare = room.gameObject.AddComponent<VCLightScare>();
        var sso = new SerializedObject(scare);
        sso.FindProperty("zone").boundsValue = new Bounds(new Vector3(X + 3f, U + 1.6f, 12f), new Vector3(3.6f, 3f, 3.6f));
        sso.FindProperty("lamp").objectReferenceValue = lamp;
        sso.FindProperty("bulb").objectReferenceValue = bulb.GetComponent<Renderer>();
        sso.FindProperty("figure").objectReferenceValue = figure.gameObject;
        sso.FindProperty("source").objectReferenceValue = whisper;
        sso.FindProperty("whisper").objectReferenceValue = AB.Clip("VC_Whisper", WhisperSound);
        sso.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Store room and landing ----------

    static void StoreRoom(Transform root)
    {
        var room = new GameObject("StoreRoom").transform;
        room.SetParent(root, false);
        Loot.SearchBox(room, "VC_UpperSearchBox1", "loot_upper_box1", new Vector3(X - 3.4f, U, 14f - WallT - 0.2f), 0f, Loot.HouseTable, 0.2f);
        Loot.SearchBox(room, "VC_UpperSearchBox2", "loot_upper_box2", new Vector3(X - 2.6f, U, 10f + WallT + 0.2f), 180f, Loot.HouseTable, 0.2f, null, null, null, Loot.Kind.Battery);
        // Pebbles on the shelf.
        Vector3 shelf = VecnaCurseSlingshotBuilder.TopAt(new Vector3(X - 4.7f, U + 1.3f, 12.9f), U);
        if (shelf.y > U + 0.2f) Loot.Place(Loot.Kind.Pebbles, room, "upper_shelf_pebbles", shelf);
    }

    static void Landing(Transform root)
    {
        var room = new GameObject("Landing").transform;
        room.SetParent(root, false);
        Vector3 table = VecnaCurseSlingshotBuilder.TopAt(new Vector3(X + 2.62f, U + 1.2f, 7.3f), U);
        if (table.y > U + 0.3f) Loot.Place(Loot.Kind.Flares, room, "upper_landing_flares", table);
    }

    static void Creaks(Transform root)
    {
        var go = new GameObject("VC_FloorCreaks");
        go.transform.SetParent(root, false);
        AudioSource source = IB.AudioChild(go.transform, "Creak");
        source.spatialBlend = 1f;
        source.playOnAwake = false;
        source.maxDistance = 12f;
        var creak = go.AddComponent<VCFloorCreak>();
        var so = new SerializedObject(creak);
        Vector3[] spots =
        {
            new Vector3(X - 0.4f, U, 6.4f), new Vector3(X, U, 10.4f), new Vector3(X, U, 14.3f),
            new Vector3(X - 3.7f, U, 5f), new Vector3(X + 5.4f, U, 3.2f), new Vector3(X - 5.2f, U, 3.4f),
        };
        SerializedProperty list = so.FindProperty("spots");
        list.arraySize = spots.Length;
        for (int i = 0; i < spots.Length; i++) list.GetArrayElementAtIndex(i).vector3Value = spots[i];
        SerializedProperty clips = so.FindProperty("clips");
        clips.arraySize = 2;
        clips.GetArrayElementAtIndex(0).objectReferenceValue = AB.Clip("VC_Creak_A", () => CreakSound(91, 0.55f, 180f));
        clips.GetArrayElementAtIndex(1).objectReferenceValue = AB.Clip("VC_Creak_B", () => CreakSound(92, 0.8f, 120f));
        so.FindProperty("source").objectReferenceValue = source;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void GateBasementDoor()
    {
        var door = Object.FindFirstObjectByType<VCLockedDoor>();
        if (door == null) { Debug.LogWarning("[VecnaCurse] Basement door not found; photo 4 gate not set."); return; }
        var so = new SerializedObject(door);
        so.FindProperty("requireItem").stringValue = "memory.4";
        so.FindProperty("requireNote").stringValue = "The key turns, but the door won't move, as if something holds it from the other side.\nUpstairs, a music box starts to play.";
        so.FindProperty("requireObjective").stringValue = "A music box is playing upstairs. Take the foyer stairs and find it.";
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Helpers ----------

    static Transform Prim(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    static void Wall(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
    {
        Prim(parent, PrimitiveType.Cube, name, localPos, size, mat).gameObject.AddComponent<BoxCollider>();
    }

    // ---------- Sounds ----------

    /// <summary>An original slow lullaby in A minor on a music-box comb (bright partials, quick decay).</summary>
    static float[] Lullaby()
    {
        int[] notes = { 76, 72, 69, 72, 76, 77, 76, 74, 72, 74, 76, 72, 69, -1, 71, 72, 74, 72, 71, 68, 69, -1, 64, -1 };
        const float beat = 0.5f;
        int rate = AB.Rate;
        int n = (int)(rate * beat * notes.Length) + rate;
        var data = new float[n];
        for (int k = 0; k < notes.Length; k++)
        {
            if (notes[k] < 0) continue;
            float f = 440f * Mathf.Pow(2f, (notes[k] - 69 + 12) / 12f);
            int start = (int)(k * beat * rate);
            // A soft bass tine every other note.
            float bass = k % 4 == 0 ? f / 4f : 0f;
            for (int i = 0; i < rate * 1.5f && start + i < n; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-t * 3.2f) * Mathf.Min(1f, t * 400f);
                float s = Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 3.01f * t) * Mathf.Exp(-t * 8f)
                        + 0.18f * Mathf.Sin(2f * Mathf.PI * f * 5.4f * t) * Mathf.Exp(-t * 14f);
                if (bass > 0f) s += 0.5f * Mathf.Sin(2f * Mathf.PI * bass * t) * Mathf.Exp(-t * 2f);
                data[start + i] += s * env * 0.22f;
            }
        }
        // Fold the tail into the start so the loop is seamless.
        int loop = (int)(rate * beat * notes.Length);
        var looped = new float[loop];
        for (int i = 0; i < n; i++) looped[i % loop] += data[i];
        return looped;
    }

    /// <summary>Breathy whispering: band-passed noise in syllable-like bursts.</summary>
    static float[] WhisperSound()
    {
        var rnd = new System.Random(93);
        int n = (int)(AB.Rate * 1.8f);
        var d = new float[n];
        float lp = 0f, hp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            lp += (noise - lp) * 0.35f;
            hp = lp - hp * 0.92f;
            float syll = Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 3.3f)) * Mathf.Max(0f, Mathf.Sin(Mathf.PI * t / 1.8f));
            d[i] = hp * syll * 0.7f;
        }
        return d;
    }

    /// <summary>A floorboard creak: a slow, rough, falling squeak.</summary>
    static float[] CreakSound(int seed, float length, float pitch)
    {
        var rnd = new System.Random(seed);
        int n = (int)(AB.Rate * length);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float f = pitch * (1f + 0.4f * Mathf.Sin(t * 7f)) * (1f - 0.3f * t / length);
            phase += f / AB.Rate;
            float stick = Mathf.Repeat(phase, 1f) < 0.12f ? 1f : -0.15f; // stick-slip pulses
            float rough = 0.7f + 0.3f * (float)rnd.NextDouble();
            d[i] = stick * rough * Mathf.Sin(Mathf.PI * t / length) * 0.35f;
        }
        return d;
    }
}
