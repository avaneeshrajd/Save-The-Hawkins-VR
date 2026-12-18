using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IB = VecnaCurseIntroBuilder;

/// <summary>
/// Milestone 17c: adds VCPlayerHealth to the Vecna Curse scene, with a red damage vignette (a quad just in
/// front of the camera, clear in the middle and red at the edges), a hit sound and a heartbeat.
/// </summary>
public static class VecnaCurseHealthBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string TexPath = "Assets/VecnaCurse/Textures/VC_DamageVignette.png";

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 17c Player Health")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_PlayerHealth");
        if (old != null) Object.DestroyImmediate(old);
        Camera cam = Camera.main;
        Transform oldQuad = cam.transform.Find("VC_DamageVignette");
        if (oldQuad != null) Object.DestroyImmediate(oldQuad.gameObject);

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "VC_DamageVignette";
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(cam.transform, false);
        quad.transform.localPosition = new Vector3(0f, 0f, 0.06f);
        quad.transform.localScale = new Vector3(0.24f, 0.24f, 1f);
        var r = quad.GetComponent<MeshRenderer>();
        r.sharedMaterial = VignetteMaterial();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.enabled = false;

        var root = new GameObject("VC_PlayerHealth");
        AudioSource hit = IB.AudioChild(root.transform, "Hit");
        hit.clip = IB.LoadClip("VC_Intro_Hit.wav");
        hit.playOnAwake = false; hit.spatialBlend = 0f;
        AudioSource heart = IB.AudioChild(root.transform, "Heartbeat");
        heart.clip = IB.LoadClip("VC_Intro_HeartbeatBeat.wav");
        heart.playOnAwake = false; heart.spatialBlend = 0f; heart.volume = 0.7f;

        var health = root.AddComponent<VCPlayerHealth>();
        var so = new SerializedObject(health);
        so.FindProperty("vignette").objectReferenceValue = r;
        so.FindProperty("hitSource").objectReferenceValue = hit;
        so.FindProperty("heartSource").objectReferenceValue = heart;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[VecnaCurse] Milestone 17c: player health built.");
    }

    static Material VignetteMaterial()
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1.05f, d));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        System.IO.File.WriteAllBytes(TexPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(TexPath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(TexPath);
        ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = false; ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();

        const string path = "Assets/VecnaCurse/Materials/Player/VC_DamageVignette.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3990;
        EditorUtility.SetDirty(m);
        return m;
    }
}
