using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// The locked basement door in the Creel House hall. Red light leaks through the gaps around it and throbs
/// like a heartbeat, brighter as the player comes close. Grabbing it while locked rattles it, buzzes the
/// controllers, shows a "LOCKED" note and sets the objective. The door portal behind it stays off until
/// <see cref="Unlock"/> (the key, Act 2 milestone B), which swings the door open.
/// </summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public class VCLockedDoor : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Transform leaf;
    [SerializeField] private Renderer[] leaks;
    [SerializeField] private Light glow;
    [SerializeField] private Behaviour portal;
    [SerializeField] private Collider blocker;
    [SerializeField] private AudioSource hum;
    [SerializeField] private AudioSource rattleSource;
    [SerializeField] private AudioClip rattleClip;
    [SerializeField] private string keyItem = "key.basement";
    [SerializeField] private string wrongKeyItem = "key.old";
    [SerializeField] private AudioClip unlockClip;
    [SerializeField, TextArea] private string unlockedObjective = "Go down into the basement.";
    [SerializeField] private Color colour = new Color(1f, 0.08f, 0.05f);
    [SerializeField, TextArea] private string lockedNote = "Something is keeping time behind this door.\nFind the key.";
    [SerializeField, TextArea] private string lockedObjective = "The basement door is locked. Search the house for the key.";
    [Tooltip("Optional: an item also needed before the key turns (for example memory.4). Empty means only the key.")]
    [SerializeField] private string requireItem = "";
    [SerializeField, TextArea] private string requireNote = "";
    [SerializeField, TextArea] private string requireObjective = "";

    /// <summary>Raised when the key is right but <see cref="requireItem"/> is still missing.</summary>
    public static event System.Action Held;

    MaterialPropertyBlock block;
    Transform head;
    float rattle, flare, open;
    bool unlocked, warned;
    Quaternion leafClosed;

    public bool Unlocked => unlocked;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        if (leaf != null) leafClosed = leaf.localRotation;
        GetComponent<XRSimpleInteractable>().selectEntered.AddListener(_ => TryOpen());
        if (portal != null) portal.enabled = false;
        foreach (Collider c in portal != null ? portal.GetComponents<Collider>() : new Collider[0]) c.enabled = false;
    }

    void Start()
    {
        if (VCPlayerState.Count("door.basement") > 0) { Unlock(); open = 1f; }
    }

    void TryOpen()
    {
        if (unlocked) return;
        if (VCPlayerState.Count(keyItem) > 0 && !string.IsNullOrEmpty(requireItem) && VCPlayerState.Count(requireItem) == 0)
        {
            rattle = 0.6f;
            flare = 1.2f;
            if (rattleSource != null && rattleClip != null) rattleSource.PlayOneShot(rattleClip);
            VCHaptics.Pulse(0.8f, 0.3f);
            if (!string.IsNullOrEmpty(requireNote) && VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(requireNote, "IT WON'T GIVE", 6f);
            if (!string.IsNullOrEmpty(requireObjective)) VCPlayerState.SetObjective(requireObjective);
            Held?.Invoke();
            return;
        }
        if (VCPlayerState.Count(keyItem) > 0)
        {
            VCPlayerState.UseItem(keyItem);
            if (rattleSource != null && unlockClip != null) rattleSource.PlayOneShot(unlockClip);
            VCHaptics.Pulse(0.9f, 0.3f);
            if (VCBriefing.Instance != null) VCBriefing.Instance.ShowLead("The key turns. The ticking stops.", "UNLOCKED", 4f);
            VCPlayerState.SetObjective(unlockedObjective);
            Unlock();
            return;
        }
        if (VCPlayerState.Count(wrongKeyItem) > 0)
        {
            rattle = 0.3f;
            if (rattleSource != null && rattleClip != null) rattleSource.PlayOneShot(rattleClip);
            VCHaptics.Pulse(0.5f, 0.15f);
            if (VCBriefing.Instance != null) VCBriefing.Instance.ShowLead("The old iron key doesn't fit this lock.", "WRONG KEY", 4f);
            return;
        }
        rattle = 0.5f;
        flare = 1f;
        if (rattleSource != null && rattleClip != null) rattleSource.PlayOneShot(rattleClip);
        VCHaptics.Pulse(0.8f, 0.25f);
        if (VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(lockedNote, "LOCKED");
        if (!warned && !VCPlayerState.Objective.Contains("key"))
        {
            warned = true;
            VCPlayerState.SetObjective(lockedObjective);
        }
    }

    /// <summary>Unlocks and swings the door open; the portal behind it switches on.</summary>
    public void Unlock()
    {
        if (unlocked) return;
        unlocked = true;
        if (VCPlayerState.Count("door.basement") == 0) VCPlayerState.AddItem("door.basement");
        flare = 1.5f;
        if (blocker != null) blocker.enabled = false;
        // The grab box fills the doorway; once open, nothing here is grabbed any more and the way down is clear.
        foreach (Collider c in GetComponents<Collider>()) c.enabled = false;
        if (portal != null)
        {
            portal.enabled = true;
            foreach (Collider c in portal.GetComponents<Collider>()) c.enabled = true;
        }
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        float near = head == null ? 0f : Mathf.InverseLerp(9f, 1.5f, Vector3.Distance(head.position, transform.position));
        // Heartbeat: two quick beats, then rest.
        float t = Mathf.Repeat(Time.time, 1.4f);
        float beat = Mathf.Exp(-t * 9f) + 0.7f * Mathf.Exp(-Mathf.Max(0f, t - 0.28f) * 9f) * (t > 0.28f ? 1f : 0f);
        flare = Mathf.MoveTowards(flare, 0f, Time.deltaTime * 1.2f);
        float k = (0.35f + 0.65f * beat) * (0.5f + 0.5f * near) + flare;

        Color c = colour * k * 2f;
        c.a = Mathf.Clamp01(k);
        block.SetColor(BaseColorId, c);
        foreach (Renderer r in leaks) if (r != null) r.SetPropertyBlock(block);
        if (glow != null) glow.intensity = 0.5f + 1.5f * k;
        if (hum != null) hum.volume = 0.15f + 0.35f * near;

        if (leaf == null) return;
        if (unlocked) open = Mathf.MoveTowards(open, 1f, Time.deltaTime * 0.7f);
        float shake = 0f;
        if (rattle > 0f) { rattle -= Time.deltaTime; shake = Mathf.Sin(Time.time * 60f) * rattle * 3f; }
        leaf.localRotation = leafClosed * Quaternion.Euler(0f, -100f * Mathf.SmoothStep(0f, 1f, open) + shake, 0f);
    }
}
