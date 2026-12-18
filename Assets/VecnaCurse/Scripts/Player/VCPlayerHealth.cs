using UnityEngine;

/// <summary>
/// Milestone 17c: player health. Damage() lowers VCPlayerState.Health with a short grace period between
/// hits, flashes a red vignette, buzzes both controllers and plays a hit sound. Below 30% health the
/// vignette pulses with a heartbeat. Health slowly recovers to 40% after 6 s without damage (medkits do the
/// rest). At 0 the checkpoint death sequence runs.
/// </summary>
public class VCPlayerHealth : MonoBehaviour
{
    public static VCPlayerHealth Instance { get; private set; }

    [SerializeField] private Renderer vignette;
    [SerializeField] private AudioSource hitSource;
    [SerializeField] private AudioSource heartSource;
    [SerializeField] private float graceSeconds = 0.6f;
    [SerializeField] private float regenDelay = 6f;
    [SerializeField] private float regenPerSecond = 4f;
    [SerializeField] private float regenCap = 40f;
    [SerializeField] private float lowHealth = 30f;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    MaterialPropertyBlock block;
    float lastHit = -99f, flash, heartTimer;
    bool dead;

    void Awake()
    {
        Instance = this;
        block = new MaterialPropertyBlock();
        // Draw over the scene but under the black fader (URP resets particle material queues on import).
        if (vignette != null) vignette.material.renderQueue = 3990;
        VCCheckpoints.Respawned += _ => { dead = false; flash = 0f; };
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    /// <summary>Damages the player. Returns true if the hit landed (not inside the grace period).</summary>
    public static bool Damage(float amount)
    {
        return Instance != null && Instance.Hit(amount);
    }

    /// <summary>Restores health (medkits). Never above the maximum.</summary>
    public static void Heal(float amount) => VCPlayerState.SetHealth(VCPlayerState.Health + amount);

    bool Hit(float amount)
    {
        if (dead || Time.time - lastHit < graceSeconds) return false;
        lastHit = Time.time;
        VCPlayerState.SetHealth(VCPlayerState.Health - amount);
        flash = Mathf.Clamp01(0.45f + amount / 50f);
        if (hitSource != null) hitSource.PlayOneShot(hitSource.clip, Mathf.Clamp01(0.5f + amount / 60f));
        VCHaptics.Pulse(Mathf.Clamp01(0.4f + amount / 40f), 0.2f);
        if (VCPlayerState.Health <= 0f)
        {
            dead = true;
            if (VCCheckpoints.Instance != null) VCCheckpoints.Instance.Die();
        }
        return true;
    }

    void Update()
    {
        float hp = VCPlayerState.Health;
        if (!dead && hp < regenCap && Time.time - lastHit > regenDelay)
            VCPlayerState.SetHealth(Mathf.Min(regenCap, hp + regenPerSecond * Time.deltaTime));

        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 1.6f);
        float low = 0f;
        if (!dead && hp < lowHealth)
        {
            // Heartbeat speeds up as health falls; each beat pulses the vignette.
            float interval = Mathf.Lerp(0.55f, 1.1f, hp / lowHealth);
            heartTimer -= Time.deltaTime;
            if (heartTimer <= 0f)
            {
                heartTimer = interval;
                if (heartSource != null) heartSource.Play();
                VCHaptics.Pulse(0.15f, 0.05f);
            }
            low = (1f - hp / lowHealth) * (0.35f + 0.25f * Mathf.Exp(-(interval - heartTimer) * 6f));
        }
        if (vignette != null)
        {
            float a = Mathf.Clamp01(Mathf.Max(flash, low));
            vignette.enabled = a > 0.01f;
            block.SetColor(BaseColorId, new Color(0.7f, 0f, 0f, a));
            vignette.SetPropertyBlock(block);
        }
    }

    [ContextMenu("Test: take 25 damage")]
    void TestHit() => Hit(25f);
}
