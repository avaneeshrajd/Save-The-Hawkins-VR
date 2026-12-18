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
    [SerializeField] private AudioSource effects;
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
        foreach (TMP_Text t in lines) { t.maxVisibleCharacters = 0; t.gameObject.SetActive(true); }
        SetDay(1f);
    }

    IEnumerator Start()
    {
        VCScreenFader fader = VCScreenFader.Instance;
        if (fader != null) { fader.SetColour(Color.black); fader.SetAlpha(1f); }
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
        gameObject.SetActive(false);
    }

    /// <summary>1 = clear day, 0 = the scene's saved night look.</summary>
    void SetDay(float day)
    {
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
