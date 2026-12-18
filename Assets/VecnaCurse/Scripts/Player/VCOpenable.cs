using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// A cupboard door, drawer or case door the player opens by hand: grab it (grip) and pull. A hinge follows the
/// hand around its axis; a drawer slides along its local axis. It stays where it is let go. A locked one only
/// rattles. Lives on the moving part's pivot; needs an XRSimpleInteractable with a collider on it or a child.
/// </summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public class VCOpenable : MonoBehaviour
{
    public enum Kind { Hinge, Drawer }

    [SerializeField] private Kind kind = Kind.Hinge;
    [Tooltip("Hinge: degrees it can swing (sign picks the direction). Drawer: metres it can slide.")]
    [SerializeField] private float limit = 100f;
    [Tooltip("Drawer: local slide direction.")]
    [SerializeField] private Vector3 slideAxis = Vector3.forward;
    [SerializeField] private bool locked;
    [SerializeField] private AudioSource sound;
    [SerializeField] private AudioClip openClip;
    [SerializeField] private AudioClip lockedClip;
    [Tooltip("Note shown when a locked one is tried.")]
    [SerializeField, TextArea] private string lockedNote = "";

    /// <summary>Raised once, the first time this is pulled more than half open.</summary>
    public event Action<VCOpenable> FirstOpened;
    public static event Action<VCOpenable> AnyFirstOpened;

    XRSimpleInteractable interactable;
    Transform hand;
    Quaternion closedRot;
    Vector3 closedPos;
    float value;      // degrees or metres
    float grabValue;
    Vector3 grabLocal;
    float grabAngle;
    bool opened;
    float rattle;

    public bool Locked { get => locked; set => locked = value; }
    public float Amount => limit == 0f ? 0f : Mathf.Abs(value / limit);

    void Awake()
    {
        closedRot = transform.localRotation;
        closedPos = transform.localPosition;
        interactable = GetComponent<XRSimpleInteractable>();
        interactable.selectEntered.AddListener(OnGrab);
        interactable.selectExited.AddListener(_ => hand = null);
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        if (locked)
        {
            rattle = 0.35f;
            if (sound != null && lockedClip != null) sound.PlayOneShot(lockedClip);
            VCHaptics.Pulse(0.6f, 0.12f);
            if (!string.IsNullOrEmpty(lockedNote) && VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(lockedNote, "LOCKED", 4f);
            return;
        }
        hand = args.interactorObject.GetAttachTransform(interactable);
        grabValue = value;
        grabLocal = LocalHand();
        grabAngle = HandAngle();
        if (sound != null && openClip != null && value == 0f) sound.PlayOneShot(openClip, 0.7f);
    }

    /// <summary>Opens it fully from code (for example when a puzzle is solved).</summary>
    public void OpenFully() { locked = false; value = limit; Apply(); Check(); }

    Vector3 LocalHand() => transform.parent.InverseTransformPoint(hand.position);

    float HandAngle()
    {
        Vector3 v = LocalHand() - closedPos;
        v = Quaternion.Inverse(closedRot) * v;
        return Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
    }

    void Update()
    {
        if (hand != null)
        {
            if (kind == Kind.Drawer)
            {
                Vector3 axis = closedRot * slideAxis.normalized;
                value = grabValue + Vector3.Dot(LocalHand() - grabLocal, axis);
            }
            else value = grabValue + Mathf.DeltaAngle(grabAngle, HandAngle());
            value = limit >= 0f ? Mathf.Clamp(value, 0f, limit) : Mathf.Clamp(value, limit, 0f);
            Apply();
            Check();
        }
        if (rattle > 0f)
        {
            rattle -= Time.deltaTime;
            float shake = Mathf.Sin(Time.time * 70f) * rattle;
            if (kind == Kind.Drawer) transform.localPosition = closedPos + closedRot * slideAxis.normalized * shake * 0.02f;
            else transform.localRotation = closedRot * Quaternion.Euler(0f, shake * 4f, 0f);
            if (rattle <= 0f) Apply();
        }
    }

    void Apply()
    {
        if (kind == Kind.Drawer) transform.localPosition = closedPos + closedRot * slideAxis.normalized * value;
        else transform.localRotation = closedRot * Quaternion.Euler(0f, value, 0f);
    }

    void Check()
    {
        if (opened || Amount < 0.5f) return;
        opened = true;
        FirstOpened?.Invoke(this);
        AnyFirstOpened?.Invoke(this);
    }
}
