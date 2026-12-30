using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using AB = VecnaCurseAmbienceBuilder;
using DB = VecnaCurseDemodogBuilder;

/// <summary>
/// Milestone 28: vine traps. Builds a vine-trap prefab (a dark flesh patch, six vines of four segments that curl
/// in round the legs, a hit capsule, 45 health, grab and burn sounds, <see cref="VCVineTrap"/>) and places traps
/// along the Upside Down street, plus one in the Creel basement's vine corner. Safe to run more than once.
/// </summary>
public static class VecnaCurseVineTrapBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string PrefabPath = "Assets/VecnaCurse/Prefabs/Chapter1/VC_VineTrap.prefab";
    const string Flesh = "Assets/VecnaCurse/Materials/UpsideDown/VC_UD_CreelVineFlesh.mat";

    static readonly Vector3[] Spots =
    {
        new Vector3(-2.5f, 0f, -598f), new Vector3(2.8f, 0f, -618f), new Vector3(-1.5f, 0f, -652f),
        new Vector3(3.2f, 0f, -675f), new Vector3(-2.8f, 0f, -695f), new Vector3(421.5f, -4f, 11.2f),
    };

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 28 Vine Trap Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_VineTraps");
        if (old != null) Object.DestroyImmediate(old);
        GameObject prefab = Prefab();
        var root = new GameObject("VC_VineTraps").transform;
        int placed = 0;
        foreach (Vector3 spot in Spots)
        {
            // Sit on whatever floor is there.
            Vector3 p = spot;
            if (Physics.Raycast(spot + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore)) p = hit.point + Vector3.up * 0.01f;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            g.name = "VC_VineTrap" + placed++;
            g.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, placed * 47f, 0f));
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[VecnaCurse] Milestone 28: {placed} vine traps placed.");
    }

    static GameObject Prefab()
    {
        Material flesh = AssetDatabase.LoadAssetAtPath<Material>(Flesh);
        var root = new GameObject("VC_VineTrap");
        var health = root.AddComponent<VCDamageable>();
        var hso = new SerializedObject(health);
        hso.FindProperty("maxHealth").floatValue = 45f;
        hso.ApplyModifiedPropertiesWithoutUndo();

        var patch = Prim(root.transform, PrimitiveType.Cylinder, "Patch", new Vector3(0f, 0.005f, 0f), new Vector3(1.7f, 0.006f, 1.7f), flesh);
        patch.localRotation = Quaternion.identity;

        var vines = new GameObject("Vines").transform;
        vines.SetParent(root.transform, false);
        for (int v = 0; v < 6; v++)
        {
            float a = v * 60f;
            Transform parent = vines;
            // The root of each vine sits on the patch rim, leaning in towards the legs.
            var baseT = new GameObject("Vine" + v).transform;
            baseT.SetParent(vines, false);
            baseT.localPosition = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.55f);
            baseT.localRotation = Quaternion.Euler(0f, a + 180f, 0f) * Quaternion.Euler(28f, 0f, 0f);
            parent = baseT;
            float len = 0.32f, thick = 0.07f;
            for (int s = 0; s < 4; s++)
            {
                var seg = new GameObject("Seg" + s).transform;
                seg.SetParent(parent, false);
                seg.localPosition = s == 0 ? Vector3.zero : new Vector3(0f, len, 0f);
                seg.localRotation = Quaternion.Euler(14f, 25f, 0f); // curl in and round
                Prim(seg, PrimitiveType.Cylinder, "Mesh", new Vector3(0f, len * 0.5f, 0f), new Vector3(thick, len * 0.5f, thick), flesh);
                parent = seg;
                thick *= 0.82f;
                len *= 0.92f;
            }
        }

        var body = root.AddComponent<CapsuleCollider>();
        body.radius = 0.45f;
        body.height = 1.2f;
        body.center = new Vector3(0f, 0.6f, 0f);

        AudioSource sound = VecnaCurseIntroBuilder.AudioChild(root.transform, "Sound");
        sound.playOnAwake = false;
        sound.spatialBlend = 1f;
        sound.maxDistance = 20f;

        var trap = root.AddComponent<VCVineTrap>();
        var so = new SerializedObject(trap);
        so.FindProperty("vines").objectReferenceValue = vines;
        so.FindProperty("body").objectReferenceValue = body;
        so.FindProperty("sound").objectReferenceValue = sound;
        so.FindProperty("grabClip").objectReferenceValue = AB.Clip("VC_Vine_Grab", DB.Growl);
        so.FindProperty("burnClip").objectReferenceValue = AB.Clip("VC_Vine_Burn", () => DB.Screech(95, 1.2f, 3000f, 900f));
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static Transform Prim(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var p = GameObject.CreatePrimitive(type);
        p.name = name;
        Object.DestroyImmediate(p.GetComponent<Collider>());
        p.transform.SetParent(parent, false);
        p.transform.localPosition = pos;
        p.transform.localScale = scale;
        var r = p.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return p.transform;
    }
}
