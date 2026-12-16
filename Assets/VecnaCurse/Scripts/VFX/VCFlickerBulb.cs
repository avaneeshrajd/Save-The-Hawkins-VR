using System.Collections;
using UnityEngine;

/// <summary>
/// A hanging bulb that glows steadily and can be told to flicker, with an electrical buzz.
/// Drives the bulb, its halo and its floor glow through material property blocks.
/// </summary>
public class VCFlickerBulb : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Renderer bulb;
    [SerializeField] private Renderer halo;
    [SerializeField] private Renderer floorGlow;
    [Tooltip("Warm glow on the surface the bulb hangs from.")]
    [SerializeField] private Renderer ceilingGlow;
    [SerializeField] private Color bulbColour = new Color(1f, 0.78f, 0.5f, 1f);
    [SerializeField] private Color haloColour = new Color(0.55f, 0.36f, 0.18f, 1f);
    [SerializeField] private Color floorColour = new Color(0.35f, 0.22f, 0.1f, 1f);
    [SerializeField] private Color ceilingColour = new Color(0.5f, 0.32f, 0.15f, 1f);
    [Tooltip("Brightness when the bulb is not flickering.")]
    [SerializeField] private float steadyLevel = 0.7f;
    [SerializeField] private AudioSource buzzSource;
    [SerializeField] private AudioClip buzzClip;
    [Tooltip("Optional swing: the cord rocks slightly around its top.")]
    [SerializeField] private Transform swing;
    [SerializeField] private float swingDegrees = 2.5f;

    [Header("Fall and break (intro ending)")]
    [SerializeField] private Transform bulbBody;
    [SerializeField] private Transform socket;
    [SerializeField] private Transform cord;
    [SerializeField] private ParticleSystem breakBurst;
    [Tooltip("Plays the snap and the break where they happen.")]
    [SerializeField] private AudioSource impactSource;
    [SerializeField] private AudioClip snapClip;
    [SerializeField] private AudioClip breakClip;
    [SerializeField] private float floorHeight;
    [Tooltip("The bulb never travels further sideways than this while falling.")]
    [SerializeField] private float maxTravel = 1.5f;

    MaterialPropertyBlock block;
    Coroutine flicker;
    float level;
    bool broken;
    bool dark;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        Apply(steadyLevel);
    }

    void Update()
    {
        if (broken) return;
        if (flicker == null && !dark)
            Apply(steadyLevel * (0.94f + 0.06f * Mathf.PerlinNoise(Time.time * 3f, 0.5f)));
        if (swing != null)
        {
            float t = Time.time;
            swing.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f) * swingDegrees, 0f, Mathf.Sin(t * 0.63f + 1f) * swingDegrees * 0.6f);
        }
    }

    /// <summary>The bulb's glowing parts, for drawing them above the intro's darkness.</summary>
    public Renderer[] GlowRenderers => new[] { bulb, halo, floorGlow, ceilingGlow };

    /// <summary>Switches the bulb off until Ignite is called (the intro starts in darkness).</summary>
    public void SetDark()
    {
        dark = true;
        Apply(0f);
    }

    /// <summary>Lights the bulb: one flicker, a pause, two flickers, then a steady glow.</summary>
    public IEnumerator Ignite()
    {
        if (broken) yield break;
        if (buzzSource != null && buzzClip != null) buzzSource.PlayOneShot(buzzClip, 0.6f);
        float[] steps = { 0.08f, 0.7f, 0.06f, 0.12f, 0.08f, 0.3f };
        for (int i = 0; i < steps.Length; i++)
        {
            Apply(i % 2 == 0 ? steadyLevel * 1.2f : 0f);
            yield return new WaitForSecondsRealtime(steps[i]);
        }
        for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
        {
            Apply(steadyLevel * t / 0.4f);
            yield return null;
        }
        dark = false;
    }

    /// <summary>Flickers on and off for the given time, with a buzz, then settles back.</summary>
    public void Flicker(float seconds)
    {
        if (broken || dark) return;
        if (flicker != null) StopCoroutine(flicker);
        flicker = StartCoroutine(FlickerRoutine(seconds));
    }

    IEnumerator FlickerRoutine(float seconds)
    {
        if (buzzSource != null && buzzClip != null) buzzSource.PlayOneShot(buzzClip, 0.8f);
        float end = Time.time + seconds;
        while (Time.time < end)
        {
            Apply(Random.value > 0.45f ? Random.Range(0.6f, 1.3f) : Random.Range(0f, 0.08f));
            yield return new WaitForSeconds(Random.Range(0.025f, 0.11f));
        }
        // Dies for a moment, then comes back.
        Apply(0f);
        yield return new WaitForSeconds(0.35f);
        flicker = null;
    }

    /// <summary>
    /// Ending: the bulb flickers wildly, the cord snaps, the bulb falls towards the landing point
    /// (still glowing) and shatters on the floor, and the light goes out for good.
    /// The coroutine finishes at the moment of impact.
    /// </summary>
    public IEnumerator FallAndBreak(Vector3 landing, float flickerSeconds)
    {
        if (broken || bulbBody == null) yield break;
        if (flicker != null) StopCoroutine(flicker);
        flicker = null;
        broken = true;

        // Wild flicker with a buzz.
        if (buzzSource != null && buzzClip != null) buzzSource.PlayOneShot(buzzClip, 1f);
        float end = Time.unscaledTime + flickerSeconds;
        while (Time.unscaledTime < end)
        {
            Apply(Random.value > 0.4f ? Random.Range(0.8f, 1.5f) : Random.Range(0f, 0.05f));
            yield return new WaitForSecondsRealtime(Random.Range(0.02f, 0.07f));
        }
        Apply(1.2f);

        // Snap: the bulb and socket come free; what is left of the cord hangs shorter.
        Vector3 start = bulbBody.position;
        PlayAt(snapClip, start, 0.9f);
        if (socket != null) socket.SetParent(bulbBody, true);
        bulbBody.SetParent(null, true);
        if (cord != null)
        {
            Vector3 scale = cord.localScale;
            float length = scale.y * 2f * 0.45f;
            cord.localScale = new Vector3(scale.x, length * 0.5f, scale.z);
            cord.localPosition = new Vector3(cord.localPosition.x, -length * 0.5f, cord.localPosition.z);
        }

        // Fall under gravity, drifting sideways towards the landing point and tumbling.
        Vector3 flatStart = new Vector3(start.x, 0f, start.z);
        Vector3 flatLanding = new Vector3(landing.x, 0f, landing.z);
        flatLanding = flatStart + Vector3.ClampMagnitude(flatLanding - flatStart, maxTravel);
        float drop = Mathf.Max(0.1f, start.y - floorHeight - 0.06f);
        float fallTime = Mathf.Sqrt(2f * drop / 9.81f);
        Quaternion spinStart = bulbBody.rotation;
        Vector3 spinAxis = new Vector3(Random.Range(-1f, 1f), 0.2f, Random.Range(-1f, 1f)).normalized;
        for (float t = 0f; t < fallTime; t += Time.unscaledDeltaTime)
        {
            Vector3 flat = Vector3.Lerp(flatStart, flatLanding, t / fallTime);
            bulbBody.position = new Vector3(flat.x, start.y - 0.5f * 9.81f * t * t, flat.z);
            bulbBody.rotation = Quaternion.AngleAxis(t * 540f, spinAxis) * spinStart;
            FollowBulb();
            yield return null;
        }

        // Impact: glass and sparks, the break sound, and darkness.
        Vector3 impact = new Vector3(flatLanding.x, floorHeight + 0.03f, flatLanding.z);
        bulbBody.gameObject.SetActive(false);
        if (breakBurst != null)
        {
            breakBurst.transform.position = impact;
            breakBurst.Play();
        }
        PlayAt(breakClip, impact, 1f);
        Apply(0f);
    }

    /// <summary>Keeps the halo and the floor glow with the falling bulb.</summary>
    void FollowBulb()
    {
        if (halo != null) halo.transform.position = bulbBody.position;
        if (floorGlow != null)
            floorGlow.transform.position = new Vector3(bulbBody.position.x, floorGlow.transform.position.y, bulbBody.position.z);
        // The glow on the ceiling fades as the bulb drops away from it.
        Set(ceilingGlow, ceilingColour * level * 0.3f);
    }

    void PlayAt(AudioClip clip, Vector3 position, float volume)
    {
        if (impactSource == null || clip == null) return;
        impactSource.transform.position = position;
        impactSource.PlayOneShot(clip, volume);
    }

    void Apply(float value)
    {
        level = value;
        Set(bulb, bulbColour * Mathf.Lerp(0.15f, 1.2f, Mathf.Clamp01(level)));
        Set(halo, haloColour * level);
        Set(floorGlow, floorColour * level);
        Set(ceilingGlow, ceilingColour * level);
    }

    void Set(Renderer target, Color colour)
    {
        if (target == null) return;
        colour.a = 1f;
        target.GetPropertyBlock(block);
        block.SetColor(BaseColorId, colour);
        target.SetPropertyBlock(block);
    }
}
