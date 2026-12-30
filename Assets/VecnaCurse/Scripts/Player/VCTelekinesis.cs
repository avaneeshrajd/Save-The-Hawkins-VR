using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Milestone 29: telekinesis Push, Chapter 1's power. Unlocked when the player reaches 60% of the chapter's
/// checkpoints (<see cref="unlockAtPercent"/>). With an EMPTY hand, hold the trigger and thrust the hand forward:
/// a force blast leaves the palm. In a cone in front of the hand it knocks back and hurts demodogs, staggers a
/// Demogorgon, shoves loose physics objects, swings doors and drawers open and tears vine traps apart.
/// Each push costs energy (the PSI bar on the watch), which refills slowly after a short rest. Using it gives a
/// nosebleed: a red pulse at the edge of sight, a ringing sound and a strong haptic kick.
/// </summary>
public class VCTelekinesis : MonoBehaviour
{
    [SerializeField] private Transform leftHand, rightHand;
    [SerializeField] private NearFarInteractor leftInteractor, rightInteractor;
    [SerializeField] private AudioSource sound;
    [SerializeField] private AudioClip pushClip, emptyClip;
    [SerializeField] private Renderer shockwave;

    [Header("Unlock")]
    [SerializeField, Range(0f, 1f)] private float unlockAtPercent = 0.6f;
    [SerializeField, TextArea] private string unlockNote =
        "Something tears open inside your head. Your nose is bleeding.\nPUSH: with an empty hand, hold the trigger and thrust your palm forward.\nIt drains your PSI energy (watch). Rest to refill it.";

    [Header("Push")]
    [SerializeField] private float cost = 34f;
    [SerializeField] private float thrustSpeed = 1.3f;
    [SerializeField] private float range = 7f;
    [SerializeField] private float coneAngle = 38f;
    [SerializeField] private float damage = 14f;
    [SerializeField] private float force = 9f;
    [SerializeField] private float regenPerSecond = 7f;
    [SerializeField] private float regenDelay = 1.5f;

    InputAction leftTrigger, rightTrigger;
    Vector3 lastLeft, lastRight;
    bool leftSpent, rightSpent;
    float lastUse = -99f, wave;
    Vector3 waveFrom, waveDir;
    readonly Collider[] hits = new Collider[48];

    void Awake()
    {
        leftTrigger = new InputAction("PushLeft", InputActionType.Button, "<XRController>{LeftHand}/triggerPressed");
        rightTrigger = new InputAction("PushRight", InputActionType.Button, "<XRController>{RightHand}/triggerPressed");
        if (shockwave != null) shockwave.enabled = false;
    }

    void OnEnable() { leftTrigger.Enable(); rightTrigger.Enable(); VCCheckpoints.Reached += OnReached; }
    void OnDisable() { leftTrigger.Disable(); rightTrigger.Disable(); VCCheckpoints.Reached -= OnReached; }
    void OnDestroy() { leftTrigger.Dispose(); rightTrigger.Dispose(); }

    void OnReached(int number)
    {
        if (VCPlayerState.PowerUnlocked || VCCheckpoints.Instance == null) return;
        int planned = VCCheckpoints.Instance.PlannedRings;
        if (number < Mathf.CeilToInt(planned * unlockAtPercent)) return;
        Unlock();
    }

