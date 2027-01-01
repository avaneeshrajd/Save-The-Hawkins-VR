using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;

/// <summary>
/// Milestone 28: a vine trap. A dark, faintly twitching patch on the ground. Step on it and vines burst up and
/// wrap the player's legs: the player is held in place and takes damage over time. Break free by hitting the
/// vines (bat, revolver, pebbles all go through <see cref="VCDamageable"/>) or by burning them with a flare.
/// Freed, the vines shrivel back into the ground and the trap re-arms after a while. Respawning releases it.
/// The vines are built by VecnaCurseVineTrapBuilder as chains of segments under "Vines"; this script only raises,
/// sways and lowers them.
/// </summary>
[RequireComponent(typeof(VCDamageable))]
public class VCVineTrap : MonoBehaviour
{
    [SerializeField] private float radius = 0.9f;
    [SerializeField] private float holdRadius = 0.25f;
    [SerializeField] private float damagePerSecond = 2.5f;
    [SerializeField] private float rearmSeconds = 25f;
    [Tooltip("The vines let go at this health: a trap hurts and delays, but never kills on its own.")]
    [SerializeField] private float mercyHealth = 15f;
    [SerializeField] private Transform vines;
    [SerializeField] private Collider body;
    [SerializeField] private AudioSource sound;
    [SerializeField] private AudioClip grabClip, burnClip;
    [SerializeField, TextArea] private string firstNote = "Vines! You're caught.\nHit them with the bat, shoot them, or burn them with a flare.";

    public bool Holding { get; private set; }
    public static bool AnyHolding => holding > 0;
    static int holding;
    static bool noteShown;

    VCDamageable health;
    XROrigin origin;
    CharacterController player;
    Transform head;
    float rise, rearmAt, tick;
    readonly List<(Transform t, Quaternion rest, float phase)> segments = new List<(Transform, Quaternion, float)>();

    void Awake()
    {
        health = GetComponent<VCDamageable>();
        health.Died += Release;
        if (vines != null)
            foreach (Transform t in vines.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Seg")) segments.Add((t, t.localRotation, Random.value * 6.28f));
        if (body != null) body.enabled = false;
        SetRise(0f);
    }

    void OnEnable() => VCCheckpoints.Respawned += OnRespawn;
    void OnDisable() { VCCheckpoints.Respawned -= OnRespawn; if (Holding) { Holding = false; holding--; } }

    void Start()
    {
        origin = FindFirstObjectByType<XROrigin>();
        player = origin != null ? origin.GetComponent<CharacterController>() : null;
        if (player != null && body != null) Physics.IgnoreCollision(player, body);
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (head == null) return;
        float dt = Time.deltaTime;
        Vector3 flatHead = new Vector3(head.position.x, transform.position.y, head.position.z);
        float d = Vector3.Distance(flatHead, transform.position);

        if (!Holding)
        {
            rise = Mathf.MoveTowards(rise, 0f, dt * 1.5f);
            bool armed = Time.time >= rearmAt && !AnyHolding && VCPlayerState.Health > mercyHealth;
            bool feetLow = Mathf.Abs(head.position.y - transform.position.y) < 2.3f;
            if (armed && feetLow && d < radius) Grab();
        }
        else
        {
            rise = Mathf.MoveTowards(rise, 1f, dt * 4f);
            // Burned by a nearby flare: let go at once.
            if (VCFireZone.Near(transform.position, out _))
            {
                if (sound != null && burnClip != null) sound.PlayOneShot(burnClip, 1f);
                health.TakeHit(9999f, transform.position, Vector3.up);
                return;
            }
            // Held: pull the rig back so the head stays over the trap.
            if (d > holdRadius && origin != null)
            {
                Vector3 pull = (transform.position - flatHead).normalized * (d - holdRadius);
                if (player != null) player.enabled = false;
                origin.transform.position += pull;
                if (player != null) player.enabled = true;
            }
            if (VCPlayerState.Health <= mercyHealth) { Release(); return; }
            tick += dt;
            if (tick >= 0.5f) { tick = 0f; VCPlayerHealth.Damage(damagePerSecond * 0.5f); VCHaptics.Pulse(0.35f, 0.08f); }
        }
        SetRise(rise);
    }

    void Grab()
    {
        Holding = true;
        holding++;
        health.Restore();
        if (body != null) body.enabled = true;
        if (sound != null && grabClip != null) sound.PlayOneShot(grabClip, 1f);
        VCHaptics.Pulse(0.8f, 0.3f);
        VCNoise.Make(transform.position, 6f);
        if (!noteShown && VCBriefing.Instance != null) { noteShown = true; VCBriefing.Instance.ShowLead(firstNote, "TRAPPED", 6f); }
    }

    void Release()
    {
        if (!Holding) return;
        Holding = false;
        holding--;
        rearmAt = Time.time + rearmSeconds;
        if (body != null) body.enabled = false;
    }

    void OnRespawn(int _)
    {
        Release();
        rise = 0f;
        rearmAt = Time.time + 3f;
        SetRise(0f);
    }

    /// <summary>0 = flat in the ground, 1 = up and coiled round the legs, with a slow writhe.</summary>
    void SetRise(float k)
    {
        if (vines == null) return;
        vines.localScale = new Vector3(1f, Mathf.Max(0.02f, k), 1f);
        float writhe = Holding ? 1f : 0.25f;
        foreach (var (t, rest, phase) in segments)
            t.localRotation = rest * Quaternion.Euler(Mathf.Sin(Time.time * 3f + phase) * 12f * writhe, 0f, Mathf.Cos(Time.time * 2.3f + phase) * 10f * writhe);
    }
}
