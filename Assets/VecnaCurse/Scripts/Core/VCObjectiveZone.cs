using UnityEngine;

/// <summary>
/// Sets the watch objective once when the player's head enters a box (for example "Find the flashlight." on
/// entering the Creel House). Optionally skipped when the player already has the flashlight.
/// </summary>
public class VCObjectiveZone : MonoBehaviour
{
    [SerializeField] private Vector3 size = new Vector3(4f, 4f, 4f);
    [SerializeField, TextArea] private string objective = "";
    [SerializeField] private bool skipIfHasFlashlight = true;

    Transform head;
    bool done;

    void Update()
    {
        if (done) return;
        if (head == null) { if (Camera.main == null) return; head = Camera.main.transform; }
        Vector3 local = transform.InverseTransformPoint(head.position);
        if (Mathf.Abs(local.x) > size.x / 2f || Mathf.Abs(local.y) > size.y / 2f || Mathf.Abs(local.z) > size.z / 2f) return;
        done = true;
        if (skipIfHasFlashlight && VCPlayerState.HasFlashlight) return;
        VCPlayerState.SetObjective(objective);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, size);
    }
}
