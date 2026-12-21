using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// The 1895 Nagant revolver: seven chambers, loaded through a side gate one round at a time.
/// Trigger: the hammer falls, the cylinder turns, and a hitscan shot does <see cref="damage"/> to any
/// <see cref="VCDamageable"/> (with flash, bang, kick and a very loud noise). The secondary button (B or Y on the
/// holding hand) opens or closes the loading gate; opening drops the spent cases. With the gate open, push a
/// round from the belly pouch into the gate to load it. Let go of the gun and it returns to its chest holster.
/// The loaded count is saved as the "revolver.loaded" item.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
public class VCRevolver : MonoBehaviour
{
    public const string Item = "weapon.revolver";
    public const string Loaded = "revolver.loaded";
    public const int Chambers = 6; // owner: six rounds per load (Session 29)

    [SerializeField] private Transform model;
    [SerializeField] private Transform muzzle;
    [SerializeField] private Transform gate;
    [SerializeField] private Transform cylinder;
    [SerializeField] private Transform hammer;
    [SerializeField] private Transform trigger;
    [SerializeField] private Transform gateFlap;
    [SerializeField] private Transform holster;
    [SerializeField] private Light flashLight;
    [SerializeField] private Renderer flash;
    [SerializeField] private ParticleSystem impactDust;
    [SerializeField] private Material holeMaterial;
    [SerializeField] private GameObject casePrefab;
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip bangClip;
    [SerializeField] private AudioClip dryClip;
    [SerializeField] private AudioClip gateClip;
    [SerializeField] private AudioClip loadClip;
    [SerializeField] private float damage = 50f;
    [SerializeField] private float range = 60f;
    [SerializeField] private int startLoaded = 4;
    [SerializeField, TextArea] private string firstGrabNote = "";

    public bool GateOpen { get; private set; }
    public int LoadedCount => VCPlayerState.Count(Loaded);

