using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Session 29 headset fixes for the player rig. Held items used to attach at the controller's aim point, which
/// sits about 11 cm ahead of the hand model's palm, so everything floated in front of the fingers. Each hand's
/// near-far interactor now follows a "VC_GripPoint" placed in the palm (taken from the hand model's palm bone),
/// so every grab, weapon, flare, photo and pickup sits in the fist. Safe to run more than once.
/// </summary>
public static class VecnaCurseVRFixes
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";

    [MenuItem("Save The Hawkins/Vecna Curse/Apply VR Grip Fix")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        int done = 0;
        foreach (NearFarInteractor nf in Object.FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Transform controller = nf.transform.parent;
            if (controller == null) continue;
            Transform palm = null;
            foreach (Transform t in controller.GetComponentsInChildren<Transform>(true))
                if (t.name.EndsWith("_Palm")) { palm = t; break; }
            Vector3 grip = palm != null ? nf.transform.InverseTransformPoint(palm.position) : new Vector3(0f, -0.035f, -0.11f);
            // A held handle sits a little below the palm's centre, inside the curled fingers.
            grip += new Vector3(0f, -0.012f, 0.01f);

            Transform old = nf.transform.Find("VC_GripPoint");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var point = new GameObject("VC_GripPoint").transform;
            point.SetParent(nf.transform, false);
            point.localPosition = grip;
            point.localRotation = Quaternion.identity;

            var attach = nf.GetComponent<UnityEngine.XR.Interaction.Toolkit.Attachment.InteractionAttachController>();
            if (attach == null) continue;
            var so = new SerializedObject(attach);
            so.FindProperty("m_TransformToFollow").objectReferenceValue = point;
            so.ApplyModifiedPropertiesWithoutUndo();
            done++;
            Debug.Log($"[VecnaCurse] {controller.name}: grip point at {grip:F3} (palm {(palm != null ? palm.name : "not found")}).");
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[VecnaCurse] VR grip fix applied to {done} hands.");
    }
}
