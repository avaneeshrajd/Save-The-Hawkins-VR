using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// One revolver round taken from the ammo pouch. Push it into the revolver's open loading gate to load it
/// (<see cref="VCRevolver"/> looks for held rounds near its gate). Letting go of it anywhere else returns it to
/// the pouch.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class VCRound : MonoBehaviour
{
    public const string Item = "ammo";

    static readonly List<VCRound> held = new List<VCRound>();
    public static IReadOnlyList<VCRound> Held => held;

    XRGrabInteractable grab;
    bool used;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(_ => { if (!held.Contains(this)) held.Add(this); });
        grab.selectExited.AddListener(_ => Release());
    }

    void OnDestroy() => held.Remove(this);

    void Release()
    {
        held.Remove(this);
        if (used) return;
        VCPlayerState.AddItem(Item); // back in the pouch
        used = true;
        Destroy(gameObject);
    }

    /// <summary>Called by the revolver when this round goes into a chamber.</summary>
    public void Consume()
    {
        used = true;
        held.Remove(this);
        if (grab.isSelected) grab.interactionManager.SelectExit(grab.interactorsSelecting[0], grab);
        Destroy(gameObject);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => held.Clear();
}
