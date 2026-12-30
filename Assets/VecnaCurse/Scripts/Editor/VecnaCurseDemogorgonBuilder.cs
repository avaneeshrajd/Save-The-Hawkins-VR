using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using AB = VecnaCurseAmbienceBuilder;
using DB = VecnaCurseDemodogBuilder;

/// <summary>
/// Milestone 27: the Demogorgon. Builds an animator controller from the model's own clips (Idle, Walk, Hunt,
/// Search, Swing, Hit, Destroy), the live prefab (agent, capsule, 400 health, voice, <see cref="VCDemogorgon"/>),
/// synthesised roar and hiss, a NavMesh over the Upside Down street, and one Demogorgon patrolling the street
/// between the arrival by the Creel House and the rift. Re-run after any Upside Down rebuild.
/// </summary>
public static class VecnaCurseDemogorgonBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string Model = "Assets/VecnaCurse/Models/Chapter1/VC_Demogorgon.fbx";
    const string ModelPrefab = "Assets/VecnaCurse/Prefabs/Chapter1/VC_Demogorgon.prefab";
    const string ControllerPath = "Assets/VecnaCurse/Prefabs/Chapter1/VC_Demogorgon.controller";
    const string LivePath = "Assets/VecnaCurse/Prefabs/Chapter1/VC_DemogorgonLive.prefab";

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 27 Demogorgon Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        foreach (string n in new[] { "VC_Demogorgons", "VC_NavMesh_UpsideDown" })
        {
            GameObject old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }
        GameObject live = LivePrefab(Controller());
        var surface = DB.Bake("VC_NavMesh_UpsideDown", new Vector3(0f, 2f, -640f), new Vector3(60f, 14f, 170f));

        var root = new GameObject("VC_Demogorgons").transform;
        var points = new[] { new Vector3(-3f, 0f, -605f), new Vector3(4f, 0f, -630f), new Vector3(-4f, 0f, -660f), new Vector3(3f, 0f, -690f), new Vector3(0f, 0f, -645f) };
        var patrol = new Transform[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            patrol[i] = new GameObject("Patrol" + i).transform;
            patrol[i].SetParent(root, false);
            patrol[i].position = NavMesh.SamplePosition(points[i], out NavMeshHit h, 4f, NavMesh.AllAreas) ? h.position : points[i];
        }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(live, root);
        g.name = "VC_Demogorgon_Street";
        g.transform.SetPositionAndRotation(patrol[4].position, Quaternion.Euler(0f, 180f, 0f));
        var so = new SerializedObject(g.GetComponent<VCDemogorgon>());
        so.FindProperty("id").stringValue = "ud_street";
        var pp = so.FindProperty("patrol");
        pp.arraySize = patrol.Length;
        for (int i = 0; i < patrol.Length; i++) pp.GetArrayElementAtIndex(i).objectReferenceValue = patrol[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[VecnaCurse] Milestone 27: Demogorgon prefab, Upside Down NavMesh ({(surface.navMeshData != null ? "baked" : "FAILED")}), street patrol of {patrol.Length} points.");
    }

    static RuntimeAnimatorController Controller()
    {
        AssetDatabase.DeleteAsset(ControllerPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        var sm = ctrl.layers[0].stateMachine;
        // State name, clip name, speed, loop.
        var map = new (string state, string clip, float speed)[]
        {
            ("Idle", "IdleHunt", 1f), ("Walk", "Run", 0.45f), ("Hunt", "RunHunt", 1f), ("Search", "Search", 1f),
            ("Swing", "Swing", 1f), ("Hit", "Hit", 1.6f), ("Destroy", "Destroy", 1f),
        };
        var clips = new System.Collections.Generic.Dictionary<string, AnimationClip>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Model))
            if (o is AnimationClip c && !c.name.StartsWith("__")) clips[c.name] = c;
        foreach (var (state, clip, speed) in map)
        {
            var st = sm.AddState(state);
            st.speed = speed;
            if (clips.TryGetValue(clip, out AnimationClip ac)) st.motion = ac;
            else Debug.LogWarning("[VecnaCurse] Demogorgon clip missing: " + clip);
            if (state == "Idle") sm.defaultState = st;
        }
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    static GameObject LivePrefab(RuntimeAnimatorController ctrl)
    {
        var root = new GameObject("VC_DemogorgonLive", typeof(NavMeshAgent), typeof(CapsuleCollider), typeof(Rigidbody));
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPrefab), root.transform);
        model.name = "Model";
        var animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = ctrl;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        foreach (SkinnedMeshRenderer smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var agent = root.GetComponent<NavMeshAgent>();
        agent.radius = 0.35f;
        agent.height = 2.2f;
        agent.acceleration = 14f;
        agent.angularSpeed = 300f;
        agent.autoBraking = true;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

        var body = root.GetComponent<CapsuleCollider>();
        body.radius = 0.45f;
        body.height = 2.3f;
        body.center = new Vector3(0f, 1.15f, 0f);
        var rb = root.GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var health = root.AddComponent<VCDamageable>();
        var hso = new SerializedObject(health);
        hso.FindProperty("maxHealth").floatValue = 400f;
        hso.ApplyModifiedPropertiesWithoutUndo();

        AudioSource voice = VecnaCurseIntroBuilder.AudioChild(root.transform, "Voice");
        voice.transform.localPosition = new Vector3(0f, 2f, 0.4f);
        voice.playOnAwake = false;
        voice.spatialBlend = 1f;
        voice.minDistance = 3f;
        voice.maxDistance = 45f;
        voice.rolloffMode = AudioRolloffMode.Linear;

        var d = root.AddComponent<VCDemogorgon>();
        var so = new SerializedObject(d);
        so.FindProperty("animator").objectReferenceValue = animator;
        so.FindProperty("voice").objectReferenceValue = voice;
        so.FindProperty("roar").objectReferenceValue = AB.Clip("VC_Demogorgon_Roar", () => DB.Screech(91, 2.2f, 420f, 140f));
        so.FindProperty("hiss").objectReferenceValue = AB.Clip("VC_Demogorgon_Hiss", () => DB.Screech(92, 1.1f, 2600f, 1800f));
        so.FindProperty("swingClip").objectReferenceValue = AB.Clip("VC_Demogorgon_Swing", DB.Growl);
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, LivePath);
        Object.DestroyImmediate(root);
        return prefab;
    }
}
