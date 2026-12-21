using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Vecna's curse meter (VCPlayerState.Curse, 0–100). Off until the player holds <see cref="activateItem"/>
/// (memory photo 3: "the curse marks you"). Then it rises in the dark (flashlight off, no lamp or fire close by)
/// and faster in cursed places, and falls slowly in light. Each quarter brings worse symptoms:
/// 25% headaches (dark red pulses, thumps), 50% visions (red flashes, whispers, the shadow runner),
/// 75% Vecna's clock chimes with a red-edged view, and at 100% Vecna lifts the player off the ground, then drops
/// them hurt with the curse knocked back to 60%.
/// </summary>
public class VCCurse : MonoBehaviour
{
    public const string ActiveItem = "curse.active";

    public static VCCurse Instance { get; private set; }

    /// <summary>True once the curse has marked the player.</summary>
    public static bool Active => VCPlayerState.Count(ActiveItem) > 0;

    /// <summary>0 below 25%, then 1, 2, 3, and 4 at full.</summary>
    public static int Stage => Mathf.Clamp(Mathf.FloorToInt(VCPlayerState.Curse / 25f), 0, 4);

    [SerializeField] private string activateItem = "memory.3";
    [SerializeField, TextArea] private string activateNote = "";
    [SerializeField] private float darkRate = 0.6f;
    [SerializeField] private float cursedRate = 1.2f;
    [SerializeField] private float lightFall = 0.1f;
    [SerializeField] private Renderer vignette;
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip thumpClip;
    [SerializeField] private AudioClip whisperClip;
    [SerializeField] private AudioClip chimeClip;
    [SerializeField] private AudioClip roarClip;
    [SerializeField] private float levitateDamage = 35f;

    /// <summary>Why the meter is moving right now, for testing: "dark", "cursed", "lit" or "paused".</summary>
    public string Reason { get; private set; } = "";
    public bool Levitating { get; private set; }

    readonly List<Light> lamps = new List<Light>();
    Transform head;
    VCFlashlight flashlight;
    MaterialPropertyBlock block;
    Color tint;
    float lampScan, nextEffect, pulse, pending;
    int lastStage;

    void Awake()
    {
        Instance = this;
        block = new MaterialPropertyBlock();
        if (vignette != null)
        {
            tint = vignette.sharedMaterial.HasProperty("_BaseColor") ? vignette.sharedMaterial.GetColor("_BaseColor") : Color.red;
            vignette.enabled = false;
        }
        VCCheckpoints.Respawned += OnRespawn;
    }

    void OnDestroy()
    {
        VCCheckpoints.Respawned -= OnRespawn;
        if (Instance == this) Instance = null;
    }

    void Start() => lastStage = Stage;

    // Coming back from death at full curse would only kill again.
    void OnRespawn(int _) => VCPlayerState.SetCurse(Mathf.Min(VCPlayerState.Curse, 30f));

