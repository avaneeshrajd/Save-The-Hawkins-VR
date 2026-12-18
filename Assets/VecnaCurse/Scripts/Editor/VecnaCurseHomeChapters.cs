using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Milestone 14: the chapter select cards shared by all four Home menu skins. A carousel of five 16:9 picture
/// cards (VCChapterCarousel): one large centre card with the chapter name on a dark strip, smaller side
/// cards, arrows, and a "Lock" overlay on chapters not yet opened. Colours and font come from the skin.
/// </summary>
public static partial class VecnaCurseHomeBuilder
{
    /// <summary>World size of every Home menu canvas: 900×700 units at 1.125 mm each, so about 1.01 m × 0.79 m at 1.65 m.</summary>
    const float MenuScale = 0.001125f;

    static readonly string[] ChapterNames = { "Vecna's Curse", "The Mall", "The Lab", "School Night", "The Upside Down War" };

    static Texture2D ChapterImage(int n)
    {
        string path = $"Assets/sprites/Chapter{n}_dp.png";
        if (AssetImporter.GetAtPath(path) is TextureImporter ti && ti.maxTextureSize != 1024)
        {
            ti.maxTextureSize = 1024;
            ti.mipmapEnabled = true;
            ti.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null) Debug.LogError("[VecnaCurse] Chapter image missing: " + path);
        return tex;
    }

