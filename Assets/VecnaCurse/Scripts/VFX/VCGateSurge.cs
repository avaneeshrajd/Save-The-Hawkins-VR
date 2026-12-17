using System.Collections;
using UnityEngine;

/// <summary>
/// The Home gate room's Start effect: the gate tear swells and burns brighter, the room shakes
/// with a rumble, the menu fades away and the view washes out to a white-red flash.
/// </summary>
public class VCGateSurge : VCHomeStartEffect
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Transform tear;
    [SerializeField] private Renderer[] glows = new Renderer[0];
    [Tooltip("Flicker components on the glows; stopped so the surge controls the colour.")]
    [SerializeField] private Behaviour[] stopDuring = new Behaviour[0];
    [SerializeField] private CanvasGroup menu;
    [SerializeField] private AudioSource rumble;
    [SerializeField] private AudioClip[] rumbleClips = new AudioClip[0];
    [SerializeField] private float seconds = 2.4f;
    [SerializeField] private Color flashColour = new Color(1f, 0.82f, 0.78f);

    public override IEnumerator Play()
    {
        foreach (Behaviour b in stopDuring) if (b != null) b.enabled = false;
        var block = new MaterialPropertyBlock();
        var baseColours = new Color[glows.Length];
        for (int i = 0; i < glows.Length; i++)
            if (glows[i] != null) baseColours[i] = glows[i].sharedMaterial.GetColor(BaseColorId);
        Vector3 tearScale = tear != null ? tear.localScale : Vector3.one;

        if (rumble != null)
            foreach (AudioClip clip in rumbleClips) if (clip != null) rumble.PlayOneShot(clip);
        VCScreenFader fader = VCScreenFader.Instance;
        if (fader != null) fader.SetColour(flashColour);

        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = t / seconds;
            float shake = Mathf.PerlinNoise(t * 18f, 0.3f) - 0.5f;
            if (tear != null)
                tear.localScale = new Vector3(tearScale.x * (1f + 1.4f * k * k + 0.08f * shake), tearScale.y * (1f + 0.25f * k), tearScale.z);
            for (int i = 0; i < glows.Length; i++)
            {
                if (glows[i] == null) continue;
                Color c = baseColours[i] * (1f + 3f * k + 0.6f * shake);
                c.a = baseColours[i].a;
                block.SetColor(BaseColorId, c);
                glows[i].SetPropertyBlock(block);
            }
            if (menu != null) menu.alpha = 1f - Mathf.Clamp01(k * 3f);
            if (fader != null) fader.SetAlpha(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, k)));
            yield return null;
        }
        if (fader != null) fader.SetAlpha(1f);
    }
}