    XRGrabInteractable grab;
    Rigidbody body;
    Transform head;
    InputAction rightButton, leftButton;
    Quaternion cylinderHome, hammerHome, triggerHome, flapHome, modelHome;
    float cylinderAngle, kick, hammerBack;
    int spentInCylinder;
    Coroutine returning;
    VCReturnToSlot slotReturn;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        body = GetComponent<Rigidbody>();
        slotReturn = GetComponent<VCReturnToSlot>();
        if (slotReturn == null) slotReturn = gameObject.AddComponent<VCReturnToSlot>();
        slotReturn.SetHome(holster, ToHolster);
        grab.selectEntered.AddListener(OnGrab);
        grab.selectExited.AddListener(OnRelease);
        grab.activated.AddListener(_ => Fire());
        cylinderHome = cylinder.localRotation;
        hammerHome = hammer.localRotation;
        triggerHome = trigger.localRotation;
        flapHome = gateFlap.localRotation;
        modelHome = model.localRotation;
        rightButton = new InputAction("RevolverGateRight", InputActionType.Button, "<XRController>{RightHand}/secondaryButton");
        leftButton = new InputAction("RevolverGateLeft", InputActionType.Button, "<XRController>{LeftHand}/secondaryButton");
        // SetActive, not Renderer.enabled: the side-on flash quad is a child of this one and must hide too.
        flash.gameObject.SetActive(false);
        flashLight.enabled = false;
    }

    void OnEnable() { rightButton.Enable(); leftButton.Enable(); }
    void OnDisable() { rightButton.Disable(); leftButton.Disable(); }
    void OnDestroy() { rightButton.Dispose(); leftButton.Dispose(); }

    void Start()
    {
        var rig = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        var player = rig != null ? rig.GetComponent<CharacterController>() : null;
        if (player != null) foreach (Collider c in GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(player, c);
        if (VCPlayerState.Count(Item) > 0)
        {
            // Owned already (resumed from a checkpoint): the yellow pickup marker must not ride along.
            var owned = GetComponentInChildren<VCCollectableMarker>(true);
            if (owned != null) owned.HideNow();
            ToHolster();
        }
    }

    void OnGrab(SelectEnterEventArgs _)
    {
        if (returning != null) { StopCoroutine(returning); returning = null; }
        if (VCPlayerState.Count(Item) > 0) return;
        VCPlayerState.AddItem(Item);
        VCPlayerState.AddItem(Loaded, startLoaded);
        if (!string.IsNullOrEmpty(firstGrabNote) && VCBriefing.Instance != null)
            VCBriefing.Instance.ShowLead(firstGrabNote, "REVOLVER", 10f);
        var marker = GetComponentInChildren<VCCollectableMarker>();
        if (marker != null) marker.Collect();
    }

    void OnRelease(SelectExitEventArgs _)
    {
        // Straight back to the chest holster (Session 29: no more hanging in the air).
        slotReturn.Send(holster, ToHolster);
    }

    void ToHolster()
    {
        if (GateOpen) SetGate(false);
        if (holster == null) return;
        body.isKinematic = true;
        transform.SetParent(holster, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public void Fire()
    {
        if (!grab.isSelected) return;
        // Session 29: empty cylinder reloads itself from the ammo the player carries.
        if (!GateOpen && LoadedCount <= 0) AutoReload();
        if (GateOpen || LoadedCount <= 0)
        {
            if (!GateOpen && VCPlayerState.Count(VCRound.Item) <= 0) VCBriefing.Instance?.ShowLead("No Ammo Left", "REVOLVER", 2.5f);
            if (source != null && dryClip != null) source.PlayOneShot(dryClip, 0.8f);
            hammerBack = 1f;
            Turn();
            VCHaptics.Pulse(0.1f, 0.03f);
            return;
        }
        VCPlayerState.UseItem(Loaded);
        spentInCylinder++;
        if (LoadedCount <= 0) AutoReload();
        Turn();
        hammerBack = 1f;
        kick = 1f;
        StartCoroutine(Flash());
        if (source != null && bangClip != null) { source.pitch = Random.Range(0.95f, 1.05f); source.PlayOneShot(bangClip, 1f); }
        VCHaptics.Pulse(1f, 0.12f);
        VCNoise.Make(muzzle.position, 30f);

        if (Physics.Raycast(muzzle.position, muzzle.forward, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
        {
            var target = hit.collider.GetComponentInParent<VCDamageable>();
            if (target != null) target.TakeHit(damage, hit.point, muzzle.forward);
            if (hit.rigidbody != null && !hit.rigidbody.isKinematic) hit.rigidbody.AddForceAtPosition(muzzle.forward * 4f, hit.point, ForceMode.Impulse);
            if (impactDust != null)
            {
                impactDust.transform.SetPositionAndRotation(hit.point, Quaternion.LookRotation(hit.normal));
                impactDust.Emit(12);
            }
            if (target == null && hit.rigidbody == null && holeMaterial != null) Hole(hit);
        }
    }

    void Turn() => cylinderAngle += 360f / Chambers;

    void Hole(RaycastHit hit)
    {
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(quad.GetComponent<Collider>());
        quad.name = "BulletHole";
        quad.transform.SetPositionAndRotation(hit.point + hit.normal * 0.003f, Quaternion.LookRotation(-hit.normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
        quad.transform.localScale = Vector3.one * 0.035f;
        var r = quad.GetComponent<Renderer>();
        r.sharedMaterial = holeMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(quad, 30f);
    }

    IEnumerator Flash()
    {
        flash.enabled = true;
        flash.gameObject.SetActive(true);
        flashLight.enabled = true;
        flash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        yield return new WaitForSeconds(0.05f);
        flash.gameObject.SetActive(false);
        yield return new WaitForSeconds(0.03f);
        flashLight.enabled = false;
    }

    /// <summary>Fills the cylinder from carried ammo (spent cases are cleared); the gate stays shut.</summary>
    void AutoReload()
    {
        int n = Mathf.Min(Chambers, VCPlayerState.Count(VCRound.Item));
        if (n <= 0) return;
        for (int i = 0; i < n; i++) VCPlayerState.UseItem(VCRound.Item);
        VCPlayerState.AddItem(Loaded, n);
        spentInCylinder = 0;
        if (source != null && loadClip != null) source.PlayOneShot(loadClip, 0.9f);
        VCHaptics.Pulse(0.4f, 0.08f);
    }

    public void ToggleGate() => SetGate(!GateOpen);

    void SetGate(bool open)
    {
        GateOpen = open;
        if (source != null && gateClip != null) source.PlayOneShot(gateClip, 0.7f);
        VCHaptics.Pulse(0.15f, 0.03f);
        if (!open || casePrefab == null) return;
        // Spent cases drop out of the gate.
        for (int i = 0; i < spentInCylinder; i++)
        {
            GameObject c = Instantiate(casePrefab, gate.position + Random.insideUnitSphere * 0.01f, Random.rotation);
            var rb = c.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = (transform.right * 0.6f + Vector3.down * 0.3f + Random.insideUnitSphere * 0.3f);
            Destroy(c, 6f);
        }
        spentInCylinder = 0;
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (holster != null && head != null)
        {
            // Right side of the chest, barrel down.
            Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (flat.sqrMagnitude > 0.01f)
            {
                flat.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, flat);
                holster.SetPositionAndRotation(head.position + right * 0.16f + flat * 0.1f + Vector3.down * 0.42f,
                    Quaternion.LookRotation(Vector3.down, flat));
            }
        }

        if (grab.isSelected)
        {
            var hand = grab.firstInteractorSelecting as XRBaseInteractor;
            InputAction button = hand != null && hand.handedness == InteractorHandedness.Left ? leftButton : rightButton;
            if (button.WasPressedThisFrame()) ToggleGate();
        }

        // Loading: a held round pushed into the open gate.
        if (GateOpen && LoadedCount + spentInCylinder < Chambers)
        {
            foreach (VCRound round in VCRound.Held)
            {
                if (round == null || (round.transform.position - gate.position).sqrMagnitude > 0.06f * 0.06f) continue;
                round.Consume();
                VCPlayerState.AddItem(Loaded);
                Turn();
                if (source != null && loadClip != null) source.PlayOneShot(loadClip, 0.8f);
                VCHaptics.Pulse(0.25f, 0.04f);
                break;
            }
        }

        // Moving parts.
        hammerBack = Mathf.MoveTowards(hammerBack, 0f, Time.deltaTime * 8f);
        kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 6f);
        float spin = Mathf.Repeat(cylinderAngle, 360f);
        cylinder.localRotation = Quaternion.Slerp(cylinder.localRotation, cylinderHome * Quaternion.AngleAxis(spin, Vector3.forward), Time.deltaTime * 25f);
        hammer.localRotation = hammerHome * Quaternion.AngleAxis(-25f * hammerBack, Vector3.right);
        trigger.localRotation = triggerHome * Quaternion.AngleAxis(15f * hammerBack, Vector3.right);
        gateFlap.localRotation = Quaternion.Slerp(gateFlap.localRotation, flapHome * Quaternion.AngleAxis(GateOpen ? -75f : 0f, Vector3.forward), Time.deltaTime * 20f);
        model.localRotation = modelHome * Quaternion.Euler(-14f * kick * kick, 0f, 0f);
    }
}
