using UnityEngine;

/// <summary>
/// Milestones 33 and 34: keeps a portal (and its glow and gate visuals) shut until the player holds
/// <see cref="needCount"/> of <see cref="item"/>. Then it opens with a sound, a note and a new objective.
/// With <see cref="needCheckpoint"/> set, reaching that checkpoint opens it instead (owning the item still opens it
/// too, so an older save never loses what the player already found). Also used to hold back Act 3's finds.
/// </summary>
public class VCPortalGate : MonoBehaviour
{
    [SerializeField] private GameObject[] parts;
    [SerializeField] private string item = "anchor";
    [SerializeField] private int needCount = 3;
    [Tooltip("Above 0: opens when this checkpoint has been reached.")]
    [SerializeField] private int needCheckpoint;
    [SerializeField] private AudioSource openSound;
    [SerializeField, TextArea] private string openNote = "";
    [SerializeField, TextArea] private string openObjective = "";

    public bool Open { get; private set; }

    void OnEnable() { VCPlayerState.Changed += Check; VCCheckpoints.Reached += OnReached; }
    void OnDisable() { VCPlayerState.Changed -= Check; VCCheckpoints.Reached -= OnReached; }
    void OnReached(int _) => Check();

    bool Earned =>
        (!string.IsNullOrEmpty(item) && VCPlayerState.Count(item) >= needCount) ||
        (needCheckpoint > 0 && VCCheckpoints.Instance != null && VCCheckpoints.Instance.Last >= needCheckpoint);

    void Start()
    {
        Open = Earned;
        Set(Open);
    }

    void Check()
    {
        if (Open || !Earned) return;
        Open = true;
        Set(true);
        if (openSound != null) openSound.Play();
        if (openSound != null) VCHaptics.Pulse(0.8f, 0.4f);
        if (!string.IsNullOrEmpty(openNote) && VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(openNote, "THE WAY OPENS", 6f);
        if (!string.IsNullOrEmpty(openObjective)) VCPlayerState.SetObjective(openObjective);
    }

    void Set(bool on)
    {
        foreach (GameObject p in parts) if (p != null) p.SetActive(on);
    }
}
