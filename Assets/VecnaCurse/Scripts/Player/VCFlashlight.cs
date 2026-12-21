using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Milestone 18: the flashlight. Grab it, pull the trigger to switch it on or off. It drains its battery
/// while on and flickers when low; when flat it only clicks. While holding it, press A or X to swap in a
/// battery from the inventory. Let go and it flies straight back into a holster on the player's right hip
/// (VCReturnToSlot), so it can never be lost. Charge and "found" state live in VCPlayerState (saved at checkpoints).
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class VCFlashlight : MonoBehaviour
{
    [SerializeField] private Light beam;
    [SerializeField] private Renderer lens;
    [Tooltip("Faint visible light cone; follows the light's on/off and flicker.")]
    [SerializeField] private Renderer haze;
    [SerializeField] private AudioSource clickSource;
    [SerializeField] private AudioClip clickClip, reloadClip;
    [Tooltip("Seconds of light from a full battery.")]
    [SerializeField] private float drainSeconds = 240f;
    [SerializeField] private float lowCharge = 20f;
    [Tooltip("Hip holster the flashlight returns to when let go (child of the XR Origin, placed by this script).")]
    [SerializeField] private Transform holster;
    [Tooltip("Objective set when the flashlight is first picked up (empty = keep the current one).")]
    [SerializeField, TextArea] private string objectiveAfterPickup = "";
    [Tooltip("Yellow ring and light column where the flashlight lies; goes away on the first pickup.")]
    [SerializeField] private VCCollectableMarker marker;

    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    XRGrabInteractable grab;
    Rigidbody body;
    InputAction reload;
    MaterialPropertyBlock block;
    Transform head;
    float baseIntensity, flicker;
    bool on, holding, holstered;
    Coroutine returning;
    VCReturnToSlot slotReturn;

    /// <summary>True while the flashlight is switched on and has charge.</summary>
    public bool IsLit => on && VCPlayerState.LightCharge > 0f;
    public Light Beam => beam;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        body = GetComponent<Rigidbody>();
        slotReturn = GetComponent<VCReturnToSlot>();
        if (slotReturn == null) slotReturn = gameObject.AddComponent<VCReturnToSlot>();
        slotReturn.SetHome(holster, Holster);
        block = new MaterialPropertyBlock();
        baseIntensity = beam.intensity;
        reload = new InputAction("Reload", InputActionType.Button);
        reload.AddBinding("<XRController>{LeftHand}/primaryButton");
        reload.AddBinding("<XRController>{RightHand}/primaryButton");
        grab.selectEntered.AddListener(OnGrab);
        grab.selectExited.AddListener(OnRelease);
        grab.activated.AddListener(_ => Toggle());
        SetLit(false);
    }

    IEnumerator Start()
    {
        yield return null;
        // Resumed from a checkpoint after finding it: start in the holster.
        if (VCPlayerState.HasFlashlight)
        {
            if (marker != null) marker.HideNow();
            Holster();
        }
    }

    void OnEnable() => reload.Enable();
    void OnDisable() => reload.Disable();

    void OnGrab(SelectEnterEventArgs args)
    {
        holding = true;
        holstered = false;
        if (returning != null) { StopCoroutine(returning); returning = null; }
        transform.SetParent(null, true);
        if (!VCPlayerState.HasFlashlight)
        {
            VCPlayerState.GiveFlashlight();
            if (marker != null) marker.Collect();
            if (!on) Toggle();
            if (!string.IsNullOrEmpty(objectiveAfterPickup)) VCPlayerState.SetObjective(objectiveAfterPickup);
        }
    }

    void OnRelease(SelectExitEventArgs args)
    {
        holding = false;
        if (returning != null) { StopCoroutine(returning); returning = null; }
        // Session 29 (headset bug: it stayed in the air). It used to return only while HasFlashlight was set,
        // after a timed coroutine; once held, it is the player's, so it always goes straight back to the hip.
        slotReturn.Send(holster, Holster);
        if (!VCPlayerState.HasFlashlight) VCPlayerState.GiveFlashlight();
    }

    void Holster()
    {
        if (holster == null) return;
        holstered = true;
        body.isKinematic = true;
        transform.SetParent(holster, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    void Toggle()
    {
        if (clickSource != null && clickClip != null) clickSource.PlayOneShot(clickClip, 0.8f);
        on = !on;
        // Session 29: a flat flashlight swaps in a carried battery by itself; with none left, say so.
        if (on && VCPlayerState.LightCharge <= 0f) Reload();
        if (on && VCPlayerState.LightCharge <= 0f) VCBriefing.Instance?.ShowLead("No Batteries Left", "FLASHLIGHT", 2.5f);
        SetLit(IsLit);
    }

    void SetLit(bool lit)
    {
        beam.enabled = lit;
        if (haze != null) haze.enabled = lit && beam.intensity > baseIntensity * 0.25f;
        if (lens != null)
        {
            block.SetColor(EmissionId, lit ? new Color(1f, 0.9f, 0.7f) * 2f : Color.black);
            lens.SetPropertyBlock(block);
        }
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (holster != null && head != null)
        {
            // Holster on the right hip: below and to the right of the head, turning with the body's facing.
            Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (flat.sqrMagnitude > 0.01f)
            {
                flat.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, flat);
                holster.SetPositionAndRotation(
                    head.position + right * 0.22f + flat * 0.05f + Vector3.down * 0.65f,
                    Quaternion.LookRotation(flat, Vector3.up) * Quaternion.Euler(70f, 0f, 0f));
            }
        }

        if (holding && reload.WasPressedThisFrame()) Reload();

        if (!on) return;
        float charge = VCPlayerState.LightCharge;
        if (charge <= 0f) { SetLit(false); return; }
        VCPlayerState.SetLightCharge(charge - 100f / drainSeconds * Time.deltaTime);
        // Low battery: dips and dropouts, more often as it runs down.
        float intensity = baseIntensity;
        if (charge < lowCharge)
        {
            flicker -= Time.deltaTime;
            if (flicker <= 0f) flicker = Random.Range(0.05f, Mathf.Lerp(0.15f, 1.2f, charge / lowCharge));
            if (flicker < 0.08f) intensity *= Random.Range(0f, 0.3f);
            else intensity *= Mathf.Lerp(0.45f, 1f, charge / lowCharge);
        }
        beam.intensity = intensity;
        if (on && VCPlayerState.LightCharge <= 0f && VCPlayerState.Count("battery") > 0) Reload(); // ran flat: auto swap
        SetLit(VCPlayerState.LightCharge > 0f);
    }

    void Reload()
    {
        if (VCPlayerState.LightCharge >= 99f) return;
        if (!VCPlayerState.UseItem("battery"))
        {
            if (clickSource != null && clickClip != null) clickSource.PlayOneShot(clickClip, 0.4f);
            return;
        }
        VCPlayerState.SetLightCharge(100f);
        if (clickSource != null && reloadClip != null) clickSource.PlayOneShot(reloadClip, 0.9f);
        VCHaptics.Pulse(0.6f, 0.12f);
        SetLit(IsLit);
    }

    [ContextMenu("Test: drain to 10%")]
    void TestLow() => VCPlayerState.SetLightCharge(10f);
}
