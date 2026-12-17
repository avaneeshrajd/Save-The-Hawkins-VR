using System.Collections;
using UnityEngine;

/// <summary>
/// Basement Start effect: a burst of radio static, the lights stutter and die one by one,
/// the menu fades, then the view goes black.
/// </summary>
public class VCLightsOut : VCHomeStartEffect
{
    [SerializeField] private Renderer[] lights = new Renderer[0];
    [SerializeField] private Behaviour[] stopDuring = new Behaviour[0];
    [SerializeField] private CanvasGroup menu;
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip[] clips = new AudioClip[0];
    [SerializeField] private float seconds = 1.8f;

    public override IEnumerator Play()
    {
        foreach (Behaviour b in stopDuring) if (b != null) b.enabled = false;
        if (source != null) foreach (AudioClip c in clips) if (c != null) source.PlayOneShot(c);
        VCScreenFader fader = VCScreenFader.Instance;
        if (fader != null) fader.SetColour(Color.black);
        var deadAt = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++) deadAt[i] = Random.Range(0.3f, 0.95f);
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = t / seconds;
            for (int i = 0; i < lights.Length; i++)
                if (lights[i] != null) lights[i].enabled = k < deadAt[i] && Random.value > k * 0.6f;
            if (menu != null) menu.alpha = 1f - Mathf.Clamp01(k * 2.5f);
            if (fader != null) fader.SetAlpha(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1f, k)));
            yield return null;
        }
        if (fader != null) fader.SetAlpha(1f);
    }
}
