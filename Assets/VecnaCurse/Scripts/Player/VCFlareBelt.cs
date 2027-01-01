using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// The flare belt at the left of the waist, out of the way of a downward look. While the player has flares a flare shows strapped there; grabbing
/// it takes one flare and puts a live <see cref="VCFlare"/> in that hand. Lives under the XR Origin and follows
/// the head's facing.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class VCFlareBelt : MonoBehaviour
{
    [SerializeField] private VCFlare flarePrefab;
    [SerializeField] private GameObject strapped;
    [SerializeField] private Collider reach;

    XRGrabInteractable grab;
    Transform head;
    bool drawing;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(a => StartCoroutine(Draw(a.interactorObject)));
    }

    void Start()
    {
        var rig = GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
        var player = rig != null ? rig.GetComponent<CharacterController>() : null;
        if (player != null && reach != null) Physics.IgnoreCollision(player, reach);
    }

    IEnumerator Draw(IXRSelectInteractor hand)
    {
        drawing = true;
        yield return null; // swap the hand's selection outside the select event
        var manager = grab.interactionManager;
        if (grab.isSelected) manager.SelectExit(hand, grab);
        if (VCPlayerState.UseItem(VCFlare.Item))
        {
            VCFlare flare = Instantiate(flarePrefab, hand.GetAttachTransform(grab).position, transform.rotation);
            yield return null; // let the new flare register with the interaction manager
            manager.SelectEnter(hand, flare.GetComponent<XRGrabInteractable>());
            VCHaptics.Pulse(0.25f, 0.05f);
        }
        drawing = false;
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (head != null)
        {
            Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (flat.sqrMagnitude > 0.01f)
            {
                flat.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, flat);
                transform.SetPositionAndRotation(head.position - right * 0.19f + flat * 0.02f + Vector3.down * 0.47f,
                    Quaternion.LookRotation(flat, Vector3.up));
            }
        }
        bool has = VCPlayerState.Count(VCFlare.Item) > 0 && !drawing;
        if (strapped != null && strapped.activeSelf != has) strapped.SetActive(has);
        if (reach != null) reach.enabled = has;
    }
}
