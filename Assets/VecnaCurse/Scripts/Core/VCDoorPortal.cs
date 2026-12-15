using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;

/// <summary>
/// Trigger in front of a door. When the player's rig walks into it, the view fades out, the rig is
/// moved so the player's head stands at the destination facing its forward direction, and the view
/// fades back in. Used for the Creel House doors and for the rifts between Hawkins, the Upside Down and the Mindscape.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class VCDoorPortal : MonoBehaviour
{
    [Tooltip("Where the player's head arrives (floor height). Its forward axis is the facing on arrival.")]
    [SerializeField] private Transform destination;
    [SerializeField] private float fadeOutSeconds = 0.45f;
    [SerializeField] private float holdSeconds = 0.2f;
    [SerializeField] private float fadeInSeconds = 0.6f;
    [Tooltip("Optional sound played as the door is passed (door creak).")]
    [SerializeField] private AudioSource doorSound;
    [Tooltip("Optional sky, fog and light settings to apply on arrival (for portals between areas).")]
    [SerializeField] private VCAtmosphereZone atmosphere;

    /// <summary>Raised after the player has been moved, before the fade in. Argument: this portal.</summary>
    public static event System.Action<VCDoorPortal> Crossed;

    static bool busy;
    static float readyTime;
    bool crossing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        busy = false;
        readyTime = 0f;
        Crossed = null;
    }

    public Transform Destination => destination;
    public VCAtmosphereZone Atmosphere => atmosphere;

    void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (busy || Time.time < readyTime || destination == null) return;
        XROrigin origin = other.GetComponentInParent<XROrigin>();
        if (origin == null) return;
        StartCoroutine(Cross(origin));
    }

    IEnumerator Cross(XROrigin origin)
    {
        busy = true;
        crossing = true;
        if (doorSound != null) doorSound.Play();

        VCScreenFader fader = VCScreenFader.Instance;
        if (fader != null) yield return fader.FadeTo(1f, fadeOutSeconds);

        MoveRig(origin, destination.position, destination.eulerAngles.y);
        if (atmosphere != null) atmosphere.Apply();
        Crossed?.Invoke(this);

        yield return new WaitForSecondsRealtime(holdSeconds);
        if (fader != null) yield return fader.FadeTo(0f, fadeInSeconds);

        readyTime = Time.time + 0.75f;
        busy = false;
        crossing = false;
    }

    void OnDisable()
    {
        // A crossing cut short must not lock every portal, or leave the view black.
        if (!crossing) return;
        crossing = false;
        busy = false;
        if (VCScreenFader.Instance != null) VCScreenFader.Instance.SetAlpha(0f);
    }

    /// <summary>Moves the rig so the camera is over target (at floor height target.y) and faces yaw.</summary>
    public static void MoveRig(XROrigin origin, Vector3 target, float yaw)
    {
        Transform rig = origin.transform;
        Transform cam = origin.Camera != null ? origin.Camera.transform : rig;
        var controller = origin.GetComponent<CharacterController>();
        bool controllerWasOn = controller != null && controller.enabled;
        if (controller != null) controller.enabled = false;

        float yawDelta = Mathf.DeltaAngle(cam.eulerAngles.y, yaw);
        rig.RotateAround(cam.position, Vector3.up, yawDelta);

        Vector3 headOffset = cam.position - rig.position;
        rig.position = new Vector3(target.x - headOffset.x, target.y, target.z - headOffset.z);
        Physics.SyncTransforms();

        if (controller != null) controller.enabled = controllerWasOn;
    }

    void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider>();
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.35f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(box.center, box.size);
        Gizmos.matrix = Matrix4x4.identity;
        if (destination != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(destination.position + Vector3.up * 0.1f, 0.25f);
            Gizmos.DrawRay(destination.position + Vector3.up * 0.1f, destination.forward * 0.8f);
        }
    }
}
