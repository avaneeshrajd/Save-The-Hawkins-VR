using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using IB = VecnaCurseIntroBuilder;
using RK = VecnaCurseRealmKit;
using HB = VecnaCurseHawkinsBuilder;

/// <summary>
/// Milestone 18: the grabbable flashlight and battery pickups in the Vecna Curse scene. The flashlight waits
/// inside the Creel House (entering sets the objective to find it); four batteries glow along the way to the
/// house. Also the hip holster the flashlight returns to.
/// </summary>
public static class VecnaCurseFlashlightBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string FlashlightPrefab = "Assets/VecnaCurse/Prefabs/Props/VC_Prop_Flashlight.prefab";
    const string BatteryPrefab = "Assets/VecnaCurse/Prefabs/Chapter1/VC_Battery.prefab";
    const string BmxPrefab = "Assets/VecnaCurse/Prefabs/Chapter1/VC_BMX.prefab";

    static readonly Vector3[] BatterySpots =
    {
        new Vector3(-1.8f, 0.95f, 16f), new Vector3(2.6f, 0.95f, 52f), new Vector3(-2.4f, 0.95f, 88f), new Vector3(1.8f, 0.95f, 116f),
    };

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 18 Flashlight Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        foreach (string old in new[] { "VC_FlashlightSetup", "VC_FlashlightHolster" })
        {
            GameObject found = GameObject.Find(old);
            if (found != null) Object.DestroyImmediate(found);
        }
        var root = new GameObject("VC_FlashlightSetup").transform;
        var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();

        // The flashlight waits inside the Creel House, where the interior prop flashlight used to sit (the prop is
        // hidden). Entering the house sets the objective "Find the flashlight."
        GameObject prop = GameObject.Find("VC_Prop_Flashlight");
        Vector3 spotPos = prop != null ? prop.transform.position : new Vector3(402.6f, 0.72f, 7f);
        if (prop != null) prop.SetActive(false);
        var zone = new GameObject("FindFlashlightZone").transform;
        zone.SetParent(root, false);
        zone.position = new Vector3(407.5f, 2f, 9f);
        var zso = new SerializedObject(zone.gameObject.AddComponent<VCObjectiveZone>());
        zso.FindProperty("size").vector3Value = new Vector3(37f, 4f, 18f);
        zso.FindProperty("objective").stringValue = "Find the flashlight. It is too dark to search the house without one.";
        zso.ApplyModifiedPropertiesWithoutUndo();

        // Flashlight.
        var flashlight = new GameObject("VC_Flashlight", typeof(Rigidbody), typeof(CapsuleCollider)).transform;
        flashlight.SetParent(root, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FlashlightPrefab), flashlight);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Model";
        // Turn the model so its head (mesh +Y end) points along the flashlight's +Z, centred on the origin.
        MeshFilter meshFilter = model.GetComponentInChildren<MeshFilter>();
        Transform meshT = meshFilter.transform;
        Bounds mb = meshFilter.sharedMesh.bounds;
        model.transform.localRotation = Quaternion.FromToRotation(flashlight.InverseTransformDirection(meshT.TransformDirection(Vector3.up)), Vector3.forward) * model.transform.localRotation;
        Vector3 centre = flashlight.InverseTransformPoint(meshT.TransformPoint(mb.center));
        model.transform.localPosition -= centre;
        float length = 0.24f;
        Renderer lens = model.GetComponentInChildren<Renderer>();
        lens.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Material lensMat = lens.sharedMaterial;
        if (lensMat != null) { lensMat.EnableKeyword("_EMISSION"); EditorUtility.SetDirty(lensMat); }

        var capsule = flashlight.GetComponent<CapsuleCollider>();
        capsule.direction = 2;
        capsule.radius = 0.035f;
        capsule.height = length;
        var rb = flashlight.GetComponent<Rigidbody>();
        rb.mass = 0.4f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.isKinematic = true; // resting on the lid until grabbed

        var attach = new GameObject("Attach").transform;
        attach.SetParent(flashlight, false);
        attach.localPosition = new Vector3(0f, 0f, -0.04f);

        var lightGo = new GameObject("Beam", typeof(Light));
        lightGo.transform.SetParent(flashlight, false);
        lightGo.transform.localPosition = new Vector3(0f, 0f, length / 2f + 0.005f);
        var spot = lightGo.GetComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = new Color(1f, 0.92f, 0.78f);
        spot.intensity = 150f;
        spot.range = 25f;
        spot.spotAngle = 50f;
        spot.innerSpotAngle = 22f;
        spot.shadows = LightShadows.None;
        spot.renderMode = LightRenderMode.ForcePixel;

        AudioSource click = IB.AudioChild(flashlight, "Click");
        click.playOnAwake = false;
        click.spatialBlend = 1f;

        var grab = flashlight.gameObject.AddComponent<XRGrabInteractable>();
        grab.attachTransform = attach;
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.retainTransformParent = false;
        grab.throwOnDetach = false;
        grab.useDynamicAttach = false;

        var holster = new GameObject("VC_FlashlightHolster").transform;
        holster.SetParent(origin.transform, false);

        var fl = flashlight.gameObject.AddComponent<VCFlashlight>();
        var so = new SerializedObject(fl);
        so.FindProperty("beam").objectReferenceValue = spot;
        so.FindProperty("lens").objectReferenceValue = lens;
        so.FindProperty("clickSource").objectReferenceValue = click;
        so.FindProperty("clickClip").objectReferenceValue = IB.LoadClip("VC_Intro_Click.wav");
        so.FindProperty("reloadClip").objectReferenceValue = IB.LoadClip("VC_Intro_Snap.wav");
        so.FindProperty("holster").objectReferenceValue = holster;
        so.FindProperty("objectiveAfterPickup").stringValue = "Search the Creel House. Find out what happened in 1959.";
        so.ApplyModifiedPropertiesWithoutUndo();
        // Lying on its side where the prop was.
        flashlight.SetPositionAndRotation(spotPos + new Vector3(0f, 0.04f, 0f), Quaternion.Euler(0f, -60f, 90f));
        VCCollectableMarker lightMarker = VecnaCurseCheckpointBuilder.AddCollectableMarker(root, GroundBelow(spotPos), 0.45f);
        var fso = new SerializedObject(flashlight.GetComponent<VCFlashlight>());
        fso.FindProperty("marker").objectReferenceValue = lightMarker;
        fso.ApplyModifiedPropertiesWithoutUndo();

        // Battery pickups.
        for (int i = 0; i < BatterySpots.Length; i++)
        {
            MakeBattery(root, BatterySpots[i], "Battery" + (i + 1), "ch1_battery" + (i + 1));
        }

        // First objective (the flashlight is found later, inside the Creel House).
        GameObject ring1 = GameObject.Find("VC_Checkpoints/Checkpoint1");
        if (ring1 != null)
        {
            var rso = new SerializedObject(ring1.GetComponent<VCCheckpointRing>());
            rso.FindProperty("objective").stringValue = "Walk down the street. Something is wrong in Hawkins.";
            rso.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[VecnaCurse] Milestone 18: flashlight, holster and " + BatterySpots.Length + " batteries built.");
    }

    // Open cone along +Y, both faces; v runs 0 at the narrow end to 1 at the wide end.
    static Mesh Cone(float baseRadius, float topRadius, float height, int segments)
    {
        var verts = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var tris = new System.Collections.Generic.List<int>();
        for (int i = 0; i <= segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            verts.Add(dir * baseRadius); uvs.Add(new Vector2((float)i / segments, 0f));
            verts.Add(dir * topRadius + Vector3.up * height); uvs.Add(new Vector2((float)i / segments, 1f));
        }
        for (int i = 0; i < segments; i++)
        {
            int a = i * 2;
            tris.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 });
            tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
        }
        var mesh = new Mesh { name = "VC_Cone" };
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static Bounds Bounds(GameObject go)
    {
        Bounds b = new Bounds(go.transform.position, Vector3.zero);
        bool first = true;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (first) { b = r.bounds; first = false; }
            else b.Encapsulate(r.bounds);
        }
        return b;
    }

    /// <summary>A grabbable battery pickup with its yellow marker on the ground (or shelf) below it.</summary>
    public static Transform MakeBattery(Transform root, Vector3 position, string name, string id, float markerRadius = 0.4f)
    {
        var batteryAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BatteryPrefab);
        AudioClip pickClip = IB.LoadClip("VC_Intro_Tick.wav");
        var pickup = new GameObject(name, typeof(Rigidbody), typeof(BoxCollider)).transform;
        pickup.SetParent(root, false);
        pickup.position = position;
        var prb = pickup.GetComponent<Rigidbody>();
        prb.isKinematic = true;
        prb.useGravity = false;
        var box = pickup.GetComponent<BoxCollider>();
        box.size = Vector3.one * 0.18f; // generous, easy to grab
        box.isTrigger = false;
        var visual = new GameObject("Visual").transform;
        visual.SetParent(pickup, false);
        var battery = (GameObject)PrefabUtility.InstantiatePrefab(batteryAsset, visual);
        battery.transform.localScale *= 2.2f; // a real AA is too small to spot in VR
        Bounds bb = Bounds(battery);
        battery.transform.position += pickup.position - bb.center;
        foreach (var r in battery.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        VCCollectableMarker marker = VecnaCurseCheckpointBuilder.AddCollectableMarker(pickup, GroundBelow(pickup.position), markerRadius);

        var pg = pickup.gameObject.AddComponent<XRGrabInteractable>();
        pg.movementType = XRBaseInteractable.MovementType.Instantaneous;
        pg.throwOnDetach = false;
        var pick = pickup.gameObject.AddComponent<VCPickup>();
        var pso = new SerializedObject(pick);
        pso.FindProperty("id").stringValue = id;
        pso.FindProperty("item").stringValue = "battery";
        pso.FindProperty("visual").objectReferenceValue = visual;
        pso.FindProperty("marker").objectReferenceValue = marker;
        pso.FindProperty("pickClip").objectReferenceValue = pickClip;
        pso.ApplyModifiedPropertiesWithoutUndo();
        return pickup;
    }

    /// <summary>The ground (or floor) point straight below a position.</summary>
    static Vector3 GroundBelow(Vector3 p)
    {
        foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 0.3f, Vector3.down, 6f))
            if (h.collider.GetComponentInParent<VCPickup>() == null && h.collider.GetComponentInParent<VCFlashlight>() == null)
                return h.point;
        return new Vector3(p.x, 0f, p.z);
    }

    static void Prim(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
    {
        var p = GameObject.CreatePrimitive(type);
        p.name = name;
        if (!keepCollider) Object.DestroyImmediate(p.GetComponent<Collider>());
        p.transform.SetParent(parent, false);
        p.transform.localPosition = pos;
        p.transform.localScale = scale;
        p.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static Material Lit(string name, Color colour, float smooth, float metallic)
    {
        string path = "Assets/VecnaCurse/Materials/Props/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(m);
        return m;
    }
}
