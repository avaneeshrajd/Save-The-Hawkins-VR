using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds Chapter 1's sound beds (night street, Creel House, Upside Down), the shadow that runs behind the player
/// in the house and the memory photo panel. The night, house and shadow sounds are synthesised here and saved as
/// WAVs, so they are original; the Upside Down plays the owner's Vecna theme and the house uses their heartbeat.
/// </summary>
public static class VecnaCurseAmbienceBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string AudioDir = "Assets/VecnaCurse/Audio";
    const string MatDir = "Assets/VecnaCurse/Materials/Furniture";
    internal const int Rate = 22050;

    [MenuItem("Save The Hawkins/Vecna Curse/Run Act 2 Ambience Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_Ambience");
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("VC_Ambience").transform;

        // ---- Sound beds ----
        var amb = root.gameObject.AddComponent<VCAmbience>();
        // The owner's recordings are long: stream them as Vorbis so they cost little memory on Quest.
        const string nightPath = "Assets/Audio/Night_Sound.wav";
        const string creelPath = "Assets/Audio/Creel_house_sound.mp3";
        Stream(nightPath);
        Stream(creelPath);
        AudioSource night = Bed(root, "Night", AssetDatabase.LoadAssetAtPath<AudioClip>(nightPath));
        AudioSource house = Bed(root, "House", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/Intro/VC_Intro_Drone.wav"));
        AudioSource houseRecording = Bed(root, "HouseRecording", AssetDatabase.LoadAssetAtPath<AudioClip>(creelPath));
        AudioSource upside = Bed(root, "UpsideDown", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vecna_s_theme (1).mp3"));
        AudioSource heart = Bed(root, "Heartbeat", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Heart Beat.mp3"));
        var oneShotGo = new GameObject("HouseOneShot");
        oneShotGo.transform.SetParent(root, false);
        var oneShot = oneShotGo.AddComponent<AudioSource>();
        oneShot.playOnAwake = false;
        oneShot.spatialBlend = 1f;
        oneShot.rolloffMode = AudioRolloffMode.Linear;
        oneShot.minDistance = 1f;
        oneShot.maxDistance = 14f;
        var so = new SerializedObject(amb);
        so.FindProperty("night").objectReferenceValue = night;
        so.FindProperty("house").objectReferenceValue = house;
        so.FindProperty("houseRecording").objectReferenceValue = houseRecording;
        so.FindProperty("upside").objectReferenceValue = upside;
        so.FindProperty("heartbeat").objectReferenceValue = heart;
        so.FindProperty("oneShot").objectReferenceValue = oneShot;
        var shots = so.FindProperty("houseSounds");
        AudioClip[] clips =
        {
            Clip("VC_Amb_Creak", Creak), Clip("VC_Amb_Knock", Knock), Clip("VC_Amb_Whisper", Whisper),
            AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/Intro/VC_Intro_Snap.wav"),
        };
        shots.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++) shots.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        so.FindProperty("houseBounds").boundsValue = new Bounds(new Vector3(407.5f, -0.5f, 9f), new Vector3(40f, 10f, 22f));
        so.ApplyModifiedPropertiesWithoutUndo();

        // ---- Shadow runner ----
        var runnerGo = new GameObject("VC_ShadowRunner");
        runnerGo.transform.SetParent(root, false);
        var figure = new GameObject("Figure").transform;
        figure.SetParent(runnerGo.transform, false);
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.name = "Silhouette";
        quad.transform.SetParent(figure, false);
        quad.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        quad.transform.localScale = new Vector3(0.9f, 1.8f, 1f);
        var qr = quad.GetComponent<Renderer>();
        qr.sharedMaterial = SilhouetteMaterial();
        qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var whooshGo = new GameObject("Whoosh");
        whooshGo.transform.SetParent(runnerGo.transform, false);
        var whoosh = whooshGo.AddComponent<AudioSource>();
        whoosh.playOnAwake = false;
        whoosh.spatialBlend = 1f;
        whoosh.maxDistance = 12f;
        whoosh.volume = 0.9f;
        whoosh.clip = Clip("VC_Amb_Whoosh", Whoosh);
        var runner = runnerGo.AddComponent<VCShadowRunner>();
        var rso = new SerializedObject(runner);
        rso.FindProperty("figure").objectReferenceValue = figure;
        rso.FindProperty("whoosh").objectReferenceValue = whoosh;
        rso.ApplyModifiedPropertiesWithoutUndo();

        // ---- Memory panel ----
        BuildPanel(root);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[VecnaCurse] Act 2 ambience, shadow runner and memory panel built.");
    }

    static AudioSource Bed(Transform root, string name, AudioClip clip)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        var s = go.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.volume = 0f;
        return s;
    }

    static void BuildPanel(Transform root)
    {
        var panelRoot = new GameObject("VC_MemoryPanel");
        panelRoot.transform.SetParent(root, false);
        var panel = new GameObject("Panel").transform;
        panel.SetParent(panelRoot.transform, false);
        Quad(panel, "Frame", new Vector3(0f, 0f, 0.002f), new Vector2(1.04f, 0.6f), Unlit("VC_MemoryPanelFrame", new Color(0.32f, 0.05f, 0.04f)));
        Quad(panel, "Back", Vector3.zero, new Vector2(1.01f, 0.57f), Unlit("VC_MemoryPanelBack", new Color(0.05f, 0.04f, 0.04f)));
        Renderer picture = Quad(panel, "Picture", new Vector3(-0.23f, 0f, -0.002f), new Vector2(0.46f, 0.33f), null);
        var stencil = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/VecnaCurse/Fonts/BlackOpsOne SDF.asset");
        var mono = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/VecnaCurse/Fonts/ShareTechMono SDF.asset");
        TMP_Text title = Text(panel, "Title", stencil, 0.36f, new Color(0.95f, 0.3f, 0.25f), new Vector3(0.245f, 0.225f, -0.003f), new Vector2(0.46f, 0.07f));
        TMP_Text body = Text(panel, "Body", mono, 0.22f, new Color(0.9f, 0.88f, 0.82f), new Vector3(0.245f, -0.035f, -0.003f), new Vector2(0.46f, 0.43f));
        body.enableAutoSizing = true;
        body.fontSizeMin = 0.12f;
        body.fontSizeMax = 0.22f;
        body.alignment = TextAlignmentOptions.TopLeft;
        var mp = panelRoot.AddComponent<VCMemoryPanel>();
        var so = new SerializedObject(mp);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("picture").objectReferenceValue = picture;
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("body").objectReferenceValue = body;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static TMP_Text Text(Transform parent, string name, TMP_FontAsset font, float size, Color colour, Vector3 pos, Vector2 box)
    {
        // TextMeshPro resets its own position when added, so it sits at the origin of a placed holder.
        var holder = new GameObject(name + "_Holder").transform;
        holder.SetParent(parent, false);
        holder.localPosition = pos;
        var go = new GameObject(name);
        go.transform.SetParent(holder, false);
        var t = go.AddComponent<TextMeshPro>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = colour;
        t.alignment = TextAlignmentOptions.Left;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.rectTransform.sizeDelta = box;
        t.rectTransform.localPosition = Vector3.zero;
        return t;
    }

    static Renderer Quad(Transform parent, string name, Vector3 pos, Vector2 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    static Material Unlit(string name, Color colour)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", colour);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Shadow silhouette ----------

    static Material SilhouetteMaterial()
    {
        const string texPath = "Assets/VecnaCurse/Textures/VC_ShadowFigure.png";
        if (!System.IO.File.Exists(texPath))
        {
            const int w = 128, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // Coordinates in metres on a 0.9 x 1.8 m card, feet at y = 0.
                    var p = new Vector2((x + 0.5f) / w * 0.9f - 0.45f, (y + 0.5f) / h * 1.8f);
                    float d = Mathf.Min(
                        Mathf.Min(Circle(p, new Vector2(0.03f, 1.62f), 0.11f), Capsule(p, new Vector2(0.02f, 1.42f), new Vector2(-0.02f, 0.92f), 0.15f)),
                        Mathf.Min(
                            Mathf.Min(Capsule(p, new Vector2(-0.02f, 0.92f), new Vector2(0.2f, 0.05f), 0.07f), Capsule(p, new Vector2(-0.02f, 0.92f), new Vector2(-0.24f, 0.1f), 0.07f)),
                            Mathf.Min(Capsule(p, new Vector2(0.05f, 1.38f), new Vector2(0.3f, 0.95f), 0.05f), Capsule(p, new Vector2(-0.02f, 1.38f), new Vector2(-0.28f, 1.02f), 0.05f))));
                    float a = Mathf.Clamp01(0.5f - d / 0.05f);
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
                }
            tex.Apply();
            System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath);
            var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
        }
        Material m = VecnaCurseIntroBuilder.UnlitMaterial("VC_ShadowFigure", new Color(0.01f, 0.01f, 0.015f, 0.93f), true);
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        m.SetFloat("_Cull", 0f);
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        return m;
    }

    static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

    static float Capsule(Vector2 p, Vector2 a, Vector2 b, float r)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return (p - (a + ab * t)).magnitude - r;
    }

    // ---------- Synthesised sounds ----------

    internal static void Stream(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer == null) return;
        AudioImporterSampleSettings ss = importer.defaultSampleSettings;
        if (ss.loadType == AudioClipLoadType.Streaming && ss.compressionFormat == AudioCompressionFormat.Vorbis) return;
        ss.loadType = AudioClipLoadType.Streaming;
        ss.compressionFormat = AudioCompressionFormat.Vorbis;
        ss.quality = 0.6f;
        importer.defaultSampleSettings = ss;
        importer.SaveAndReimport();
    }

    internal static AudioClip Clip(string name, System.Func<float[]> make)
    {
        string path = AudioDir + "/" + name + ".wav";
        if (!System.IO.File.Exists(path))
        {
            float[] data = make();
            using (var f = new System.IO.FileStream(path, System.IO.FileMode.Create))
            using (var wr = new System.IO.BinaryWriter(f))
            {
                int n = data.Length;
                wr.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); wr.Write(36 + n * 2);
                wr.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); wr.Write(16); wr.Write((short)1); wr.Write((short)1);
                wr.Write(Rate); wr.Write(Rate * 2); wr.Write((short)2); wr.Write((short)16);
                wr.Write(System.Text.Encoding.ASCII.GetBytes("data")); wr.Write(n * 2);
                foreach (float v in data) wr.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32000f));
            }
            AssetDatabase.ImportAsset(path);
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    /// <summary>20 s seamless loop: soft wind with three crickets chirping at their own pace.</summary>
    static float[] NightLoop()
    {
        var rnd = new System.Random(7);
        int n = Rate * 20, fade = Rate / 2;
        var d = new float[n + fade];
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            lp += (noise - lp) * 0.02f;
            lp2 += (lp - lp2) * 0.05f;
            float gust = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * t / 10f) * Mathf.Sin(2f * Mathf.PI * t / 6.67f + 1f);
            d[i] = lp2 * 2.2f * gust;
        }
        float[] pitch = { 4300f, 4750f, 3900f };
        float[] gain = { 0.1f, 0.06f, 0.045f };
        for (int c = 0; c < 3; c++)
        {
            float t0 = (float)rnd.NextDouble();
            while (t0 < 20f + 0.5f)
            {
                for (int pulse = 0; pulse < 3; pulse++)
                {
                    int start = (int)((t0 + pulse * 0.045f) * Rate);
                    for (int k = 0; k < Rate * 0.03f && start + k < d.Length; k++)
                    {
                        float tt = k / (float)Rate;
                        float env = Mathf.Sin(Mathf.PI * tt / 0.03f);
                        d[start + k] += Mathf.Sin(2f * Mathf.PI * pitch[c] * tt) * env * gain[c];
                    }
                }
                t0 += 0.55f + (float)rnd.NextDouble() * 0.5f + (rnd.NextDouble() < 0.15 ? 1.5f : 0f);
            }
        }
        var o = new float[n];
        for (int i = 0; i < n; i++) o[i] = d[i];
        for (int i = 0; i < fade; i++)
        {
            float k = i / (float)fade;
            o[i] = d[i] * k + d[n + i] * (1f - k);
        }
        return o;
    }

    /// <summary>An old floorboard or door creaking: stick-slip clicks through wood resonances.</summary>
    static float[] Creak()
    {
        var rnd = new System.Random(3);
        int n = (int)(Rate * 1.4f);
        var d = new float[n];
        float t = 0.05f;
        while (t < 1.3f)
        {
            float env = Mathf.Sin(Mathf.PI * t / 1.35f);
            int start = (int)(t * Rate);
            for (int k = 0; k < Rate / 50 && start + k < n; k++)
            {
                float tt = k / (float)Rate;
                d[start + k] += env * Mathf.Exp(-tt * 300f) * (Mathf.Sin(2f * Mathf.PI * 820f * tt) + 0.6f * Mathf.Sin(2f * Mathf.PI * 1430f * tt) + 0.3f * Mathf.Sin(2f * Mathf.PI * 2310f * tt)) * 0.45f;
            }
            float rate = 35f + 30f * Mathf.Sin(t * 4.1f) + (float)rnd.NextDouble() * 8f;
            t += 1f / rate;
        }
        return d;
    }

    /// <summary>Three slow knocks on a wall.</summary>
    static float[] Knock()
    {
        var rnd = new System.Random(5);
        int n = (int)(Rate * 1.6f);
        var d = new float[n];
        float[] at = { 0.02f, 0.5f, 0.95f };
        foreach (float a in at)
        {
            int start = (int)(a * Rate);
            float lp = 0f;
            for (int k = 0; k < Rate / 3 && start + k < n; k++)
            {
                float tt = k / (float)Rate;
                lp += (((float)rnd.NextDouble() * 2f - 1f) - lp) * 0.15f;
                d[start + k] += (Mathf.Sin(2f * Mathf.PI * 105f * tt) * Mathf.Exp(-tt * 22f) + lp * Mathf.Exp(-tt * 60f) * 1.4f) * 0.7f;
            }
        }
        return d;
    }

    /// <summary>A breathy, wordless whisper: band-limited noise shaped into syllables.</summary>
    static float[] Whisper()
    {
        var rnd = new System.Random(11);
        int n = (int)(Rate * 2f);
        var d = new float[n];
        float a = 0f, b = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            a += (noise - a) * 0.5f;
            b += (noise - b) * 0.12f;
            float band = a - b;
            float syll = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * (4.3f + Mathf.Sin(t * 2f)) * t)), 2f);
            float env = Mathf.Sin(Mathf.PI * t / 2f);
            d[i] = band * syll * env * 0.6f;
        }
        return d;
    }

    /// <summary>A fast rush of air passing behind you.</summary>
    static float[] Whoosh()
    {
        var rnd = new System.Random(13);
        int n = (int)(Rate * 1f);
        var d = new float[n];
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            float cut = 0.03f + 0.25f * Mathf.Sin(Mathf.PI * t);
            lp += (noise - lp) * cut;
            lp2 += (lp - lp2) * cut;
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f)), 2f);
            d[i] = (lp - lp2 * 0.5f) * env * 1.4f;
        }
        return d;
    }
}
