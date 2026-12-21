using System.Collections;
using UnityEngine;

/// <summary>
/// A one-off room scare: the first time the player's head enters <see cref="zone"/>, the room's light
/// stutters, goes out for a moment while a figure shows (for example in the bathroom mirror) and a whisper
/// plays, then the light comes back with the figure gone. Afterwards the light keeps a faint flicker.
/// </summary>
public class VCLightScare : MonoBehaviour
{
    [SerializeField] private Bounds zone;
    [SerializeField] private Light lamp;
    [SerializeField] private Renderer bulb;
    [SerializeField] private GameObject figure;
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip whisper;
    [SerializeField] private float delay = 1.2f;

    Transform head;
    float baseIntensity;
    bool fired, running;

    void Awake()
    {
        if (lamp != null) baseIntensity = lamp.intensity;
        if (figure != null) figure.SetActive(false);
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (!fired && head != null && zone.Contains(head.position))
        {
            fired = true;
            StartCoroutine(Run());
        }
        if (fired && !running && lamp != null)
            SetLight(baseIntensity * (0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 6f, 0.3f)));
    }

    IEnumerator Run()
    {
        running = true;
        yield return new WaitForSeconds(delay);
        // Stutter.
        for (int i = 0; i < 9; i++)
        {
            SetLight(i % 2 == 0 ? baseIntensity * 0.1f : baseIntensity * Random.Range(0.6f, 1.2f));
            yield return new WaitForSeconds(Random.Range(0.05f, 0.16f));
        }
        // Out, and something is there.
        SetLight(0f);
        if (figure != null) figure.SetActive(true);
        if (source != null && whisper != null) source.PlayOneShot(whisper, 0.9f);
        VCAmbience.Scare(60f);
        VCHaptics.Pulse(0.6f, 0.3f);
        yield return new WaitForSeconds(1.1f);
        if (figure != null) figure.SetActive(false);
        SetLight(baseIntensity * 0.3f);
        yield return new WaitForSeconds(0.15f);
        SetLight(baseIntensity);
        running = false;
    }

    void SetLight(float intensity)
    {
        if (lamp != null) lamp.intensity = intensity;
        if (bulb != null) bulb.enabled = intensity > baseIntensity * 0.2f;
    }
}
