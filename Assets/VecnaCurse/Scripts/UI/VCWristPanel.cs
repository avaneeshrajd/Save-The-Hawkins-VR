using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Milestones 16 and 17d: the "Hawkins Lab prototype" watch on the left wrist. When the player turns the watch
/// face toward their eyes, a light beam grows out of it and a holographic panel flickers in on top of the beam,
/// always turned to face the player. The panel shows the objective, health, curse, telekinesis energy and items.
/// The watch face glows: a green blink for a new objective, a red blink at low health. A floating tag
/// ("NEW OBJECTIVE - CHECK WATCH") hovers over the wrist until the player looks, and a reminder beep sounds if
/// they have not looked after a while. Tapping the watch with the right index finger raises Tapped.
/// </summary>
public class VCWristPanel : MonoBehaviour
{
    public static VCWristPanel Instance { get; private set; }

    [Header("Panel")]
    [Tooltip("The hologram canvas; positioned above the watch each frame.")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text objective;
    [SerializeField] private TMP_Text items;
    [SerializeField] private Image healthBar, curseBar, energyBar, lightBar;
    [SerializeField] private GameObject energyRow, lightRow;
    [SerializeField] private Graphic alertLed;
    [SerializeField] private AudioSource beep;
    [SerializeField] private AudioSource hum;

    [Header("Watch")]
    [Tooltip("The watch on the wrist; its up axis is the face normal.")]
    [SerializeField] private Transform watch;
    [SerializeField] private Transform beam;
    [SerializeField] private Renderer faceLight;
    [Tooltip("Colour property the face light drives: _BaseColor for the placeholder face, _EmissionColor for the watch model.")]
    [SerializeField] private string faceColorProperty = "_BaseColor";
    [SerializeField] private CanvasGroup tagGroup;
    [SerializeField] private TMP_Text tagText;
    [Tooltip("Right index fingertip of the hand model, for tapping the watch.")]
    [SerializeField] private Transform tapFinger;

    [Header("Inventory page (Session 29)")]
    [Tooltip("Grid page inside the hologram; tapping the watch swaps between it and the status page.")]
    [SerializeField] private GameObject inventoryPage;
    [Tooltip("One per InventoryCells entry, in order: dimmed when the player has none.")]
    [SerializeField] private CanvasGroup[] inventoryCells;
    [SerializeField] private TMP_Text[] inventoryCounts;

    [Header("Tuning")]
    [Tooltip("The hologram opens when the watch face is turned within this angle of the player's eyes.")]
    [SerializeField] private float showAngle = 45f;
    [SerializeField] private float maxDistance = 0.7f;
    [SerializeField] private float beamHeight = 0.13f;
    [SerializeField] private float reminderSeconds = 45f;
    [SerializeField] private float tapRadius = 0.035f;

    static readonly (string key, string label)[] ItemRows =
    {
        ("battery", "BATT"), ("ammo", "AMMO"), ("flare", "FLARE"), ("cassette", "TAPE"), ("key", "KEY"), ("medkit", "MED"), ("pebble", "PEBL"),
    };

    /// <summary>Grid cells, in order: label shown under the icon, and how the count is read.</summary>
    static readonly string[] InventoryLabels = { "BAT", "REVOLVER", "SLINGSHOT", "FLASHLIGHT", "AMMO", "BATTERY", "FLARE", "MEDKIT", "PEBBLE", "TAPES", "KEYS", "PHOTOS" };

    /// <summary>True while the watch shows the inventory grid instead of the status page.</summary>
    public static bool InventoryOpen { get; private set; }

    readonly System.Collections.Generic.List<GameObject> statusOnly = new System.Collections.Generic.List<GameObject>();
    Transform head;
    MaterialPropertyBlock block;
    Vector3 panelScale;
    float open, alert, objectiveTime, lastTap = -9f;
    bool unseen, reminded, forcedTag, fingerAway = true;
    const float TagSeconds = 8f;
    float tagSince = -99f;

    /// <summary>True while the watch is turned toward the player's eyes.</summary>
    public static bool Raised { get; private set; }

    /// <summary>The player tapped the watch with the right index finger.</summary>
    public static event Action Tapped;

    void Awake()
    {
        Instance = this;
        // Room for a hint line under the objective.
        if (objective != null) objective.fontSizeMin = Mathf.Min(objective.fontSizeMin, 12f);
        block = new MaterialPropertyBlock();
        panelScale = panel.localScale;
        group.alpha = 0f;
        if (tagGroup != null) tagGroup.alpha = 0f;
        if (beam != null) beam.localScale = new Vector3(1f, 0.001f, 1f);
        // Everything on the status page except the shared frame (face, edges, brand line, LED).
        foreach (Transform child in panel)
        {
            string n = child.name;
            if (n == "Face" || n.StartsWith("Edge") || n == "AlertLed" || (inventoryPage != null && child.gameObject == inventoryPage)) continue;
            statusOnly.Add(child.gameObject);
        }
        InventoryOpen = false;
        ShowPage();
    }

    /// <summary>Swaps the hologram between the status page and the inventory grid.</summary>
    public void ToggleInventory()
    {
        if (inventoryPage == null) return;
        InventoryOpen = !InventoryOpen;
        ShowPage();
        Refresh();
    }

    void ShowPage()
    {
        if (inventoryPage == null) return;
        inventoryPage.SetActive(InventoryOpen);
        foreach (GameObject g in statusOnly) if (g != null) g.SetActive(!InventoryOpen);
        // The curse, energy and light rows decide their own visibility again on the status page.
        if (!InventoryOpen) Refresh();
    }

    void OnEnable()
    {
        VCPlayerState.Changed += Refresh;
        VCPlayerState.ObjectiveChanged += OnObjective;
        Refresh();
    }

    void OnDisable()
    {
        Raised = false;
        VCPlayerState.Changed -= Refresh;
        VCPlayerState.ObjectiveChanged -= OnObjective;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    /// <summary>Shows the floating tag over the wrist until the player raises the watch.</summary>
    public void ShowTag(string text)
    {
        if (tagText != null) tagText.text = text;
        forcedTag = true;
        tagSince = Time.time;
    }

    /// <summary>Redraws the objective with the current hint under it; with alert, also beeps and floats "HINT".</summary>
    public void ShowHint(bool alertPlayer)
    {
        Refresh();
        if (!alertPlayer) return;
        ShowTag("HINT\nCHECK WATCH");
        alert = 6f;
        unseen = true;
        reminded = false;
        objectiveTime = Time.time;
        if (beep != null) beep.Play();
        VCHaptics.Pulse(0.4f, 0.12f);
    }

    void OnObjective(string text)
    {
        alert = 6f;
        unseen = true;
        reminded = false;
        objectiveTime = Time.time;
        if (!forcedTag && tagText != null) tagText.text = "NEW OBJECTIVE\nCHECK WATCH";
        tagSince = Time.time;
        if (beep != null) beep.Play();
        VCHaptics.Pulse(0.4f, 0.12f);
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (head == null || watch == null) return;

        Vector3 toEye = head.position - watch.position;
        bool show = toEye.magnitude < maxDistance && Vector3.Angle(watch.up, toEye) < showAngle;
        if (show && !Raised && hum != null) hum.Play();
        Raised = show;
        if (show) { unseen = false; forcedTag = false; }

        // Beam first (0 to 0.5), then the panel flickers in on top of it (0.5 to 1).
        open = Mathf.MoveTowards(open, show ? 1f : 0f, Time.deltaTime * (show ? 3.5f : 5f));
        float beamT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(open * 2f));
        float panelT = Mathf.Clamp01(open * 2f - 1f);
        if (beam != null)
        {
            beam.gameObject.SetActive(beamT > 0.001f);
            beam.localScale = new Vector3(1f, Mathf.Max(0.001f, beamT), 1f);
        }
        bool flicker = panelT > 0f && panelT < 1f && UnityEngine.Random.value < 0.35f;
        group.alpha = flicker ? panelT * 0.3f : panelT;
        panel.gameObject.SetActive(panelT > 0f);
        if (panelT > 0f)
        {
            Vector3 pos = watch.position + watch.up * (beamHeight * beamT + 0.06f);
            panel.SetPositionAndRotation(pos, Quaternion.LookRotation(pos - head.position, Vector3.up));
            panel.localScale = new Vector3(panelScale.x, panelScale.y * Mathf.Lerp(0.1f, 1f, panelT), panelScale.z);
        }

        // Floating tag over the wrist until the player looks.
        if (tagGroup != null)
        {
            // Shown for a few seconds only (and again with the reminder beep), so it does not cover the view for minutes.
            bool tagOn = (unseen || forcedTag) && !show && Time.time - tagSince < TagSeconds;
            tagGroup.alpha = Mathf.MoveTowards(tagGroup.alpha, tagOn ? 1f : 0f, Time.deltaTime * 4f);
            if (tagGroup.alpha > 0f)
            {
                Vector3 tagPos = watch.position + Vector3.up * (0.09f + 0.01f * Mathf.Sin(Time.time * 4f));
                tagGroup.transform.SetPositionAndRotation(tagPos, Quaternion.LookRotation(tagPos - head.position, Vector3.up));
            }
        }
        if (unseen && !reminded && Time.time - objectiveTime > reminderSeconds)
        {
            reminded = true;
            tagSince = Time.time;
            alert = 4f;
            if (beep != null) beep.Play();
            VCHaptics.Pulse(0.4f, 0.12f);
        }

        // Watch face light and the panel LED.
        alert = Mathf.Max(0f, alert - Time.deltaTime);
        bool blink = Mathf.Repeat(Time.time, 0.5f) < 0.25f;
        bool lowHealth = VCPlayerState.Health < 30f;
        Color face = new Color(0.1f, 0.45f, 0.35f);
        if (lowHealth && blink) face = new Color(1f, 0.12f, 0.08f);
        else if ((alert > 0f || unseen) && blink) face = new Color(0.4f, 1f, 0.6f);
        if (faceLight != null)
        {
            block.SetColor(faceColorProperty, face);
            faceLight.SetPropertyBlock(block);
        }
        if (alertLed != null) alertLed.color = alert > 0f && blink ? new Color(1f, 0.2f, 0.1f) : new Color(0.25f, 0.05f, 0.03f);

        // Tap the watch with the right index finger.
        // One tap per touch: the finger has to leave the watch before the next tap counts.
        float fingerDistance = tapFinger != null && tapFinger.gameObject.activeInHierarchy
            ? Vector3.Distance(tapFinger.position, watch.position) : 99f;
        if (fingerDistance > tapRadius * 1.6f) fingerAway = true;
        if (fingerAway && Time.time - lastTap > 0.4f && fingerDistance < tapRadius)
        {
            fingerAway = false;
            lastTap = Time.time;
            if (beep != null) beep.Play();
            VCHaptics.Pulse(0.5f, 0.06f);
            ToggleInventory();
            Tapped?.Invoke();
        }
    }

    void Refresh()
    {
        if (objective != null)
        {
            string text = string.IsNullOrEmpty(VCPlayerState.Objective) ? "--" : VCPlayerState.Objective.ToUpperInvariant();
            if (!string.IsNullOrEmpty(VCHints.Current)) text += "\n<color=#FFD36B>HINT: " + VCHints.Current + "</color>";
            objective.text = text;
        }
        SetBar(healthBar, VCPlayerState.Health / VCPlayerState.MaxHealth);
        SetBar(curseBar, VCPlayerState.Curse / VCPlayerState.MaxCurse);
        // The curse row (fill, track, row) shows only once the curse has marked the player.
        if (curseBar != null && curseBar.transform.parent != null && curseBar.transform.parent.parent != null)
        {
            GameObject curseRow = curseBar.transform.parent.parent.gameObject;
            bool on = VCCurse.Active && !InventoryOpen;
            if (curseRow.activeSelf != on) curseRow.SetActive(on);
        }
        SetBar(energyBar, VCPlayerState.Energy / VCPlayerState.MaxEnergy);
        if (energyRow != null) energyRow.SetActive(VCPlayerState.PowerUnlocked && !InventoryOpen);
        SetBar(lightBar, VCPlayerState.LightCharge / 100f);
        if (lightRow != null) lightRow.SetActive(VCPlayerState.HasFlashlight && !InventoryOpen);
        RefreshInventory();
        if (items != null)
        {
            var text = new System.Text.StringBuilder();
            int shown = 0;
            bool sling = VCPlayerState.Count(VCSlingshot.Item) > 0;
            int perLine = sling ? 4 : 3;
            foreach (var (key, label) in ItemRows)
            {
                if (key == "pebble" && !sling) continue; // pebbles only matter once the slingshot is found
                int n = VCPlayerState.Count(key);
                if (key == "key") foreach (var kv in VCPlayerState.Items) if (kv.Key.StartsWith("key.")) n += kv.Value; // every key kind
                text.Append(label).Append(' ').Append(n.ToString("00"));
                text.Append(++shown % perLine == 0 ? "\n" : sling ? "  " : "   ");
            }
            items.text = text.ToString().TrimEnd();
        }
    }

    void RefreshInventory()
    {
        if (inventoryCells == null || inventoryCounts == null) return;
        for (int i = 0; i < inventoryCells.Length && i < InventoryLabels.Length; i++)
        {
            string count;
            bool have;
            switch (i)
            {
                case 0: have = VCPlayerState.Count(VCNailBat.Item) > 0; count = have ? "" : "--"; break;
                case 1:
                    have = VCPlayerState.Count(VCRevolver.Item) > 0;
                    count = have ? VCPlayerState.Count(VCRevolver.Loaded) + "/" + VCRevolver.Chambers : "--";
                    break;
                case 2: have = VCPlayerState.Count(VCSlingshot.Item) > 0; count = have ? "" : "--"; break;
                case 3:
                    have = VCPlayerState.HasFlashlight;
                    count = have ? Mathf.CeilToInt(VCPlayerState.LightCharge) + "%" : "--";
                    break;
                case 9:
                    int tapes = 0;
                    foreach (var kv in VCPlayerState.Items) if (kv.Key.StartsWith("tape.") && kv.Value > 0) tapes++;
                    have = tapes > 0;
                    count = tapes.ToString();
                    break;
                case 10:
                    int keys = VCPlayerState.Count("key");
                    foreach (var kv in VCPlayerState.Items) if (kv.Key.StartsWith("key.")) keys += kv.Value;
                    have = keys > 0;
                    count = keys.ToString();
                    break;
                case 11:
                    int photos = 0;
                    foreach (var kv in VCPlayerState.Items) if (kv.Key.StartsWith("memory.") && kv.Value > 0) photos++;
                    have = photos > 0;
                    count = photos + "/4";
                    break;
                default:
                    string key = i == 4 ? VCRound.Item : i == 5 ? "battery" : i == 6 ? VCFlare.Item : i == 7 ? VCMedkit.Item : VCSlingshot.Ammo;
                    int n = VCPlayerState.Count(key);
                    have = n > 0;
                    count = "x" + n;
                    break;
            }
            if (inventoryCells[i] != null) inventoryCells[i].alpha = have ? 1f : 0.3f;
            if (i < inventoryCounts.Length && inventoryCounts[i] != null) inventoryCounts[i].text = count;
        }
    }

    /// <summary>Labels for the inventory grid, used by the builder.</summary>
    public static string[] CellLabels => InventoryLabels;

    static void SetBar(Image bar, float value)
    {
        if (bar == null) return;
        var rect = bar.rectTransform;
        rect.anchorMax = new Vector2(Mathf.Clamp01(value), rect.anchorMax.y);
    }
}
