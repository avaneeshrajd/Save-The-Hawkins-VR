using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// The slingshot. Hold it in one hand; with the other, grab the pouch between the fork tips and pull back. The
/// band stretches (drawn between the tips and the pouch) and the controller buzzes harder the further you pull.
/// Let go and a pebble flies from the fork, faster the longer the pull. Uses "pebble" items. Let go of the
/// slingshot itself and it returns to the left hip.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
public class VCSlingshot : MonoBehaviour
{
    public const string Item = "weapon.slingshot";
    public const string Ammo = "pebble";

    [SerializeField] private Transform tipLeft;
    [SerializeField] private Transform tipRight;
    [Tooltip("The pouch: child of the slingshot, resting between the tips.")]
    [SerializeField] private Transform pouch;
    [SerializeField] private XRSimpleInteractable pouchGrab;
    [SerializeField] private GameObject loadedPebble;
    [SerializeField] private LineRenderer band;
    [SerializeField] private Rigidbody pebblePrefab;
    [SerializeField] private Transform hipSlot;
    [SerializeField] private float maxPull = 0.5f;
    [SerializeField] private float maxSpeed = 30f;
    [SerializeField] private int startPebbles = 10;
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip stretchClip;
    [SerializeField] private AudioClip snapClip;
    [SerializeField, TextArea] private string firstGrabNote = "";

    XRGrabInteractable grab;
    Rigidbody body;
    Transform head, puller;
    Vector3 pouchRest;
    bool holding;
    float buzz;
    Coroutine returning;
    VCReturnToSlot slotReturn;
    Collider[] ownColliders;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        body = GetComponent<Rigidbody>();
        slotReturn = GetComponent<VCReturnToSlot>();
        if (slotReturn == null) slotReturn = gameObject.AddComponent<VCReturnToSlot>();
        slotReturn.SetHome(hipSlot, ToHip);
        grab.selectEntered.AddListener(OnGrab);
        grab.selectExited.AddListener(OnRelease);
        pouchGrab.selectEntered.AddListener(a => { puller = a.interactorObject.transform; if (source != null && stretchClip != null) source.PlayOneShot(stretchClip, 0.6f); });
        pouchGrab.selectExited.AddListener(_ => Fire());
        pouchRest = pouch.localPosition;
        ownColliders = GetComponentsInChildren<Collider>(true);
        SetPouchGrabbable(false);
    }

    void Start()
    {
        var rig = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        var player = rig != null ? rig.GetComponent<CharacterController>() : null;
        if (player != null) foreach (Collider c in ownColliders) Physics.IgnoreCollision(player, c);
        if (VCPlayerState.Count(Item) > 0)
        {
            // Owned already (resumed from a checkpoint): the yellow pickup marker must not ride along.
            var owned = GetComponentInChildren<VCCollectableMarker>(true);
            if (owned != null) owned.HideNow();
            ToHip();
        }
    }

    void SetPouchGrabbable(bool on)
    {
        foreach (Collider c in pouchGrab.colliders) c.enabled = on;
        pouchGrab.enabled = on;
    }

    void OnGrab(SelectEnterEventArgs _)
    {
        holding = true;
        if (returning != null) { StopCoroutine(returning); returning = null; }
        SetPouchGrabbable(true);
        if (VCPlayerState.Count(Item) == 0)
        {
            VCPlayerState.AddItem(Item);
            VCPlayerState.AddItem(Ammo, startPebbles);
            if (!string.IsNullOrEmpty(firstGrabNote) && VCBriefing.Instance != null)
                VCBriefing.Instance.ShowLead(firstGrabNote, "SLINGSHOT", 9f);
            var marker = GetComponentInChildren<VCCollectableMarker>();
            if (marker != null) marker.Collect();
        }
    }

    void OnRelease(SelectExitEventArgs _)
    {
        holding = false;
        if (pouchGrab.isSelected) pouchGrab.interactionManager.SelectExit(pouchGrab.interactorsSelecting[0], pouchGrab);
        SetPouchGrabbable(false);
        // Straight back to the hip (Session 29: no more hanging in the air).
        slotReturn.Send(hipSlot, ToHip);
    }

    void ToHip()
    {
        if (hipSlot == null) return;
        body.isKinematic = true;
        transform.SetParent(hipSlot, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    /// <summary>How far back the pouch is pulled, 0 to 1.</summary>
    public float Pull { get; private set; }

    void Fire()
    {
        float pull = Pull;
        puller = null;
        Vector3 from = pouch.position;
        pouch.localPosition = pouchRest;
        Pull = 0f;
        if (pull >= 0.12f && VCPlayerState.Count(Ammo) <= 0) VCBriefing.Instance?.ShowLead("No Pebbles Left", "SLINGSHOT", 2.5f);
        if (pull < 0.12f || VCPlayerState.Count(Ammo) <= 0 || pebblePrefab == null) return;
        VCPlayerState.UseItem(Ammo);
        Vector3 rest = transform.TransformPoint(pouchRest);
        Vector3 dir = (rest - from).normalized;
        Rigidbody pebble = Instantiate(pebblePrefab, rest + dir * 0.05f, Quaternion.identity);
        foreach (Collider c in ownColliders) Physics.IgnoreCollision(pebble.GetComponent<Collider>(), c);
        var rig = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        var player = rig != null ? rig.GetComponent<CharacterController>() : null;
        if (player != null) Physics.IgnoreCollision(pebble.GetComponent<Collider>(), player);
        pebble.linearVelocity = dir * maxSpeed * pull;
        if (source != null && snapClip != null) source.PlayOneShot(snapClip, 0.5f + pull * 0.5f);
        VCHaptics.Pulse(0.3f + pull * 0.5f, 0.06f);
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (hipSlot != null && head != null)
        {
            // Left hip, handle down, turning with the body's facing.
            Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (flat.sqrMagnitude > 0.01f)
            {
                flat.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, flat);
                hipSlot.SetPositionAndRotation(head.position - right * 0.22f + flat * 0.05f + Vector3.down * 0.7f,
                    Quaternion.LookRotation(flat, Vector3.up) * Quaternion.Euler(-20f, 0f, 0f));
            }
        }

        if (puller != null)
        {
            // The pouch follows the pulling hand, no further than the band allows.
            Vector3 rest = transform.TransformPoint(pouchRest);
            Vector3 offset = Vector3.ClampMagnitude(puller.position - rest, maxPull);
            pouch.position = rest + offset;
            Pull = offset.magnitude / maxPull;
            buzz -= Time.deltaTime;
            if (buzz <= 0f) { VCHaptics.Pulse(0.08f + Pull * 0.35f, 0.04f); buzz = 0.05f; }
            pouch.rotation = Quaternion.LookRotation(rest - pouch.position + transform.forward * 0.001f, transform.up);
        }
        if (loadedPebble != null) loadedPebble.SetActive(holding && VCPlayerState.Count(Ammo) > 0);

        if (band != null)
        {
            band.SetPosition(0, tipLeft.position);
            band.SetPosition(1, pouch.position);
            band.SetPosition(2, tipRight.position);
        }
    }
}
