using UnityEngine;

/// <summary>
/// Slow floating motion for one object: a gentle bob, a small tilt sway and a slow yaw swing
/// around its starting pose. It never drifts away or turns over, however long it runs.
/// </summary>
public class VCDrift : MonoBehaviour
{
    [SerializeField] private float bobHeight = 0.06f;
    [SerializeField] private float bobSpeed = 0.35f;
    [SerializeField] private float tiltDegrees = 2.5f;
    [SerializeField] private float tiltSpeed = 0.18f;
    [SerializeField] private float yawDegrees = 6f;
    [SerializeField] private float yawSpeed = 0.07f;

    Vector3 basePosition;
    Quaternion baseRotation;

    void Awake()
    {
        basePosition = transform.localPosition;
        baseRotation = transform.localRotation;
    }

    void Update()
    {
        float t = Time.time;
        transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(t * bobSpeed) * bobHeight);
        transform.localRotation = baseRotation * Quaternion.Euler(
            Mathf.Sin(t * tiltSpeed) * tiltDegrees,
            Mathf.Sin(t * yawSpeed + 1f) * yawDegrees,
            Mathf.Sin(t * tiltSpeed * 0.8f + 2f) * tiltDegrees * 0.7f);
    }
}
