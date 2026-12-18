using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using IB = VecnaCurseIntroBuilder;

/// <summary>
/// Milestone 17b: builds the Chapter 1 case file (a 1986 police file on aged paper: typewriter text, a red
/// CLASSIFIED stamp, three goals) and the "new lead" note card, both world-space canvases driven by
/// VCBriefing. Also gives the Creel porch ring its lead note.
/// </summary>
public static class VecnaCurseBriefingBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string PaperPath = "Assets/VecnaCurse/Textures/VC_CaseFilePaper.png";
    static readonly Color Ink = new Color(0.12f, 0.1f, 0.08f);
    static readonly Color Stamp = new Color(0.72f, 0.06f, 0.05f, 0.85f);

    const string Story =
        "Three Hawkins teenagers have died in one week. Each one heard a grandfather clock chiming in the days " +
        "before the end. Every trail leads to the same place: the old Creel House, empty since the night in 1959 " +
        "when a whole family vanished.";
    const string Goals = "<b>OBJECTIVES</b>\n-  Find the Creel House\n-  Discover what happened in 1959\n-  Break Vecna's curse";

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 17b Chapter Briefing")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_Briefing");
        if (old != null) Object.DestroyImmediate(old);
        var mono = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/VecnaCurse/Fonts/ShareTechMono SDF.asset");
        var stencil = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/VecnaCurse/Fonts/BlackOpsOne SDF.asset");
        Texture2D paper = PaperTexture();

        var root = new GameObject("VC_Briefing");

        // Case file: 800 × 560 units at 1 mm = 0.8 m × 0.56 m, 1.3 m away.
        CanvasGroup file = Card(root.transform, "CaseFile", new Vector2(800f, 560f), paper);
        Label(file.transform, "Header", "HAWKINS POLICE DEPT.  -  CASE FILE 86-031", mono, 30f, Ink, new Vector2(0f, 232f), new Vector2(680f, 40f), TextAlignmentOptions.Left);
        Label(file.transform, "Rule", "____________________________________________", mono, 26f, Ink, new Vector2(0f, 210f), new Vector2(680f, 30f), TextAlignmentOptions.Left);
        Label(file.transform, "Story", Story, mono, 27f, Ink, new Vector2(0f, 100f), new Vector2(680f, 180f), TextAlignmentOptions.TopLeft);
        Label(file.transform, "Goals", Goals, mono, 29f, Ink, new Vector2(0f, -100f), new Vector2(680f, 160f), TextAlignmentOptions.TopLeft);
        Label(file.transform, "Close", "PULL TRIGGER TO CLOSE", mono, 22f, new Color(0.35f, 0.3f, 0.25f), new Vector2(0f, -248f), new Vector2(680f, 30f), TextAlignmentOptions.Left);
        TMP_Text stamp = Label(file.transform, "Stamp", "CLASSIFIED", stencil, 64f, Stamp, new Vector2(215f, -190f), new Vector2(420f, 90f), TextAlignmentOptions.Center);
        stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 14f);
        Outline(file.transform, "StampBox", Stamp, new Vector2(215f, -190f), new Vector2(430f, 96f), 14f);

        // Lead note: a small paper slip, 480 × 150 units.
        CanvasGroup lead = Card(root.transform, "LeadNote", new Vector2(480f, 150f), paper);
        TMP_Text leadTag = Label(lead.transform, "Tag", "NEW LEAD", stencil, 34f, Stamp, new Vector2(0f, 40f), new Vector2(430f, 44f), TextAlignmentOptions.Left);
        TMP_Text leadText = Label(lead.transform, "Text", "", mono, 30f, Ink, new Vector2(0f, -20f), new Vector2(420f, 84f), TextAlignmentOptions.TopLeft);

        AudioSource sound = IB.AudioChild(root.transform, "Paper");
        sound.clip = IB.LoadClip("VC_Intro_Snap.wav");
        sound.playOnAwake = false;
        sound.spatialBlend = 0f;
        sound.volume = 0.5f;

        var briefing = root.AddComponent<VCBriefing>();
        var so = new SerializedObject(briefing);
        so.FindProperty("caseFile").objectReferenceValue = file;
        so.FindProperty("leadNote").objectReferenceValue = lead;
        so.FindProperty("leadText").objectReferenceValue = leadText;
        so.FindProperty("leadTag").objectReferenceValue = leadTag;
        so.FindProperty("paper").objectReferenceValue = sound;
        so.ApplyModifiedPropertiesWithoutUndo();

        // The porch ring opens Act 2.
        GameObject porch = GameObject.Find("VC_Checkpoints/Checkpoint3");
        if (porch != null)
        {
            var ring = new SerializedObject(porch.GetComponent<VCCheckpointRing>());
            ring.FindProperty("leadOnReach").stringValue = "The Creel House. The door is open. Something inside is still keeping time.";
            ring.ApplyModifiedPropertiesWithoutUndo();
        }
        // The basement ring (Act 2 checkpoint 4).
        GameObject basement = GameObject.Find("VC_Checkpoints/Checkpoint4");
        if (basement != null)
        {
            var ring = new SerializedObject(basement.GetComponent<VCCheckpointRing>());
            ring.FindProperty("leadOnReach").stringValue = "The basement. The air is cold, and something behind these walls is keeping time.";
            ring.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[VecnaCurse] Milestone 17b: briefing built.");
    }

    static CanvasGroup Card(Transform parent, string name, Vector2 size, Texture2D paper)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(RawImage));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        rect.localScale = Vector3.one * 0.001f;
        go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var raw = go.GetComponent<RawImage>();
        raw.texture = paper;
        raw.raycastTarget = false;
        var group = go.GetComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        return group;
    }

    static TMP_Text Label(Transform parent, string name, string text, TMP_FontAsset font, float size, Color colour, Vector2 pos, Vector2 box, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchoredPosition = pos;
        r.sizeDelta = box;
        var t = go.GetComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = colour;
        t.alignment = align;
        t.raycastTarget = false;
        // Always fits its box: wraps inside the paper margins and shrinks (down to 55%) if the text is long.
        t.textWrappingMode = TextWrappingModes.Normal;
        t.enableAutoSizing = true;
        t.fontSizeMax = size;
        t.fontSizeMin = size * 0.55f;
        t.overflowMode = TextOverflowModes.Truncate;
        return t;
    }

    static void Outline(Transform parent, string name, Color colour, Vector2 pos, Vector2 size, float angle)
    {
        var box = new GameObject(name, typeof(RectTransform));
        var r = (RectTransform)box.transform;
        r.SetParent(parent, false);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        r.localRotation = Quaternion.Euler(0f, 0f, angle);
        foreach (var (p, s) in new[] { (new Vector2(0f, size.y / 2), new Vector2(size.x, 6f)), (new Vector2(0f, -size.y / 2), new Vector2(size.x, 6f)),
                                     (new Vector2(-size.x / 2, 0f), new Vector2(6f, size.y)), (new Vector2(size.x / 2, 0f), new Vector2(6f, size.y)) })
        {
            var edge = new GameObject("Edge", typeof(RectTransform), typeof(Image));
            var er = (RectTransform)edge.transform;
            er.SetParent(r, false);
            er.anchoredPosition = p;
            er.sizeDelta = s;
            var img = edge.GetComponent<Image>();
            img.color = colour;
            img.raycastTarget = false;
        }
    }

    // Aged manila paper: warm base, soft noise, darker worn edges, a coffee ring.
    static Texture2D PaperTexture()
    {
        const int w = 512, h = 360;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        var rng = new System.Random(86);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float nx = x / (float)w, ny = y / (float)h;
                float edge = Mathf.Min(nx, 1f - nx, ny, 1f - ny);
                float wear = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.08f, edge));
                float noise = Mathf.PerlinNoise(x * 0.04f, y * 0.04f) * 0.08f + (float)rng.NextDouble() * 0.03f;
                float ring = Mathf.Abs(Vector2.Distance(new Vector2(nx * 1.4f, ny), new Vector2(1.2f, 0.78f)) - 0.09f);
                float coffee = ring < 0.006f ? 0.12f : 0f;
                float v = Mathf.Lerp(0.62f, 0.92f, wear) - noise - coffee;
                tex.SetPixel(x, y, new Color(v * 0.98f, v * 0.88f, v * 0.68f));
            }
        System.IO.File.WriteAllBytes(PaperPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(PaperPath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(PaperPath);
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.mipmapEnabled = false;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(PaperPath);
    }
}
