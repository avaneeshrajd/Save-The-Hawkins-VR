using UnityEngine;

/// <summary>
/// Per-type 3D audio tells so VR players hear threats before they see them:
/// Runner = fast clicking, Brute = deep growl, Pouncer = rising screech (also right before a leap),
/// Normal = wet hiss, Boss = huge roar-growl. Clips are procedural (generated once, shared).
/// One AudioSource per enemy, only plays within earshot, so the cost stays tiny.
/// </summary>
public class EnemyVoice : MonoBehaviour
{
    public DemogorgonType type;
    AudioSource src;
    DemogorgonHealth health;
    Transform player;
    float next;

    const int Rate = 22050;
    static AudioClip click, growl, screech, hiss;

    public static AudioClip Click => click != null ? click : (click = Make("RunnerClick", 0.9f, ClickWave));
    public static AudioClip Growl => growl != null ? growl : (growl = Make("BruteGrowl", 1.6f, GrowlWave));
    public static AudioClip Screech => screech != null ? screech : (screech = Make("PounceScreech", 0.7f, ScreechWave));
    public static AudioClip Hiss => hiss != null ? hiss : (hiss = Make("DemoHiss", 1.1f, HissWave));

    public static EnemyVoice Attach(GameObject enemy, DemogorgonType type)
    {
        var v = enemy.AddComponent<EnemyVoice>();
        v.type = type;
        return v;
    }

    void Start()
    {
        health = GetComponent<DemogorgonHealth>();
        player = Camera.main != null ? Camera.main.transform : null;
        src = gameObject.AddComponent<AudioSource>();
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 2f;
        src.maxDistance = type == DemogorgonType.Boss || type == DemogorgonType.Brute ? 45f : 30f;
        src.dopplerLevel = 0f;
        src.playOnAwake = false;
        next = Time.time + Random.Range(0.2f, 0.8f); // announce on arrival
    }

    void Update()
    {
        if (Time.time < next || src == null) return;
        if (health != null && health.IsDead) { enabled = false; return; }
        next = Time.time + Interval();
        if (player != null && (player.position - transform.position).sqrMagnitude > src.maxDistance * src.maxDistance) return;
        src.pitch = Pitch() * Random.Range(0.93f, 1.07f);
        src.PlayOneShot(ClipFor(type), type == DemogorgonType.Runner ? 0.8f : 1f);
    }

    /// <summary>Warning screech right before a pounce.</summary>
    public void Warn()
    {
        if (src == null) return;
        src.pitch = type == DemogorgonType.Boss ? 0.6f : 1.1f;
        src.PlayOneShot(Screech, 1f);
    }

    float Interval() => type switch
    {
        DemogorgonType.Runner => Random.Range(2f, 3.5f),
        DemogorgonType.Brute => Random.Range(4f, 6f),
        DemogorgonType.Boss => Random.Range(5f, 7f),
        _ => Random.Range(4f, 7f),
    };

    float Pitch() => type switch
    {
        DemogorgonType.Brute => 0.8f,
        DemogorgonType.Boss => 0.55f,
        _ => 1f,
    };

    static AudioClip ClipFor(DemogorgonType t) => t switch
    {
        DemogorgonType.Runner => Click,
        DemogorgonType.Brute => Growl,
        DemogorgonType.Boss => Growl,
        DemogorgonType.Pouncer => Screech,
        _ => Hiss,
    };

    // ---------------------------------------------------------------- synthesis
    static AudioClip Make(string name, float seconds, System.Func<float, float, System.Random, float> wave)
    {
        int n = (int)(seconds * Rate);
        var d = new float[n];
        var rng = new System.Random(name.GetHashCode());
        float peak = 0.0001f;
        for (int i = 0; i < n; i++) { d[i] = wave((float)i / Rate, seconds, rng); peak = Mathf.Max(peak, Mathf.Abs(d[i])); }
        for (int i = 0; i < n; i++) d[i] *= 0.9f / peak;
        var c = AudioClip.Create(name, n, 1, Rate, false);
        c.SetData(d, 0);
        return c;
    }

    static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

    // Train of sharp clicks, speeding up (clicking throat).
    static float ClickWave(float t, float len, System.Random r)
    {
        float period = Mathf.Lerp(0.09f, 0.045f, t / len);
        float ph = (t % period) / period;
        float env = Mathf.Exp(-ph * 60f);
        return (Noise(r) * 0.6f + Mathf.Sin(t * 2f * Mathf.PI * 1800f)) * env * Mathf.Clamp01((len - t) * 6f);
    }

    static float lpG;
    // Low rumbling growl: pulsing low saw + filtered noise.
    static float GrowlWave(float t, float len, System.Random r)
    {
        float f = 55f + 10f * Mathf.Sin(t * 7f);
        float saw = 2f * ((t * f) % 1f) - 1f;
        float flutter = 0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * 18f);
        lpG += 0.08f * (Noise(r) - lpG);
        float env = Mathf.Clamp01(t * 6f) * Mathf.Clamp01((len - t) * 2.5f);
        return (saw * 0.7f + lpG * 2.5f) * flutter * env;
    }

    // Rising shriek with rasp.
    static float ScreechWave(float t, float len, System.Random r)
    {
        float k = t / len;
        float f = Mathf.Lerp(700f, 2200f, k * k);
        float tone = Mathf.Sin(t * 2f * Mathf.PI * f) + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * f * 1.49f);
        float env = Mathf.Clamp01(t * 20f) * Mathf.Clamp01((len - t) * 8f);
        return (tone * 0.6f + Noise(r) * 0.5f) * env;
    }

    static float lpH;
    // Wet breathy hiss.
    static float HissWave(float t, float len, System.Random r)
    {
        lpH += 0.35f * (Noise(r) - lpH);
        float breath = Mathf.Sin(Mathf.PI * t / len);
        return (Noise(r) - lpH) * breath * breath;
    }
}
