using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using IB = VecnaCurseIntroBuilder;
using HB = VecnaCurseHawkinsBuilder;

/// <summary>
/// Milestones 16 and 17d: builds the "Hawkins Lab prototype" watch on the left hand's wrist bone in the Vecna
/// Curse scene: a placeholder watch body, a light beam, and a 16 × 11 cm holographic panel (VT323 LCD font:
/// alert LED, brand line, objective, health / curse / energy bars, item counts) that floats above the beam,
/// plus the floating "check watch" tag and the one-time watch tutorial.
/// </summary>
public static class VecnaCurseWristPanelBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const float W = 400f, H = 320f;
    const string ModelPath = "Assets/VecnaCurse/Models/Watch/source/Reloj_Baja.fbx";
    const string WatchTextures = "Assets/VecnaCurse/Models/Watch/textures/Reloj_Baja_DefaultMaterial_";
    static readonly Color Lcd = new Color(0.55f, 1f, 0.6f);
    static readonly Color LcdDim = new Color(0.2f, 0.45f, 0.25f);

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 16 Wrist Panel Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        Transform left = null;
        foreach (Transform t in Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>().GetComponentsInChildren<Transform>(true))
            if (t.name == "Left Controller") { left = t; break; }
        if (left == null) { Debug.LogError("[VecnaCurse] Left Controller not found."); return; }
        Transform wrist = null, tapFinger = null;
        foreach (Transform t in left.GetComponentsInChildren<Transform>(true))
            if (t.name == "VC_WristPanel" || t.name == "VC_Watch") { Object.DestroyImmediate(t.gameObject); break; }
        foreach (Transform t in left.GetComponentsInChildren<Transform>(true))
            if (t.name == "L_Wrist") { wrist = t; break; }
        foreach (Transform t in left.parent.GetComponentsInChildren<Transform>(true))
            if (t.name == "R_IndexTip") { tapFinger = t; break; }

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/VecnaCurse/Fonts/VT323 SDF.asset");

        // The watch: strapped to the hand model's wrist bone so it follows the hand exactly. Bone axes: up = back
        // of the hand, forward = toward the fingers, right = thumb side. Without a hand model it sits on the
        // controller. The body is a placeholder until the owner's watch model arrives (swap the Body child).
        var watch = new GameObject("VC_Watch").transform;
        if (wrist != null)
        {
            watch.SetParent(wrist, false);
            watch.localPosition = new Vector3(0f, 0.022f, 0.01f);
            watch.localRotation = Quaternion.identity;
        }
        else
        {
            watch.SetParent(left, false);
            watch.localPosition = new Vector3(-0.035f, -0.03f, -0.13f);
            watch.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
        Renderer face;
        float faceTop;
        string faceProperty;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model != null)
        {
            // Owner's watch model (730 triangles, real size). Mesh axes: +Z = face, Y = strap, X = through the
            // loop. Turned so the face points out of the back of the hand and the loop wraps the wrist bone.
            var body = new GameObject("Body", typeof(MeshFilter), typeof(MeshRenderer));
            body.transform.SetParent(watch, false);
            body.transform.localPosition = new Vector3(0f, -0.022f, 0f);
            body.transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
            body.GetComponent<MeshFilter>().sharedMesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
            face = body.GetComponent<MeshRenderer>();
            face.sharedMaterial = WatchModelMaterial();
            face.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            faceTop = 0.013f;
            faceProperty = "_EmissionColor";
        }
        else
        {
            Material dark = LitMaterial("VC_WatchBody", new Color(0.12f, 0.12f, 0.13f), 0.6f);
            Material strapMat = LitMaterial("VC_WatchStrap", new Color(0.05f, 0.05f, 0.05f), 0.2f);
            Material faceMat = UnlitMaterial("VC_WatchFace", new Color(0.1f, 0.45f, 0.35f));
            Part("Strap", PrimitiveType.Cube, new Vector3(0f, -0.004f, 0f), new Vector3(0.078f, 0.006f, 0.024f), strapMat);
            var body = new GameObject("Body").transform;
            body.SetParent(watch, false);
            Part("Case", PrimitiveType.Cube, Vector3.zero, new Vector3(0.04f, 0.012f, 0.044f), dark).SetParent(body, true);
            face = Part("Face", PrimitiveType.Quad, new Vector3(0f, 0.0062f, 0f), new Vector3(0.031f, 0.034f, 1f), faceMat, Quaternion.Euler(90f, 0f, 0f)).GetComponent<Renderer>();
            face.transform.SetParent(body, true);
            faceTop = 0.0065f;
            faceProperty = "_BaseColor";
        }

        // Light beam: a cone that grows out of the face; VCWristPanel scales it from 0 to 1 along its height.
        var beam = new GameObject("Beam", typeof(MeshFilter), typeof(MeshRenderer));
        beam.transform.SetParent(watch, false);
        beam.transform.localPosition = new Vector3(0f, faceTop, 0f);
        beam.GetComponent<MeshFilter>().sharedMesh = HB.SaveMesh(Cone(0.012f, 0.075f, 0.13f, 32), "VC_WatchBeamMesh");
        var beamRenderer = beam.GetComponent<MeshRenderer>();
        beamRenderer.sharedMaterial = BeamMaterial();
        beamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        beam.SetActive(false);

        // Hologram panel (16 x 11 cm), turned to the player's eyes every frame by VCWristPanel.
        var go = new GameObject("Hologram", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        var rect = (RectTransform)go.transform;
        rect.SetParent(watch, false);
        rect.localPosition = new Vector3(0f, 0.19f, 0f);
        rect.localScale = Vector3.one * 0.0004f;
        rect.sizeDelta = new Vector2(W, H);
        go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var group = go.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        Color edge = new Color(0.35f, 1f, 0.85f, 0.9f);
        Box(rect, "Face", new Color(0.01f, 0.09f, 0.08f, 0.72f), Vector2.zero, new Vector2(W, H));
        Box(rect, "EdgeTop", edge, new Vector2(0f, H / 2f), new Vector2(W, 3f));
        Box(rect, "EdgeBottom", edge, new Vector2(0f, -H / 2f), new Vector2(W, 3f));
        Box(rect, "EdgeLeft", edge, new Vector2(-W / 2f, 0f), new Vector2(3f, H));
        Box(rect, "EdgeRight", edge, new Vector2(W / 2f, 0f), new Vector2(3f, H));

        Image led = Box(rect, "AlertLed", new Color(0.25f, 0.05f, 0.03f), new Vector2(-W / 2 + 34f, H / 2 - 30f), new Vector2(14f, 14f));
        Text(rect, "Brand", "HAWKINS LAB  //  PROTOTYPE", 24f, LcdDim, new Vector2(30f, H / 2 - 30f), new Vector2(300f, 28f), TextAlignmentOptions.Right);
        Text(rect, "ObjectiveLabel", "OBJECTIVE", 22f, LcdDim, new Vector2(0f, 88f), new Vector2(W - 50f, 22f), TextAlignmentOptions.Left);
        TMP_Text objective = Text(rect, "Objective", "--", 30f, Lcd, new Vector2(0f, 52f), new Vector2(W - 50f, 52f), TextAlignmentOptions.TopLeft);
        objective.enableAutoSizing = true;
        objective.fontSizeMin = 18f;
        objective.fontSizeMax = 30f;
        objective.lineSpacing = -20f;

        Image health = Bar(rect, "Health", "HP", -2f, new Color(0.9f, 0.15f, 0.1f), out _);
        Image curse = Bar(rect, "Curse", "CURSE", -28f, new Color(0.75f, 0.2f, 1f), out _);
        Image lightCharge = Bar(rect, "Light", "LIGHT", -54f, new Color(1f, 0.85f, 0.35f), out GameObject lightRow);
        Image energy = Bar(rect, "Energy", "PSI", -80f, new Color(0.3f, 0.85f, 1f), out GameObject energyRow);
        TMP_Text items = Text(rect, "Items", "", 24f, Lcd, new Vector2(0f, -112f), new Vector2(W - 50f, 50f), TextAlignmentOptions.Left);
        items.lineSpacing = -20f;
        Text(rect, "Hint", "TAP WATCH: CASE FILE", 18f, LcdDim, new Vector2(0f, -H / 2 + 18f), new Vector2(W - 50f, 18f), TextAlignmentOptions.Right);
        go.SetActive(false);

        // Floating tag over the wrist ("NEW OBJECTIVE - CHECK WATCH").
        var tagGo = new GameObject("Tag", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        var tagRect = (RectTransform)tagGo.transform;
        tagRect.SetParent(watch, false);
        tagRect.localPosition = new Vector3(0f, 0.09f, 0f);
        tagRect.localScale = Vector3.one * 0.0004f;
        tagRect.sizeDelta = new Vector2(260f, 90f);
        tagGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var tagGroup = tagGo.GetComponent<CanvasGroup>();
        tagGroup.alpha = 0f;
        tagGroup.interactable = false;
        tagGroup.blocksRaycasts = false;
        Box(tagRect, "Back", new Color(0.01f, 0.09f, 0.08f, 0.8f), Vector2.zero, new Vector2(260f, 90f));
        Box(tagRect, "Edge", edge, new Vector2(0f, -45f), new Vector2(260f, 3f));
        TMP_Text tagText = Text(tagRect, "Text", "NEW OBJECTIVE\nCHECK WATCH", 34f, Lcd, Vector2.zero, new Vector2(250f, 84f), TextAlignmentOptions.Center);
        tagText.lineSpacing = -25f;

        AudioSource beep = IB.AudioChild(watch, "Beep");
        beep.clip = IB.LoadClip("VC_Intro_Tick.wav");
        beep.playOnAwake = false;
        beep.spatialBlend = 1f;
        beep.volume = 0.6f;
        AudioSource hum = IB.AudioChild(watch, "Hum");
        hum.clip = IB.LoadClip("VC_Intro_Buzz.wav");
        hum.playOnAwake = false;
        hum.spatialBlend = 1f;
        hum.volume = 0.35f;

        var panel = watch.gameObject.AddComponent<VCWristPanel>();
        watch.gameObject.AddComponent<VCWatchTutorial>();
        var so = new SerializedObject(panel);
        so.FindProperty("panel").objectReferenceValue = rect;
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("objective").objectReferenceValue = objective;
        so.FindProperty("items").objectReferenceValue = items;
        so.FindProperty("healthBar").objectReferenceValue = health;
        so.FindProperty("curseBar").objectReferenceValue = curse;
        so.FindProperty("energyBar").objectReferenceValue = energy;
        so.FindProperty("energyRow").objectReferenceValue = energyRow;
        so.FindProperty("lightBar").objectReferenceValue = lightCharge;
        so.FindProperty("lightRow").objectReferenceValue = lightRow;
        so.FindProperty("alertLed").objectReferenceValue = led;
        so.FindProperty("beep").objectReferenceValue = beep;
        so.FindProperty("hum").objectReferenceValue = hum;
        so.FindProperty("watch").objectReferenceValue = watch;
        so.FindProperty("beam").objectReferenceValue = beam.transform;
        so.FindProperty("faceLight").objectReferenceValue = face;
        so.FindProperty("faceColorProperty").stringValue = faceProperty;
        so.FindProperty("tagGroup").objectReferenceValue = tagGroup;
        so.FindProperty("tagText").objectReferenceValue = tagText;
        so.FindProperty("tapFinger").objectReferenceValue = tapFinger;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[VecnaCurse] Milestone 17d: hologram watch built on " + (wrist != null ? wrist.name : left.name) + ", tap finger " + (tapFinger != null) + ".");

        Transform Part(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            var p = GameObject.CreatePrimitive(type);
            p.name = name;
            Object.DestroyImmediate(p.GetComponent<Collider>());
            p.transform.SetParent(watch, false);
            p.transform.localPosition = pos;
            p.transform.localRotation = rot ?? Quaternion.identity;
            p.transform.localScale = scale;
            var r = p.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return p.transform;
        }

        TMP_Text Text(Transform parent, string name, string content, float size, Color colour, Vector2 pos, Vector2 box, TextAlignmentOptions align)
        {
            var t = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var r = (RectTransform)t.transform;
            r.SetParent(parent, false);
            r.anchoredPosition = pos;
            r.sizeDelta = box;
            var tmp = t.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = content;
            tmp.fontSize = size;
            tmp.color = colour;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        // A labelled bar; the fill is anchored left and VCWristPanel sets its right anchor to the value.
        Image Bar(Transform parent, string name, string label, float y, Color colour, out GameObject row)
        {
            row = new GameObject(name + "Row", typeof(RectTransform));
            var rowRect = (RectTransform)row.transform;
            rowRect.SetParent(parent, false);
            rowRect.anchoredPosition = new Vector2(0f, y);
            rowRect.sizeDelta = new Vector2(W - 50f, 24f);
            Text(rowRect, "Label", label, 24f, LcdDim, new Vector2(-W / 2 + 70f, 0f), new Vector2(90f, 24f), TextAlignmentOptions.Left);
            Image track = Box(rowRect, "Track", new Color(0.1f, 0.12f, 0.11f), new Vector2(45f, 0f), new Vector2(W - 150f, 16f));
            Image fill = Box(track.rectTransform, "Fill", colour, Vector2.zero, Vector2.zero);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            return fill;
        }
    }

    static Image Box(Transform parent, string name, Color colour, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = colour;
        img.raycastTarget = false;
        return img;
    }
    static Material LitMaterial(string name, Color colour, float smooth)
    {
        string path = "Assets/VecnaCurse/Materials/Player/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material UnlitMaterial(string name, Color colour)
    {
        string path = "Assets/VecnaCurse/Materials/Player/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", colour);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Additive cyan-green light that fades toward the top (reuses the checkpoint beam's fade texture).
    static Material BeamMaterial()
    {
        Material m = VecnaCurseRealmKit.PoolMaterial("VC_WatchBeam", new Color(0.5f, 1.6f, 1.35f));
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/VecnaCurse/Textures/VC_CheckpointBeam.png"));
        EditorUtility.SetDirty(m);
        return m;
    }

    // Open cone, both faces, widening upward; v runs 0 at the base to 1 at the top.
    static Mesh Cone(float baseRadius, float topRadius, float height, int segments)
    {
        var verts = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var tris = new System.Collections.Generic.List<int>();
        for (int i = 0; i <= segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            verts.Add(dir * baseRadius); uvs.Add(new Vector2((float)i / segments, 0f));
            verts.Add(dir * topRadius + Vector3.up * height); uvs.Add(new Vector2((float)i / segments, 1f));
        }
        for (int i = 0; i < segments; i++)
        {
            int a = i * 2;
            tris.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 });
            tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
        }
        var mesh = new Mesh { name = "VC_WatchBeam" };
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
    // URP Lit material from the watch model's base, normal and emissive maps. The emission colour is driven at
    // runtime by VCWristPanel (new-objective and low-health blinks).
    static Material WatchModelMaterial()
    {
        string normalPath = WatchTextures + "Normal.png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(normalPath);
        if (ti != null && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
        foreach (string map in new[] { "BaseMap", "Normal", "Emissive" })
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(WatchTextures + map + ".png");
            if (t != null && t.maxTextureSize > 1024) { t.maxTextureSize = 1024; t.SaveAndReimport(); }
        }
        Material m = LitMaterial("VC_WatchModel", Color.white, 0.55f);
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(WatchTextures + "BaseMap.png"));
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(WatchTextures + "Emissive.png"));
        m.SetColor("_EmissionColor", new Color(0.1f, 0.45f, 0.35f));
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        return m;
    }
}
