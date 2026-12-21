using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// A pouch on the player's body that hands out one item at a time (revolver rounds). While the player has the
/// item, the pouch shows and can be grabbed; grabbing it takes one and puts <see cref="prefab"/> in that hand.
/// Lives under the XR Origin and follows the head's facing at <see cref="offset"/> (right, up, forward).
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class VCItemPouch : MonoBehaviour
{
    [SerializeField] private string item = "ammo";
    [SerializeField] private string unlockItem = "";
    [SerializeField] private GameObject prefab;
    [SerializeField] private GameObject visual;
    [SerializeField] private Collider reach;
    [SerializeField] private Vector3 offset = new Vector3(-0.08f, -0.6f, 0.15f);
    [Tooltip("Hide the pouch while the player has none of the item (instead of only when locked).")]
    [SerializeField] private bool hideWhenEmpty;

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
        yield return null;
        var manager = grab.interactionManager;
        if (grab.isSelected) manager.SelectExit(hand, grab);
        if (VCPlayerState.UseItem(item))
        {
            GameObject one = Instantiate(prefab, hand.GetAttachTransform(grab).position, transform.rotation);
            yield return null;
            manager.SelectEnter(hand, one.GetComponent<XRGrabInteractable>());
            VCHaptics.Pulse(0.2f, 0.04f);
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
                transform.SetPositionAndRotation(head.position + right * offset.x + Vector3.up * offset.y + flat * offset.z,
                    Quaternion.LookRotation(flat, Vector3.up));
            }
        }
        bool unlocked = string.IsNullOrEmpty(unlockItem) || VCPlayerState.Count(unlockItem) > 0;
        bool has = unlocked && VCPlayerState.Count(item) > 0 && !drawing;
        bool show = unlocked && (!hideWhenEmpty || VCPlayerState.Count(item) > 0);
        if (visual != null && visual.activeSelf != show) visual.SetActive(show);
        if (reach != null) reach.enabled = has;
    }
}
