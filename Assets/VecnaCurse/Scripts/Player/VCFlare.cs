using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// A road flare drawn from the chest belt. Light it by pulling the cap off with the other hand (or by pulling
/// the trigger); it then hisses, sparks, smokes and throws red light for <see cref="burnTime"/> seconds, and its
/// <see cref="VCFireZone"/> keeps monsters back. Throw it by letting go. Letting go of an unlit flare puts it
/// back on the belt.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
public class VCFlare : MonoBehaviour
{
    [SerializeField] private Transform cap;
    [SerializeField] private XRSimpleInteractable capGrab;
    [SerializeField] private Light glow;
    [SerializeField] private ParticleSystem sparks;
    [SerializeField] private ParticleSystem smoke;
    [SerializeField] private Renderer tipGlow;
    [SerializeField] private AudioSource hiss;
    [SerializeField] private AudioClip igniteClip;
    [SerializeField] private VCFireZone fireZone;
    [SerializeField] private float burnTime = 30f;
    [SerializeField] private float fadeTime = 5f;
    [SerializeField] private float intensity = 3.5f;

    public const string Item = "flare";

    public bool Lit { get; private set; }
    public bool Spent { get; private set; }

    XRGrabInteractable grab;
    float burnt, seed;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        grab.activated.AddListener(_ => Ignite());
        grab.selectExited.AddListener(OnRelease);
        capGrab.selectEntered.AddListener(_ => StartCoroutine(PopCap()));
        seed = Random.value * 100f;
        glow.enabled = false;
        if (tipGlow != null) tipGlow.enabled = false;
        fireZone.enabled = false;
    }

    void Start()
    {
        var rig = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        var player = rig != null ? rig.GetComponent<CharacterController>() : null;
        if (player != null)
            foreach (Collider c in GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(player, c);
    }

    void OnRelease(SelectExitEventArgs _)
    {
        if (Lit || Spent) return;
        // Not lit: it goes back on the belt rather than littering the floor.
        VCPlayerState.AddItem(Item);
        Destroy(gameObject);
    }

    IEnumerator PopCap()
    {
        yield return null; // let the grab finish before ending it
        if (capGrab.isSelected) capGrab.interactionManager.SelectExit(capGrab.interactorsSelecting[0], capGrab);
        Ignite();
    }

    public void Ignite()
    {
        if (Lit || Spent) return;
        Lit = true;
        capGrab.enabled = false;
        if (cap != null)
        {
            // The cap comes away and drops.
            cap.SetParent(null, true);
            var body = cap.gameObject.AddComponent<Rigidbody>();
            body.mass = 0.02f;
            body.linearVelocity = transform.up * 0.6f + Random.insideUnitSphere * 0.4f;
            foreach (Collider c in cap.GetComponents<Collider>()) c.isTrigger = false;
            Destroy(cap.gameObject, 8f);
        }
        glow.enabled = true;
        if (tipGlow != null) tipGlow.enabled = true;
        sparks.Play();
        smoke.Play();
        if (hiss != null) { hiss.Play(); if (igniteClip != null) hiss.PlayOneShot(igniteClip, 1f); }
        fireZone.enabled = true;
        VCNoise.Make(transform.position, 12f);
        VCHaptics.Pulse(0.6f, 0.2f);
    }

    void Update()
    {
        if (!Lit) return;
        burnt += Time.deltaTime;
        float left = burnTime - burnt;
        float fade = Mathf.Clamp01(left / fadeTime);
        float flicker = 0.75f + 0.5f * Mathf.PerlinNoise(seed, Time.time * 9f);
        glow.intensity = intensity * flicker * fade;
        if (hiss != null) hiss.volume = 0.7f * fade;
        if (left <= 0f) BurnOut();
    }

    void BurnOut()
    {
        Lit = false;
        Spent = true;
        glow.enabled = false;
        if (tipGlow != null) tipGlow.enabled = false;
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (hiss != null) hiss.Stop();
        fireZone.enabled = false;
        Destroy(gameObject, 20f);
    }
}
