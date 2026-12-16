using System.Collections;
using UnityEngine;

/// <summary>
/// Distant red lightning without any light objects: briefly tints the fog, camera background and
/// ambient light, and lights one of several far glow quads, then plays thunder after a delay.
/// </summary>
public class VCLightningFlash : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Camera targetCamera;
    [Tooltip("Large additive quads far away. One lights up per strike, so the flash comes from different directions.")]
    [SerializeField] private Renderer[] skyGlows = new Renderer[0];
    [SerializeField] private Color glowColour = new Color(1f, 0.12f, 0.08f, 1f);
    [SerializeField] private Color flashFog = new Color(0.32f, 0.03f, 0.03f);
    [SerializeField] private Color flashAmbient = new Color(0.6f, 0.15f, 0.15f);
    [SerializeField] private Vector2 interval = new Vector2(8f, 15f);
    [SerializeField] private float firstStrikeDelay = 6f;
    [SerializeField] private AudioSource thunderSource;
    [Tooltip("One is picked at random per strike, never the same one twice in a row.")]
    [SerializeField] private AudioClip[] thunderClips = new AudioClip[0];
    [SerializeField] private Vector2 thunderDelay = new Vector2(1f, 2f);

    Color baseFog, baseBackground, baseAmbient;
    MaterialPropertyBlock block;
    float level;
    int glowIndex;
    int lastClip = -1;

    // Colours are captured in Awake so OnDisable restores the right values even if the component
    // is disabled before Start runs (the intro keeps it off until the world appears).
    void Awake()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        baseFog = RenderSettings.fogColor;
        baseAmbient = RenderSettings.ambientLight;
        baseBackground = targetCamera != null ? targetCamera.backgroundColor : Color.black;
        block = new MaterialPropertyBlock();
    }

    void Start()
    {
        Apply(0f);
        StartCoroutine(Loop());
    }

    void OnDisable()
    {
        // Leaves the scene's colours as they were, even if a flash was cut off.
        RenderSettings.fogColor = baseFog;
        RenderSettings.ambientLight = baseAmbient;
        if (targetCamera != null) targetCamera.backgroundColor = baseBackground;
    }

    IEnumerator Loop()
    {
        yield return new WaitForSeconds(firstStrikeDelay);
        while (true)
        {
            // Disabling the component pauses the storm (the intro keeps it quiet until the world appears).
            if (enabled) Strike(Random.Range(0.6f, 1f));
            yield return new WaitForSeconds(Random.Range(interval.x, interval.y));
        }
    }

    /// <summary>One lightning strike now. strength 1 is a normal strike; above 1 is brighter.</summary>
    public void Strike(float strength)
    {
        if (skyGlows.Length > 0) glowIndex = Random.Range(0, skyGlows.Length);
        StartCoroutine(Flash(strength));
        if (thunderSource != null && thunderClips.Length > 0)
            StartCoroutine(Thunder(Random.Range(thunderDelay.x, thunderDelay.y), Mathf.Clamp01(0.55f + 0.4f * strength)));
    }

    IEnumerator Flash(float strength)
    {
        // Two or three quick flickers, then a slow fade, like real lightning.
        int flickers = Random.Range(2, 4);
        for (int i = 0; i < flickers; i++)
        {
            Apply(strength * Random.Range(0.6f, 1f));
            yield return new WaitForSeconds(Random.Range(0.04f, 0.08f));
            Apply(strength * 0.15f);
            yield return new WaitForSeconds(Random.Range(0.04f, 0.12f));
        }
        float start = strength;
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            Apply(Mathf.Lerp(start, 0f, t / 0.6f));
            yield return null;
        }
        Apply(0f);
    }

    IEnumerator Thunder(float delay, float volume)
    {
        yield return new WaitForSeconds(delay);
        int index = Random.Range(0, thunderClips.Length);
        if (thunderClips.Length > 1 && index == lastClip) index = (index + 1) % thunderClips.Length;
        lastClip = index;
        thunderSource.pitch = Random.Range(0.92f, 1.05f);
        if (thunderClips[index] != null) thunderSource.PlayOneShot(thunderClips[index], volume);
    }

    void Apply(float value)
    {
        level = Mathf.Max(0f, value);
        float k = Mathf.Clamp01(level);
        RenderSettings.fogColor = Color.Lerp(baseFog, flashFog, k);
        RenderSettings.ambientLight = Color.Lerp(baseAmbient, flashAmbient, k);
        if (targetCamera != null)
        {
            // Colour only: the background alpha must stay as it was, or the XR view composites wrongly.
            Color sky = Color.Lerp(baseBackground, flashFog * 0.6f, k);
            sky.a = baseBackground.a;
            targetCamera.backgroundColor = sky;
        }
        for (int i = 0; i < skyGlows.Length; i++)
        {
            if (skyGlows[i] == null) continue;
            float glow = i == glowIndex ? level : 0f;
            skyGlows[i].enabled = glow > 0.001f;
            skyGlows[i].GetPropertyBlock(block);
            Color colour = glowColour * glow;
            colour.a = 1f;
            block.SetColor(BaseColorId, colour);
            skyGlows[i].SetPropertyBlock(block);
        }
    }
}
