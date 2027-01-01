using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Demodog AI (milestone 26). A fast, pack-hunting creature on the NavMesh.
/// - Prowls near home, walks to noises (<see cref="VCNoise"/>: pebbles, shots, creaks) and chases the player
///   on sight.
/// - Packs: at most <see cref="MaxAttackers"/> dogs hold an attack token at once; the rest circle the player at
///   spread-out slots and wait their turn.
/// - Attacks with a leap and bite. Weapons knock it back (<see cref="VCDamageable"/>).
/// - Fears light: the flashlight beam on its head stuns it and drives it back (and drains the battery a
///   little); it won't step into a burning flare's circle and circles outside it instead.
/// - Optional dormant start: hidden until the player holds <see cref="wakeItem"/> nearby (the basement ambush).
/// - When killed it saves "killed.id" with the next checkpoint; after the player dies it resets to home.
/// Bones are animated by <see cref="VCDemodogBody"/>.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(VCDamageable))]
public class VCDemodog : MonoBehaviour
{
    public enum State { Dormant, Prowl, Investigate, Chase, Circle, Lunge, Recover, Stunned, Dead }

    [Header("Identity")]
    [SerializeField] private string id = "";
    [Tooltip("If set, hidden and still until the player holds this item within wakeRange.")]
    [SerializeField] private string wakeItem = "";
    [SerializeField] private float wakeRange = 12f;
    [SerializeField] private float wakeDelay = 2.5f;
    [SerializeField, TextArea] private string wakeObjective = "";
    [SerializeField, TextArea] private string wakeNote = "";

    [Header("Senses")]
    [SerializeField] private float sight = 14f;
    [SerializeField] private float fieldOfView = 150f;
    [SerializeField] private float hearing = 1f;

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 1.4f;
    [SerializeField] private float runSpeed = 5.2f;
    [SerializeField] private float circleRadius = 4.5f;
    [SerializeField] private float prowlRadius = 5f;

    [Header("Attack")]
    [SerializeField] private float lungeRange = 3.2f;
    [SerializeField] private float biteRange = 1.5f;
    const float LandingGap = 1.2f;
    [SerializeField] private float biteDamage = 12f;
    [SerializeField] private float lungeTime = 0.45f;
    [SerializeField] private float lungeCooldown = 2f;

    [Header("Light and fire")]
    [SerializeField] private float stunTime = 1.5f;
    [SerializeField] private float stunImmunity = 3.5f;
    [SerializeField] private float beamRange = 7f;
    [SerializeField] private float beamAngle = 20f;
    [SerializeField] private float stunBatteryCost = 3f;

    [Header("Sound")]
    [SerializeField] private AudioSource voice;
    [SerializeField] private AudioClip growl;
    [SerializeField] private AudioClip screech;
    [SerializeField] private AudioClip bite;
    [SerializeField] private AudioClip yelp;
    [SerializeField] private AudioClip death;

    public static int MaxAttackers = 2;
    static readonly List<VCDemodog> all = new List<VCDemodog>();
    public static IReadOnlyList<VCDemodog> All => all;

    public State Current => state;
    /// <summary>0 standing, 1 full run.</summary>
    public float Speed01 { get; private set; }
    /// <summary>0..1 through a leap (0 when not leaping).</summary>
    public float LeapT { get; private set; }
    /// <summary>0 shut, 1 petals wide open.</summary>
    public float Mouth { get; private set; }
    /// <summary>A short jolt after a hit (1 fading to 0).</summary>
    public float Flinch { get; private set; }
    public Vector3 LookTarget { get; private set; }
    public bool HasToken => token;

