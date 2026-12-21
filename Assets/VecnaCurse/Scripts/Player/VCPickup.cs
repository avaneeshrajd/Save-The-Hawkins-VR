using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Milestone 18: an inventory pickup (batteries now; ammo, flares, medkits later). It bobs and turns slowly over
/// a soft glow so it can be spotted in the dark. Grabbing it adds the item to VCPlayerState (shown on the
/// watch), plays a sound, buzzes and removes the pickup.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class VCPickup : MonoBehaviour
{
    [Tooltip("Unique id; a collected pickup is saved with the checkpoint and stays gone when resuming.")]
    [SerializeField] private string id = "";
    [SerializeField] private string item = "battery";
    [SerializeField] private int amount = 1;
    [SerializeField] private Transform visual;
    [Tooltip("Yellow ground ring and light column; fades away when collected.")]
    [SerializeField] private VCCollectableMarker marker;
    [SerializeField] private AudioClip pickClip;
    [Tooltip("Optional note shown on pickup (for example a key's description).")]
    [SerializeField, TextArea] private string note = "";
    [SerializeField] private string noteTag = "FOUND";
    [Tooltip("Optional objective set on pickup.")]
    [SerializeField, TextArea] private string objective = "";
    [Tooltip("Bob and turn (off for things lying in drawers or hanging in place).")]
    [SerializeField] private bool animate = true;

    Vector3 rest;

    void Awake()
    {
        GetComponent<XRGrabInteractable>().selectEntered.AddListener(OnGrab);
        if (visual != null) rest = visual.localPosition;
        // Session 29: items stored in a cupboard, drawer or box must lie still, or they bob into the shelf.
        if (GetComponentInParent<VCOpenable>(true) != null || name.StartsWith("Loot_")) animate = false;
    }

    void Start()
    {
        // Under a lid or shelf (toy chest, cupboard): lie still too.
        if (animate && Physics.Raycast(transform.position + Vector3.up * 0.06f, Vector3.up, 0.8f, ~0, QueryTriggerInteraction.Ignore)) animate = false;
        if (!string.IsNullOrEmpty(id) && VCPlayerState.Count("got." + id) > 0)
        {
            if (marker != null) marker.HideNow();
            Destroy(gameObject);
        }
    }

    void Update()
    {
        if (visual == null) return;
        // The item itself also waits for the opening case file to close.
        bool show = !VCCheckpoints.WaitingForBriefing;
        if (visual.gameObject.activeSelf != show) visual.gameObject.SetActive(show);
        if (!animate) return;
        visual.localPosition = rest + Vector3.up * (0.02f * Mathf.Sin(Time.time * 2f));
        visual.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        VCPlayerState.AddItem(item, amount);
        if (!string.IsNullOrEmpty(id)) VCPlayerState.AddItem("got." + id);
        if (pickClip != null) AudioSource.PlayClipAtPoint(pickClip, transform.position, 0.8f);
        VCHaptics.Pulse(0.4f, 0.08f);
        if (!string.IsNullOrEmpty(note) && VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(note, noteTag, 6f);
        if (!string.IsNullOrEmpty(objective)) VCPlayerState.SetObjective(objective);
        // Let the interactor finish selecting before the object goes away.
        if (marker != null) marker.Collect();
        gameObject.SetActive(false);
        Destroy(gameObject, 0.1f);
    }
}