    /// <summary>Gives the power (also used by the test menu).</summary>
    public void Unlock()
    {
        VCPlayerState.UnlockPower();
        VCPlayerState.SetEnergy(VCPlayerState.MaxEnergy);
        if (VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(unlockNote, "POWER UNLOCKED", 12f);
        if (sound != null && pushClip != null) sound.PlayOneShot(pushClip, 0.8f);
        VCHaptics.Pulse(1f, 0.4f);
    }

    void Update()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Hand(leftHand, leftInteractor, leftTrigger, ref lastLeft, ref leftSpent, dt);
        Hand(rightHand, rightInteractor, rightTrigger, ref lastRight, ref rightSpent, dt);

        if (VCPlayerState.PowerUnlocked && Time.time - lastUse > regenDelay && VCPlayerState.Energy < VCPlayerState.MaxEnergy)
            VCPlayerState.SetEnergy(VCPlayerState.Energy + regenPerSecond * dt);

        if (shockwave != null && wave > 0f)
        {
            wave = Mathf.Max(0f, wave - dt * 3f);
            float k = 1f - wave;
            shockwave.enabled = wave > 0f;
            shockwave.transform.SetPositionAndRotation(waveFrom + waveDir * (k * 2.5f), Quaternion.LookRotation(waveDir));
            shockwave.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 3f, k);
        }
    }

    void Hand(Transform hand, NearFarInteractor interactor, InputAction trigger, ref Vector3 last, ref bool spent, float dt)
    {
        if (hand == null) return;
        Vector3 velocity = (hand.position - last) / dt;
        last = hand.position;
        if (!trigger.IsPressed()) { spent = false; return; }
        if (spent || !VCPlayerState.PowerUnlocked) return;
        if (interactor != null && interactor.hasSelection) return; // the trigger belongs to whatever is held
        // A forward thrust: fast, and roughly along the way the palm faces.
        if (velocity.magnitude < thrustSpeed || Vector3.Angle(velocity, hand.forward) > 60f) return;
        spent = true;
        if (VCPlayerState.Energy < cost)
        {
            if (sound != null && emptyClip != null) sound.PlayOneShot(emptyClip, 0.7f);
            VCHaptics.Pulse(0.2f, 0.05f);
            return;
        }
        Push(hand.position, Vector3.Lerp(velocity.normalized, hand.forward, 0.5f).normalized);
    }

    /// <summary>Fires one push from a point along a direction (also used by tests).</summary>
    public void Push(Vector3 from, Vector3 dir)
    {
        lastUse = Time.time;
        VCPlayerState.SetEnergy(VCPlayerState.Energy - cost);
        if (sound != null && pushClip != null) sound.PlayOneShot(pushClip, 1f);
        VCHaptics.Pulse(1f, 0.25f);
        VCNoise.Make(from, 8f);
        wave = 1f;
        waveFrom = from;
        waveDir = dir;
        if (VCScreenFader.Instance != null) StartCoroutine(Nosebleed());

        int n = Physics.OverlapSphereNonAlloc(from + dir * (range * 0.5f), range * 0.55f, hits, ~0, QueryTriggerInteraction.Ignore);
        var done = new System.Collections.Generic.HashSet<Object>();
        for (int i = 0; i < n; i++)
        {
            Collider c = hits[i];
            Vector3 to = c.bounds.center - from;
            if (to.magnitude > range || Vector3.Angle(dir, to) > coneAngle) continue;
            float falloff = 1f - Mathf.Clamp01(to.magnitude / range) * 0.6f;

            var trap = c.GetComponentInParent<VCVineTrap>();
            var target = c.GetComponentInParent<VCDamageable>();
            if (target != null && done.Add(target))
            {
                float dmg = trap != null ? 9999f : c.GetComponentInParent<VCDemogorgon>() != null ? 35f : damage * falloff;
                target.TakeHit(dmg, c.bounds.center, dir);
            }
            // Shove demodogs a couple of metres back along the floor.
            var dog = c.GetComponentInParent<VCDemodog>();
            if (dog != null && done.Add(dog))
            {
                var agent = dog.GetComponent<UnityEngine.AI.NavMeshAgent>();
                Vector3 flat = new Vector3(dir.x, 0f, dir.z).normalized;
                if (agent != null && agent.isOnNavMesh &&
                    UnityEngine.AI.NavMesh.SamplePosition(dog.transform.position + flat * 2.2f * falloff, out UnityEngine.AI.NavMeshHit nh, 1.5f, UnityEngine.AI.NavMesh.AllAreas))
                    agent.Warp(nh.position);
            }
            var open = c.GetComponentInParent<VCOpenable>();
            if (open != null && done.Add(open) && !open.Locked) open.OpenFully();
            Rigidbody rb = c.attachedRigidbody;
            if (rb != null && !rb.isKinematic && done.Add(rb)) rb.AddForce(dir * force * falloff, ForceMode.VelocityChange);
        }
    }

    System.Collections.IEnumerator Nosebleed()
    {
        var fader = VCScreenFader.Instance;
        fader.SetColour(new Color(0.55f, 0f, 0f));
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            fader.SetAlpha(Mathf.Sin(t / 0.5f * Mathf.PI) * 0.35f);
            yield return null;
        }
        fader.SetAlpha(0f);
        fader.SetColour(Color.black);
    }
}
