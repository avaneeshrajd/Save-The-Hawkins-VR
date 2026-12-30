using UnityEngine;

/// <summary>
/// Milestones 33 and 34: keeps a portal (and its glow and gate visuals) shut until the player holds
/// <see cref="needCount"/> of <see cref="item"/>. Then it opens with a sound, a note and a new objective.
/// </summary>
public class VCPortalGate : MonoBehaviour
{
    [SerializeField] private GameObject[] parts;
    [SerializeField] private string item = "anchor";
    [SerializeField] private int needCount = 3;
    [SerializeField] private AudioSource openSound;
    [SerializeField, TextArea] private string openNote = "";
    [SerializeField, TextArea] private string openObjective = "";

    public bool Open { get; private set; }

    void OnEnable() => VCPlayerState.Changed += Check;
    void OnDisable() => VCPlayerState.Changed -= Check;

    void Start()
    {
        Open = VCPlayerState.Count(item) >= needCount;
        Set(Open);
    }

    void Check()
    {
        if (Open || VCPlayerState.Count(item) < needCount) return;
        Open = true;
        Set(true);
        if (openSound != null) openSound.Play();
        VCHaptics.Pulse(0.8f, 0.4f);
        if (!string.IsNullOrEmpty(openNote) && VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(openNote, "THE WAY OPENS", 6f);
        if (!string.IsNullOrEmpty(openObjective)) VCPlayerState.SetObjective(openObjective);
    }

    void Set(bool on)
    {
        foreach (GameObject p in parts) if (p != null) p.SetActive(on);
    }
}
