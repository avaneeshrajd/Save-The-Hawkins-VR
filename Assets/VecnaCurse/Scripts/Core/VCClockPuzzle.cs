using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// The grandfather clock puzzle. Each hand is grabbed and turned around the dial by moving the controller in
/// a circle. When the hands read the target time (7:15, written on the back of memory photo 2) the clock
/// chimes, the hands lock and the trunk door swings open to show the key.
/// </summary>
public class VCClockPuzzle : MonoBehaviour
{
    [SerializeField] private Transform hourHand;
    [SerializeField] private Transform minuteHand;
    [SerializeField] private XRSimpleInteractable hourGrab;
    [SerializeField] private XRSimpleInteractable minuteGrab;
    [SerializeField] private VCOpenable trunkDoor;
    [SerializeField] private AudioSource chime;
    [SerializeField] private AudioSource tick;
    [SerializeField] private int targetHour = 7;
    [SerializeField] private int targetMinute = 15;
    [SerializeField] private float startHour = 110f;   // hand angles in degrees clockwise from 12
    [SerializeField] private float startMinute = 240f;
    [SerializeField, TextArea] private string solvedObjective = "Take the key from inside the clock.";

    Quaternion hourRest, minuteRest;
    float hourAngle, minuteAngle, lastTick;
    Transform holding;
    bool holdingHour, solved;

    public bool Solved => solved;

    Vector3 Front => transform.forward;   // the dial faces the clock's +Z

    void Awake()
    {
        hourRest = hourHand.localRotation;
        minuteRest = minuteHand.localRotation;
        hourAngle = startHour;
        minuteAngle = startMinute;
        Apply();
        hourGrab.selectEntered.AddListener(a => Grab(a, true));
        minuteGrab.selectEntered.AddListener(a => Grab(a, false));
        hourGrab.selectExited.AddListener(_ => holding = null);
        minuteGrab.selectExited.AddListener(_ => holding = null);
    }

    void Start()
    {
        // Resumed from a checkpoint after the puzzle: hands at the answer, trunk open, quietly.
        if (VCPlayerState.Count("clock.solved") == 0) return;
        solved = true;
        hourAngle = (targetHour % 12) * 30f + targetMinute * 0.5f;
        minuteAngle = targetMinute * 6f;
        Apply();
        hourGrab.enabled = false;
        minuteGrab.enabled = false;
        if (trunkDoor != null) trunkDoor.OpenFully();
    }

    void Grab(SelectEnterEventArgs args, bool hour)
    {
        if (solved) return;
        holding = args.interactorObject.GetAttachTransform(hour ? hourGrab : minuteGrab);
        holdingHour = hour;
    }

    /// <summary>Clockwise angle from 12 o'clock of a world point around the dial centre.</summary>
    float AngleOf(Vector3 world)
    {
        Vector3 v = world - hourHand.position;
        Vector3 right = Vector3.Cross(Vector3.up, -Front); // the viewer's right when facing the dial
        return Mathf.Repeat(Mathf.Atan2(Vector3.Dot(v, right), Vector3.Dot(v, Vector3.up)) * Mathf.Rad2Deg, 360f);
    }

    float stuck;
    bool hinted;

    void Update()
    {
        // Safety net: three minutes after the clue photo with no answer, the clock "reminds" the player.
        if (!solved && !hinted && VCPlayerState.Count("memory.2") > 0)
        {
            stuck += Time.deltaTime;
            if (stuck > 180f)
            {
                hinted = true;
                if (chime != null) chime.PlayOneShot(chime.clip, 0.5f);
                if (VCBriefing.Instance != null)
                    VCBriefing.Instance.ShowLead("His mother's note on the back of the photo: quarter past seven. Turn the clock's hands to it.", "HINT", 8f);
            }
        }
        if (holding == null || solved) return;
        float a = AngleOf(holding.position);
        float before = holdingHour ? hourAngle : minuteAngle;
        if (holdingHour) hourAngle = a; else minuteAngle = a;
        if (Mathf.Abs(Mathf.DeltaAngle(before, a)) > 4f && Time.time - lastTick > 0.12f)
        {
            lastTick = Time.time;
            if (tick != null) tick.PlayOneShot(tick.clip, 0.6f);
            VCHaptics.Pulse(0.15f, 0.02f);
        }
        Apply();
        Check();
    }

    void Apply()
    {
        // Unity rotations are left-handed: turning about the dial normal reads clockwise to a viewer facing it.
        Quaternion parentInv = Quaternion.Inverse(hourHand.parent.rotation);
        hourHand.localRotation = parentInv * Quaternion.AngleAxis(hourAngle, Front) * hourHand.parent.rotation * hourRest;
        minuteHand.localRotation = parentInv * Quaternion.AngleAxis(minuteAngle, Front) * minuteHand.parent.rotation * minuteRest;
    }

    void Check()
    {
        float hourTarget = (targetHour % 12) * 30f + targetMinute * 0.5f;
        float minuteTarget = targetMinute * 6f;
        if (Mathf.Abs(Mathf.DeltaAngle(hourAngle, hourTarget)) > 16f) return;
        if (Mathf.Abs(Mathf.DeltaAngle(minuteAngle, minuteTarget)) > 12f) return;
        Solve();
    }

    /// <summary>Snaps the hands to the target, chimes and opens the trunk.</summary>
    public void Solve()
    {
        if (solved) return;
        solved = true;
        holding = null;
        hourAngle = (targetHour % 12) * 30f + targetMinute * 0.5f;
        minuteAngle = targetMinute * 6f;
        Apply();
        hourGrab.enabled = false;
        minuteGrab.enabled = false;
        if (chime != null) chime.Play();
        VCHaptics.Pulse(1f, 0.4f);
        if (VCMemoryFlash.Instance != null) VCMemoryFlash.Instance.Flash(0.35f, 0.6f, false);
        if (trunkDoor != null) trunkDoor.Invoke(nameof(VCOpenable.OpenFully), 1.2f);
        VCPlayerState.AddItem("clock.solved");
        VCPlayerState.SetObjective(solvedObjective);
    }
}
