using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IB = VecnaCurseIntroBuilder;
using AB = VecnaCurseAmbienceBuilder;

/// <summary>
/// Milestone 23: the curse meter. Adds VC_Curse (meter, symptoms, levitation), a dark red curse vignette in
/// front of the camera (built from the damage vignette's texture), cursed zones over the memory room and the
/// vine growths, and synthesises the headache thump, Vecna's clock chime and the levitation roar.
/// Run after Milestone 17c (player health) and the Act 2 ambience setup.
/// </summary>
public static class VecnaCurseCurseBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string MatPath = "Assets/VecnaCurse/Materials/VC_CurseVignette.mat";

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 23 Curse Meter Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_Curse");
        if (old != null) Object.DestroyImmediate(old);
        Camera cam = Camera.main;
        Transform oldQuad = cam.transform.Find("VC_CurseVignette");
        if (oldQuad != null) Object.DestroyImmediate(oldQuad.gameObject);

        // Vignette: same texture and shader as the damage vignette, darker red, just behind it.
        Transform damage = cam.transform.Find("VC_DamageVignette");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            mat = new Material(damage.GetComponent<Renderer>().sharedMaterial);
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        else mat.CopyPropertiesFromMaterial(damage.GetComponent<Renderer>().sharedMaterial);
        mat.SetColor("_BaseColor", new Color(0.32f, 0f, 0.04f, 1f));
        EditorUtility.SetDirty(mat);
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "VC_CurseVignette";
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(cam.transform, false);
        quad.transform.localPosition = new Vector3(0f, 0f, 0.065f);
        quad.transform.localScale = damage.localScale * (0.065f / Mathf.Max(0.01f, damage.localPosition.z));
        var qr = quad.GetComponent<Renderer>();
        qr.sharedMaterial = mat;
        qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        qr.enabled = false;

        var root = new GameObject("VC_Curse");
        AudioSource audio = IB.AudioChild(root.transform, "Audio");
        audio.spatialBlend = 0f;
        var curse = root.AddComponent<VCCurse>();
        var so = new SerializedObject(curse);
        so.FindProperty("vignette").objectReferenceValue = qr;
        so.FindProperty("source").objectReferenceValue = audio;
        so.FindProperty("thumpClip").objectReferenceValue = AB.Clip("VC_Curse_Thump", Thump);
        so.FindProperty("whisperClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/VecnaCurse/Audio/VC_Amb_Whisper.wav");
        so.FindProperty("chimeClip").objectReferenceValue = AB.Clip("VC_Curse_Chime", Chime);
        so.FindProperty("roarClip").objectReferenceValue = AB.Clip("VC_Curse_Roar", Roar);
        so.FindProperty("activateNote").stringValue =
            "Something followed you out of that photograph. Your head is pounding.\nThe curse grows in the dark and in cursed places. Keep a light on you.\nWatch the CURSE bar. If it fills, Vecna takes you.";
        so.ApplyModifiedPropertiesWithoutUndo();

        Zone(root.transform, "MemoryRoom", new Vector3(423f, -2.5f, 13f), new Vector3(6f, 3.6f, 6f));
        Zone(root.transform, "BasementVines", new Vector3(419.6f, -2.5f, 14.6f), new Vector3(2.6f, 3.2f, 2.6f));
        Zone(root.transform, "BedroomVines", new Vector3(393.6f, 1.5f, 15.4f), new Vector3(2.4f, 3.2f, 2.4f));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[VecnaCurse] Milestone 23: curse meter, vignette and 3 cursed zones built.");
    }

    static void Zone(Transform parent, string name, Vector3 centre, Vector3 size)
    {
        var go = new GameObject("CurseZone_" + name);
        go.transform.SetParent(parent, false);
        go.transform.position = centre;
        var z = go.AddComponent<VCCurseZone>();
        var so = new SerializedObject(z);
        so.FindProperty("size").vector3Value = size;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>A headache throb: two low, muffled beats.</summary>
    static float[] Thump()
    {
        int n = (int)(AB.Rate * 0.9f);
        var d = new float[n];
        foreach (float at in new[] { 0f, 0.28f })
            for (int i = (int)(at * AB.Rate); i < n; i++)
            {
                float t = i / (float)AB.Rate - at;
                d[i] += Mathf.Sin(2f * Mathf.PI * (42f + 30f * Mathf.Exp(-t * 20f)) * t) * Mathf.Exp(-t * 9f) * (at == 0f ? 0.9f : 0.6f);
            }
        return d;
    }

    /// <summary>Vecna's grandfather clock: three slow, detuned bell strikes.</summary>
    static float[] Chime()
    {
        int n = (int)(AB.Rate * 6.5f);
        var d = new float[n];
        float[] partials = { 1f, 2.01f, 2.76f, 4.07f, 5.43f };
        float[] levels = { 0.5f, 0.25f, 0.18f, 0.1f, 0.06f };
        foreach (float at in new[] { 0f, 1.6f, 3.2f })
            for (int i = (int)(at * AB.Rate); i < n; i++)
            {
                float t = i / (float)AB.Rate - at;
                float s = 0f;
                for (int p = 0; p < partials.Length; p++)
                    s += Mathf.Sin(2f * Mathf.PI * 196f * partials[p] * t) * levels[p] * Mathf.Exp(-t * (0.8f + p * 0.6f));
                d[i] += s * Mathf.Min(1f, t * 200f) * 0.7f;
            }
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
        return d;
    }

    /// <summary>A rising, roaring swell for the levitation.</summary>
    static float[] Roar()
    {
        var rnd = new System.Random(61);
        int n = (int)(AB.Rate * 5.5f);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            lp += (((float)rnd.NextDouble() * 2f - 1f) - lp) * 0.05f;
            float env = Mathf.Clamp01(t / 2f) * Mathf.Clamp01((5.5f - t) / 0.6f);
            float drone = Mathf.Sin(2f * Mathf.PI * (38f + t * 4f) * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 57f * t) * 0.3f;
            d[i] = Mathf.Clamp((lp * 5f + drone) * env * 0.6f, -1f, 1f);
        }
        return d;
    }
}
