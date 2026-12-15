using UnityEngine;

/// <summary>
/// Flickers or pulses the colour of emissive lamp surfaces without real lights, which the
/// project's URP asset disables. Uses MaterialPropertyBlocks, so shared materials stay untouched.
/// </summary>
public class EmissiveFlicker : MonoBehaviour
{
    public enum Pattern
    {
        /// <summary>Mostly on, with short random drop-outs (failing streetlight).</summary>
        Flicker,
        /// <summary>Regular on/off blink (emergency flasher).</summary>
        Pulse,
        /// <summary>Smooth, uneven glow between offBrightness and full (embers, firelight).</summary>
        Smoulder
    }

    [System.Serializable]
    public struct Target
    {
        public Renderer renderer;
        [Tooltip("Material slot to tint. -1 tints every slot.")]
        public int materialIndex;
    }

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Target[] targets = new Target[0];
    [SerializeField] private Pattern pattern = Pattern.Flicker;
    [SerializeField, Range(0f, 1f)] private float offBrightness = 0.08f;

    [Header("Flicker")]
    [SerializeField] private Vector2 steadySeconds = new Vector2(1.5f, 6f);
    [SerializeField] private Vector2 burstSeconds = new Vector2(0.15f, 0.7f);

    [Header("Pulse")]
    [SerializeField] private float pulsePeriod = 1f;

    [Header("Smoulder")]
    [SerializeField] private float smoulderSpeed = 1.6f;

    private Color[] baseColours;
    private MaterialPropertyBlock block;
    private float nextChange;
    private bool inBurst;
    private float shownBrightness = -1f;
    private float seed;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        baseColours = new Color[targets.Length];
        for (int i = 0; i < targets.Length; i++)
        {
            Renderer r = targets[i].renderer;
            if (r == null) continue;
            int slot = Mathf.Clamp(targets[i].materialIndex, 0, r.sharedMaterials.Length - 1);
            Material material = r.sharedMaterials[slot];
            baseColours[i] = material != null && material.HasProperty(BaseColorId) ? material.GetColor(BaseColorId) : Color.white;
        }
        nextChange = Time.time + Random.Range(steadySeconds.x, steadySeconds.y);
        seed = Random.Range(0f, 100f);
    }

    void OnDisable()
    {
        Apply(1f);
        shownBrightness = -1f;
    }

    void Update()
    {
        float brightness = pattern == Pattern.Pulse ? PulseBrightness()
            : pattern == Pattern.Smoulder ? SmoulderBrightness()
            : FlickerBrightness();
        if (!Mathf.Approximately(brightness, shownBrightness))
            Apply(brightness);
    }

    float PulseBrightness()
    {
        float phase = Mathf.Repeat(Time.time / Mathf.Max(0.05f, pulsePeriod), 1f);
        return phase < 0.5f ? 1f : offBrightness;
    }

    float SmoulderBrightness()
    {
        // Two noise rates mixed, so the glow drifts slowly with small fast licks on top.
        float t = Time.time * smoulderSpeed + seed;
        float n = Mathf.PerlinNoise(t, 0.37f) * 0.7f + Mathf.PerlinNoise(t * 4.3f, 2.1f) * 0.3f;
        return Mathf.Lerp(offBrightness, 1f, n);
    }

    float FlickerBrightness()
    {
        if (Time.time >= nextChange)
        {
            inBurst = !inBurst;
            Vector2 range = inBurst ? burstSeconds : steadySeconds;
            nextChange = Time.time + Random.Range(range.x, range.y);
        }
        if (!inBurst) return 1f;

        // Change state in short steps so the drop-out reads as an electrical stutter.
        return Mathf.Repeat(Mathf.Floor(Time.time * 18f) * 0.618f, 1f) > 0.45f ? 1f : offBrightness;
    }

    void Apply(float brightness)
    {
        shownBrightness = brightness;
        if (block == null || baseColours == null) return;

        for (int i = 0; i < targets.Length; i++)
        {
            Renderer r = targets[i].renderer;
            if (r == null) continue;

            Color c = baseColours[i];
            block.Clear();
            block.SetColor(BaseColorId, new Color(c.r * brightness, c.g * brightness, c.b * brightness, c.a));
            if (targets[i].materialIndex < 0) r.SetPropertyBlock(block);
            else r.SetPropertyBlock(block, targets[i].materialIndex);
        }
    }
}
