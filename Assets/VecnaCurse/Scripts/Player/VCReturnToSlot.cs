using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Session 29: a let-go weapon or tool flies straight back to its body slot (about 0.15 s) instead of hanging in
/// the air. The owner script calls <see cref="Send"/> on release with its slot and its own "snap into the slot"
/// method, which runs on arrival. Grabbing the item again on the way cancels the flight. Runs in Update on
/// unscaled time, so nothing (a paused coroutine, a time-scale change) can leave the item floating.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class VCReturnToSlot : MonoBehaviour
{
    [SerializeField] private float flightSeconds = 0.15f;

    XRGrabInteractable grab;
    Rigidbody body;
    Transform slot;
    Action arrive;
    Vector3 fromPos;
    Quaternion fromRot;
    Transform home;
    Action homeArrive;
    float t, stuck;
    bool flying, owned;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        body = GetComponent<Rigidbody>();
        grab.selectEntered.AddListener(_ => owned = true);
    }

    /// <summary>Sets the slot the watchdog returns the item to, before the first release.</summary>
    public void SetHome(Transform target, Action onArrive)
    {
        home = target;
        homeArrive = onArrive;
    }

    /// <summary>Flies to the slot, then calls arrive (which parents and zeroes the item in the slot).</summary>
    public void Send(Transform target, Action onArrive)
    {
        if (target == null) { onArrive?.Invoke(); return; }
        slot = home = target;
        arrive = homeArrive = onArrive;
        stuck = 0f;
        if (body != null) body.isKinematic = true;
        transform.SetParent(null, true);
        fromPos = transform.position;
        fromRot = transform.rotation;
        t = 0f;
        flying = true;
    }

    void Update()
    {
        if (!flying)
        {
            // Watchdog (Session 29 headset bug: the bat and torch stayed in the air): once the item has a home,
            // if it is let go and not in that slot for a moment, whatever moved it, send it back.
            if (transform.parent == home && home != null) owned = true; // resumed from a checkpoint
            if (!owned || home == null || grab.isSelected || transform.parent == home) { stuck = 0f; return; }
            stuck += Time.unscaledDeltaTime;
            if (stuck < 0.25f) return;
            Debug.LogWarning($"[VecnaCurse] {name} was left out of its slot (parent {(transform.parent != null ? transform.parent.name : "none")}); sending it back.");
            Send(home, homeArrive);
            return;
        }
        if (grab.isSelected) { flying = false; return; } // caught again on the way
        t += Time.unscaledDeltaTime / Mathf.Max(0.01f, flightSeconds);
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        transform.SetPositionAndRotation(Vector3.Lerp(fromPos, slot.position, k), Quaternion.Slerp(fromRot, slot.rotation, k));
        if (t < 1f) return;
        flying = false;
        arrive?.Invoke();
        VCHaptics.Pulse(0.2f, 0.04f);
    }
}
