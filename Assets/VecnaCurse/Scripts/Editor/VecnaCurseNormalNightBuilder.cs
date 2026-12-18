using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Owner request (Session 27): Hawkins before the gate is an ordinary night, not the cursed red one. Builds a
/// night sky (deep blue gradient, stars, a moon over the Creel House end of the street) as a panoramic
/// skybox, sets the Hawkins atmosphere zone to cool moonlight with no ash, and makes the house material
/// double-sided so the thin porch flags show from both sides.
/// </summary>
public static class VecnaCurseNormalNightBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string TexPath = "Assets/VecnaCurse/Textures/VC_Sky_NormalNight.png";
    const string MatPath = "Assets/VecnaCurse/Materials/Hawkins/VC_Sky_NormalNight.mat";
    const string HouseMatPath = "Assets/VecnaCurse/Materials/Hawkins/VC_Hawkins_House.mat";
    // Direction toward the moon: above the far (Creel House) end of the street, a little to the left.
    static readonly Vector3 MoonDir = new Vector3(-0.35f, 0.47f, 0.81f).normalized;

    [MenuItem("Save The Hawkins/Vecna Curse/Run Normal Night Fixes")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        Material sky = SkyMaterial();

        GameObject zoneGo = GameObject.Find(VecnaCurseRealmKit.HawkinsZoneName);
        var zone = zoneGo.GetComponent<VCAtmosphereZone>();
        var so = new SerializedObject(zone);
        so.FindProperty("skybox").objectReferenceValue = sky;
        so.FindProperty("ambient").colorValue = new Color(0.2f, 0.23f, 0.32f);
        so.FindProperty("fogColour").colorValue = new Color(0.05f, 0.065f, 0.1f);
        so.FindProperty("fogStart").floatValue = 18f;
        so.FindProperty("fogEnd").floatValue = 150f;
        so.FindProperty("keyColour").colorValue = new Color(0.62f, 0.72f, 0.95f);
        so.FindProperty("keyIntensity").floatValue = 0.45f;
        so.FindProperty("keyEuler").vector3Value = Quaternion.LookRotation(-MoonDir).eulerAngles;
        so.FindProperty("ashRate").floatValue = 0f;
        so.ApplyModifiedPropertiesWithoutUndo();
        zone.Apply(); // writes the scene's starting RenderSettings, which the chapter welcome reads as "night"

        var house = AssetDatabase.LoadAssetAtPath<Material>(HouseMatPath);
        if (house != null)
        {
            house.SetFloat("_Cull", 0f); // the porch flags are single planes
            house.doubleSidedGI = true;
            EditorUtility.SetDirty(house);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[VecnaCurse] Normal night: sky, moonlight, flags.");
    }

    static Material SkyMaterial()
    {
        const int w = 2048, h = 1024;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        var rng = new System.Random(1986);
        var px = new Color[w * h];
        Color zenith = new Color(0.008f, 0.012f, 0.035f), horizon = new Color(0.06f, 0.08f, 0.13f);
        for (int y = 0; y < h; y++)
        {
            float lat = (1f - (y + 0.5f) / h) * Mathf.PI; // 0 at the top
            for (int x = 0; x < w; x++)
            {
                float lon = (0.5f - (x + 0.5f) / w) * 2f * Mathf.PI;
                // Matches Unity's Skybox/Panoramic lat-long lookup (checked in a screenshot: the first guess was 180° off).
                var dir = new Vector3(-Mathf.Sin(lat) * Mathf.Sin(lon), Mathf.Cos(lat), -Mathf.Sin(lat) * Mathf.Cos(lon));
                float up = Mathf.Clamp01(dir.y);
                Color c = Color.Lerp(horizon, zenith, Mathf.Pow(up, 0.45f));
                if (dir.y < 0f) c = horizon * 0.6f;
                // Moon: a bright disc with a soft halo.
                float ang = Vector3.Angle(dir, MoonDir);
                if (ang < 2.2f) c = Color.Lerp(new Color(0.95f, 0.95f, 0.88f), new Color(0.8f, 0.82f, 0.8f), Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.6f);
                else c += new Color(0.25f, 0.3f, 0.4f) * Mathf.Exp(-(ang - 2.2f) / 6f) * 0.5f;
                px[y * w + x] = c;
            }
        }
        // Stars above the horizon, fewer and dimmer toward it.
        for (int i = 0; i < 3200; i++)
        {
            int x = rng.Next(w), y = rng.Next(h / 2 + 20, h);
            float b = (float)rng.NextDouble();
            float fade = Mathf.InverseLerp(h / 2f, h * 0.62f, y);
            b = Mathf.Pow(b, 3f) * fade;
            if (b < 0.05f) continue;
            Color star = new Color(0.85f, 0.9f, 1f) * Mathf.Lerp(0.3f, 1.2f, b);
            px[y * w + x] += star;
            if (b > 0.6f)
            {
                foreach (var o in new[] { 1, -1, w, -w })
                {
                    int k = y * w + x + o;
                    if (k >= 0 && k < px.Length) px[k] += star * 0.35f;
                }
            }
        }
        tex.SetPixels(px);
        System.IO.File.WriteAllBytes(TexPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(TexPath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(TexPath);
        ti.mipmapEnabled = false;
        ti.wrapModeU = TextureWrapMode.Repeat;
        ti.wrapModeV = TextureWrapMode.Clamp;
        ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        ti.SaveAndReimport();

        var m = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (m == null) { m = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(m, MatPath); }
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath));
        m.SetFloat("_Mapping", 1f); // latitude-longitude
        m.SetFloat("_ImageType", 0f); // 360 degrees
        m.SetFloat("_Exposure", 1f);
        EditorUtility.SetDirty(m);
        return m;
    }
}
