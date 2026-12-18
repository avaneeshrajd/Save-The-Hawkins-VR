using UnityEngine;

/// <summary>
/// One checkpoint ring: a glowing ring on the ground with a soft light column, gently spinning and
/// pulsing. When the player's head comes within the radius it reports to VCCheckpoints, flashes and fades.
/// </summary>
public class VCCheckpointRing : MonoBehaviour
{
    [SerializeField] private Transform respawn;
    [SerializeField] private Transform spin;
    [SerializeField] private Renderer[] glows = new Renderer[0];
    [SerializeField] private float radius = 1.4f;
    [SerializeField] private Color colour = new Color(0.3f, 0.9f, 1f);
    [Tooltip("Objective shown on the wrist panel while this ring is the next target.")]
    [SerializeField, TextArea] private string objective = "";
    [Tooltip("Optional \"new lead\" note shown when this ring is reached (start of an act).")]
    [SerializeField, TextArea] private string leadOnReach = "";

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    VCCheckpoints owner;
    int number;
    bool active;
    float fade;
    MaterialPropertyBlock block;
    Transform head;

    public Transform Respawn => respawn != null ? respawn : transform;
    public string Objective => objective;
    public string LeadOnReach => leadOnReach;

    public void Init(VCCheckpoints checkpoints, int index)
    {
        owner = checkpoints;
        number = index;
        block = new MaterialPropertyBlock();
    }

    public void SetState(bool next)
    {
        active = next;
        if (next && !gameObject.activeSelf) { fade = 0f; gameObject.SetActive(true); } // fades in
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (active && head != null)
        {
            Vector3 d = head.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < radius * radius && head.position.y - transform.position.y < 3f)
            {
                active = false;
                owner.Reach(number);
                flash = 1f;
            }
        }
        fade = Mathf.MoveTowards(fade, active ? 1f : 0f, Time.deltaTime * 0.8f);
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 2f);
        if (spin != null) spin.Rotate(0f, 40f * Time.deltaTime, 0f, Space.Self);
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 2.4f);
        Color c = Color.Lerp(colour, Color.white, flash) * (pulse + flash) * fade;
        c.a = fade;
        block.SetColor(BaseColorId, c);
        foreach (Renderer r in glows) if (r != null) r.SetPropertyBlock(block);
        if (!active && fade <= 0f) gameObject.SetActive(false);
    }

    float flash;
}
