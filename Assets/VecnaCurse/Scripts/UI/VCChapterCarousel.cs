using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Home chapter select carousel. One large chapter card sits in the centre, popped out toward the player
/// with a pulsing glow; its neighbours sit smaller, dimmed and angled at the sides. The arrows, or a click
/// on a side card, slide the row. A click on the centre card plays the chapter if it is open.
/// </summary>
public class VCChapterCarousel : MonoBehaviour
{
    [SerializeField] private RectTransform[] slots = new RectTransform[0];
    [SerializeField] private Button[] cards = new Button[0];
    [SerializeField] private GameObject[] locks = new GameObject[0];
    [SerializeField] private Image[] glows = new Image[0];
    [SerializeField] private VCChapterCardTilt[] tilts = new VCChapterCardTilt[0];
    [SerializeField] private Button prev, next;
    [SerializeField] private TMP_Text status;
    [SerializeField] private AudioSource slideSource;
    [SerializeField] private float spacing = 290f;
    [SerializeField] private float sideScale = 0.48f;
    [SerializeField] private float popOut = 45f;
    [SerializeField] private float sideYaw = 22f;

    bool[] open = new bool[0];
    Action<int> play;
    int index;
    float pos;
    CanvasGroup[] groups;
    int[] order;

    /// <summary>Called by VCHomeMenu with which chapters may be started and what to do when one is chosen.</summary>
    public void Init(bool[] openChapters, Action<int> onPlay)
    {
        open = openChapters;
        play = onPlay;
        groups = new CanvasGroup[slots.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            groups[i] = slots[i].GetComponent<CanvasGroup>();
            if (locks[i] != null) locks[i].SetActive(i >= open.Length || !open[i]);
            int n = i;
            cards[i].onClick.AddListener(() => Pick(n));
        }
        if (prev != null) prev.onClick.AddListener(() => Go(index - 1));
        if (next != null) next.onClick.AddListener(() => Go(index + 1));
        Go(0);
        pos = index;
    }

    void Pick(int i)
    {
        if (i != index) { Go(i); return; }
        if (i < open.Length && open[i]) play?.Invoke(i);
    }

    void Go(int i)
    {
        int target = Mathf.Clamp(i, 0, slots.Length - 1);
        if (target != index && slideSource != null) slideSource.Play();
        index = target;
        if (prev != null) prev.gameObject.SetActive(index > 0);
        if (next != null) next.gameObject.SetActive(index < slots.Length - 1);
        if (status != null)
            status.text = index < open.Length && open[index] ? "POINT AT THE CARD AND PULL TRIGGER TO PLAY" : "LOCKED - CLEAR THE CHAPTER BEFORE IT";
        for (int k = 0; k < tilts.Length; k++) if (tilts[k] != null) tilts[k].Active = k == index;
    }

    void Update()
    {
        if (groups == null) return;
        pos = Mathf.Lerp(pos, index, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 9f));
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
        for (int i = 0; i < slots.Length; i++)
        {
            float d = i - pos, a = Mathf.Abs(d), near = Mathf.Clamp01(a);
            float scale = a <= 1f ? Mathf.Lerp(1f, sideScale, a) : sideScale - 0.15f * (a - 1f);
            slots[i].localPosition = new Vector3(d * spacing, 0f, -popOut * (1f - near));
            slots[i].localRotation = Quaternion.Euler(0f, Mathf.Clamp(d, -1f, 1f) * sideYaw, 0f);
            slots[i].localScale = Vector3.one * Mathf.Max(scale, 0.01f);
            float alpha = a <= 1f ? Mathf.Lerp(1f, 0.5f, a) : Mathf.Lerp(0.5f, 0f, a - 1f);
            if (groups[i] != null)
            {
                groups[i].alpha = alpha;
                groups[i].blocksRaycasts = a < 1.5f;
            }
            if (glows[i] != null)
            {
                Color c = glows[i].color;
                c.a = (0.25f + 0.35f * pulse) * (1f - near);
                glows[i].color = c;
            }
        }
        // Draw the nearest card last so it overlaps its neighbours; the arrows stay on top.
        if (order == null) order = new int[slots.Length];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        Array.Sort(order, (x, y) => Mathf.Abs(y - pos).CompareTo(Mathf.Abs(x - pos)));
        for (int r = 0; r < order.Length; r++) slots[order[r]].SetSiblingIndex(r);
        if (prev != null) prev.transform.SetAsLastSibling();
        if (next != null) next.transform.SetAsLastSibling();
    }
}
