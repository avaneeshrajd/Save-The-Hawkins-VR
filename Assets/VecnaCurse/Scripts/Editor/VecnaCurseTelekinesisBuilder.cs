using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using AB = VecnaCurseAmbienceBuilder;

/// <summary>
/// Milestone 29: telekinesis Push. Adds <see cref="VCTelekinesis"/> to the XR Origin (both hands, their
/// near-far interactors, a synthesised whoomph and a fizzle, and a shockwave ring), and sets the chapter to
/// its designed 14 checkpoints so Push unlocks at the 9th (60%). Safe to run more than once.
/// </summary>
public static class VecnaCurseTelekinesisBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 29 Telekinesis Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        var old = origin.GetComponent<VCTelekinesis>();
        if (old != null) Object.DestroyImmediate(old);
        Transform oldFx = origin.transform.Find("VC_PushFX");
        if (oldFx != null) Object.DestroyImmediate(oldFx.gameObject);

        Transform left = null, right = null;
        NearFarInteractor li = null, ri = null;
        foreach (NearFarInteractor nf in origin.GetComponentsInChildren<NearFarInteractor>(true))
        {
            if (nf.transform.parent.name == "Left Controller") { li = nf; left = nf.transform.parent; }
            if (nf.transform.parent.name == "Right Controller") { ri = nf; right = nf.transform.parent; }
        }

        var fx = new GameObject("VC_PushFX").transform;
        fx.SetParent(origin.transform, false);
        var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
        ring.name = "Shockwave";
        Object.DestroyImmediate(ring.GetComponent<Collider>());
        ring.transform.SetParent(fx, false);
        var r = ring.GetComponent<Renderer>();
        Material m = VecnaCurseRealmKit.PoolMaterial("VC_PushWave", new Color(0.6f, 1.2f, 1.8f));
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/VecnaCurse/Textures/VC_SoftDot.png"));
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        AudioSource sound = VecnaCurseIntroBuilder.AudioChild(fx, "Sound");
        sound.playOnAwake = false;
        sound.spatialBlend = 0f;

        var tk = origin.gameObject.AddComponent<VCTelekinesis>();
        var so = new SerializedObject(tk);
        so.FindProperty("leftHand").objectReferenceValue = left;
        so.FindProperty("rightHand").objectReferenceValue = right;
        so.FindProperty("leftInteractor").objectReferenceValue = li;
        so.FindProperty("rightInteractor").objectReferenceValue = ri;
        so.FindProperty("sound").objectReferenceValue = sound;
        so.FindProperty("shockwave").objectReferenceValue = r;
        so.FindProperty("pushClip").objectReferenceValue = AB.Clip("VC_Push_Blast", Blast);
        so.FindProperty("emptyClip").objectReferenceValue = AB.Clip("VC_Push_Fizzle", () => VecnaCurseDemodogBuilder.Screech(97, 0.3f, 900f, 300f));
        so.ApplyModifiedPropertiesWithoutUndo();

        var cp = Object.FindFirstObjectByType<VCCheckpoints>();
        var cso = new SerializedObject(cp);
        cso.FindProperty("plannedRings").intValue = 14;
        cso.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[VecnaCurse] Milestone 29: telekinesis on the rig (hands {left != null}/{right != null}), 14 planned checkpoints, Push at 9.");
    }

    /// <summary>A deep whoomph: a falling sine thump with a burst of filtered noise and a high ring.</summary>
    static float[] Blast()
    {
        var rnd = new System.Random(96);
        int n = (int)(AB.Rate * 1.3f);
        var d = new float[n];
        float lp = 0f, phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            phase += Mathf.Lerp(90f, 35f, Mathf.Clamp01(t * 3f)) / AB.Rate;
            float thump = Mathf.Sin(2f * Mathf.PI * phase) * Mathf.Exp(-t * 5f);
            lp += (((float)rnd.NextDouble() * 2f - 1f) - lp) * 0.15f;
            float whoosh = lp * Mathf.Exp(-t * 7f) * 1.6f;
            float ring = Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.06f * Mathf.Exp(-t * 2f);
            d[i] = Mathf.Clamp((thump * 0.9f + whoosh + ring) * Mathf.Min(1f, t * 200f), -0.95f, 0.95f);
        }
        return d;
    }
}
