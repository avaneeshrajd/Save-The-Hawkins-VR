using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Milestone 27: the Demogorgon. It is nearly blind and hunts by sound.
/// - Patrols slowly between points. Hears VCNoise events (gunshots, flares, pebbles, creaks) and the player's own
///   footsteps: walking makes noise in proportion to speed, crouching (head low) or standing still makes none.
/// - A heard sound sends it to investigate; a loud or close one, or the player brushing past it, starts a hunt.
///   With no new sound for a while it searches the spot, then goes back to patrolling.
/// - Up close it swings for heavy damage. It fears fire: a burning flare near it, or between it and the player,
///   makes it shriek and back off. Heavy hits stagger it; it can be killed, but it takes most of a box of ammo.
/// Animations come from the model's own clips through a controller built by VecnaCurseDemogorgonBuilder.
/// </summary>
[RequireComponent(typeof(NavMeshAgent), typeof(VCDamageable))]
public class VCDemogorgon : MonoBehaviour
{
    public enum State { Patrol, Investigate, Hunt, Search, Attack, Flee, Stagger, Dead }

    [SerializeField] private string id = "demogorgon";
    [SerializeField] private Transform[] patrol;
    [SerializeField] private Animator animator;
    [SerializeField] private AudioSource voice;
    [SerializeField] private AudioClip roar, hiss, swingClip;

    [Header("Senses")]
    [Tooltip("A sound of loudness L is heard up to L x this many metres away.")]
    [SerializeField] private float hearingScale = 4f;
    [Tooltip("Head height below this (metres above the feet) counts as crouching: silent footsteps.")]
    [SerializeField] private float crouchHeight = 1.15f;
    [SerializeField] private float touchRange = 2.5f;
    [SerializeField] private float loseSeconds = 6f;
    [Tooltip("Beyond this distance from the player it does nothing at all (saves the Quest some work).")]
    [SerializeField] private float activeRange = 70f;

    [Header("Movement and attack")]
    [SerializeField] private float walkSpeed = 1.4f;
    [SerializeField] private float runSpeed = 4.6f;
    [SerializeField] private float attackRange = 2.1f;
    [SerializeField] private float damage = 34f;
    [SerializeField] private float attackCooldown = 2.2f;
    [SerializeField] private float fearRadius = 5f;

    public State Current => state;
    public static VCDemogorgon Nearest { get; private set; }

