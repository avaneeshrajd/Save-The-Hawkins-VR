using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Milestone 17a: replaces the controller models in the Vecna Curse rig with the XR Hands sample hand
/// models (VCControllerHand animates the fingers from grip and trigger). The controllers stay the input.
/// </summary>
public static class VecnaCurseHandsBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string ModelFolder = "Assets/Samples/XR Hands/1.7.3/HandVisualizer/Models/";
    // Hand pose relative to the controller (tuned so the palm wraps the Touch controller grip).
    internal static Vector3 LeftOffset = new Vector3(-0.005f, -0.035f, -0.09f), LeftEuler = new Vector3(0f, 0f, 90f);

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 17a Controller Hands")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        Material skin = SkinMaterial();
        foreach (bool left in new[] { true, false })
        {
            string side = left ? "Left" : "Right";
            Transform controller = null;
            foreach (Transform t in origin.GetComponentsInChildren<Transform>(true))
                if (t.name == side + " Controller") { controller = t; break; }
            if (controller == null) { Debug.LogError("[VecnaCurse] " + side + " Controller not found."); continue; }
            Transform visual = controller.Find(side + " Controller Visual");
            if (visual != null) visual.gameObject.SetActive(false);
            Transform old = controller.Find("VC_" + side + "Hand");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + side + "Hand.fbx");
            var hand = (GameObject)PrefabUtility.InstantiatePrefab(model, controller);
            PrefabUtility.UnpackPrefabInstance(hand, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            hand.name = "VC_" + side + "Hand";
            Vector3 offset = LeftOffset, euler = LeftEuler;
            if (!left) { offset.x = -offset.x; euler.y = -euler.y; euler.z = -euler.z; }
            hand.transform.localPosition = offset;
            hand.transform.localRotation = Quaternion.Euler(euler);
            foreach (var r in hand.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                r.sharedMaterial = skin;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.updateWhenOffscreen = false;
            }

            var comp = hand.AddComponent<VCControllerHand>();
            var so = new SerializedObject(comp);
            so.FindProperty("leftHand").boolValue = left;
            string p = left ? "L_" : "R_";
            Fill(so, "index", hand, p, "Index");
            Fill(so, "middle", hand, p, "Middle");
            Fill(so, "ring", hand, p, "Ring");
            Fill(so, "little", hand, p, "Little");
            SerializedProperty thumb = so.FindProperty("thumb");
            thumb.arraySize = 2;
            thumb.GetArrayElementAtIndex(0).objectReferenceValue = Find(hand, p + "ThumbProximal");
            thumb.GetArrayElementAtIndex(1).objectReferenceValue = Find(hand, p + "ThumbDistal");
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[VecnaCurse] Milestone 17a: controller hands built.");
    }

    static void Fill(SerializedObject so, string field, GameObject hand, string p, string finger)
    {
        SerializedProperty list = so.FindProperty(field);
        list.arraySize = 3;
        list.GetArrayElementAtIndex(0).objectReferenceValue = Find(hand, p + finger + "Proximal");
        list.GetArrayElementAtIndex(1).objectReferenceValue = Find(hand, p + finger + "Intermediate");
        list.GetArrayElementAtIndex(2).objectReferenceValue = Find(hand, p + finger + "Distal");
    }

    static Transform Find(GameObject root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        return null;
    }

    static Material SkinMaterial()
    {
        const string path = "Assets/VecnaCurse/Materials/Player/VC_HandSkin.mat";
        System.IO.Directory.CreateDirectory("Assets/VecnaCurse/Materials/Player");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", new Color(0.78f, 0.6f, 0.5f));
        m.SetFloat("_Smoothness", 0.35f);
        EditorUtility.SetDirty(m);
        return m;
    }
}
