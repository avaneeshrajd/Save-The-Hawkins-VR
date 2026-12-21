using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using IB = VecnaCurseIntroBuilder;
using AB = VecnaCurseAmbienceBuilder;

/// <summary>
/// Milestone 19: the nail bat (leaning at the foot of the basement stairs) and breakable wooden crates in the
/// basement to try it on, one hiding a battery. Synthesises the hit, thud and wood-breaking sounds.
/// Run after the Act 2 setup.
/// </summary>
public static class VecnaCurseBatBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string BatPrefab = "Assets/VecnaCurse/Prefabs/Chapter1/VC_NailBat.prefab";
    const string MatDir = "Assets/VecnaCurse/Materials/Furniture";

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 19 Nail Bat Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_NailBatSetup");
        if (old != null) Object.DestroyImmediate(old);
        var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        Transform oldSlot = origin.transform.Find("VC_BatBackSlot");
        if (oldSlot != null) Object.DestroyImmediate(oldSlot.gameObject);
        var root = new GameObject("VC_NailBatSetup").transform;

        AudioClip hit = AB.Clip("VC_Bat_Hit", BatHit);
        AudioClip thud = AB.Clip("VC_Bat_Thud", Thud);
        AudioClip crack = AB.Clip("VC_Wood_Crack", WoodCrack);
        AudioClip smash = AB.Clip("VC_Wood_Break", WoodBreak);
        AudioClip swing = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/VecnaCurse/Audio/VC_Amb_Whoosh.wav");
        Material splinterMat = ParticleMaterial("VC_Splinter", new Color(0.45f, 0.3f, 0.18f));

        // ---- The bat: leaning against the wall at the foot of the basement stairs, barrel down. ----
        var bat = new GameObject("VC_NailBat", typeof(Rigidbody), typeof(CapsuleCollider)).transform;
        bat.SetParent(root, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BatPrefab), bat);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Model";
        model.transform.localPosition = new Vector3(0f, -0.056f, 0f); // centre the mesh on the bat's axis
        var capsule = bat.GetComponent<CapsuleCollider>();
        capsule.direction = 2;
        capsule.radius = 0.04f;
        capsule.height = 0.86f;
        var rb = bat.GetComponent<Rigidbody>();
        rb.mass = 0.9f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.isKinematic = true;

        var attach = new GameObject("Attach").transform; // the handle, 10 cm from the knob
        attach.SetParent(bat, false);
        attach.localPosition = new Vector3(0f, 0f, -0.32f);
        var tip = new GameObject("Tip").transform;
        tip.SetParent(bat, false);
        tip.localPosition = new Vector3(0f, 0f, 0.4f);
        var hitZone = new GameObject("HitZone", typeof(CapsuleCollider)).transform;
        hitZone.SetParent(bat, false);
        hitZone.localPosition = new Vector3(0f, 0f, 0.2f);
        var hz = hitZone.GetComponent<CapsuleCollider>();
        hz.isTrigger = true;
        hz.direction = 2;
        hz.radius = 0.09f;
        hz.height = 0.48f;

        AudioSource batAudio = IB.AudioChild(bat, "Audio");
        batAudio.spatialBlend = 1f;
        batAudio.maxDistance = 15f;
        ParticleSystem batSplinters = Splinters(bat, "Splinters", splinterMat);

        var grab = bat.gameObject.AddComponent<XRGrabInteractable>();
        grab.attachTransform = attach;
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.retainTransformParent = false;
        grab.throwOnDetach = false;
        grab.useDynamicAttach = false;
        grab.colliders.Clear();
        grab.colliders.Add(capsule);

        var slot = new GameObject("VC_BatBackSlot").transform;
        slot.SetParent(origin.transform, false);

        var nb = bat.gameObject.AddComponent<VCNailBat>();
        var so = new SerializedObject(nb);
        so.FindProperty("tip").objectReferenceValue = tip;
        so.FindProperty("backSlot").objectReferenceValue = slot;
        so.FindProperty("source").objectReferenceValue = batAudio;
        so.FindProperty("hitClip").objectReferenceValue = hit;
        so.FindProperty("thudClip").objectReferenceValue = thud;
        so.FindProperty("swingClip").objectReferenceValue = swing;
        so.FindProperty("sparks").objectReferenceValue = batSplinters;
        so.FindProperty("firstGrabNote").stringValue =
            "Swing hard: the faster the swing, the harder the hit. A slow tap does nothing.\nLet go and it hangs on your back. Reach over your right shoulder to draw it again.";
        so.ApplyModifiedPropertiesWithoutUndo();

        // Lean it: knob up against the west wall of the stair landing, barrel on the floor.
        Vector3 foot = new Vector3(408.42f, -4f, 12.4f);
        Vector3 axis = (Vector3.down * 0.93f + Vector3.right * 0.37f).normalized; // handle-to-barrel direction
        bat.rotation = Quaternion.LookRotation(axis, Vector3.right);
        bat.position = foot + Vector3.up * 0.06f - axis * 0.43f;
        VecnaCurseCheckpointBuilder.AddCollectableMarker(bat, foot + Vector3.right * 0.25f + Vector3.up * 0.02f, 0.4f);

        // ---- Breakable crates in the basement ----
        Material wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/VecnaCurse/Materials/Interior/VC_Int_Boards.mat");
        Material dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/VecnaCurse/Materials/Interior/VC_Int_Trim.mat");
        if (wood == null) wood = Lit("VC_CrateWood", new Color(0.34f, 0.24f, 0.15f));
        if (dark == null) dark = Lit("VC_CrateSlat", new Color(0.14f, 0.09f, 0.05f));
        Vector3[] spots =
        {
            new Vector3(418.9f, -4f, 10.75f), new Vector3(418.9f, -4f, 17.25f), new Vector3(416.4f, -4f, 10.75f),
            new Vector3(413.0f, -4f, 17.25f), new Vector3(413.0f, -4f, 10.75f), new Vector3(417.6f, -4f, 17.25f),
        };
        int placed = 0;
        foreach (Vector3 spot in spots)
        {
            if (placed == 3) break;
            if (Physics.CheckBox(spot + Vector3.up * 0.35f, new Vector3(0.34f, 0.3f, 0.34f))) continue;
            Crate(root, "VC_Crate" + (placed + 1), "ch1_crate" + (placed + 1), spot, wood, dark, splinterMat, crack, smash, placed == 0);
            placed++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[VecnaCurse] Milestone 19: nail bat and {placed} breakable crates built.");
    }

    static void Crate(Transform root, string name, string id, Vector3 floor, Material wood, Material dark, Material splinterMat,
        AudioClip crack, AudioClip smash, bool withBattery)
    {
        const float s = 0.6f;
        var crate = new GameObject(name, typeof(BoxCollider)).transform;
        crate.SetParent(root, false);
        crate.position = floor;
        crate.rotation = Quaternion.Euler(0f, Random.Range(-12f, 12f), 0f);
        var box = crate.GetComponent<BoxCollider>();
        box.center = Vector3.up * s * 0.5f;
        box.size = Vector3.one * s;

        var intact = new GameObject("Intact").transform;
        intact.SetParent(crate, false);
        Cube(intact, "Body", new Vector3(0f, s * 0.5f, 0f), Vector3.one * (s - 0.02f), wood);
        // Corner posts and cross slats so it reads as a slatted crate.
        foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f })
                Cube(intact, "Post", new Vector3(x * (s * 0.5f - 0.025f), s * 0.5f, z * (s * 0.5f - 0.025f)), new Vector3(0.06f, s, 0.06f), dark);
        foreach (float y in new[] { 0.12f, 0.48f })
        {
            Cube(intact, "SlatX", new Vector3(0f, y, -s * 0.5f), new Vector3(s, 0.06f, 0.02f), dark);
            Cube(intact, "SlatX", new Vector3(0f, y, s * 0.5f), new Vector3(s, 0.06f, 0.02f), dark);
            Cube(intact, "SlatZ", new Vector3(-s * 0.5f, y, 0f), new Vector3(0.02f, 0.06f, s), dark);
            Cube(intact, "SlatZ", new Vector3(s * 0.5f, y, 0f), new Vector3(0.02f, 0.06f, s), dark);
        }

        // Loose planks for when it breaks.
        var pieces = new Rigidbody[8];
        for (int i = 0; i < pieces.Length; i++)
        {
            var plank = Cube(crate, "Plank" + i, new Vector3(Random.Range(-0.2f, 0.2f), 0.1f + i * 0.06f, Random.Range(-0.2f, 0.2f)),
                new Vector3(s * Random.Range(0.6f, 1f), 0.09f, 0.025f), i % 3 == 0 ? dark : wood);
            plank.localRotation = Quaternion.Euler(Random.Range(-20f, 20f), Random.Range(0f, 180f), Random.Range(-20f, 20f));
            plank.gameObject.AddComponent<BoxCollider>();
            var prb = plank.gameObject.AddComponent<Rigidbody>();
            prb.mass = 0.4f;
            pieces[i] = prb;
        }

        GameObject contents = null;
        if (withBattery)
        {
            contents = new GameObject("Contents");
            contents.transform.SetParent(crate, false);
            Transform battery = VecnaCurseFlashlightBuilder.MakeBattery(contents.transform, floor + Vector3.up * 0.05f, "Battery_" + id, "ch1_battery_" + id, 0.3f);
            Transform beam = battery.GetComponentInChildren<VCCollectableMarker>()?.transform.Find("Beam");
            if (beam != null) Object.DestroyImmediate(beam.gameObject);
        }

        AudioSource audio = IB.AudioChild(crate, "Audio");
        audio.spatialBlend = 1f;
        audio.maxDistance = 14f;
        ParticleSystem splinters = Splinters(crate, "Splinters", splinterMat);
        var dmg = crate.gameObject.AddComponent<VCDamageable>();
        var dso = new SerializedObject(dmg);
        dso.FindProperty("maxHealth").floatValue = 45f;
        dso.ApplyModifiedPropertiesWithoutUndo();
        var br = crate.gameObject.AddComponent<VCBreakable>();
        var so = new SerializedObject(br);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("intact").objectReferenceValue = intact.gameObject;
        SerializedProperty list = so.FindProperty("debris");
        list.arraySize = pieces.Length;
        for (int i = 0; i < pieces.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = pieces[i];
        so.FindProperty("contents").objectReferenceValue = contents;
        so.FindProperty("source").objectReferenceValue = audio;
        so.FindProperty("crackClip").objectReferenceValue = crack;
        so.FindProperty("breakClip").objectReferenceValue = smash;
        so.FindProperty("splinters").objectReferenceValue = splinters;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Transform Cube(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    static ParticleSystem Splinters(Transform parent, string name, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.04f);
        main.gravityModifier = 1.2f;
        main.maxParticles = 80;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.05f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    static Material ParticleMaterial(string name, Color colour)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", colour);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Lit(string name, Color colour)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Synthesised sounds ----------

    /// <summary>A solid wooden whack: a low body thump with a sharp crack on top.</summary>
    static float[] BatHit()
    {
        var rnd = new System.Random(21);
        int n = (int)(AB.Rate * 0.5f);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            lp += (noise - lp) * 0.35f;
            d[i] = Mathf.Sin(2f * Mathf.PI * (85f + 60f * Mathf.Exp(-t * 30f)) * t) * Mathf.Exp(-t * 14f) * 0.8f
                 + lp * Mathf.Exp(-t * 45f) * 0.9f;
        }
        return d;
    }

    /// <summary>A dull knock for hitting walls and floors.</summary>
    static float[] Thud()
    {
        var rnd = new System.Random(22);
        int n = (int)(AB.Rate * 0.35f);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            lp += (((float)rnd.NextDouble() * 2f - 1f) - lp) * 0.08f;
            d[i] = (Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Exp(-t * 20f) + lp * Mathf.Exp(-t * 30f)) * 0.7f;
        }
        return d;
    }

    /// <summary>Wood cracking under a blow: a few sharp splits.</summary>
    static float[] WoodCrack()
    {
        var rnd = new System.Random(23);
        int n = (int)(AB.Rate * 0.45f);
        var d = new float[n];
        foreach (float at in new[] { 0f, 0.05f, 0.11f, 0.2f })
        {
            int start = (int)(at * AB.Rate);
            float hp = 0f, prev = 0f;
            for (int k = 0; k < AB.Rate / 8 && start + k < n; k++)
            {
                float t = k / (float)AB.Rate;
                float noise = (float)rnd.NextDouble() * 2f - 1f;
                hp = 0.8f * (hp + noise - prev);
                prev = noise;
                d[start + k] += (hp * 0.6f + Mathf.Sin(2f * Mathf.PI * 340f * t) * 0.4f) * Mathf.Exp(-t * 60f) * (at == 0f ? 1f : 0.55f);
            }
        }
        return d;
    }

    /// <summary>A crate bursting apart: a big crack, then planks clattering.</summary>
    static float[] WoodBreak()
    {
        var rnd = new System.Random(24);
        int n = (int)(AB.Rate * 1.3f);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            lp += (((float)rnd.NextDouble() * 2f - 1f) - lp) * 0.4f;
            d[i] = lp * Mathf.Exp(-t * 9f) * 0.9f + Mathf.Sin(2f * Mathf.PI * 95f * t) * Mathf.Exp(-t * 10f) * 0.6f;
        }
        for (int c = 0; c < 9; c++)
        {
            int start = (int)((0.15f + (float)rnd.NextDouble() * 1f) * AB.Rate);
            float f = 500f + (float)rnd.NextDouble() * 700f;
            for (int k = 0; k < AB.Rate / 10 && start + k < n; k++)
            {
                float t = k / (float)AB.Rate;
                d[start + k] += (Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 2.3f * t)) * Mathf.Exp(-t * 55f) * 0.3f;
            }
        }
        return d;
    }
}
