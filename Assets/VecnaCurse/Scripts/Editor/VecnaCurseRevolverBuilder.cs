using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using IB = VecnaCurseIntroBuilder;
using AB = VecnaCurseAmbienceBuilder;

/// <summary>
/// Milestone 22: the Nagant revolver with gate loading. Builds the gun (moving cylinder, hammer, trigger and
/// gate on their own pivots), the round and spent-case prefabs, the chest holster and the belly ammo pouch,
/// and places the gun and two ammo boxes in the basement until Act 3 exists. Run after the milestone 21 setup.
/// </summary>
public static class VecnaCurseRevolverBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string GunModel = "Assets/VecnaCurse/Prefabs/Chapter1/VC_Revolver.prefab";
    const string BoxModel = "Assets/VecnaCurse/Prefabs/Chapter1/VC_AmmoBox.prefab";
    const string RoundPath = "Assets/VecnaCurse/Prefabs/Chapter1/VC_Round.prefab";
    const string CasePath = "Assets/VecnaCurse/Prefabs/Chapter1/VC_SpentCase.prefab";
    const string MatDir = "Assets/VecnaCurse/Materials/Furniture";
    const float Scale = 1.85f; // the model is about half real size; a Nagant is 23.5 cm long

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 22 Revolver Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_RevolverSetup");
        if (old != null) Object.DestroyImmediate(old);
        var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        foreach (string n in new[] { "VC_RevolverHolster", "VC_AmmoPouch" })
        {
            Transform t = origin.transform.Find(n);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }
        var root = new GameObject("VC_RevolverSetup").transform;

        Texture2D soft = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/VecnaCurse/Textures/VC_SoftDot.png");
        Material brass = Lit("VC_Brass", new Color(0.78f, 0.6f, 0.3f), 0.7f, 1f);
        Material lead = Lit("VC_Lead", new Color(0.35f, 0.34f, 0.33f), 0.4f, 0.6f);
        Material leather = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/VC_SlingPouch.mat");
        Material flashMat = Particle("VC_MuzzleFlash", soft, new Color(1f, 0.75f, 0.4f), true);
        Material holeMat = Particle("VC_BulletHole", soft, new Color(0.02f, 0.02f, 0.02f, 0.95f), false);
        Material dustMat = Particle("VC_ImpactDust", soft, new Color(0.6f, 0.56f, 0.5f, 0.6f), false);

        AudioClip bang = AB.Clip("VC_Revolver_Bang", Bang);
        AudioClip dry = AB.Clip("VC_Revolver_Dry", () => Click(51, 0.12f, 2600f, 0.6f));
        AudioClip gateClip = AB.Clip("VC_Revolver_Gate", () => Click(52, 0.15f, 1500f, 0.5f));
        AudioClip load = AB.Clip("VC_Revolver_Load", () => Click(53, 0.18f, 900f, 0.7f));

        SteelFinish();
        GameObject casePrefab = Cartridge(CasePath, brass, null, false);
        GameObject roundPrefab = Cartridge(RoundPath, brass, lead, true);

        // ---- The gun ----
        var gun = new GameObject("VC_Revolver", typeof(Rigidbody), typeof(BoxCollider)).transform;
        gun.SetParent(root, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GunModel), gun);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Model";
        model.transform.localScale = Vector3.one * Scale;
        Transform patron = Find(model.transform, "patron_low");
        if (patron != null) Object.DestroyImmediate(patron.gameObject);

        Renderer bodyR = Find(model.transform, "main_body_low").GetComponent<Renderer>();
        Bounds bodyB = bodyR.bounds;
        Transform cylinder = Pivot(model.transform, "cylinder_low", "CylinderPivot", b => b.center);
        Transform hammer = Pivot(model.transform, "hammer_low", "HammerPivot", b => new Vector3(b.center.x, b.min.y, b.max.z));
        Transform trigger = Pivot(model.transform, "trigger_low", "TriggerPivot", b => new Vector3(b.center.x, b.max.y, b.center.z));
        Transform flap = Pivot(model.transform, "cap_low", "GatePivot", b => new Vector3(b.min.x, b.min.y, b.center.z));
        Bounds capB = Find(model.transform, "cap_low").GetComponent<Renderer>().bounds;

        // Barrel axis: the body's vertices at the very front.
        Vector3 muzzlePos = FrontOf(bodyR.GetComponent<MeshFilter>(), bodyB.max.z);
        Vector3 gripPos = GripOf(bodyR.GetComponent<MeshFilter>(), bodyB);

        var box = gun.GetComponent<BoxCollider>();
        box.center = bodyB.center;
        box.size = bodyB.size;
        var rb = gun.GetComponent<Rigidbody>();
        rb.mass = 0.8f;
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        var attach = Point(gun, "Attach", gripPos);
        var muzzle = Point(model.transform, "Muzzle", muzzlePos);
        muzzle.rotation = Quaternion.identity;
        var gate = Point(model.transform, "Gate", capB.center + Vector3.right * 0.012f);

        var flash = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(flash.GetComponent<Collider>());
        flash.name = "Flash";
        flash.transform.SetParent(muzzle, false);
        flash.transform.localPosition = new Vector3(0f, 0f, 0.035f);
        flash.transform.localScale = Vector3.one * 0.12f;
        flash.transform.localRotation = Quaternion.identity;
        var fr = flash.GetComponent<Renderer>();
        fr.sharedMaterial = flashMat;
        fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var flashSide = Object.Instantiate(flash, muzzle);
        flashSide.name = "FlashSide";
        flashSide.transform.localPosition = new Vector3(0f, 0f, 0.05f);
        flashSide.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        flashSide.transform.localScale = new Vector3(0.12f, 0.06f, 1f);
        flashSide.transform.SetParent(flash.transform, true);
        var light = new GameObject("FlashLight").AddComponent<Light>();
        light.transform.SetParent(muzzle, false);
        light.transform.localPosition = new Vector3(0f, 0f, 0.06f);
        light.type = LightType.Point;
        light.color = new Color(1f, 0.75f, 0.45f);
        light.range = 5f;
        light.intensity = 4f;
        light.shadows = LightShadows.None;

        ParticleSystem dust = Dust(root, dustMat);
        AudioSource audio = IB.AudioChild(gun, "Audio");
        audio.spatialBlend = 0.6f;
        audio.maxDistance = 30f;

        var grab = gun.gameObject.AddComponent<XRGrabInteractable>();
        grab.attachTransform = attach;
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.retainTransformParent = false;
        grab.throwOnDetach = false;
        grab.useDynamicAttach = false;
        grab.colliders.Clear();
        grab.colliders.Add(box);
        gun.gameObject.AddComponent<VCSingleHolder>();

        var holster = new GameObject("VC_RevolverHolster").transform;
        holster.SetParent(origin.transform, false);

        var rev = gun.gameObject.AddComponent<VCRevolver>();
        var so = new SerializedObject(rev);
        so.FindProperty("model").objectReferenceValue = model.transform;
        so.FindProperty("muzzle").objectReferenceValue = muzzle;
        so.FindProperty("gate").objectReferenceValue = gate;
        so.FindProperty("cylinder").objectReferenceValue = cylinder;
        so.FindProperty("hammer").objectReferenceValue = hammer;
        so.FindProperty("trigger").objectReferenceValue = trigger;
        so.FindProperty("gateFlap").objectReferenceValue = flap;
        so.FindProperty("holster").objectReferenceValue = holster;
        so.FindProperty("flashLight").objectReferenceValue = light;
        so.FindProperty("flash").objectReferenceValue = fr;
        so.FindProperty("impactDust").objectReferenceValue = dust;
        so.FindProperty("holeMaterial").objectReferenceValue = holeMat;
        so.FindProperty("casePrefab").objectReferenceValue = casePrefab;
        so.FindProperty("source").objectReferenceValue = audio;
        so.FindProperty("bangClip").objectReferenceValue = bang;
        so.FindProperty("dryClip").objectReferenceValue = dry;
        so.FindProperty("gateClip").objectReferenceValue = gateClip;
        so.FindProperty("loadClip").objectReferenceValue = load;
        so.FindProperty("firstGrabNote").stringValue =
            "Dad's old revolver. Six rounds to a load, four left in it.\nTrigger fires. B (or Y) opens the loading gate on the side: the empty cases drop out.\nWhen it runs dry it reloads itself from the ammo you carry (or load by hand: a round from the belt pouch into the open gate, then B again).\nEvery shot is loud. Make each one count.";
        so.ApplyModifiedPropertiesWithoutUndo();

        // On the basement table, lying on its side.
        Vector3 top = VecnaCurseSlingshotBuilder.TopAt(new Vector3(415.65f, -2f, 16.88f), -4f);
        gun.SetPositionAndRotation(top + Vector3.up * 0.017f, Quaternion.Euler(0f, 15f, 90f));
        VCCollectableMarker gunMarker = VecnaCurseCheckpointBuilder.AddCollectableMarker(gun, top + Vector3.up * 0.003f, 0.3f);
        gunMarker.transform.rotation = Quaternion.identity; // the gun lies on its side; the ring stays flat

        // ---- Ammo pouch at the belt, left of the belly ----
        var pouch = new GameObject("VC_AmmoPouch", typeof(Rigidbody), typeof(BoxCollider)).transform;
        pouch.SetParent(origin.transform, false);
        pouch.GetComponent<Rigidbody>().isKinematic = true;
        var reach = pouch.GetComponent<BoxCollider>();
        reach.size = new Vector3(0.1f, 0.08f, 0.08f);
        var pv = new GameObject("Visual").transform;
        pv.SetParent(pouch, false);
        Shape(pv, PrimitiveType.Cube, Vector3.zero, new Vector3(0.08f, 0.06f, 0.035f), leather);
        Shape(pv, PrimitiveType.Cube, new Vector3(0f, 0.028f, 0.003f), new Vector3(0.084f, 0.012f, 0.04f), leather);
        var pgrab = pouch.gameObject.AddComponent<XRGrabInteractable>();
        pgrab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        pgrab.trackPosition = false;
        pgrab.trackRotation = false;
        pgrab.throwOnDetach = false;
        pgrab.colliders.Clear();
        pgrab.colliders.Add(reach);
        var ip = pouch.gameObject.AddComponent<VCItemPouch>();
        var pso = new SerializedObject(ip);
        pso.FindProperty("item").stringValue = VCRound.Item;
        pso.FindProperty("unlockItem").stringValue = VCRevolver.Item;
        pso.FindProperty("prefab").objectReferenceValue = roundPrefab;
        pso.FindProperty("visual").objectReferenceValue = pv.gameObject;
        pso.FindProperty("reach").objectReferenceValue = reach;
        pso.FindProperty("offset").vector3Value = new Vector3(-0.1f, -0.6f, 0.16f);
        pso.ApplyModifiedPropertiesWithoutUndo();

        // ---- Ammo boxes ----
        AmmoBox(root, "VC_AmmoBox1", "ch1_ammo1", VecnaCurseSlingshotBuilder.TopAt(new Vector3(414.65f, -2f, 16.95f), -4f));
        AmmoBox(root, "VC_AmmoBox2", "ch1_ammo2", VecnaCurseSlingshotBuilder.TopAt(new Vector3(412.45f, -1.2f, 13.5f), -4f));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[VecnaCurse] Milestone 22: revolver at {gun.position}, muzzle {muzzlePos}, grip {gripPos}, 2 ammo boxes.");
    }

    /// <summary>
    /// The model's texture is a light grey detail mask, not a colour map: tint it to dark blued steel, and cap
    /// its 4096 px import at 1024 for Quest.
    /// </summary>
    static void SteelFinish()
    {
        const string texPath = "Assets/VecnaCurse/Models/Chapter1/Textures/VC_Revolver/nagant_BaseColor.png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
        if (imp != null && imp.maxTextureSize != 1024) { imp.maxTextureSize = 1024; imp.SaveAndReimport(); }
        var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/VecnaCurse/Models/Chapter1/Materials/VC_Revolver_nagant1895.mat");
        if (m == null) return;
        m.SetColor("_BaseColor", new Color(0.2f, 0.21f, 0.24f));
        m.SetFloat("_Metallic", 0.75f);
        m.SetFloat("_Smoothness", 0.5f);
        EditorUtility.SetDirty(m);
    }

    static Transform Find(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        return null;
    }

    /// <summary>Puts a part on a new pivot (aligned with the gun) at a point picked from its bounds.</summary>
    static Transform Pivot(Transform model, string part, string name, System.Func<Bounds, Vector3> at)
    {
        Transform mesh = Find(model, part);
        var pivot = new GameObject(name).transform;
        pivot.SetParent(mesh.parent, false);
        pivot.position = at(mesh.GetComponent<Renderer>().bounds);
        pivot.rotation = model.rotation;
        mesh.SetParent(pivot, true);
        return pivot;
    }

    static Vector3 FrontOf(MeshFilter mf, float maxZ)
    {
        Vector3 sum = Vector3.zero;
        int n = 0;
        foreach (Vector3 v in mf.sharedMesh.vertices)
        {
            Vector3 w = mf.transform.TransformPoint(v);
            if (w.z > maxZ - 0.004f) { sum += w; n++; }
        }
        return n > 0 ? sum / n : new Vector3(0f, 0.1f, maxZ);
    }

    static Vector3 GripOf(MeshFilter mf, Bounds b)
    {
        Vector3 sum = Vector3.zero;
        int n = 0;
        foreach (Vector3 v in mf.sharedMesh.vertices)
        {
            Vector3 w = mf.transform.TransformPoint(v);
            if (w.y < b.min.y + b.size.y * 0.35f) { sum += w; n++; }
        }
        Vector3 grip = n > 0 ? sum / n : b.center;
        return grip + Vector3.up * 0.015f;
    }

    static Transform Point(Transform parent, string name, Vector3 world)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.position = world;
        return t;
    }

    static GameObject Cartridge(string path, Material brass, Material lead, bool grabbable)
    {
        var go = new GameObject(grabbable ? "VC_Round" : "VC_SpentCase", typeof(Rigidbody), typeof(CapsuleCollider));
        const float len = 0.039f * 1.2f, dia = 0.0095f * 1.2f;
        Shape(go.transform, PrimitiveType.Cylinder, new Vector3(0f, len * 0.4f, 0f), new Vector3(dia, len * 0.4f, dia), brass);
        Shape(go.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.001f, 0f), new Vector3(dia * 1.15f, 0.001f, dia * 1.15f), brass);
        if (lead != null) Shape(go.transform, PrimitiveType.Sphere, new Vector3(0f, len * 0.82f, 0f), new Vector3(dia * 0.8f, len * 0.2f, dia * 0.8f), lead);
        var col = go.GetComponent<CapsuleCollider>();
        col.direction = 1;
        col.center = new Vector3(0f, len * 0.45f, 0f);
        col.height = len;
        col.radius = dia * 0.6f;
        var rb = go.GetComponent<Rigidbody>();
        rb.mass = 0.012f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        if (grabbable)
        {
            var attach = new GameObject("Attach").transform;
            attach.SetParent(go.transform, false);
            attach.localPosition = new Vector3(0f, len * 0.2f, 0f);
            attach.localRotation = Quaternion.Euler(90f, 0f, 0f); // bullet points along the hand's forward
            var grab = go.AddComponent<XRGrabInteractable>();
            grab.attachTransform = attach;
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.colliders.Clear();
            grab.colliders.Add(col);
            go.AddComponent<VCRound>();
        }
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    internal static void AmmoBox(Transform root, string name, string id, Vector3 at)
    {
        var pick = new GameObject(name, typeof(Rigidbody), typeof(BoxCollider)).transform;
        pick.SetParent(root, false);
        pick.position = at;
        pick.rotation = Quaternion.Euler(0f, -30f, 0f);
        var visual = new GameObject("Visual").transform;
        visual.SetParent(pick, false);
        var m = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BoxModel), visual);
        PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        foreach (string junk in new[] { "Camera", "Light", "Empty" })
        {
            Transform t = Find(m.transform, junk);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }
        m.transform.localScale = Vector3.one * 1.3f;
        var bounds = new Bounds(pick.position, Vector3.zero);
        foreach (Renderer r in m.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
        m.transform.position += Vector3.up * (at.y - bounds.min.y);
        var col = pick.GetComponent<BoxCollider>();
        col.center = pick.InverseTransformPoint(bounds.center + Vector3.up * (at.y - bounds.min.y));
        col.size = new Vector3(0.12f, 0.06f, 0.17f);
        pick.GetComponent<Rigidbody>().isKinematic = true;
        var grab = pick.gameObject.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.throwOnDetach = false;
        var pu = pick.gameObject.AddComponent<VCPickup>();
        var so = new SerializedObject(pu);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("item").stringValue = VCRound.Item;
        so.FindProperty("amount").intValue = 36; // a full box of rounds (Session 29)
        so.FindProperty("visual").objectReferenceValue = visual;
        so.FindProperty("noteTag").stringValue = "AMMO";
        so.FindProperty("note").stringValue = "+7 revolver rounds. They go in the pouch at your belt.";
        so.FindProperty("pickClip").objectReferenceValue = IB.LoadClip("VC_Intro_Tick.wav");
        VCCollectableMarker marker = VecnaCurseCheckpointBuilder.AddCollectableMarker(pick, at + Vector3.up * 0.003f, 0.25f);
        Transform beam = marker.transform.Find("Beam");
        if (beam != null) Object.DestroyImmediate(beam.gameObject);
        so.FindProperty("marker").objectReferenceValue = marker;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static ParticleSystem Dust(Transform parent, Material mat)
    {
        var go = new GameObject("VC_ImpactDust");
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
        main.gravityModifier = 0.4f;
        main.maxParticles = 60;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 30f;
        shape.radius = 0.01f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    static Transform Shape(Transform parent, PrimitiveType type, Vector3 pos, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    static Material Lit(string name, Color colour, float smooth, float metal)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Particle(string name, Texture2D tex, Color colour, bool additive)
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
        m.SetFloat("_Cull", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Synthesised sounds ----------

    /// <summary>A gunshot: a hard crack, a low boom and a short room tail.</summary>
    static float[] Bang()
    {
        var rnd = new System.Random(50);
        int n = (int)(AB.Rate * 1.2f);
        var d = new float[n];
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            lp += (noise - lp) * 0.5f;
            lp2 += (noise - lp2) * 0.04f;
            float crack = noise * Mathf.Exp(-t * 90f);
            float boom = Mathf.Sin(2f * Mathf.PI * (55f + 90f * Mathf.Exp(-t * 25f)) * t) * Mathf.Exp(-t * 9f);
            float tail = lp2 * 6f * Mathf.Exp(-t * 4f) + lp * 0.3f * Mathf.Exp(-t * 12f);
            d[i] = Mathf.Clamp(crack * 1.1f + boom * 0.9f + tail * 0.5f, -1f, 1f);
        }
        return d;
    }

    /// <summary>A small metal click.</summary>
    static float[] Click(int seed, float length, float freq, float level)
    {
        var rnd = new System.Random(seed);
        int n = (int)(AB.Rate * length);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            d[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.6f + noise * 0.4f) * Mathf.Exp(-t * 80f) * level
                 + (t > 0.03f ? Mathf.Sin(2f * Mathf.PI * freq * 1.6f * t) * Mathf.Exp(-(t - 0.03f) * 120f) * level * 0.4f : 0f);
        }
        return d;
    }
}
