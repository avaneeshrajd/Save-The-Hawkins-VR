using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Milestone 30 (Act 1): the friend's walkie-talkie on the porch. Picking it up plays a crackly message that
/// cuts off mid-sentence, then the walkie clips onto the player and keeps hissing static that grows louder the
/// closer the player gets to <see cref="beacon"/> (the Creel House), so the static leads the way. The static stops
/// once the beacon checkpoint is reached.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class VCWalkie : MonoBehaviour
{
    public const string Item = "walkie";

    [SerializeField] private Transform visual;
    [SerializeField] private VCCollectableMarker marker;
    [SerializeField] private AudioSource staticLoop;
    [SerializeField] private AudioSource clicks;
    [SerializeField] private AudioClip keyClip, burstClip;
    [SerializeField] private Transform beacon;
    [SerializeField] private float farDistance = 110f;
    [SerializeField] private int stopAtCheckpoint = 3;
    [SerializeField, TextArea] private string[] lines =
    {
        "\"...hello? Is anybody on this channel? It's me. Over.\"",
        "\"The old Creel place, at the end of the street. The clock in there won't stop ticking. I can hear it from my room.\"",
        "\"If you find this, come to the house. Don't go in alone. It's not... it's not empty, there's something in the—\"",
    };
    [SerializeField, TextArea] private string objective = "Follow the walkie static toward the old house.";

    bool beaconOn;
    Transform head;

    void Awake()
    {
        GetComponent<XRGrabInteractable>().selectEntered.AddListener(_ => PickUp());
        if (staticLoop != null) staticLoop.volume = 0f;
    }

    void OnEnable() => VCCheckpoints.Reached += OnReached;
    void OnDisable() => VCCheckpoints.Reached -= OnReached;

    void Start()
    {
        if (VCPlayerState.Count(Item) == 0) return;
        // Resumed after finding it: no walkie on the porch; the static only runs until the beacon ring.
        Hide();
        int saved = VCCheckpoints.Instance != null ? PlayerPrefs.GetInt("VC_Ch1_Checkpoint", 0) : 0;
        if (saved < stopAtCheckpoint) StartBeacon();
    }

    void PickUp()
    {
        if (VCPlayerState.Count(Item) > 0) return;
        VCPlayerState.AddItem(Item);
        if (marker != null) marker.Collect();
        Hide(); // it clips onto the player straight away; the message plays from there
        StartCoroutine(Message());
    }

    IEnumerator Message()
    {
        if (clicks != null && keyClip != null) clicks.PlayOneShot(keyClip, 1f);
        for (int i = 0; i < lines.Length; i++)
        {
            if (VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(lines[i], "WALKIE", i == lines.Length - 1 ? 4.5f : 5.5f);
            if (clicks != null && burstClip != null) clicks.PlayOneShot(burstClip, 0.5f);
            yield return new WaitForSeconds(i == lines.Length - 1 ? 3.6f : 5.8f);
        }
        // Cut off mid-sentence: dead air, then a harsh burst.
        if (clicks != null) clicks.Stop();
        yield return new WaitForSeconds(1.6f);
        if (clicks != null && burstClip != null) clicks.PlayOneShot(burstClip, 1f);
        VCHaptics.Pulse(0.7f, 0.2f);
        VCPlayerState.SetObjective(objective);
        StartBeacon();
    }

    void Hide()
    {
        if (visual != null) visual.gameObject.SetActive(false);
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        var grab = GetComponent<XRGrabInteractable>();
        if (grab.isSelected && grab.interactionManager != null) grab.interactionManager.CancelInteractableSelection((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)grab);
        grab.enabled = false;
        if (marker != null) marker.HideNow();
    }

    void StartBeacon()
    {
        // Already past the house: no static to follow.
        if (PlayerPrefs.GetInt("VC_Ch1_Checkpoint", 0) >= stopAtCheckpoint) return;
        beaconOn = true;
        if (staticLoop != null && !staticLoop.isPlaying) staticLoop.Play();
    }

    void OnReached(int n)
    {
        if (n < stopAtCheckpoint) return;
        beaconOn = false;
        if (staticLoop != null) staticLoop.Stop();
    }

    void Update()
    {
        if (!beaconOn || staticLoop == null || beacon == null) return;
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (head == null) return;
        // Static follows the player (2D) and swells near the house; a little louder when facing it.
        float d = Vector3.Distance(head.position, beacon.position);
        float near = 1f - Mathf.Clamp01(d / farDistance);
        float facing = Mathf.Clamp01(Vector3.Dot(head.forward, (beacon.position - head.position).normalized));
        staticLoop.volume = Mathf.Lerp(staticLoop.volume, 0.05f + 0.35f * near * near + 0.12f * facing, Time.deltaTime * 2f);
    }
}
