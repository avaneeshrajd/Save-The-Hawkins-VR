using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Session 29: the watch inventory page. Renders a 256 px icon of each item from its own model (renderers only,
/// on a spare layer, with a temporary camera and lights), then adds a 4 x 3 grid page to the watch hologram:
/// icon, name and count per cell. VCWristPanel swaps between this page and the status page when the watch is
/// tapped, and dims the cells the player has none of. Weapons stay on the body; the page is display only.
/// Run after "Run Milestone 16 Wrist Panel Setup" (that rebuild removes the page). Safe to run more than once.
/// </summary>
public static class VecnaCurseWatchInventoryBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string IconFolder = "Assets/VecnaCurse/Textures/Icons";
    const int IconLayer = 31;
    const float W = 400f, H = 320f;
    static readonly Color Lcd = new Color(0.55f, 1f, 0.6f);
    static readonly Color LcdDim = new Color(0.2f, 0.45f, 0.25f);

    // Icon source per grid cell, in VCWristPanel.CellLabels order: a prefab path, or "scene:" + object name.
    static readonly string[] Sources =
    {
        "Assets/VecnaCurse/Prefabs/Chapter1/VC_NailBat.prefab",
        "Assets/VecnaCurse/Prefabs/Chapter1/VC_Revolver.prefab",
        "Assets/VecnaCurse/Prefabs/Chapter1/VC_Slingshot.prefab",
        "Assets/VecnaCurse/Prefabs/Props/VC_Prop_Flashlight.prefab",
        "Assets/VecnaCurse/Prefabs/Chapter1/VC_Round.prefab",
        "Assets/VecnaCurse/Prefabs/Chapter1/VC_Battery.prefab",
        "Assets/VecnaCurse/Prefabs/Chapter1/VC_Flare.prefab",
        "Assets/VecnaCurse/Prefabs/Chapter1/VC_FirstAid.prefab",
        "Assets/VecnaCurse/Prefabs/Chapter1/VC_Pebble.prefab",
        "Assets/VecnaCurse/Prefabs/Chapter1/VC_Cassette.prefab",
        "scene:VC_OldKey",
        "scene:VC_MemoryPhoto4",
    };

    [MenuItem("Save The Hawkins/Vecna Curse/Run Watch Inventory Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var panel = Object.FindFirstObjectByType<VCWristPanel>(FindObjectsInactive.Include);
        if (panel == null) { Debug.LogError("[VecnaCurse] Watch not found: run Milestone 16 Wrist Panel Setup first."); return; }
        string[] labels = VCWristPanel.CellLabels;

        var icons = new Sprite[labels.Length];
        for (int i = 0; i < labels.Length; i++) icons[i] = RenderIcon(Sources[i], labels[i]);

        var so = new SerializedObject(panel);
        var hologram = (RectTransform)so.FindProperty("panel").objectReferenceValue;
        Transform old = hologram.Find("InventoryPage");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/VecnaCurse/Fonts/VT323 SDF.asset");

        var page = new GameObject("InventoryPage", typeof(RectTransform));
        var pageRect = (RectTransform)page.transform;
        pageRect.SetParent(hologram, false);
        pageRect.sizeDelta = new Vector2(W, H);
        Text(pageRect, "Title", "INVENTORY", 26f, Lcd, new Vector2(-W / 2 + 125f, H / 2 - 30f), new Vector2(150f, 28f), TextAlignmentOptions.Left, font);

        const int cols = 4, rows = 3;
        const float cellW = 88f, cellH = 70f, gap = 5f;
        float gridTop = H / 2 - 56f;
        var cells = new CanvasGroup[labels.Length];
        var counts = new TMP_Text[labels.Length];
        Color frame = new Color(0.35f, 1f, 0.85f, 0.35f);
        for (int i = 0; i < labels.Length; i++)
        {
            int c = i % cols, r = i / cols;
            if (r >= rows) break;
            var cell = new GameObject("Cell_" + labels[i], typeof(RectTransform), typeof(CanvasGroup));
            var cr = (RectTransform)cell.transform;
            cr.SetParent(pageRect, false);
            cr.sizeDelta = new Vector2(cellW, cellH);
            cr.anchoredPosition = new Vector2((c - (cols - 1) / 2f) * (cellW + gap), gridTop - cellH / 2f - r * (cellH + gap));
            Box(cr, "Back", new Color(0.02f, 0.16f, 0.13f, 0.75f), Vector2.zero, new Vector2(cellW, cellH));
            Box(cr, "Top", frame, new Vector2(0f, cellH / 2f), new Vector2(cellW, 2f));
            Box(cr, "Bottom", frame, new Vector2(0f, -cellH / 2f), new Vector2(cellW, 2f));
            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            var ir = (RectTransform)icon.transform;
            ir.SetParent(cr, false);
            ir.anchoredPosition = new Vector2(-12f, 6f);
            ir.sizeDelta = new Vector2(48f, 48f);
            var img = icon.GetComponent<Image>();
            img.sprite = icons[i];
            img.preserveAspect = true;
            img.raycastTarget = false;
            Text(cr, "Label", labels[i], 15f, LcdDim, new Vector2(0f, -cellH / 2f + 9f), new Vector2(cellW - 6f, 16f), TextAlignmentOptions.Center, font);
            counts[i] = Text(cr, "Count", "x0", 19f, Lcd, new Vector2(cellW / 2f - 19f, cellH / 2f - 12f), new Vector2(36f, 20f), TextAlignmentOptions.Right, font);
            cells[i] = cell.GetComponent<CanvasGroup>();
        }
        Text(pageRect, "Hint", "TAP WATCH: BACK", 18f, LcdDim, new Vector2(0f, -H / 2 + 18f), new Vector2(W - 50f, 18f), TextAlignmentOptions.Right, font);
        page.SetActive(false);

        // The status page's hint now points at the inventory and the X button.
        Transform hint = hologram.Find("Hint");
        if (hint != null) hint.GetComponent<TMP_Text>().text = "TAP WATCH: ITEMS   X: CASE FILE";

        so.FindProperty("inventoryPage").objectReferenceValue = page;
        var cellProp = so.FindProperty("inventoryCells");
        var countProp = so.FindProperty("inventoryCounts");
        cellProp.arraySize = countProp.arraySize = labels.Length;
        for (int i = 0; i < labels.Length; i++)
        {
            cellProp.GetArrayElementAtIndex(i).objectReferenceValue = cells[i];
            countProp.GetArrayElementAtIndex(i).objectReferenceValue = counts[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[VecnaCurse] Watch inventory page built: {labels.Length} cells, icons in {IconFolder}.");
    }

    // ---- Icons ----

    static Sprite RenderIcon(string source, string label)
    {
        GameObject src = source.StartsWith("scene:")
            ? GameObject.Find(source.Substring(6))
            : AssetDatabase.LoadAssetAtPath<GameObject>(source);
        if (src == null) { Debug.LogWarning("[VecnaCurse] Icon source missing: " + source); return null; }

        // Renderer-only copy at the origin, far below the world, so no scripts run and markers are left out.
        var root = new GameObject("VC_IconStage");
        root.transform.position = new Vector3(0f, -1000f, 0f);
        var copy = new GameObject("Copy").transform;
        copy.SetParent(root.transform, false);
        Matrix4x4 toLocal = src.transform.worldToLocalMatrix;
        foreach (Renderer r in src.GetComponentsInChildren<Renderer>(false))
        {
            if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer) continue;
            if (Skip(r)) continue;
            // Stray tiny parts (the revolver's loose cartridge) would shrink the icon.
            if (r.bounds.size.magnitude < 0.006f) continue;
            // The first-aid model is a kit with ammo boxes; the icon shows only the bag and bottle.
            if (label == "MEDKIT" && !r.name.StartsWith("first_aid")) continue;
            Mesh mesh = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null) continue;
            var part = new GameObject(r.name, typeof(MeshFilter), typeof(MeshRenderer));
            part.layer = IconLayer;
            part.transform.SetParent(copy, false);
            Matrix4x4 m = toLocal * r.transform.localToWorldMatrix;
            part.transform.localPosition = m.GetColumn(3);
            part.transform.localRotation = m.rotation;
            part.transform.localScale = m.lossyScale;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
        }

        // Lay the longest side across the picture and face the flattest side to the camera, tilted for depth.
        Bounds b = WorldBounds(copy);
        Vector3 e = b.size;
        int longest = e.x >= e.y && e.x >= e.z ? 0 : e.y >= e.z ? 1 : 2;
        int thinnest = e.x <= e.y && e.x <= e.z ? 0 : e.y <= e.z ? 1 : 2;
        if (thinnest == longest) thinnest = (longest + 1) % 3;
        Vector3 along = Axis(longest), facing = Axis(thinnest);
        copy.localRotation = Quaternion.Inverse(Quaternion.LookRotation(facing, Vector3.Cross(facing, along)));
        bool elongated = e[longest] > 2.2f * e[3 - longest - thinnest];
        // The photo's picture and the cassette's label face the other way.
        if (label == "PHOTOS" || label == "TAPES") copy.localRotation = Quaternion.Euler(0f, 180f, 0f) * copy.localRotation;
        copy.localRotation = Quaternion.Euler(-25f, 20f, elongated ? 35f : 0f) * copy.localRotation;
        b = WorldBounds(copy);
        copy.position += root.transform.position - b.center;

        var camGo = new GameObject("IconCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = Mathf.Max(b.extents.x, b.extents.y, b.extents.z) * 1.08f;
        cam.transform.position = root.transform.position + Vector3.back * 5f;
        cam.transform.rotation = Quaternion.identity;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 20f;
        cam.cullingMask = 1 << IconLayer;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.allowHDR = false;
        cam.allowMSAA = false;

        var key = new GameObject("IconKey").AddComponent<Light>();
        key.type = LightType.Directional;
        key.cullingMask = 1 << IconLayer;
        key.intensity = 1.6f;
        key.transform.rotation = Quaternion.Euler(35f, -30f, 0f);
        var fill = new GameObject("IconFill").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.cullingMask = 1 << IconLayer;
        fill.intensity = 0.7f;
        fill.color = new Color(0.7f, 0.9f, 1f);
        fill.transform.rotation = Quaternion.Euler(-20f, 150f, 0f);

        bool fog = RenderSettings.fog;
        var ambientMode = RenderSettings.ambientMode;
        Color ambient = RenderSettings.ambientLight;
        RenderSettings.fog = false;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.45f);

        const int size = 256;
        var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;

        RenderSettings.fog = fog;
        RenderSettings.ambientMode = ambientMode;
        RenderSettings.ambientLight = ambient;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(key.gameObject);
        Object.DestroyImmediate(fill.gameObject);
        Object.DestroyImmediate(root);

        Directory.CreateDirectory(IconFolder);
        string path = IconFolder + "/VC_Icon_" + label + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.maxTextureSize = 256;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Pickup markers, glows and effects are not part of the item.
    static bool Skip(Renderer r)
    {
        for (Transform t = r.transform; t != null; t = t.parent)
            if (t.name == "CollectMarker" || t.name == "Flash" || t.name == "FlashSide") return true;
        Material m = r.sharedMaterial;
        if (m == null) return true;
        string n = m.name;
        return n.Contains("Checkpoint") || n.Contains("Collect") || n.Contains("Glow") || n.Contains("Muzzle") || n.Contains("Spark") || n.Contains("Smoke");
    }

    static Vector3 Axis(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;

    static Bounds WorldBounds(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(t.position, Vector3.one * 0.1f);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // ---- UI helpers ----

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

    static TMP_Text Text(Transform parent, string name, string content, float size, Color colour, Vector2 pos, Vector2 box, TextAlignmentOptions align, TMP_FontAsset font)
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
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }
}
