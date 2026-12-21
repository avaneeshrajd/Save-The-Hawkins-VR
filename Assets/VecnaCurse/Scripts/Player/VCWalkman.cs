using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// The Walkman. Music is the only thing that pushes Vecna back: while it plays the curse falls
/// (<see cref="CurseRelief"/> per second) and its symptoms stop. Grab it and pull the trigger to play or stop;
/// B or Y skips to the next tape the player owns. Let go and it clips to the belt and keeps playing.
/// Runs on "battery" items (shared with the flashlight): one battery is <see cref="secondsPerBattery"/> of music.
/// The charge is saved as the "walkman.charge" item (0–100).
/// </summary>
[RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
public class VCWalkman : MonoBehaviour
{
    public const string Item = "walkman";
    public const string ChargeItem = "walkman.charge";
    public const float CurseRelief = 2.5f;

    public static bool Playing { get; private set; }

    [Tooltip("Tape songs in order; tape N is owned when the player holds the item tape.N.")]
    [SerializeField] private AudioClip[] tapes;
    [SerializeField] private string[] tapeNames;
    [Tooltip("Tape 1 is a mixtape: these songs play one after the other, in turn, instead of tapes[0].")]
    [SerializeField] private AudioClip[] mixtape;
    [SerializeField] private string[] mixtapeNames;
    [Tooltip("Seconds skipped at the start of each mixtape song (both files open with silence).")]
    [SerializeField] private float mixtapeStart = 10f;
    [SerializeField] private AudioSource music;
    [SerializeField] private AudioSource clicks;
    [SerializeField] private AudioClip buttonClip;
    [SerializeField] private AudioClip stopClip;
    [SerializeField] private Renderer led;
    [SerializeField] private Transform beltSlot;
    [SerializeField] private float secondsPerBattery = 90f;
    [SerializeField, TextArea] private string firstGrabNote = "";

    XRGrabInteractable grab;
    Rigidbody body;
    Transform head;
    InputAction rightButton, leftButton;
    MaterialPropertyBlock block;
    int mixIndex;
    bool mixStarted;
    float pressTime = -9f;
    bool pressPending;
    const float DoubleClick = 0.35f;
    Coroutine returning;
    VCReturnToSlot slotReturn;
    int track;
    float drained;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        body = GetComponent<Rigidbody>();
        slotReturn = GetComponent<VCReturnToSlot>();
        if (slotReturn == null) slotReturn = gameObject.AddComponent<VCReturnToSlot>();
        slotReturn.SetHome(beltSlot, ToBelt);
        grab.selectEntered.AddListener(OnGrab);
        // Straight back to the belt (Session 29: no more hanging in the air).
        grab.selectExited.AddListener(_ => slotReturn.Send(beltSlot, ToBelt));
        grab.activated.AddListener(_ => TriggerPressed());
        rightButton = new InputAction("WalkmanNextRight", InputActionType.Button, "<XRController>{RightHand}/secondaryButton");
        leftButton = new InputAction("WalkmanNextLeft", InputActionType.Button, "<XRController>{LeftHand}/secondaryButton");
        block = new MaterialPropertyBlock();
        Playing = false;
    }

    void OnEnable() { rightButton.Enable(); leftButton.Enable(); }
    void OnDisable() { rightButton.Disable(); leftButton.Disable(); Stop(false); }
    void OnDestroy() { rightButton.Dispose(); leftButton.Dispose(); }

    void Start()
    {
        var rig = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        var player = rig != null ? rig.GetComponent<CharacterController>() : null;
        if (player != null) foreach (Collider c in GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(player, c);
        if (VCPlayerState.Count(Item) > 0)
        {
            // Owned already (resumed from a checkpoint): the yellow pickup marker must not ride along.
            var owned = GetComponentInChildren<VCCollectableMarker>(true);
            if (owned != null) owned.HideNow();
            ToBelt();
        }
        SetLed(false);
    }

    void OnGrab(SelectEnterEventArgs _)
    {
        if (returning != null) { StopCoroutine(returning); returning = null; }
        if (VCPlayerState.Count(Item) > 0) return;
        // First pickup: tape 1 is inside and the batteries are fresh.
        VCPlayerState.AddItem(Item);
        VCPlayerState.AddItem(ChargeItem, 100);
        if (VCPlayerState.Count("tape.1") == 0) { VCPlayerState.AddItem("tape.1"); VCPlayerState.AddItem("cassette"); }
        if (!string.IsNullOrEmpty(firstGrabNote) && VCBriefing.Instance != null)
            VCBriefing.Instance.ShowLead(firstGrabNote, "WALKMAN", 10f);
        var marker = GetComponentInChildren<VCCollectableMarker>();
        if (marker != null) marker.Collect();
    }

    void ToBelt()
    {
        if (beltSlot == null) return;
        body.isKinematic = true;
        transform.SetParent(beltSlot, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    bool Owns(int index) => index < tapes.Length &&
        (VCPlayerState.Count("tape." + (index + 1)) > 0 || VCPlayerState.Count("got.tape" + (index + 1)) > 0);

    /// <summary>
    /// Session 29: one trigger press plays or stops; two quick presses skip to the next song. A single press
    /// waits <see cref="DoubleClick"/> seconds to see if a second one follows.
    /// </summary>
    void TriggerPressed()
    {
        if (pressPending && Time.unscaledTime - pressTime < DoubleClick)
        {
            pressPending = false;
            NextSong();
            return;
        }
        pressPending = true;
        pressTime = Time.unscaledTime;
    }

    /// <summary>Skips to the next song on the mixtape (or the next tape) and plays it.</summary>
    public void NextSong()
    {
        if (!IsMixtape) { NextTape(); if (!Playing) Play(); return; }
        mixIndex = (mixIndex + 1) % mixtape.Length;
        mixStarted = false; // Play must not skip again
        if (Playing) { Click(buttonClip); PlayMixSong(); mixStarted = true; }
        else Play();
    }

    public void Toggle()
    {
        if (Playing) Stop(true);
        else Play();
    }

    public void Play()
    {
        if (!Owns(track)) { track = 0; while (track < tapes.Length && !Owns(track)) track++; }
        if (track >= tapes.Length) { Click(stopClip); return; }
        if (!HasCharge()) { Click(stopClip); Tag("NO\nBATTERY"); return; }
        Click(buttonClip);
        Playing = true;
        VCAmbience.Ducked = true;
        SetLed(true);
        if (IsMixtape)
        {
            // Each new play starts the other song from last time.
            if (mixStarted) mixIndex = (mixIndex + 1) % mixtape.Length;
            mixStarted = true;
            PlayMixSong();
            return;
        }
        music.clip = tapes[track];
        music.loop = true;
        music.Play();
        Tag("TAPE " + (track + 1) + "\n" + (track < tapeNames.Length ? tapeNames[track] : ""));
    }

    bool IsMixtape => track == 0 && mixtape != null && mixtape.Length > 0;

    /// <summary>Plays the current mixtape song from <see cref="mixtapeStart"/>; Update moves on to the next one.</summary>
    void PlayMixSong()
    {
        mixIndex %= mixtape.Length;
        AudioClip clip = mixtape[mixIndex];
        music.clip = clip;
        music.loop = false;
        music.time = Mathf.Clamp(mixtapeStart, 0f, Mathf.Max(0f, clip.length - 1f));
        music.Play();
        Tag("TAPE 1\n" + (mixIndex < mixtapeNames.Length ? mixtapeNames[mixIndex] : ""));
    }

    void Stop(bool click)
    {
        if (!Playing) return;
        if (click) Click(stopClip);
        if (music != null) music.Stop();
        Playing = false;
        VCAmbience.Ducked = false;
        SetLed(false);
    }

    /// <summary>Skips to the next owned tape (and plays it if music was on).</summary>
    public void NextTape()
    {
        for (int i = 1; i <= tapes.Length; i++)
        {
            int next = (track + i) % tapes.Length;
            if (!Owns(next) || next == track) continue;
            track = next;
            if (Playing) { Playing = false; Play(); }
            else { Click(buttonClip); Tag("TAPE " + (track + 1)); }
            return;
        }
        Click(buttonClip);
    }

    bool HasCharge()
    {
        if (VCPlayerState.Count(ChargeItem) > 0) return true;
        if (!VCPlayerState.UseItem("battery")) return false;
        VCPlayerState.AddItem(ChargeItem, 100);
        Tag("NEW\nBATTERY");
        return true;
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (beltSlot != null && head != null)
        {
            // Front right of the belt, face up so the buttons show.
            Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (flat.sqrMagnitude > 0.01f)
            {
                flat.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, flat);
                beltSlot.SetPositionAndRotation(head.position + right * 0.12f + flat * 0.16f + Vector3.down * 0.62f,
                    Quaternion.LookRotation(-flat, Vector3.up) * Quaternion.Euler(-60f, 0f, 0f));
            }
        }

        if (grab.isSelected)
        {
            var hand = grab.firstInteractorSelecting as XRBaseInteractor;
            InputAction button = hand != null && hand.handedness == InteractorHandedness.Left ? leftButton : rightButton;
            if (button.WasPressedThisFrame()) NextTape();
        }

        if (pressPending && Time.unscaledTime - pressTime >= DoubleClick)
        {
            pressPending = false;
            Toggle();
        }

        if (!Playing) return;
        // Mixtape: when a song ends, the other one starts (skipping its silent opening).
        if (IsMixtape && !music.isPlaying && !AudioListener.pause)
        {
            mixIndex = (mixIndex + 1) % mixtape.Length;
            PlayMixSong();
        }
        // Drain one charge point at a time.
        drained += 100f / secondsPerBattery * Time.deltaTime;
        while (drained >= 1f)
        {
            drained -= 1f;
            VCPlayerState.UseItem(ChargeItem);
            if (VCPlayerState.Count(ChargeItem) <= 0 && !HasCharge()) { Stop(true); Tag("NO\nBATTERY"); return; }
        }
        float blink = 0.6f + 0.4f * Mathf.Sin(Time.time * 6f);
        if (led != null) { block.SetColor("_BaseColor", new Color(1f, 0.15f, 0.1f) * blink * 3f); led.SetPropertyBlock(block); }
    }

    void SetLed(bool on)
    {
        if (led == null) return;
        led.enabled = on;
    }

    void Click(AudioClip clip)
    {
        if (clicks != null && clip != null) clicks.PlayOneShot(clip, 0.8f);
        VCHaptics.Pulse(0.15f, 0.03f);
    }

    static void Tag(string text)
    {
        if (VCWristPanel.Instance != null) VCWristPanel.Instance.ShowTag(text);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Playing = false;
}
