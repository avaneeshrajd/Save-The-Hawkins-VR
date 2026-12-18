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

    [Header("Tuning")]
    [Tooltip("The hologram opens when the watch face is turned within this angle of the player's eyes.")]
    [SerializeField] private float showAngle = 45f;
    [SerializeField] private float maxDistance = 0.7f;
    [SerializeField] private float beamHeight = 0.13f;
    [SerializeField] private float reminderSeconds = 45f;
    [SerializeField] private float tapRadius = 0.035f;

    static readonly (string key, string label)[] ItemRows =
    {
        ("battery", "BATT"), ("ammo", "AMMO"), ("flare", "FLARE"), ("cassette", "TAPE"), ("key", "KEY"), ("medkit", "MED"),
    };

    Transform head;
    MaterialPropertyBlock block;
    Vector3 panelScale;
    float open, alert, objectiveTime, lastTap = -9f;
    bool unseen, reminded, forcedTag;

    /// <summary>True while the watch is turned toward the player's eyes.</summary>
    public static bool Raised { get; private set; }

    /// <summary>The player tapped the watch with the right index finger.</summary>
    public static event Action Tapped;

    void Awake()
    {
        Instance = this;
        block = new MaterialPropertyBlock();
        panelScale = panel.localScale;
        group.alpha = 0f;
        if (tagGroup != null) tagGroup.alpha = 0f;
        if (beam != null) beam.localScale = new Vector3(1f, 0.001f, 1f);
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
    }

    void OnObjective(string text)
    {
        alert = 6f;
        unseen = true;
        reminded = false;
        objectiveTime = Time.time;
        if (!forcedTag && tagText != null) tagText.text = "NEW OBJECTIVE\nCHECK WATCH";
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
            bool tagOn = (unseen || forcedTag) && !show;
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
        if (tapFinger != null && tapFinger.gameObject.activeInHierarchy && Time.time - lastTap > 0.8f
            && Vector3.Distance(tapFinger.position, watch.position) < tapRadius)
        {
            lastTap = Time.time;
            if (beep != null) beep.Play();
            VCHaptics.Pulse(0.5f, 0.06f);
            Tapped?.Invoke();
        }
    }

    void Refresh()
    {
        if (objective != null) objective.text = string.IsNullOrEmpty(VCPlayerState.Objective) ? "--" : VCPlayerState.Objective.ToUpperInvariant();
        SetBar(healthBar, VCPlayerState.Health / VCPlayerState.MaxHealth);
        SetBar(curseBar, VCPlayerState.Curse / VCPlayerState.MaxCurse);
        SetBar(energyBar, VCPlayerState.Energy / VCPlayerState.MaxEnergy);
        if (energyRow != null) energyRow.SetActive(VCPlayerState.PowerUnlocked);
        SetBar(lightBar, VCPlayerState.LightCharge / 100f);
        if (lightRow != null) lightRow.SetActive(VCPlayerState.HasFlashlight);
        if (items != null)
        {
            var text = new System.Text.StringBuilder();
            int shown = 0;
            foreach (var (key, label) in ItemRows)
            {
                int n = VCPlayerState.Count(key);
                if (key == "key") foreach (var kv in VCPlayerState.Items) if (kv.Key.StartsWith("key.")) n += kv.Value; // every key kind
                text.Append(label).Append(' ').Append(n.ToString("00"));
                text.Append(++shown % 3 == 0 ? "\n" : "   ");
            }
            items.text = text.ToString().TrimEnd();
        }
    }

    static void SetBar(Image bar, float value)
    {
        if (bar == null) return;
        var rect = bar.rectTransform;
        rect.anchorMax = new Vector2(Mathf.Clamp01(value), rect.anchorMax.y);
    }
}
