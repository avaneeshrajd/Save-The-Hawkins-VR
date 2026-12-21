using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Stops the second hand from snatching an object the first hand is holding. Two-handed items (the slingshot's
/// pouch, the flare's cap) need the second hand to reach right next to the held part without taking it over.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class VCSingleHolder : MonoBehaviour, IXRSelectFilter
{
    XRGrabInteractable grab;

    public bool canProcess => isActiveAndEnabled;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        grab.selectFilters.Add(this);
    }

    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) =>
        !grab.isSelected || grab.interactorsSelecting.Contains(interactor);
}
