using UnityEngine;

/// <summary>
/// Keeps a world-space panel floating in front of the player without locking it to the head.
/// The panel stays still until the head turns more than followAngle degrees away, then glides
/// back in front. Height follows the head slowly, so seated and standing players both read it.
/// </summary>
public class VCLazyFollow : MonoBehaviour
{
    [SerializeField] private Transform head;
    [SerializeField] private float distance = 1.8f;
    [SerializeField] private float heightOffset = -0.05f;
    [SerializeField] private float minHeight = 1.0f;
    [SerializeField] private float followAngle = 40f;
    [SerializeField] private float followSeconds = 0.6f;

    float yaw, yawVelocity, height, heightVelocity;
    bool following;

    void Start()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        Snap();
    }

    /// <summary>Puts the panel straight in front of the head at once.</summary>
    public void Snap()
    {
        if (head == null) return;
        yaw = FlatYaw(0f);
        height = TargetHeight();
        Apply();
    }

    void LateUpdate()
    {
        if (head == null) return;
        float headYaw = FlatYaw(yaw);
        if (Mathf.Abs(Mathf.DeltaAngle(yaw, headYaw)) > followAngle) following = true;
        if (following)
        {
            yaw = Mathf.SmoothDampAngle(yaw, headYaw, ref yawVelocity, followSeconds, Mathf.Infinity, Time.unscaledDeltaTime);
            if (Mathf.Abs(Mathf.DeltaAngle(yaw, headYaw)) < 2f) following = false;
        }
        height = Mathf.SmoothDamp(height, TargetHeight(), ref heightVelocity, 1.2f, Mathf.Infinity, Time.unscaledDeltaTime);
        Apply();
    }

    void Apply()
    {
        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3 p = head.position + rotation * Vector3.forward * distance;
        p.y = height;
        transform.SetPositionAndRotation(p, rotation);
    }

    float TargetHeight()
    {
        float floor = head.parent != null ? head.root.position.y : 0f;
        return Mathf.Max(head.position.y + heightOffset, floor + minHeight);
    }

    float FlatYaw(float fallback)
    {
        Vector3 f = head.forward;
        f.y = 0f;
        return f.sqrMagnitude < 0.0001f ? fallback : Quaternion.LookRotation(f).eulerAngles.y;
    }
}
