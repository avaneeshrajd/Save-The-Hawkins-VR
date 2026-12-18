using UnityEngine;

/// <summary>
/// A dark figure that dashes across the room behind the player inside the Creel House, with a whoosh. It
/// happens every minute or two, and soon after a memory photo is first picked up (<see cref="Trigger"/>).
/// It never blocks the way and has no collider; only walls decide where it can run.
/// </summary>
public class VCShadowRunner : MonoBehaviour
{
    public static VCShadowRunner Instance { get; private set; }

    [SerializeField] private Transform figure;
    [SerializeField] private AudioSource whoosh;
    [SerializeField] private Vector2 interval = new Vector2(60f, 120f);
    [SerializeField] private float speed = 6.5f;

    Transform head;
    float next, t = -1f, length;
    Vector3 from, to;

    /// <summary>Makes the figure run within this many seconds, once the player is in the house.</summary>
    public static void Trigger(float delay)
    {
        if (Instance != null) Instance.next = Mathf.Min(Instance.next, Time.time + delay);
    }

    void Awake()
    {
        Instance = this;
        figure.gameObject.SetActive(false);
        next = Time.time + Random.Range(45f, 80f);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (head == null) return;
        if (t >= 0f)
        {
            t += Time.deltaTime * speed / length;
            figure.position = Vector3.Lerp(from, to, t);
            Vector3 look = Vector3.ProjectOnPlane(head.position - figure.position, Vector3.up);
            if (look.sqrMagnitude > 1e-4f) figure.rotation = Quaternion.LookRotation(-look, Vector3.up);
            if (t >= 1f) { t = -1f; figure.gameObject.SetActive(false); }
            return;
        }
        if (Time.time < next || !VCAmbience.InHouse) return;
        next = Time.time + (TryRun() ? Random.Range(interval.x, interval.y) : 4f);
    }

    bool TryRun()
    {
        Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        if (fwd.sqrMagnitude < 0.5f) return false;
        Vector3 right = Vector3.Cross(Vector3.up, fwd);
        // The player's feet are the floor height; a raycast could land on a table.
        var rig = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        if (rig == null) return false;
        // A spot behind the player with clear line of sight, then as far sideways as the walls allow.
        Vector3 eye = head.position;
        float back = 2.6f;
        if (Physics.Raycast(eye, -fwd, out RaycastHit wall, back, ~0, QueryTriggerInteraction.Ignore)) back = wall.distance - 0.4f;
        if (back < 1.2f) return false;
        Vector3 mid = eye - fwd * back;
        float l = Side(mid, -right), r = Side(mid, right);
        if (l + r < 1.6f) return false;
        float y = rig.transform.position.y;
        from = new Vector3(mid.x, y, mid.z) - right * l;
        to = new Vector3(mid.x, y, mid.z) + right * r;
        if (Random.value < 0.5f) { Vector3 s = from; from = to; to = s; }
        length = Vector3.Distance(from, to);
        t = 0f;
        figure.position = from;
        figure.gameObject.SetActive(true);
        if (whoosh != null) { whoosh.transform.position = (from + to) * 0.5f + Vector3.up; whoosh.Play(); }
        return true;
    }

    static float Side(Vector3 mid, Vector3 dir)
    {
        const float max = 2.2f;
        return Physics.Raycast(mid, dir, out RaycastHit hit, max, ~0, QueryTriggerInteraction.Ignore) ? Mathf.Max(0f, hit.distance - 0.35f) : max;
    }
}
