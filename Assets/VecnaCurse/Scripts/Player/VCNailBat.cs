using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// The nail bat. Hold it by the handle and swing: damage comes from how fast the barrel is moving when it
/// connects (a slow tap does nothing, a full swing hits hard). Hits shake the controller, crack and splinter,
/// and push loose objects. Let go and it hangs on the player's back; reach over the right shoulder to draw it.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
public class VCNailBat : MonoBehaviour
{
    [Tooltip("Point at the end of the barrel; its speed decides the damage.")]
    [SerializeField] private Transform tip;
    [Tooltip("Back slot the bat hangs in when let go (child of the XR Origin, placed by this script).")]
    [SerializeField] private Transform backSlot;
    [SerializeField] private float minSpeed = 1.8f;
    [SerializeField] private float fullSpeed = 7f;
    [SerializeField] private Vector2 damage = new Vector2(8f, 40f);
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip hitClip;
    [SerializeField] private AudioClip thudClip;
    [SerializeField] private AudioClip swingClip;
    [SerializeField] private ParticleSystem sparks;
    [SerializeField, TextArea] private string firstGrabNote = "";

    public const string Item = "weapon.bat";

    /// <summary>The barrel's speed this frame, in metres per second.</summary>
    public float TipSpeed { get; private set; }

    XRGrabInteractable grab;
    Rigidbody body;
    Transform head;
    Vector3 lastTip, tipVelocity;
    bool holding;
    float swingCooldown;
    Coroutine returning;
    VCReturnToSlot slotReturn;
    readonly Dictionary<Object, float> lastHit = new Dictionary<Object, float>();

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        body = GetComponent<Rigidbody>();
        slotReturn = GetComponent<VCReturnToSlot>();
        if (slotReturn == null) slotReturn = gameObject.AddComponent<VCReturnToSlot>();
        slotReturn.SetHome(backSlot, ToBack);
        grab.selectEntered.AddListener(OnGrab);
        grab.selectExited.AddListener(OnRelease);
    }

    void Start()
    {
        // Hanging on the back, the bat sits inside the player's capsule: never let the two push each other.
        var rig = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        var player = rig != null ? rig.GetComponent<CharacterController>() : null;
        if (player != null)
            foreach (Collider c in GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(player, c);
        if (VCPlayerState.Count(Item) > 0)
        {
            // Owned already (resumed from a checkpoint): the yellow pickup marker must not ride along.
            var owned = GetComponentInChildren<VCCollectableMarker>(true);
            if (owned != null) owned.HideNow();
            ToBack();
        }
    }

    void OnGrab(SelectEnterEventArgs _)
    {
        holding = true;
        if (returning != null) { StopCoroutine(returning); returning = null; }
        lastTip = tip.position;
        if (VCPlayerState.Count(Item) == 0)
        {
            VCPlayerState.AddItem(Item);
            if (!string.IsNullOrEmpty(firstGrabNote) && VCBriefing.Instance != null)
                VCBriefing.Instance.ShowLead(firstGrabNote, "NAIL BAT", 8f);
            var marker = GetComponentInChildren<VCCollectableMarker>();
            if (marker != null) marker.Collect();
        }
    }

    void OnRelease(SelectExitEventArgs _)
    {
        holding = false;
        // Straight back to the back slot (Session 29: no more hanging in the air).
        slotReturn.Send(backSlot, ToBack);
    }

    void ToBack()
    {
        if (backSlot == null) return;
        body.isKinematic = true;
        transform.SetParent(backSlot, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (backSlot != null && head != null)
        {
            // Over the right shoulder, handle up, turning with the body's facing.
            Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (flat.sqrMagnitude > 0.01f)
            {
                flat.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, flat);
                backSlot.SetPositionAndRotation(
                    head.position + right * 0.16f - flat * 0.2f + Vector3.down * 0.55f,
                    Quaternion.LookRotation(Vector3.down * 0.9f - flat * 0.15f + right * 0.25f, -flat));
            }
        }

        if (tip == null) return;
        float dt = Mathf.Max(Time.deltaTime, 1e-4f);
        tipVelocity = Vector3.Lerp(tipVelocity, (tip.position - lastTip) / dt, 0.6f);
        lastTip = tip.position;
        TipSpeed = holding ? tipVelocity.magnitude : 0f;
        swingCooldown -= Time.deltaTime;
        if (holding && TipSpeed > 4.5f && swingCooldown <= 0f && source != null && swingClip != null)
        {
            source.PlayOneShot(swingClip, Mathf.InverseLerp(4.5f, 9f, TipSpeed) * 0.5f + 0.15f);
            swingCooldown = 0.5f;
        }
    }

    void OnTriggerStay(Collider other) => TryHit(other);
    void OnTriggerEnter(Collider other) => TryHit(other);

    void TryHit(Collider other)
    {
        if (!holding || other.isTrigger || TipSpeed < minSpeed) return;
        if (other.attachedRigidbody == body) return;
        // The player's own body and hands never count.
        if (other.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>() != null) return;

        var target = other.GetComponentInParent<VCDamageable>();
        Object key = target != null ? (Object)target : other;
        if (lastHit.TryGetValue(key, out float when) && Time.time - when < 0.4f) return;
        lastHit[key] = Time.time;

        Vector3 point = other.ClosestPoint(tip.position);
        Vector3 dir = tipVelocity.normalized;
        float k = Mathf.InverseLerp(minSpeed, fullSpeed, TipSpeed);
        if (target != null) target.TakeHit(Mathf.Lerp(damage.x, damage.y, k), point, dir);
        Rigidbody rb = other.attachedRigidbody;
        if (rb != null && !rb.isKinematic) rb.AddForceAtPosition(dir * Mathf.Lerp(1f, 6f, k), point, ForceMode.Impulse);

        if (source != null)
        {
            AudioClip clip = target != null ? hitClip : thudClip;
            if (clip != null) { source.pitch = Random.Range(0.9f, 1.1f); source.PlayOneShot(clip, Mathf.Lerp(0.5f, 1f, k)); }
        }
        if (sparks != null && target != null)
        {
            sparks.transform.position = point;
            sparks.Emit(Mathf.RoundToInt(Mathf.Lerp(4f, 14f, k)));
        }
        VCHaptics.Pulse(Mathf.Lerp(0.35f, 1f, k), Mathf.Lerp(0.05f, 0.14f, k));
    }
}
