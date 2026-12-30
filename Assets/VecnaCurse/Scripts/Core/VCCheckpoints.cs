using System;
using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;

/// <summary>
/// Milestone 15: chapter checkpoints. Holds the chapter's checkpoint rings in order, shows only the next
/// one, saves the last ring reached (PlayerPrefs "VC_Ch{n}_Checkpoint"), puts the player back at it when
/// the chapter is reloaded, and runs the death sequence: red flash, fade to black, respawn at the last
/// checkpoint, fade back in. Reaching the final ring completes the chapter and opens the next one.
/// </summary>
public class VCCheckpoints : MonoBehaviour
{
    public static VCCheckpoints Instance { get; private set; }

    /// <summary>Raised with the checkpoint number (1-based) when a ring is reached.</summary>
    public static event Action<int> Reached;
    /// <summary>Raised after a respawn, with the checkpoint the player returned to (0 = chapter start).</summary>
    public static event Action<int> Respawned;

    [SerializeField] private int chapter = 1;
    [SerializeField] private VCCheckpointRing[] rings = new VCCheckpointRing[0];
    [Tooltip("Rings the finished chapter will have. The chapter only completes at this count, so a scene with only some rings placed never unlocks the next chapter by mistake.")]
    [SerializeField] private int plannedRings = 10;

    /// <summary>Checkpoints the whole chapter will have (Milestone 29 unlocks Push at 60% of these).</summary>
    public int PlannedRings => plannedRings;
    [Tooltip("Objective shown after the last placed ring while the chapter still has rings to come.")]
    [SerializeField, TextArea] private string pendingObjective = "Go inside the Creel House.";
    [Tooltip("Where the player stands at the very start of the chapter (used for a death before the first ring).")]
    [SerializeField] private Transform chapterStart;
    [SerializeField] private AudioSource effects;
    [SerializeField] private AudioClip reachClip;
    [SerializeField] private AudioClip deathClip;

    int last;
    bool dying;

    public int Chapter => chapter;
    public int Last => last;
    public int Count => rings.Length;
    /// <summary>True when the chapter was loaded with saved progress (the welcome sequence is skipped).</summary>
    public static bool Resuming { get; private set; }

    string Key => $"VC_Ch{chapter}_Checkpoint";
    string StateKey => $"VC_Ch{chapter}_State";

    void Awake()
    {
        Instance = this;
        VCPlayerState.Reset();
        last = Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, rings.Length);
        Resuming = last > 0;
        if (Resuming) VCPlayerState.Load(PlayerPrefs.GetString(StateKey, ""));
        for (int i = 0; i < rings.Length; i++) rings[i].Init(this, i + 1);
        // New game: no ring shows until the player closes the opening case file (like the street lights
        // waiting for night). A resumed game skips the briefing, so its ring shows at once.
        waitingForBriefing = !Resuming && FindAnyObjectByType<VCBriefing>(FindObjectsInactive.Include) != null;
        if (waitingForBriefing) VCBriefing.CaseFileClosed += OnCaseFileClosed;
        Refresh();
    }

    bool waitingForBriefing;

    /// <summary>True on a new game until the opening case file is closed; rings, collectables and their
    /// yellow markers stay hidden until then.</summary>
    public static bool WaitingForBriefing => Instance != null && Instance.waitingForBriefing;

    void OnCaseFileClosed()
    {
        VCBriefing.CaseFileClosed -= OnCaseFileClosed;
        waitingForBriefing = false;
        Refresh();
    }

    IEnumerator Start()
    {
        if (!Resuming) yield break;
        yield return null; // let the rig settle before moving it
        MovePlayerTo(last);
    }

    void OnDestroy()
    {
        VCBriefing.CaseFileClosed -= OnCaseFileClosed;
        if (Instance == this) Instance = null;
    }

    /// <summary>Called by a ring when the player walks into it.</summary>
    public void Reach(int number)
    {
        if (number != last + 1) return;
        last = number;
        PlayerPrefs.SetInt(Key, last);
        PlayerPrefs.SetString(StateKey, VCPlayerState.Save());
        PlayerPrefs.Save();
        if (effects != null && reachClip != null) effects.PlayOneShot(reachClip);
        VCHaptics.Pulse(0.5f, 0.15f);
        Refresh();
        Reached?.Invoke(number);
        if (VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(rings[number - 1].LeadOnReach);
        if (last >= rings.Length && last >= plannedRings)
        {
            VCChapterProgress.Complete(chapter);
            PlayerPrefs.DeleteKey(Key); // a finished chapter starts fresh next time
            PlayerPrefs.DeleteKey(StateKey);
        }
    }

    /// <summary>Kills the player: red flash, black, back to the last checkpoint, fade in.</summary>
    public void Die()
    {
        if (!dying) StartCoroutine(DeathRoutine());
    }

    [ContextMenu("Test: die now")]
    void TestDie() => Die();

    [ContextMenu("Test: clear saved checkpoint")]
    void TestClear() { PlayerPrefs.DeleteKey(Key); PlayerPrefs.DeleteKey(StateKey); last = 0; Refresh(); }

    IEnumerator DeathRoutine()
    {
        dying = true;
        VCScreenFader fader = VCScreenFader.Instance;
        if (effects != null && deathClip != null) effects.PlayOneShot(deathClip);
        VCHaptics.Pulse(1f, 0.4f);
        if (fader != null)
        {
            fader.SetColour(new Color(0.45f, 0f, 0f));
            yield return fader.FadeTo(0.85f, 0.25f);
            yield return new WaitForSeconds(0.35f);
            fader.SetColour(Color.black);
            fader.SetAlpha(1f);
        }
        yield return new WaitForSeconds(1.2f);
        MovePlayerTo(last);
        VCPlayerState.SetHealth(VCPlayerState.MaxHealth);
        Respawned?.Invoke(last);
        yield return new WaitForSeconds(0.4f);
        if (fader != null) yield return fader.FadeTo(0f, 1.2f);
        dying = false;
    }

    void MovePlayerTo(int number)
    {
        Transform spot = number > 0 ? rings[number - 1].Respawn : chapterStart;
        var origin = FindFirstObjectByType<XROrigin>();
        if (origin != null && spot != null) VCDoorPortal.MoveRig(origin, spot.position, spot.eulerAngles.y);
    }

    // Only the next ring is shown; earlier ones are hidden.
    void Refresh()
    {
        for (int i = 0; i < rings.Length; i++) rings[i].SetState(i == last && !waitingForBriefing);
        VCPlayerState.SetObjective(last < rings.Length ? rings[last].Objective : last >= plannedRings ? "Chapter complete" : pendingObjective);
    }
}
