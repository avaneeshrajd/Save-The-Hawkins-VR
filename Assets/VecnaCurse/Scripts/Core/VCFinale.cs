using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Milestone 34 (Act 5): the Mindscape finale. Once all <see cref="clocksNeeded"/> clocks are smashed, Vecna rises
/// at the far side of the arena and lifts the player off the ground (walking and gravity stop, damage every
/// second). Only music breaks his hold: with the Walkman playing for <see cref="musicSeconds"/>, the player drops
/// free, Vecna is thrown back and fades, and the exit rift opens (through <see cref="VCPortalGate"/> on the item
/// "vecna.broken"). Dying resets the hold; the clocks stay smashed.
/// </summary>
public class VCFinale : MonoBehaviour
{
    public const string DoneItem = "vecna.broken";

    [SerializeField] private string clockItem = "clock";
    [SerializeField] private int clocksNeeded = 4;
    [SerializeField] private GameObject vecna;
    [SerializeField] private Light vecnaLight;
    [SerializeField] private AudioSource voice;
    [SerializeField] private AudioClip roarClip, screamClip;
    [SerializeField] private float liftHeight = 1.4f;
    [SerializeField] private float damagePerSecond = 2.5f;
    [SerializeField] private float musicSeconds = 3f;
    [SerializeField, TextArea] private string holdObjective = "Vecna has you! Play your Walkman: music breaks his hold.";
    [SerializeField, TextArea] private string holdNote = "He's lifting you. Your body won't move.\nPLAY THE WALKMAN (grab it from your belt, pull the trigger).";
    [SerializeField, TextArea] private string doneObjective = "Escape through the rift!";

    public bool Holding { get; private set; }

    Transform origin;
    CharacterController body;
    readonly List<Behaviour> paused = new List<Behaviour>();
    Vector3 start;
    float music, tick;

    void OnEnable() => VCCheckpoints.Respawned += OnRespawn;
    void OnDisable() => VCCheckpoints.Respawned -= OnRespawn;

    void Start()
    {
        var rig = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        origin = rig != null ? rig.transform : null;
        body = rig != null ? rig.GetComponent<CharacterController>() : null;
        if (vecna != null) vecna.SetActive(false);
    }

    void Update()
    {
        if (VCPlayerState.Count(DoneItem) > 0) return;
        if (!Holding)
        {
            if (VCPlayerState.Count(clockItem) >= clocksNeeded && origin != null) StartCoroutine(Rise());
            return;
        }
        float dt = Time.deltaTime;
        origin.position = start + Vector3.up * (liftHeight + Mathf.Sin(Time.time * 1.7f) * 0.06f);
        if (vecna != null && Camera.main != null)
        {
            Vector3 to = Camera.main.transform.position - vecna.transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) vecna.transform.rotation = Quaternion.Slerp(vecna.transform.rotation, Quaternion.LookRotation(to), dt * 2f);
        }
        // Keep the curse just under the ordinary levitation threshold: this hold replaces it.
        VCPlayerState.SetCurse(Mathf.Min(95f, Mathf.Max(VCPlayerState.Curse, 85f)));
        tick += dt;
        if (tick >= 1f) { tick = 0f; VCPlayerHealth.Damage(damagePerSecond); VCHaptics.Pulse(0.3f, 0.1f); }
        music = VCWalkman.Playing ? music + dt : Mathf.Max(0f, music - dt * 0.5f);
        if (music >= musicSeconds) StartCoroutine(Break());
    }

    IEnumerator Rise()
    {
        Holding = true;
        music = 0f;
        if (vecna != null) vecna.SetActive(true);
        if (voice != null && roarClip != null) voice.PlayOneShot(roarClip, 1f);
        if (VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(holdNote, "VECNA", 8f);
        VCPlayerState.SetObjective(holdObjective);
        start = origin.position;
        paused.Clear();
        foreach (Behaviour b in origin.GetComponentsInChildren<Behaviour>())
            if (b.enabled && (b.GetType().Name.EndsWith("Provider") || b.GetType().Name.Contains("BodyTransformer"))) { b.enabled = false; paused.Add(b); }
        if (body != null) body.enabled = false;
        for (float t = 0f; t < 2f && Holding; t += Time.deltaTime)
        {
            origin.position = start + Vector3.up * (liftHeight * Mathf.SmoothStep(0f, 1f, t / 2f));
            if (vecnaLight != null) vecnaLight.intensity = Mathf.Lerp(0f, 6f, t / 2f);
            yield return null;
        }
    }

    IEnumerator Break()
    {
        Holding = false;
        VCPlayerState.AddItem(DoneItem);
        if (voice != null && screamClip != null) voice.PlayOneShot(screamClip, 1f);
        VCHaptics.Pulse(1f, 0.5f);
        Vector3 from = origin.position;
        for (float t = 0f; t < 0.4f; t += Time.deltaTime) { origin.position = Vector3.Lerp(from, start, t / 0.4f); yield return null; }
        Release();
        VCPlayerState.SetCurse(30f);
        VCPlayerState.SetObjective(doneObjective);
        if (vecna != null)
        {
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                vecna.transform.position += vecna.transform.forward * -2f * Time.deltaTime + Vector3.up * Time.deltaTime;
                if (vecnaLight != null) vecnaLight.intensity = Mathf.Lerp(6f, 0f, t / 1.5f);
                yield return null;
            }
            vecna.SetActive(false);
        }
    }

    void Release()
    {
        if (origin != null) origin.position = start;
        if (body != null) body.enabled = true;
        foreach (Behaviour b in paused) if (b != null) b.enabled = true;
        paused.Clear();
    }

    void OnRespawn(int _)
    {
        if (!Holding) return;
        StopAllCoroutines();
        Holding = false;
        Release();
        if (vecna != null) vecna.SetActive(false);
    }
}
