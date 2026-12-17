using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Small terminal effects for UI text: a blinking cursor after the text, a rare neon flicker,
/// or a plain on/off blink.
/// </summary>
public class VCTerminalFx : MonoBehaviour
{
    public enum Mode { Cursor, Neon, Blink }

    [SerializeField] private Mode mode = Mode.Cursor;
    [SerializeField] private Graphic target;
    [SerializeField] private float period = 1f;

    string baseText;
    float nextFlicker, flickerEnd;
    Color baseColour;

    void Awake()
    {
        if (target == null) target = GetComponent<Graphic>();
        if (target is TMP_Text t) baseText = t.text;
        if (target != null) baseColour = target.color;
        nextFlicker = Time.unscaledTime + Random.Range(3f, 7f);
    }

    void Update()
    {
        if (target == null) return;
        float now = Time.unscaledTime;
        bool on = now % period < period * 0.55f;
        switch (mode)
        {
            case Mode.Cursor:
                if (target is TMP_Text t) t.text = on ? baseText + "_" : baseText + " ";
                break;
            case Mode.Blink:
                target.canvasRenderer.SetAlpha(on ? 1f : 0f);
                break;
            case Mode.Neon:
                // Mostly steady; every few seconds a short stutter.
                if (now > nextFlicker)
                {
                    flickerEnd = now + Random.Range(0.12f, 0.35f);
                    nextFlicker = now + Random.Range(4f, 9f);
                }
                float a = now < flickerEnd ? (Mathf.PerlinNoise(now * 40f, 0f) > 0.5f ? 1f : 0.35f) : 1f;
                target.canvasRenderer.SetAlpha(a);
                break;
        }
    }
}