    NavMeshAgent agent;
    VCDamageable health;
    Transform head;
    State state = State.Patrol;
    Vector3 home, target;
    Quaternion homeRot;
    float timer, lastHeard = -99f, cooldown, stepNoise, staggerUntil;
    int patrolIndex;
    string anim;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<VCDamageable>();
        home = transform.position;
        homeRot = transform.rotation;
        health.Damaged += OnHurt;
        health.Died += OnDied;
    }

    void OnEnable()
    {
        VCNoise.Made += OnNoise;
        VCCheckpoints.Respawned += OnRespawn;
    }

    void OnDisable()
    {
        VCNoise.Made -= OnNoise;
        VCCheckpoints.Respawned -= OnRespawn;
    }

    void Start()
    {
        if (VCPlayerState.Count("killed." + id) > 0) { gameObject.SetActive(false); return; }
        if (NavMesh.SamplePosition(home, out NavMeshHit hit, 3f, NavMesh.AllAreas)) { home = hit.position; agent.Warp(home); }
        Enter(State.Patrol);
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (head == null || state == State.Dead) return;
        float toPlayer = Vector3.Distance(Flat(head.position), Flat(transform.position));
        if (toPlayer > activeRange) { Halt(); return; }
        if (Nearest == null || toPlayer < Vector3.Distance(Flat(head.position), Flat(Nearest.transform.position))) Nearest = this;

        float dt = Time.deltaTime;
        timer += dt;
        cooldown -= dt;
        Footsteps(dt, toPlayer);

        // Fire first: never walk into a flare.
        if (state != State.Flee && state != State.Stagger && (VCFireZone.Near(transform.position, out VCFireZone fire) || FireBetween(out fire)))
        {
            target = transform.position + Flat(transform.position - fire.transform.position).normalized * (fire.Radius + fearRadius);
            Say(hiss, 1f);
            Enter(State.Flee);
        }

        switch (state)
        {
            case State.Patrol:
                if (patrol != null && patrol.Length > 0)
                {
                    Vector3 p = patrol[patrolIndex % patrol.Length].position;
                    Move(walkSpeed, p, 0.5f);
                    if (Arrived(p, 1f)) patrolIndex++;
                }
                else Halt();
                break;
            case State.Investigate:
                Move(walkSpeed * 1.5f, target, 1f);
                if (Arrived(target, 1.5f)) Enter(State.Search);
                break;
            case State.Hunt:
                Move(runSpeed, target, attackRange * 0.8f);
                if (toPlayer < attackRange && cooldown <= 0f) Enter(State.Attack);
                else if (Time.time - lastHeard > loseSeconds && Arrived(target, 2f)) Enter(State.Search);
                break;
            case State.Search:
                Halt();
                if (timer > 3f) Enter(State.Patrol);
                break;
            case State.Attack:
                Halt();
                Face(head.position, dt);
                if (timer > 0.55f && timer - dt <= 0.55f && toPlayer < attackRange + 0.4f) VCPlayerHealth.Damage(damage);
                if (timer > 1.2f) { cooldown = attackCooldown; Enter(State.Hunt); }
                break;
            case State.Flee:
                Move(runSpeed, target, 0.5f);
                if (timer > 3.5f || Arrived(target, 1f)) Enter(lastHeard > Time.time - loseSeconds ? State.Search : State.Patrol);
                break;
            case State.Stagger:
                Halt();
                if (Time.time > staggerUntil) Enter(State.Hunt);
                break;
        }
        Animate();
    }

    // ---- Senses ----

    /// <summary>The player's footsteps: noise grows with walking speed; crouched or still is silent.</summary>
    void Footsteps(float dt, float toPlayer)
    {
        stepNoise -= dt;
        if (stepNoise > 0f) return;
        stepNoise = 0.4f;
        Vector3 v = VelocityOfHead(0.4f);
        float speed = Flat(v).magnitude;
        float feet = FeetY();
        bool crouched = head.position.y - feet < crouchHeight;
        if (speed > 0.35f && !crouched) Hear(head.position, Mathf.Lerp(1f, 3.5f, (speed - 0.35f) / 2.5f), toPlayer);
        // Brushing right past it gives the player away, crouched or not.
        if (toPlayer < (crouched ? 1.2f : touchRange)) Hear(head.position, 99f, toPlayer);
    }

    Vector3 lastHead;
    float lastHeadTime;

    Vector3 VelocityOfHead(float window)
    {
        Vector3 v = lastHeadTime > 0f ? (head.position - lastHead) / Mathf.Max(0.01f, Time.time - lastHeadTime) : Vector3.zero;
        lastHead = head.position;
        lastHeadTime = Time.time;
        return v;
    }

    float FeetY()
    {
        return Physics.Raycast(head.position, Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : head.position.y - 1.6f;
    }

    void OnNoise(Vector3 at, float loudness)
    {
        if (head == null || state == State.Dead || !isActiveAndEnabled) return;
        Hear(at, loudness, Vector3.Distance(Flat(head.position), Flat(transform.position)));
    }

    void Hear(Vector3 at, float loudness, float toPlayer)
    {
        if (toPlayer > activeRange) return;
        float d = Vector3.Distance(at, transform.position);
        if (d > loudness * hearingScale) return;
        target = at;
        lastHeard = Time.time;
        if (state == State.Flee || state == State.Stagger || state == State.Attack) return;
        bool alarming = loudness >= 10f || d < 6f || state == State.Hunt;
        if (alarming && state != State.Hunt) Say(roar, 1f);
        Enter(alarming ? State.Hunt : State.Investigate);
    }

    bool FireBetween(out VCFireZone zone)
    {
        zone = null;
        if (state != State.Hunt && state != State.Investigate) return false;
        foreach (VCFireZone f in VCFireZone.Active)
        {
            if (f == null) continue;
            Vector3 a = Flat(transform.position), b = Flat(target), c = Flat(f.transform.position);
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(c - a, ab) / Mathf.Max(0.01f, ab.sqrMagnitude));
            if (Vector3.Distance(a + ab * t, c) < f.Radius + 0.5f && Vector3.Distance(a, c) < fearRadius + f.Radius) { zone = f; return true; }
        }
        return false;
    }

    // ---- Reactions ----

    void OnHurt(float amount, Vector3 point, Vector3 direction)
    {
        if (state == State.Dead) return;
        target = head != null ? head.position : point;
        lastHeard = Time.time;
        if (amount >= 30f)
        {
            staggerUntil = Time.time + 1.4f;
            Say(roar, 1f);
            Enter(State.Stagger);
        }
        else if (state != State.Attack) Enter(State.Hunt);
    }

    void OnDied()
    {
        Enter(State.Dead);
        Halt();
        agent.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        VCPlayerState.AddItem("killed." + id);
        Say(roar, 1f);
    }

    void OnRespawn(int _)
    {
        if (state == State.Dead) return;
        if (agent.enabled && agent.isOnNavMesh) agent.Warp(home);
        transform.rotation = homeRot;
        health.Restore();
        lastHeard = -99f;
        Enter(State.Patrol);
    }

    // ---- Helpers ----

    void Enter(State next)
    {
        state = next;
        timer = 0f;
    }

    void Move(float speed, Vector3 to, float stop)
    {
        if (!agent.enabled || !agent.isOnNavMesh) return;
        agent.isStopped = false;
        agent.speed = speed;
        agent.stoppingDistance = stop;
        if ((agent.destination - to).sqrMagnitude > 0.25f) agent.SetDestination(to);
    }

    void Halt()
    {
        if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
    }

    bool Arrived(Vector3 p, float within) => Vector3.Distance(Flat(transform.position), Flat(p)) < within;

    void Face(Vector3 p, float dt)
    {
        Vector3 to = Flat(p - transform.position);
        if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), dt * 6f);
    }

    void Animate()
    {
        if (animator == null) return;
        string want;
        float speed = agent.enabled ? agent.velocity.magnitude : 0f;
        switch (state)
        {
            case State.Attack: want = "Swing"; break;
            case State.Search: want = "Search"; break;
            case State.Stagger: want = "Hit"; break;
            case State.Dead: want = "Destroy"; break;
            default: want = speed > 2.5f ? "Hunt" : speed > 0.2f ? "Walk" : "Idle"; break;
        }
        if (want == anim) return;
        if (want == "Swing") Say(swingClip, 0.9f);
        anim = want;
        animator.CrossFadeInFixedTime(want, 0.2f);
    }

    void Say(AudioClip clip, float volume)
    {
        if (voice != null && clip != null) voice.PlayOneShot(clip, volume);
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