    /// <summary>Switches the curse on (once).</summary>
    public void Activate()
    {
        if (Active) return;
        VCPlayerState.AddItem(ActiveItem);
        if (!string.IsNullOrEmpty(activateNote) && VCBriefing.Instance != null)
            VCBriefing.Instance.ShowLead(activateNote, "CURSED", 10f);
        if (VCWristPanel.Instance != null) VCWristPanel.Instance.ShowTag("CURSE\nAWAKE");
        pulse = 1.5f;
        nextEffect = Time.time + 20f;
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (head == null) return;
        if (!Active)
        {
            if (!string.IsNullOrEmpty(activateItem) && VCPlayerState.Count(activateItem) > 0) Activate();
            else { ShowVignette(0f); return; }
        }

        if (!Levitating)
        {
            float rate = Rate(out string reason);
            Reason = reason;
            // Saved to the player state in half-point steps, so listeners (the watch) don't redraw every frame.
            pending += rate * Time.deltaTime;
            if (Mathf.Abs(pending) >= 0.5f) { VCPlayerState.SetCurse(VCPlayerState.Curse + pending); pending = 0f; }
        }

        int stage = Stage;
        if (stage > lastStage)
        {
            if (VCWristPanel.Instance != null) VCWristPanel.Instance.ShowTag("CURSE\n" + stage * 25 + "%");
            pulse = 1.5f;
            nextEffect = Time.time + 3f;
        }
        lastStage = stage;
        if (stage >= 4 && !Levitating) StartCoroutine(Levitate());
        else if (stage >= 1 && !Levitating && !VCWalkman.Playing && Time.time > nextEffect) Symptom(stage);

        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 1.5f);
        float baseLevel = stage >= 3 ? 0.35f : stage == 2 ? 0.12f : 0f;
        ShowVignette(Levitating ? 0.95f : Mathf.Clamp01(baseLevel + pulse * 0.45f));
    }

    float Rate(out string reason)
    {
        if (VCCheckpoints.WaitingForBriefing || Time.timeScale == 0f) { reason = "paused"; return 0f; }
        if (VCWalkman.Playing) { reason = "music"; return -VCWalkman.CurseRelief; }
        VCAtmosphereZone zone = VCAtmosphereZone.Current;
        bool realm = zone != null && zone.name != "VC_Atmosphere_Hawkins";
        if (realm || VCCurseZone.Contains(head.position)) { reason = "cursed"; return cursedRate; }
        if (IsLit()) { reason = "lit"; return -lightFall; }
        reason = "dark";
        return darkRate;
    }

    bool IsLit()
    {
        if (flashlight == null) flashlight = FindFirstObjectByType<VCFlashlight>();
        if (flashlight != null && flashlight.IsLit) return true;
        if (VCFireZone.Near(head.position, out _)) return true;
        if (Time.time > lampScan)
        {
            // Lamps: scene point and spot lights that are not carried by the player or marking a pickup.
            lampScan = Time.time + 3f;
            lamps.Clear();
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional || l.intensity < 0.3f) continue;
                if (l.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>() != null) continue;
                if (l.GetComponentInParent<VCCollectableMarker>() != null || l.GetComponentInParent<VCCheckpointRing>() != null) continue;
                lamps.Add(l);
            }
        }
        foreach (Light l in lamps)
        {
            if (l == null || !l.isActiveAndEnabled) continue;
            float reach = l.range * 0.5f;
            if ((l.transform.position - head.position).sqrMagnitude < reach * reach) return true;
        }
        return false;
    }

    void Symptom(int stage)
    {
        switch (stage)
        {
            case 1: // headache
                pulse = 1f;
                Play(thumpClip, 0.8f);
                VCHaptics.Pulse(0.2f, 0.15f);
                nextEffect = Time.time + Random.Range(15f, 25f);
                break;
            case 2: // visions
                pulse = 1.5f;
                Play(Random.value < 0.5f ? whisperClip : thumpClip, 0.9f);
                if (Random.value < 0.4f) VCShadowRunner.Trigger(1f);
                VCHaptics.Pulse(0.3f, 0.2f);
                nextEffect = Time.time + Random.Range(12f, 20f);
                break;
            default: // Vecna's clock
                pulse = 1.6f;
                Play(chimeClip, 1f);
                if (Random.value < 0.5f) VCShadowRunner.Trigger(2.5f);
                VCHaptics.Pulse(0.4f, 0.3f);
                nextEffect = Time.time + Random.Range(10f, 16f);
                break;
        }
    }

    void Play(AudioClip clip, float volume)
    {
        if (source != null && clip != null) source.PlayOneShot(clip, volume);
    }

    void ShowVignette(float alpha)
    {
        if (vignette == null) return;
        vignette.enabled = alpha > 0.01f;
        if (!vignette.enabled) return;
        block.SetColor("_BaseColor", new Color(tint.r, tint.g, tint.b, tint.a * alpha));
        vignette.SetPropertyBlock(block);
    }

    IEnumerator Levitate()
    {
        Levitating = true;
        var rig = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        Transform origin = rig != null ? rig.transform : null;
        var body = rig != null ? rig.GetComponent<CharacterController>() : null;
        // Stop walking and gravity while Vecna holds the player.
        var paused = new List<Behaviour>();
        if (rig != null)
            foreach (Behaviour b in rig.GetComponentsInChildren<Behaviour>())
                if (b.enabled && (b.GetType().Name.EndsWith("Provider") || b.GetType().Name.Contains("BodyTransformer")))
                { b.enabled = false; paused.Add(b); }
        if (body != null) body.enabled = false;
        Play(roarClip, 1f);
        if (VCWristPanel.Instance != null) VCWristPanel.Instance.ShowTag("VECNA");
        Vector3 start = origin != null ? origin.position : Vector3.zero;
        for (float t = 0f; t < 1.5f && origin != null; t += Time.deltaTime)
        {
            origin.position = start + Vector3.up * (0.6f * Mathf.SmoothStep(0f, 1f, t / 1.5f));
            VCHaptics.Pulse(0.25f + t * 0.3f, 0.05f);
            yield return null;
        }
        for (float t = 0f; t < 3.5f && origin != null; t += Time.deltaTime)
        {
            origin.position = start + Vector3.up * (0.6f + Mathf.Sin(t * 2.3f) * 0.04f);
            yield return null;
        }
        for (float t = 0f; t < 0.3f && origin != null; t += Time.deltaTime)
        {
            origin.position = start + Vector3.up * (0.6f * (1f - t / 0.3f));
            yield return null;
        }
        if (origin != null) origin.position = start;
        VCHaptics.Pulse(1f, 0.3f);
        if (body != null) body.enabled = true;
        foreach (Behaviour b in paused) if (b != null) b.enabled = true;
        VCPlayerState.SetCurse(60f);
        lastStage = Stage;
        pulse = 1.5f;
        nextEffect = Time.time + 12f;
        Levitating = false;
        VCPlayerHealth.Damage(levitateDamage);
    }
}