    NavMeshAgent agent;
    VCDamageable health;
    VCFlashlight flashlight;
    Transform head;
    Transform player;
    Collider[] colliders;
    Renderer[] renderers;
    Vector3 home;
    Quaternion homeRot;
    State state;
    bool token;
    float timer, cooldown, immuneUntil, lastSeen = -99f, nextThink, nextGrowl, wakeTimer, screechMouth;
    Vector3 target, lastSeenAt, leapFrom, leapTo, lastPosition;
    string objectiveBefore;
    int slot;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<VCDamageable>();
        colliders = GetComponentsInChildren<Collider>();
        renderers = GetComponentsInChildren<Renderer>();
        home = transform.position;
        homeRot = transform.rotation;
        health.Damaged += OnHurt;
        health.Died += OnDied;
        VCNoise.Made += OnNoise;
        VCCheckpoints.Respawned += OnRespawn;
    }

    void OnEnable() { if (!all.Contains(this)) all.Add(this); }
    void OnDisable() { all.Remove(this); token = false; }

    void OnDestroy()
    {
        VCNoise.Made -= OnNoise;
        VCCheckpoints.Respawned -= OnRespawn;
    }

    void Start()
    {
        if (!string.IsNullOrEmpty(id) && VCPlayerState.Count("killed." + id) > 0) { gameObject.SetActive(false); return; }
        if (!string.IsNullOrEmpty(wakeItem)) Sleep();
        else Enter(State.Prowl);
    }

    // ---------- States ----------

    void Enter(State next)
    {
        state = next;
        timer = 0f;
        if (next != State.Chase && next != State.Lunge && next != State.Recover) token = false;
    }

    void Sleep()
    {
        state = State.Dormant;
        wakeTimer = 0f;
        Show(false);
    }

    void Show(bool on)
    {
        foreach (Renderer r in renderers) if (r != null) r.enabled = on;
        foreach (Collider c in colliders) if (c != null) c.enabled = on;
        if (agent.enabled != on) agent.enabled = on;
    }

    void Wake()
    {
        Show(true);
        if (NavMesh.SamplePosition(home, out NavMeshHit near, 3f, NavMesh.AllAreas)) agent.Warp(near.position);
        else transform.position = home;
        lastPosition = transform.position;
        Debug.Log($"[VecnaCurse] Demodog {name} woke at {transform.position} (on NavMesh: {agent.isOnNavMesh}).");
        transform.rotation = homeRot;
        Say(screech, 1f);
        screechMouth = 1.2f;
        VCAmbience.Scare(80f);
        VCHaptics.Pulse(0.7f, 0.3f);
        if (VCPlayerState.Objective != wakeObjective) objectiveBefore = VCPlayerState.Objective; // a re-wake after a death keeps the original
        if (!string.IsNullOrEmpty(wakeObjective)) VCPlayerState.SetObjective(wakeObjective);
        if (!string.IsNullOrEmpty(wakeNote) && VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(wakeNote, "DEMODOG", 6f);
        lastSeen = Time.time;
        Enter(State.Chase);
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (player == null)
        {
            var origin = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (origin != null) player = origin.transform;
        }
        if (flashlight == null) flashlight = FindFirstObjectByType<VCFlashlight>();
        if (head == null) return;

        float dt = Time.deltaTime;
        timer += dt;
        cooldown -= dt;
        Flinch = Mathf.MoveTowards(Flinch, 0f, dt * 3f);
        screechMouth -= dt;

        if (state == State.Dormant)
        {
            bool ready = VCPlayerState.Count(wakeItem) > 0 && Vector3.Distance(head.position, home) < wakeRange;
            wakeTimer = ready ? wakeTimer + dt : 0f;
            if (wakeTimer >= wakeDelay) Wake();
            return;
        }
        if (state == State.Dead) { Mouth = Mathf.MoveTowards(Mouth, 0.4f, dt); Speed01 = 0f; return; }

        Vector3 feet = PlayerFeet();
        float dist = Flat(feet - transform.position).magnitude;
        bool sees = CanSee(dist);
        if (sees) { lastSeen = Time.time; lastSeenAt = feet; }
        LookTarget = sees || state == State.Chase || state == State.Circle || state == State.Lunge ? head.position : transform.position + transform.forward * 3f + Vector3.up * 0.6f;

        if (state != State.Stunned && state != State.Lunge && Time.time > immuneUntil && LightOnMe()) Stun();

        switch (state)
        {
            case State.Prowl: Prowl(sees); break;
            case State.Investigate: Investigate(sees); break;
            case State.Chase:
            case State.Circle: Hunt(feet, dist, sees); break;
            case State.Lunge: Leap(); break;
            case State.Recover:
                Move(walkSpeed, transform.position - Flat(feet - transform.position).normalized * 1.5f, 0.1f);
                if (timer > 0.8f) Enter(State.Chase);
                break;
            case State.Stunned:
                if (agent.isOnNavMesh) agent.Move(-Flat(feet - transform.position).normalized * 1.6f * dt);
                if (timer > stunTime) Enter(State.Chase);
                break;
        }

        // Keep out of burning flares.
        if (state != State.Lunge && VCFireZone.Near(transform.position, out VCFireZone fire))
        {
            Vector3 away = Flat(transform.position - fire.transform.position);
            if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            if (agent.isOnNavMesh) agent.Move(away.normalized * runSpeed * 0.6f * dt);
        }

        // Measured from the actual movement, so the gait also works when moving without the NavMesh.
        float moved = dt > 0f ? Flat(transform.position - lastPosition).magnitude / dt : 0f;
        lastPosition = transform.position;
        Speed01 = state == State.Lunge ? 1f : Mathf.Lerp(Speed01, Mathf.Clamp01(moved / runSpeed), dt * 10f);
        float mouth = state == State.Lunge ? 1f : state == State.Stunned ? 0.85f : screechMouth > 0f ? 1f
            : (state == State.Chase || state == State.Circle) ? 0.25f + 0.15f * Mathf.Sin(Time.time * 7f) : 0.05f;
        Mouth = Mathf.MoveTowards(Mouth, mouth, dt * 5f);

        if (Time.time > nextGrowl && state != State.Prowl)
        {
            nextGrowl = Time.time + Random.Range(2.5f, 5f);
            Say(growl, 0.7f);
        }
    }

    void Prowl(bool sees)
    {
        if (sees) { Alert(); return; }
        if (Time.time > nextThink || (agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance < 0.4f))
        {
            nextThink = Time.time + Random.Range(4f, 8f);
            Vector3 wander = home + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(1f, prowlRadius);
            if (NavMesh.SamplePosition(wander, out NavMeshHit hit, 2f, NavMesh.AllAreas)) target = hit.position;
        }
        Move(walkSpeed, target, 0.3f);
    }

    void Investigate(bool sees)
    {
        if (sees) { Alert(); return; }
        Move(runSpeed * 0.55f, target, 0.6f);
        if (timer > 12f || (agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance < 0.8f && timer > 1f))
        {
            if (timer > 3.5f) Enter(State.Prowl);
        }
    }

    void Alert()
    {
        Say(screech, 1f);
        screechMouth = 0.8f;
        foreach (VCDemodog d in all)
            if (d != this && d.state != State.Dead && d.state != State.Dormant && Vector3.Distance(d.transform.position, transform.position) < 12f
                && (d.state == State.Prowl || d.state == State.Investigate)) d.Enter(State.Chase);
        Enter(State.Chase);
    }

    void Hunt(Vector3 feet, float dist, bool sees)
    {
        // Lost: go to where the player was last seen.
        if (!sees && Time.time - lastSeen > 8f && dist > 6f)
        {
            target = lastSeenAt;
            Enter(State.Investigate);
            return;
        }
        // A burning flare protects the player: circle outside it.
        if (VCFireZone.Near(feet, out VCFireZone fire))
        {
            token = false;
            state = State.Circle;
            Vector3 c = fire.transform.position;
            Move(runSpeed * 0.6f, c + SlotDirection() * (fire.Radius + 1.2f), 0.3f);
            return;
        }
        if (!token) token = TryTakeToken();
        if (!token)
        {
            state = State.Circle;
            Move(runSpeed * 0.7f, feet + SlotDirection() * circleRadius, 0.3f);
            return;
        }
        state = State.Chase;
        Move(runSpeed, feet, 1.45f);
        if (dist < lungeRange && dist > 0.8f && cooldown <= 0f && sees) StartLeap(feet);
    }

    Vector3 SlotDirection()
    {
        if (Time.time > nextThink)
        {
            nextThink = Time.time + 0.5f;
            int i = 0, n = 0;
            foreach (VCDemodog d in all)
            {
                if (d.state != State.Circle && d != this) continue;
                if (d == this) slot = i;
                i++; n++;
            }
            slot = slot % Mathf.Max(1, n);
        }
        // Spread the waiting dogs round the side of the player they came from.
        Vector3 from = Flat(transform.position - PlayerFeet());
        float baseAngle = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg;
        float angle = baseAngle + (slot % 2 == 0 ? 1f : -1f) * (25f + 30f * (slot / 2)) + Mathf.Sin(Time.time * 0.6f + slot) * 15f;
        return Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
    }

    bool TryTakeToken()
    {
        int held = 0;
        foreach (VCDemodog d in all) if (d.token && d.state != State.Dead) held++;
        return held < MaxAttackers;
    }

    void StartLeap(Vector3 feet)
    {
        leapFrom = transform.position;
        Vector3 dir = Flat(feet - leapFrom).normalized;
        leapTo = feet - dir * LandingGap; // stop short, or the dog's head ends up inside the player's view
        if (NavMesh.SamplePosition(leapTo, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) leapTo = hit.position;
        agent.updatePosition = false;
        if (agent.isOnNavMesh) agent.isStopped = true;
        transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        Say(screech, 0.8f);
        LeapT = 0f;
        Enter(State.Lunge);
    }

    void Leap()
    {
        LeapT = Mathf.Clamp01(timer / lungeTime);
        transform.position = Vector3.Lerp(leapFrom, leapTo, LeapT) + Vector3.up * Mathf.Sin(LeapT * Mathf.PI) * 0.55f;
        if (LeapT < 1f) return;
        if (agent.isOnNavMesh) { agent.Warp(leapTo); agent.isStopped = false; } else transform.position = leapTo;
        agent.updatePosition = true;
        LeapT = 0f;
        cooldown = lungeCooldown;
        Vector3 toHead = head.position - transform.position;
        if (Flat(toHead).magnitude < biteRange && toHead.y < 2.2f)
        {
            Say(bite, 1f);
            VCPlayerHealth.Damage(biteDamage);
            VCHaptics.Pulse(0.9f, 0.2f);
        }
        Enter(State.Recover);
        token = true; // keeps its turn through the recovery
    }

    void Stun()
    {
        immuneUntil = Time.time + stunTime + stunImmunity;
        VCPlayerState.SetLightCharge(Mathf.Max(0f, VCPlayerState.LightCharge - stunBatteryCost));
        Say(yelp, 1f);
        Flinch = 1f;
        if (agent.isOnNavMesh) { agent.isStopped = false; agent.ResetPath(); }
        Enter(State.Stunned);
    }

    void Move(float speed, Vector3 destination, float stop)
    {
        if (!agent.enabled) return;
        if (!agent.isOnNavMesh)
        {
            // No NavMesh here (for example a missing bake): still come at the player in a straight line.
            Vector3 to = Flat(destination - transform.position);
            float step = Mathf.Min(speed * Time.deltaTime, to.magnitude - stop);
            if (step > 0f)
            {
                transform.position += to.normalized * step;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to, Vector3.up), Time.deltaTime * 8f);
            }
            return;
        }
        agent.speed = speed;
        agent.stoppingDistance = stop;
        agent.isStopped = false;
        if ((agent.destination - destination).sqrMagnitude > 0.09f) agent.SetDestination(destination);
    }

    // ---------- Senses ----------

    Vector3 PlayerFeet()
    {
        Vector3 p = head.position;
        if (player != null) p.y = player.position.y;
        else p.y -= 1.6f;
        return p;
    }

    Vector3 Eye => transform.position + Vector3.up * 0.8f + transform.forward * 0.55f;

    bool CanSee(float dist)
    {
        if (VCPlayerState.Health <= 0f) return false;
        if (dist < 2.5f) return true;
        if (dist > sight) return false;
        Vector3 to = head.position - Eye;
        if (Vector3.Angle(Flat(transform.forward), Flat(to)) > fieldOfView * 0.5f) return false;
        return Clear(Eye, head.position);
    }

    bool Clear(Vector3 from, Vector3 to)
    {
        if (!Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return true;
        if (player != null && hit.collider.transform.IsChildOf(player)) return true;
        return hit.collider.transform.IsChildOf(transform);
    }

    bool LightOnMe()
    {
        if (flashlight == null || !flashlight.IsLit || flashlight.Beam == null) return false;
        Transform beam = flashlight.Beam.transform;
        Vector3 to = Eye - beam.position;
        if (to.magnitude > beamRange) return false;
        if (Vector3.Angle(beam.forward, to) > beamAngle) return false;
        return Clear(beam.position, Eye);
    }

    // ---------- Events ----------

    void OnNoise(Vector3 at, float loudness)
    {
        if (state != State.Prowl && state != State.Investigate) return;
        if (Vector3.Distance(at, transform.position) > loudness * hearing) return;
        if (NavMesh.SamplePosition(at, out NavMeshHit hit, 2f, NavMesh.AllAreas)) target = hit.position;
        else target = at;
        Say(growl, 0.6f);
        Enter(State.Investigate);
    }

    void OnHurt(float damage, Vector3 point, Vector3 direction)
    {
        if (state == State.Dead || state == State.Dormant) return;
        Flinch = 1f;
        Say(yelp, 0.9f);
        if (state == State.Lunge)
        {
            // Hit mid-air: knocked out of the leap.
            Vector3 down = transform.position - Vector3.up * Mathf.Sin(LeapT * Mathf.PI) * 0.55f;
            if (agent.isOnNavMesh) agent.Warp(down); else transform.position = down;
            agent.updatePosition = true;
            LeapT = 0f;
        }
        if (agent.isOnNavMesh) agent.Move(Flat(direction).normalized * 0.6f);
        lastSeen = Time.time;
        Enter(State.Recover);
        timer = 0.3f; // a shorter recovery than after a bite
    }

    void OnDied()
    {
        state = State.Dead;
        token = false;
        LeapT = 0f;
        Say(death, 1f);
        agent.enabled = false;
        foreach (Collider c in colliders) if (c != null) c.enabled = false;
        if (!string.IsNullOrEmpty(id)) VCPlayerState.AddItem("killed." + id);
        if (!string.IsNullOrEmpty(wakeObjective) && VCPlayerState.Objective == wakeObjective && !string.IsNullOrEmpty(objectiveBefore))
            VCPlayerState.SetObjective(objectiveBefore);
        Invoke(nameof(Vanish), 25f);
    }

    void Vanish() => gameObject.SetActive(false);

    void OnRespawn(int _)
    {
        if (state == State.Dead || !gameObject.activeInHierarchy) return;
        CancelInvoke();
        if (agent.enabled) { agent.updatePosition = true; if (agent.isOnNavMesh) agent.Warp(home); }
        transform.position = home;
        transform.rotation = homeRot;
        LeapT = 0f;
        token = false;
        if (!string.IsNullOrEmpty(wakeItem)) Sleep();
        else Enter(State.Prowl);
    }

    void Say(AudioClip clip, float volume)
    {
        if (voice == null || clip == null) return;
        voice.pitch = Random.Range(0.9f, 1.1f);
        voice.PlayOneShot(clip, volume);
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
}
