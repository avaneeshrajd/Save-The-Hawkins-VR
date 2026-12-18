using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Milestone 17a: a hand model shown in place of a controller. The grip button curls the middle, ring and
/// little fingers and the thumb; the trigger curls the index finger. Bones are the OpenXR hand joints of the
/// XR Hands sample model; each joint bends about its local X axis from its rest pose.
/// </summary>
public class VCControllerHand : MonoBehaviour
{
    [SerializeField] private bool leftHand = true;
    [Tooltip("Proximal, intermediate, distal joints for index, middle, ring, little; then thumb proximal and distal.")]
    [SerializeField] private Transform[] index = new Transform[3], middle = new Transform[3], ring = new Transform[3], little = new Transform[3];
    [SerializeField] private Transform[] thumb = new Transform[2];
    [SerializeField] private Vector3 jointAngles = new Vector3(70f, 85f, 55f);
    [SerializeField] private float thumbAngle = 35f;
    [Tooltip("Flips the bend direction if the fingers curl backwards.")]
    [SerializeField] private float bendSign = 1f;

    InputAction grip, trigger;
    Quaternion[][] rest;
    Transform[][] fingers;
    float gripValue, triggerValue;

    /// <summary>0 = open, 1 = fist. Lets held items force a pose (e.g. wrapped round the bat).</summary>
    public float? GripOverride { get; set; }

    void Awake()
    {
        string side = leftHand ? "{LeftHand}" : "{RightHand}";
        grip = new InputAction("Grip", InputActionType.Value, $"<XRController>{side}/grip");
        trigger = new InputAction("Trigger", InputActionType.Value, $"<XRController>{side}/trigger");
        fingers = new[] { index, middle, ring, little, thumb };
        rest = new Quaternion[fingers.Length][];
        for (int f = 0; f < fingers.Length; f++)
        {
            rest[f] = new Quaternion[fingers[f].Length];
            for (int j = 0; j < fingers[f].Length; j++) if (fingers[f][j] != null) rest[f][j] = fingers[f][j].localRotation;
        }
    }

    void OnEnable() { grip.Enable(); trigger.Enable(); }
    void OnDisable() { grip.Disable(); trigger.Disable(); }

    void LateUpdate()
    {
        float k = 1f - Mathf.Exp(-Time.deltaTime * 18f);
        gripValue = Mathf.Lerp(gripValue, GripOverride ?? grip.ReadValue<float>(), k);
        triggerValue = Mathf.Lerp(triggerValue, trigger.ReadValue<float>(), k);
        Bend(0, Mathf.Max(triggerValue, GripOverride ?? 0f));
        for (int f = 1; f <= 3; f++) Bend(f, gripValue);
        Bend(4, gripValue, thumbAngle);
    }

    void Bend(int f, float amount, float single = -1f)
    {
        Transform[] joints = fingers[f];
        for (int j = 0; j < joints.Length; j++)
        {
            if (joints[j] == null) continue;
            float angle = single >= 0f ? single : jointAngles[Mathf.Min(j, 2)];
            joints[j].localRotation = rest[f][j] * Quaternion.Euler(bendSign * angle * amount, 0f, 0f);
        }
    }
}
