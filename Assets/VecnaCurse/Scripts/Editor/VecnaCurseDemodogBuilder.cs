using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using AB = VecnaCurseAmbienceBuilder;

/// <summary>
/// Milestone 26: demodog AI. Builds the live demodog prefab (NavMeshAgent, body collider, health, voice,
/// <see cref="VCDemodog"/> and <see cref="VCDemodogBody"/> on the owner's rigged model), synthesises its sounds,
/// bakes a NavMesh over the Creel House (ground floor, upper floor and basement, from the collision boxes) and
/// places the first ambush: one dormant demodog by the basement vines that wakes once photo 3 is taken.
/// Re-run after any interior rebuild (the NavMesh follows the collision).
/// </summary>
public static class VecnaCurseDemodogBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string ModelPrefab = "Assets/VecnaCurse/Prefabs/Chapter1/VC_Demodog.prefab";
    const string LivePath = "Assets/VecnaCurse/Prefabs/Chapter1/VC_DemodogLive.prefab";
    const string NavFolder = "Assets/VecnaCurse/NavMesh";

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 26 Demodog Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        foreach (string n in new[] { "VC_Demodogs", "VC_NavMesh_Creel" })
        {
            GameObject old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }

        GameObject live = LivePrefab();
        NavMeshSurface surface = BakeCreel();

        var root = new GameObject("VC_Demodogs").transform;
        // First ambush: by the vine mass in the basement's east corner, facing the room.
        var dog = (GameObject)PrefabUtility.InstantiatePrefab(live, root);
        dog.name = "VC_Demodog_BasementAmbush";
        Vector3 home = new Vector3(418.7f, -4f, 14.6f);
        if (NavMesh.SamplePosition(home, out NavMeshHit hit, 2f, NavMesh.AllAreas)) home = hit.position;
        dog.transform.SetPositionAndRotation(home, Quaternion.Euler(0f, -90f, 0f));
        var so = new SerializedObject(dog.GetComponent<VCDemodog>());
        so.FindProperty("id").stringValue = "basement_ambush";
        so.FindProperty("wakeItem").stringValue = "memory.3";
        so.FindProperty("wakeObjective").stringValue = "Fight off the demodog. Swing the bat, shoot it, or blind it with the flashlight.";
        so.FindProperty("wakeNote").stringValue = "Something tears out of the vines.\nHit it, or shine your flashlight in its face to drive it back.";
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[VecnaCurse] Milestone 26: demodog prefab, Creel NavMesh ({(surface.navMeshData != null ? "baked" : "FAILED")}), basement ambush at {home}.");
    }

    // ---------- NavMesh ----------

    static NavMeshSurface BakeCreel() => Bake("VC_NavMesh_Creel", new Vector3(408f, 1.2f, 9f), new Vector3(42f, 13f, 22f));

    /// <summary>Bakes a NavMesh over the colliders inside a volume and saves it as VecnaCurse/NavMesh/name.asset.</summary>
    internal static NavMeshSurface Bake(string name, Vector3 center, Vector3 size)
    {
        // The default agent type is sized for the demodog (narrow stairwells are 1.2 m wide).
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0]);
        SerializedProperty agent0 = settings.FindProperty("m_Settings").GetArrayElementAtIndex(0);
        agent0.FindPropertyRelative("agentRadius").floatValue = 0.35f;
        agent0.FindPropertyRelative("agentHeight").floatValue = 1.2f;
        agent0.FindPropertyRelative("agentClimb").floatValue = 0.4f;
        agent0.FindPropertyRelative("agentSlope").floatValue = 45f;
        settings.ApplyModifiedPropertiesWithoutUndo();

        var go = new GameObject(name);
        var surface = go.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Volume;
        surface.center = center;
        surface.size = size;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~0;

        // Triggers (portals, zones), the player rig and the creatures themselves are not floor or walls.
        var off = new List<Collider>();
        var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        foreach (Collider c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
        {
            if (!c.enabled) continue;
            bool skip = c.isTrigger || (origin != null && c.transform.IsChildOf(origin.transform)) || c.GetComponentInParent<VCDemodog>() != null || c.GetComponentInParent<VCDemogorgon>() != null
                || c.GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>() != null
                || c.GetComponentInParent<VCLockedDoor>() != null; // opens during play
            if (skip) { c.enabled = false; off.Add(c); }
        }
        surface.BuildNavMesh();
        foreach (Collider c in off) c.enabled = true;

        if (!AssetDatabase.IsValidFolder(NavFolder)) AssetDatabase.CreateFolder("Assets/VecnaCurse", "NavMesh");
        string path = NavFolder + "/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        if (surface.navMeshData != null)
        {
            AssetDatabase.CreateAsset(surface.navMeshData, path);
            EditorUtility.SetDirty(surface);
        }
        return surface;
    }

    // ---------- Prefab ----------

    static GameObject LivePrefab()
    {
        var root = new GameObject("VC_DemodogLive", typeof(NavMeshAgent), typeof(CapsuleCollider), typeof(Rigidbody));
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPrefab), root.transform);
        model.name = "Model";
        foreach (SkinnedMeshRenderer smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            smr.updateWhenOffscreen = false;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        var agent = root.GetComponent<NavMeshAgent>();
        agent.radius = 0.35f;
        agent.height = 1.1f;
        agent.speed = 1.4f;
        agent.acceleration = 24f;
        agent.angularSpeed = 600f;
        agent.autoBraking = false;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

        var body = root.GetComponent<CapsuleCollider>();
        body.direction = 2;
        body.radius = 0.3f;
        body.height = 1.4f;
        body.center = new Vector3(0f, 0.72f, 0.05f);
        var rb = root.GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var health = root.AddComponent<VCDamageable>();
        var hso = new SerializedObject(health);
        hso.FindProperty("maxHealth").floatValue = 60f;
        hso.ApplyModifiedPropertiesWithoutUndo();

        AudioSource voice = VecnaCurseIntroBuilder.AudioChild(root.transform, "Voice");
        voice.transform.localPosition = new Vector3(0f, 0.8f, 0.6f);
        voice.playOnAwake = false;
        voice.spatialBlend = 1f;
        voice.minDistance = 2f;
        voice.maxDistance = 25f;
        voice.rolloffMode = AudioRolloffMode.Linear;

        var dog = root.AddComponent<VCDemodog>();
        var so = new SerializedObject(dog);
        so.FindProperty("voice").objectReferenceValue = voice;
        so.FindProperty("growl").objectReferenceValue = AB.Clip("VC_Demodog_Growl", Growl);
        so.FindProperty("screech").objectReferenceValue = AB.Clip("VC_Demodog_Screech", () => Screech(71, 1.1f, 900f, 2200f));
        so.FindProperty("bite").objectReferenceValue = AB.Clip("VC_Demodog_Bite", Bite);
        so.FindProperty("yelp").objectReferenceValue = AB.Clip("VC_Demodog_Yelp", () => Screech(72, 0.35f, 1600f, 1100f));
        so.FindProperty("death").objectReferenceValue = AB.Clip("VC_Demodog_Death", () => Screech(73, 1.6f, 1400f, 300f));
        so.ApplyModifiedPropertiesWithoutUndo();

        var anim = root.AddComponent<VCDemodogBody>();
        var aso = new SerializedObject(anim);
        aso.FindProperty("dog").objectReferenceValue = dog;
        aso.FindProperty("model").objectReferenceValue = model.transform;
        aso.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, LivePath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ---------- Sounds ----------

    /// <summary>A wet, rattling growl: low noise through a resonance, pulsed.</summary>
    internal static float[] Growl()
    {
        var rnd = new System.Random(70);
        int n = (int)(AB.Rate * 1.4f);
        var d = new float[n];
        float lp = 0f, bp = 0f, v = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            lp += (noise - lp) * 0.08f;
            // Resonant band-pass round 180 Hz.
            float f = 2f * Mathf.Sin(Mathf.PI * 180f / AB.Rate);
            v += f * (lp - bp - v * 0.25f);
            bp += f * v;
            float rattle = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 28f * t);
            float env = Mathf.Min(1f, t * 6f) * Mathf.Min(1f, (1.4f - t) * 4f);
            d[i] = Mathf.Clamp(bp * 6f * rattle * env, -0.9f, 0.9f);
        }
        return d;
    }

    /// <summary>A screech: noisy, falling chirp with harsh harmonics.</summary>
    internal static float[] Screech(int seed, float length, float from, float to)
    {
        var rnd = new System.Random(seed);
        int n = (int)(AB.Rate * length);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float k = t / length;
            float f = Mathf.Lerp(from, to, k) * (1f + 0.05f * Mathf.Sin(t * 60f));
            phase += f / AB.Rate;
            float saw = 2f * Mathf.Repeat(phase, 1f) - 1f;
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            float env = Mathf.Min(1f, t * 30f) * Mathf.Pow(1f - k, 0.6f);
            d[i] = Mathf.Clamp((saw * 0.5f + noise * 0.35f) * env * 0.8f, -0.95f, 0.95f);
        }
        return d;
    }

    /// <summary>A snap of teeth: a click and a short wet crunch.</summary>
    static float[] Bite()
    {
        var rnd = new System.Random(74);
        int n = (int)(AB.Rate * 0.35f);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            float click = Mathf.Exp(-t * 300f);
            float crunch = t > 0.03f ? noise * Mathf.Exp(-(t - 0.03f) * 18f) * 0.6f : 0f;
            d[i] = Mathf.Clamp(click * 0.9f * Mathf.Sign(Mathf.Sin(t * 9000f)) + crunch, -0.95f, 0.95f);
        }
        return d;
    }
}
