using UnityEngine;

/// <summary>
/// A one-off scare tied to a door or drawer: the first time it is opened, a sound plays from a chosen spot
/// (for example the grandfather clock chiming across the house), the view may flash red and an optional note
/// shows.
/// </summary>
public class VCScare : MonoBehaviour
{
    [SerializeField] private VCOpenable trigger;
    [SerializeField] private AudioSource source;
    [SerializeField] private float delay = 0.4f;
    [SerializeField] private float flash = 0.35f;
    [SerializeField, TextArea] private string note = "";

    bool done;

    void OnEnable() { if (trigger != null) trigger.FirstOpened += Fire; }
    void OnDisable() { if (trigger != null) trigger.FirstOpened -= Fire; }

    void Fire(VCOpenable _)
    {
        if (done) return;
        done = true;
        Invoke(nameof(Play), delay);
    }

    void Play()
    {
        if (source != null) source.Play();
        if (flash > 0f && VCMemoryFlash.Instance != null) VCMemoryFlash.Instance.Flash(flash, 0.4f, false);
        VCHaptics.Pulse(0.7f, 0.25f);
        if (!string.IsNullOrEmpty(note) && VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(note, "...", 5f);
    }
}