    static void ChapterCards(Transform parent, TMP_FontAsset font, float fontSize, Color nameColour, Color nameHover,
        Color edgeColour, Color neon, Color hoverTint, AudioSource hover)
    {
        const float W = 520f, H = 293f;
        // Text over the dark strip and arrow pads is always light; the skin colour only tints it.
        Color stripText = Color.Lerp(nameColour, Color.white, 0.75f);
        var slots = new List<Object>(); var cards = new List<Object>(); var locks = new List<Object>();
        var glows = new List<Object>(); var tilts = new List<Object>();
        var row = new GameObject("Carousel", typeof(RectTransform));
        var rowRect = (RectTransform)row.transform;
        rowRect.SetParent(parent, false);
        rowRect.anchoredPosition = new Vector2(0f, 30f);
        for (int i = 0; i < 5; i++)
        {
            int n = i + 1;
            var slot = new GameObject("Chapter" + n, typeof(RectTransform), typeof(CanvasGroup));
            var slotRect = (RectTransform)slot.transform;
            slotRect.SetParent(rowRect, false);
            slotRect.sizeDelta = new Vector2(W, H);
            Image glow = Panel(slotRect, "Glow", hoverTint, Vector2.zero, new Vector2(W + 36f, H + 36f));
            glow.raycastTarget = false;
            Image card = Panel(slotRect, "Card", Color.black, Vector2.zero, new Vector2(W + 10f, H + 10f));
            var button = card.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var pic = new GameObject("Image", typeof(RectTransform), typeof(RawImage));
            var picRect = (RectTransform)pic.transform;
            picRect.SetParent(card.transform, false);
            picRect.sizeDelta = new Vector2(W, H);
            var raw = pic.GetComponent<RawImage>();
            raw.texture = ChapterImage(n);
            raw.raycastTarget = false;
            Image tint = Panel(card.transform, "HoverTint", Color.clear, Vector2.zero, new Vector2(W, H));
            tint.raycastTarget = false;
            var edges = new List<Object>
            {
                Panel(card.transform, "EdgeTop", Color.white, new Vector2(0f, H * 0.5f + 3f), new Vector2(W + 12f, 6f)),
                Panel(card.transform, "EdgeBottom", Color.white, new Vector2(0f, -H * 0.5f - 3f), new Vector2(W + 12f, 6f)),
                Panel(card.transform, "EdgeLeft", Color.white, new Vector2(-W * 0.5f - 3f, 0f), new Vector2(6f, H + 12f)),
                Panel(card.transform, "EdgeRight", Color.white, new Vector2(W * 0.5f + 3f, 0f), new Vector2(6f, H + 12f)),
            };
            foreach (Object e in edges) { ((Image)e).raycastTarget = false; ((Image)e).color = edgeColour; }
            // Hover: a neon streak runs round the border (no colour wash over the picture).
            var trail = new Image[18];
            for (int t = 0; t < trail.Length; t++)
            {
                trail[t] = Panel(card.transform, "Neon" + t, neon, Vector2.zero, new Vector2(26f, 12f));
                trail[t].raycastTarget = false;
                trail[t].enabled = false;
            }
            Panel(card.transform, "Strip", new Color(0f, 0f, 0f, 0.72f), new Vector2(0f, -H * 0.5f + 40f), new Vector2(W, 80f)).raycastTarget = false;
            TMP_Text label = Label(card.transform, "Label", $"CHAPTER {n}\n<size=125%>{ChapterNames[i]}</size>", font, fontSize * 1.3f, stripText,
                new Vector2(0f, -H * 0.5f + 40f), new Vector2(W - 20f, 76f));
            label.lineSpacing = -14f;

            var lockGo = new GameObject("Lock", typeof(RectTransform));
            var lockRect = (RectTransform)lockGo.transform;
            lockRect.SetParent(card.transform, false);
            lockRect.sizeDelta = new Vector2(W, H);
            lockRect.anchoredPosition = new Vector2(0f, 40f);
            Image veil = Panel(lockRect, "Veil", new Color(0f, 0f, 0f, 0.55f), new Vector2(0f, -40f), new Vector2(W, H));
            veil.raycastTarget = false;
            veil.transform.SetAsFirstSibling();
            Color metal = new Color(0.88f, 0.88f, 0.85f);
            Panel(lockRect, "Body", metal, new Vector2(0f, 0f), new Vector2(80f, 60f)).raycastTarget = false;
            Panel(lockRect, "Keyhole", new Color(0.1f, 0.1f, 0.1f), new Vector2(0f, 0f), new Vector2(12f, 24f)).raycastTarget = false;
            Panel(lockRect, "ShackleL", metal, new Vector2(-26f, 46f), new Vector2(12f, 36f)).raycastTarget = false;
            Panel(lockRect, "ShackleR", metal, new Vector2(26f, 46f), new Vector2(12f, 36f)).raycastTarget = false;
            Panel(lockRect, "ShackleTop", metal, new Vector2(0f, 64f), new Vector2(64f, 12f)).raycastTarget = false;
            Label(lockRect, "Text", "LOCKED", font, fontSize * 1.2f, metal, new Vector2(0f, -55f), new Vector2(W, 40f));
            lockGo.SetActive(false);

            var fx = card.gameObject.AddComponent<VCMenuButtonFx>();
            var so = new SerializedObject(fx);
            so.FindProperty("label").objectReferenceValue = label;
            so.FindProperty("hoverSource").objectReferenceValue = hover;
            so.FindProperty("labelIdle").colorValue = stripText;
            so.FindProperty("labelHover").colorValue = Color.white;
            so.ApplyModifiedPropertiesWithoutUndo();
            var runner = card.gameObject.AddComponent<VCNeonBorderRunner>();
            var rso = new SerializedObject(runner);
            SetArray(rso.FindProperty("trail"), new List<Object>(trail));
            rso.FindProperty("size").vector2Value = new Vector2(W + 26f, H + 26f);
            rso.FindProperty("colour").colorValue = neon;
            rso.ApplyModifiedPropertiesWithoutUndo();

            slots.Add(slotRect); cards.Add(button); locks.Add(lockGo); glows.Add(glow);
            tilts.Add(card.gameObject.AddComponent<VCChapterCardTilt>());
        }
        Button Arrow(string name, string text, float x)
        {
            Image bg = Panel(rowRect, name, new Color(0f, 0f, 0f, 0.7f), new Vector2(x, 0f), new Vector2(76f, 120f));
            var b = bg.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            TMP_Text t = Label(bg.transform, "Label", text, font, 70f, stripText, Vector2.zero, new Vector2(76f, 120f));
            var afx = bg.gameObject.AddComponent<VCMenuButtonFx>();
            var aso = new SerializedObject(afx);
            aso.FindProperty("fill").objectReferenceValue = bg;
            aso.FindProperty("label").objectReferenceValue = t;
            aso.FindProperty("hoverSource").objectReferenceValue = hover;
            aso.FindProperty("fillColour").colorValue = new Color(hoverTint.r, hoverTint.g, hoverTint.b, 1f);
            aso.FindProperty("labelIdle").colorValue = stripText;
            aso.FindProperty("labelHover").colorValue = Color.white;
            aso.ApplyModifiedPropertiesWithoutUndo();
            return b;
        }
        Button prev = Arrow("Prev", "<", -400f), next = Arrow("Next", ">", 400f);
        TMP_Text status = Label(parent, "Status", "", font, fontSize, nameColour, new Vector2(0f, -170f), new Vector2(820f, 40f));

        var carousel = parent.gameObject.AddComponent<VCChapterCarousel>();
        var cso = new SerializedObject(carousel);
        SetArray(cso.FindProperty("slots"), slots);
        SetArray(cso.FindProperty("cards"), cards);
        SetArray(cso.FindProperty("locks"), locks);
        SetArray(cso.FindProperty("glows"), glows);
        SetArray(cso.FindProperty("tilts"), tilts);
        cso.FindProperty("prev").objectReferenceValue = prev;
        cso.FindProperty("next").objectReferenceValue = next;
        cso.FindProperty("status").objectReferenceValue = status;
        cso.FindProperty("slideSource").objectReferenceValue = hover;
        cso.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>
    /// Puts a Guide body text inside a clipped, vertically scrolling view, so long text never runs into the
    /// Back button. Drag with the trigger, or use the thin scrollbar on the right.
    /// </summary>
    static void ScrollBody(TMP_Text body, Vector2 position, Vector2 size, Color barColour)
    {
        Transform parent = body.transform.parent;
        var view = new GameObject("BodyScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        var viewRect = (RectTransform)view.transform;
        viewRect.SetParent(parent, false);
        viewRect.SetSiblingIndex(body.transform.GetSiblingIndex());
        viewRect.anchoredPosition = position;
        viewRect.sizeDelta = size;
        view.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f); // catches drags anywhere in the view

        var content = (RectTransform)body.transform;
        content.SetParent(viewRect, false);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(-30f, 0f);
        body.verticalAlignment = VerticalAlignmentOptions.Top;
        body.raycastTarget = false;
        var fit = body.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Image track = Panel(viewRect, "Scrollbar", new Color(barColour.r, barColour.g, barColour.b, 0.18f), Vector2.zero, Vector2.zero);
        var trackRect = track.rectTransform;
        trackRect.anchorMin = new Vector2(1f, 0f);
        trackRect.anchorMax = new Vector2(1f, 1f);
        trackRect.pivot = new Vector2(1f, 0.5f);
        trackRect.sizeDelta = new Vector2(12f, 0f);
        trackRect.anchoredPosition = Vector2.zero;
        Image handle = Panel(trackRect, "Handle", barColour, Vector2.zero, Vector2.zero);
        handle.rectTransform.anchorMin = Vector2.zero;
        handle.rectTransform.anchorMax = Vector2.one;
        handle.rectTransform.sizeDelta = Vector2.zero;
        var bar = track.gameObject.AddComponent<Scrollbar>();
        bar.handleRect = handle.rectTransform;
        bar.targetGraphic = handle;
        bar.direction = Scrollbar.Direction.BottomToTop;

        var scroll = view.GetComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewRect;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        scroll.verticalNormalizedPosition = 1f;
    }
}
