using UnityEngine;

/// <summary>
/// Milestones 33 and 34: something the player must destroy: an Upside Down anchor (a pulsing flesh heart) or one
/// of Vecna's clocks. It pulses (scale and its light), shakes and cries out when hit (bat, revolver, pebbles,
/// Push all go through <see cref="VCDamageable"/>), and when destroyed it bursts, hides, and gives
/// <see cref="item"/> (counted by the act scripts) plus "destroyed.id" so it stays destroyed after a reload.
/// </summary>
[RequireComponent(typeof(VCDamageable))]
public class VCTarget : MonoBehaviour
{
    [SerializeField] private string id = "";
    [SerializeField] private string item = "anchor";
    [SerializeField] private Transform visual;
    [SerializeField] private Light pulseLight;
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip loopClip, hitClip, breakClip;
    [SerializeField] private float pulseRate = 1.3f;
    [SerializeField] private float pulseAmount = 0.08f;
    [SerializeField, TextArea] private string firstHitNote = "";

    public bool Destroyed { get; private set; }
    string Key => "destroyed." + id;
    static bool noteShown;

    VCDamageable health;
    Vector3 baseScale;
    float baseLight, shake;

    void Awake()
    {
        health = GetComponent<VCDamageable>();
        health.Damaged += OnHit;
        health.Died += OnDied;
        if (visual != null) baseScale = visual.localScale;
        if (pulseLight != null) baseLight = pulseLight.intensity;
    }

    void Start()
    {
        if (VCPlayerState.Count(Key) > 0) { Destroyed = true; gameObject.SetActive(false); return; }
        if (source != null && loopClip != null) { source.clip = loopClip; source.loop = true; source.Play(); }
    }

    void Update()
    {
        if (Destroyed || visual == null) return;
        float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * pulseRate)), 6f);
        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 3f);
        visual.localScale = baseScale * (1f + pulseAmount * beat);
        visual.localPosition = Random.insideUnitSphere * 0.03f * shake;
        if (pulseLight != null) pulseLight.intensity = baseLight * (0.6f + 0.8f * beat) + shake * 3f;
    }

    void OnHit(float damage, Vector3 point, Vector3 dir)
    {
        shake = 1f;
        if (source != null && hitClip != null) source.PlayOneShot(hitClip, 1f);
        VCHaptics.Pulse(0.4f, 0.08f);
        if (!noteShown && !string.IsNullOrEmpty(firstHitNote) && VCBriefing.Instance != null)
        {
            noteShown = true;
            VCBriefing.Instance.ShowLead(firstHitNote, "KEEP HITTING", 4f);
        }
    }

    void OnDied()
    {
        Destroyed = true;
        if (source != null) { source.Stop(); if (breakClip != null) source.PlayOneShot(breakClip, 1f); }
        if (visual != null) visual.gameObject.SetActive(false);
        if (pulseLight != null) pulseLight.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        VCHaptics.Pulse(0.9f, 0.3f);
        VCNoise.Make(transform.position, 10f);
        VCPlayerState.AddItem(Key);
        VCPlayerState.AddItem(item);
    }
}
