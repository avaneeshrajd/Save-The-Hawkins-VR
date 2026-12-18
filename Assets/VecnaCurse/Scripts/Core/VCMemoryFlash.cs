using UnityEngine;

/// <summary>
/// A red screen flash with a drone, used when a memory photo or a scare hits. Sits on a quad just in front of
/// the camera; <see cref="Flash"/> fades it in and out.
/// </summary>
public class VCMemoryFlash : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    public static VCMemoryFlash Instance { get; private set; }

    [SerializeField] private Renderer quad;
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip drone;
    [SerializeField] private Color colour = new Color(0.8f, 0.02f, 0.02f);

    MaterialPropertyBlock block;
    float level, hold;

    void Awake()
    {
        Instance = this;
        block = new MaterialPropertyBlock();
        if (quad != null) quad.enabled = false;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    /// <summary>Flashes the view red for about <paramref name="seconds"/>, with the drone if asked.</summary>
    public void Flash(float strength = 0.7f, float seconds = 1.2f, bool sound = true)
    {
        level = Mathf.Max(level, strength);
        hold = seconds;
        if (sound && source != null && drone != null) source.PlayOneShot(drone, 0.9f);
        VCHaptics.Pulse(0.5f, 0.3f);
    }

    void Update()
    {
        if (quad == null) return;
        if (hold > 0f) hold -= Time.deltaTime;
        else level = Mathf.MoveTowards(level, 0f, Time.deltaTime * 0.8f);
        quad.enabled = level > 0.001f;
        if (!quad.enabled) return;
        float flicker = 0.85f + 0.15f * Mathf.Sin(Time.time * 37f);
        Color c = colour;
        c.a = level * flicker;
        block.SetColor(BaseColorId, c);
        quad.SetPropertyBlock(block);
    }
}
