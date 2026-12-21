using System;
using UnityEngine;

/// <summary>
/// Hints for players who are stuck. Each search or puzzle objective has up to three hints, from a gentle nudge to
/// nearly the answer. After five minutes on an objective without progress the next hint shows on the watch (a
/// "HINT" tag over the wrist, a beep, a buzz); the third also lights a yellow beacon at the thing to find.
/// Progress (a new item, a drawer or door opened for the first time, a new objective) restarts the five minutes.
/// Objectives with no entry (fights, chases) get no hints. Add entries for new objectives in the builder.
/// </summary>
public class VCHints : MonoBehaviour
{
    [Serializable]
    public class Entry
    {
        [Tooltip("Objectives this entry covers: an objective matches when it starts with any of these.")]
        public string[] objectives;
        [Tooltip("Skip this entry once the player holds this item (lets one objective hint at several steps).")]
        public string unlessItem;
        [TextArea] public string[] hints;
        [Tooltip("Shown with the last hint: a yellow beacon at the thing to find.")]
        public GameObject beacon;
    }

    public static VCHints Instance { get; private set; }

    /// <summary>The hint now shown on the watch, or empty.</summary>
    public static string Current { get; private set; } = "";

    /// <summary>Set while hints should wait, for example during a fight.</summary>
    public static bool Suppressed;

    [SerializeField] private float interval = 300f;
    [SerializeField] private Entry[] entries;

    Entry active;
    int level;
    float timer;
    int itemTotal;
    bool pendingNote;

    void Awake()
    {
        Instance = this;
        Current = "";
        Suppressed = false;
        foreach (Entry e in entries) if (e.beacon != null) e.beacon.SetActive(false);
    }

    void OnEnable()
    {
        VCPlayerState.ObjectiveChanged += OnObjective;
        VCPlayerState.Changed += OnChanged;
        VCOpenable.AnyFirstOpened += OnOpened;
    }

    void OnDisable()
    {
        VCPlayerState.ObjectiveChanged -= OnObjective;
        VCPlayerState.Changed -= OnChanged;
        VCOpenable.AnyFirstOpened -= OnOpened;
    }

    void OnDestroy()
    {
        if (Instance == this) { Instance = null; Current = ""; }
    }

    void OnObjective(string _) => Restart();
    void OnOpened(VCOpenable _) => timer = 0f;

    void OnChanged()
    {
        int total = 0;
        foreach (var pair in VCPlayerState.Items) total += pair.Value;
        if (total > itemTotal) Restart();
        itemTotal = total;
    }

    /// <summary>Progress: the clock starts again and, if the step changed, the hints start from the first.</summary>
    void Restart()
    {
        timer = 0f;
        Entry next = Find();
        if (next == active) return;
        if (active != null && active.beacon != null) active.beacon.SetActive(false);
        active = next;
        level = 0;
        pendingNote = false;
        if (!string.IsNullOrEmpty(Current))
        {
            Current = "";
            if (VCWristPanel.Instance != null) VCWristPanel.Instance.ShowHint(false);
        }
    }

    Entry Find()
    {
        string objective = VCPlayerState.Objective ?? "";
        foreach (Entry e in entries)
        {
            if (!string.IsNullOrEmpty(e.unlessItem) && VCPlayerState.Count(e.unlessItem) > 0) continue;
            foreach (string o in e.objectives)
                if (!string.IsNullOrEmpty(o) && objective.StartsWith(o, StringComparison.OrdinalIgnoreCase)) return e;
        }
        return null;
    }

    void Update()
    {
        // The watch text is small: the first look at the watch after a new hint also shows it as a readable note.
        if (pendingNote && VCWristPanel.Raised && VCBriefing.Instance != null)
        {
            pendingNote = false;
            VCBriefing.Instance.ShowLead(Current, "HINT " + level + " / " + (active != null && active.hints != null ? active.hints.Length : level), 9f);
        }
        if (active == null && !string.IsNullOrEmpty(VCPlayerState.Objective)) { active = Find(); }
        if (active == null || active.hints == null || level >= active.hints.Length) return;
        if (Suppressed || VCCheckpoints.WaitingForBriefing) return;
        timer += Time.deltaTime;
        if (timer < interval) return;
        timer = 0f;
        Current = active.hints[level];
        level++;
        if (level == active.hints.Length && active.beacon != null) active.beacon.SetActive(true);
        pendingNote = true;
        if (VCWristPanel.Instance != null) VCWristPanel.Instance.ShowHint(true);
    }

    /// <summary>Test helper: shows the next hint now.</summary>
    public void ForceNext() => timer = interval;
}
