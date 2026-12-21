using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Chapter One welcome (Milestone 13, owner's simpler version). On entering the Vecna Curse scene:
/// 1. On black, "CHAPTER 1" then "Vecna's Curse" type out in red neon with a white neon border, flicker, and hold.
/// 2. The black lifts on a clear day: a day-sky dome hides the night skybox, there is no mist, the light is bright.
/// 3. Over a few seconds the day dome fades away to the scene's own dark sky, the mist rolls in and the light dims.
/// The night look is whatever the scene was saved with; it is read at Awake and restored exactly at the end.
/// </summary>
public class VCChapterWelcome : MonoBehaviour
{
    [SerializeField] private TMP_Text[] lines = new TMP_Text[0];
    [SerializeField] private float textDistance = 2.5f;
    [SerializeField] private Renderer dayDome;
    [SerializeField] private Light keyLight;
    [SerializeField] private Color dayAmbient = new Color(0.62f, 0.62f, 0.6f);
    [SerializeField] private Color dayLight = new Color(1f, 0.95f, 0.85f);
    [SerializeField] private float dayLightIntensity = 1.2f;
    [SerializeField] private float holdDaySeconds = 1.5f;
    [SerializeField] private float turnSeconds = 3.5f;
    [Tooltip("Parent of the Hawkins street lamps; their glow and light pools switch on as the sky darkens.")]
    [SerializeField] private Transform streetLights;
    [Tooltip("The text follows the head gently when the player looks more than this far away from it.")]
    [SerializeField] private float followAngle = 15f;
    [SerializeField] private AudioSource effects;
    [Tooltip("White spores around the welcome text; cleared once the text has faded.")]
    [SerializeField] private ParticleSystem spores;
    [SerializeField] private AudioClip typeClip;
    [SerializeField] private AudioClip hitClip;
    [SerializeField] private AudioClip thunderClip;

    Color nightAmbient, nightFog, nightLight;
    float nightFogStart, nightFogEnd, nightLightIntensity;
    bool nightFogOn;
    MaterialPropertyBlock block;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        nightAmbient = RenderSettings.ambientLight;
        nightFogOn = RenderSettings.fog;
        nightFog = RenderSettings.fogColor;
        nightFogStart = RenderSettings.fogStartDistance;
        nightFogEnd = RenderSettings.fogEndDistance;
        if (keyLight != null) { nightLight = keyLight.color; nightLightIntensity = keyLight.intensity; }
        block = new MaterialPropertyBlock();
        CollectLamps();
        foreach (TMP_Text t in lines) { t.maxVisibleCharacters = 0; t.gameObject.SetActive(true); }
        SetDay(1f);
    }

    IEnumerator Start()
    {
        VCScreenFader fader = VCScreenFader.Instance;
        if (fader != null) { fader.SetColour(Color.black); fader.SetAlpha(1f); }
        if (VCCheckpoints.Resuming)
        {
            // Loaded from a saved checkpoint: no welcome, straight into the night scene.
            following = null;
            if (spores != null) spores.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            SetDay(0f);
            yield return new WaitForSeconds(0.3f);
            if (fader != null) yield return fader.FadeTo(0f, 1.2f);
            yield break;
        }
        // URP resets particle material queues on import, so lift the spores over the fader (Overlay) here.
        if (spores != null) spores.GetComponent<ParticleSystemRenderer>().material.renderQueue = 4001;
        // Put the text straight in front of where the player looks first.
        Transform head = Camera.main != null ? Camera.main.transform : null;
        yield return null;
        if (head != null)
        {
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();
            transform.SetPositionAndRotation(head.position + forward * textDistance, Quaternion.LookRotation(forward));
        }
        following = head;
        yield return new WaitForSeconds(1.2f);

        // 1. The two lines type out, then the neon stutters and settles.
        foreach (TMP_Text line in lines)
        {
            int count = line.text.Length;
            for (int i = 1; i <= count; i++)
            {
                line.maxVisibleCharacters = i;
                if (line.text[i - 1] != ' ') Play(typeClip, 0.45f);
                yield return new WaitForSeconds(0.09f);
            }
            yield return new WaitForSeconds(0.35f);
        }
        Play(hitClip, 0.9f);
        for (int k = 0; k < 7; k++)
        {
            SetTextAlpha(Random.value < 0.5f ? 0.25f : 1f);
            yield return new WaitForSeconds(Random.Range(0.04f, 0.1f));
        }
        SetTextAlpha(1f);
        yield return new WaitForSeconds(2.2f);
        for (float t = 0f; t < 0.8f; t += Time.deltaTime) { SetTextAlpha(1f - t / 0.8f); yield return null; }
        SetTextAlpha(0f);
        following = null;
        if (spores != null) spores.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // 2. Day.
        if (fader != null) yield return fader.FadeTo(0f, 1.2f);
        yield return new WaitForSeconds(holdDaySeconds);

        // 3. The curse: the day sky fades out, the mist and the night come up.
        Play(thunderClip, 0.8f);
        for (float t = 0f; t < turnSeconds; t += Time.deltaTime)
        {
            SetDay(1f - Mathf.SmoothStep(0f, 1f, t / turnSeconds));
            yield return null;
        }
        SetDay(0f);
        // 4. The chapter case file (before this object switches itself off, which ends the coroutine).
        if (VCBriefing.Instance != null) VCBriefing.Instance.ShowCaseFile();
        gameObject.SetActive(false);
    }

    /// <summary>1 = clear day, 0 = the scene's saved night look.</summary>
    readonly System.Collections.Generic.List<(Renderer renderer, float threshold)> lamps = new();
    Transform following;

    // Lamp glow and light-pool renderers, each lamp with its own switch-on point so they come on one by one.
    void CollectLamps()
    {
        if (streetLights == null) return;
        var random = new System.Random(7);
        foreach (Transform lamp in streetLights)
        {
            float threshold = 0.3f + (float)random.NextDouble() * 0.45f;
            foreach (Renderer r in lamp.GetComponentsInChildren<Renderer>(true))
            {
                string m = r.sharedMaterial != null ? r.sharedMaterial.name : "";
                if (m.Contains("LampGlow") || m.Contains("LightPool")) lamps.Add((r, threshold));
            }
        }
    }

    // Lazy follow: while the welcome text shows, it drifts back in front of the player's view.
    void LateUpdate()
    {
        if (following == null) return;
        Vector3 forward = Vector3.ProjectOnPlane(following.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.01f) return;
        forward.Normalize();
        Vector3 toText = Vector3.ProjectOnPlane(transform.position - following.position, Vector3.up).normalized;
        if (Vector3.Angle(forward, toText) < followAngle && !catchingUp) return;
        catchingUp = Vector3.Angle(forward, toText) > 2f;
        float k = 1f - Mathf.Exp(-Time.deltaTime * 4f);
        Vector3 target = following.position + forward * textDistance;
        transform.SetPositionAndRotation(Vector3.Lerp(transform.position, target, k),
            Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(forward), k));
    }
    bool catchingUp;

    /// <summary>1 while the opening day sky shows, 0 once night has fallen (and in scenes without the welcome).</summary>
    public static float Day { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetDay() => Day = 0f;

    void OnDestroy() => Day = 0f;

    void SetDay(float day)
    {
        Day = day;
        foreach (var (r, threshold) in lamps) if (r != null) r.enabled = 1f - day >= threshold;
        RenderSettings.ambientLight = Color.Lerp(nightAmbient, dayAmbient, day);
        RenderSettings.fog = nightFogOn || day > 0f;
        RenderSettings.fogColor = nightFog;
        // Mist "rolls in": both fog distances start beyond the far clip and close in to the night values.
        RenderSettings.fogStartDistance = Mathf.Lerp(nightFogStart, 400f, day);
        RenderSettings.fogEndDistance = Mathf.Lerp(nightFogEnd, 800f, day);
        if (day <= 0f && !nightFogOn) RenderSettings.fog = false;
        if (keyLight != null)
        {
            keyLight.color = Color.Lerp(nightLight, dayLight, day);
            keyLight.intensity = Mathf.Lerp(nightLightIntensity, dayLightIntensity, day);
        }
        if (dayDome != null)
        {
            dayDome.enabled = day > 0f;
            dayDome.GetPropertyBlock(block);
            block.SetColor(BaseColor, new Color(1f, 1f, 1f, day));
            dayDome.SetPropertyBlock(block);
        }
    }

    void SetTextAlpha(float a)
    {
        foreach (TMP_Text t in lines) t.alpha = a;
    }

    void Play(AudioClip clip, float volume)
    {
        if (clip != null && effects != null) effects.PlayOneShot(clip, volume);
    }
}
