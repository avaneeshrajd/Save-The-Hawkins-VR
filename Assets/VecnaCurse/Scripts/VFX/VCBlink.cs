using UnityEngine;

/// <summary>
/// Switches renderers on and off on a fixed rhythm (alarm text, indicator lights).
/// Each instance starts at a random phase so a row of lights does not blink in step.
/// </summary>
public class VCBlink : MonoBehaviour
{
    [SerializeField] private Renderer[] targets = new Renderer[0];
    [SerializeField] private float onSeconds = 0.6f;
    [SerializeField] private float offSeconds = 0.4f;
    [SerializeField] private bool randomPhase = true;

    float phase;
    bool shown = true;

    void Start()
    {
        phase = randomPhase ? Random.value * (onSeconds + offSeconds) : 0f;
    }

    void Update()
    {
        float period = onSeconds + offSeconds;
        bool on = period <= 0f || (Time.time + phase) % period < onSeconds;
        if (on == shown) return;
        shown = on;
        foreach (Renderer r in targets) if (r != null) r.enabled = on;
    }
}
