using UnityEngine;

/// <summary>
/// The yellow ground ring and light column that mark a collectable (batteries, the flashlight and any later
/// pickup), matching the blue checkpoint rings in style. The ring spins and the glow pulses; call
/// <see cref="Collect"/> to flash it and fade it away when the item is picked up.
/// </summary>
public class VCCollectableMarker : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Transform spin;
    [SerializeField] private Renderer[] glows;
    [SerializeField] private Color colour = new Color(1f, 0.78f, 0.2f);
    [Tooltip("For items hidden in a drawer, cupboard or case: the marker only shows once this is opened.")]
    [SerializeField] private VCOpenable revealWith;

    MaterialPropertyBlock block;
    float fade = 1f, flash, appear;
    bool collected;
    static Transform head;

    void Awake() { block = new MaterialPropertyBlock(); }

    /// <summary>Flashes, then fades out and switches the marker off. Safe to call more than once.</summary>
    public void Collect()
    {
        if (collected) return;
        collected = true;
        flash = 1f;
        transform.SetParent(null, true); // keep fading even if the pickup itself is destroyed
        gameObject.SetActive(true);
    }

    /// <summary>Hides the marker at once (the item was collected in an earlier session).</summary>
    public void HideNow()
    {
        collected = true;
        gameObject.SetActive(false);
    }

    void Update()
    {
        if (collected)
        {
            fade = Mathf.MoveTowards(fade, 0f, Time.deltaTime * 1.6f);
            if (fade <= 0f) { Destroy(gameObject); return; }
        }
        // Hidden until the opening case file is closed, then fades in.
        bool hidden = VCCheckpoints.WaitingForBriefing || (revealWith != null && revealWith.Amount < 0.25f);
        appear = Mathf.MoveTowards(appear, hidden ? 0f : 1f, Time.deltaTime * 0.8f);
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 2.5f);
        if (spin != null) spin.Rotate(0f, (collected ? 220f : 50f) * Time.deltaTime, 0f, Space.Self);
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 3f);
        Color c = Color.Lerp(colour, Color.white, flash) * (pulse + flash) * fade * appear;
        // Standing in the light column filled the whole view with yellow: fade it out close to the head.
        if (head == null && Camera.main != null) head = Camera.main.transform;
        float near = 1f;
        if (head != null)
        {
            Vector3 d = head.position - transform.position;
            d.y = 0f;
            near = Mathf.Lerp(0.06f, 1f, Mathf.InverseLerp(0.6f, 1.9f, d.magnitude));
        }
        c *= near;
        c.a = fade * appear * near;
        block.SetColor(BaseColorId, c);
        foreach (Renderer r in glows) if (r != null) r.SetPropertyBlock(block);
    }
}
