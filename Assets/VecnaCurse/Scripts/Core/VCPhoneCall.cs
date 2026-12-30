using System.Collections;
using UnityEngine;

/// <summary>
/// Milestone 31 (Act 2): "a phone rings in an empty house, and the caller has the player's own voice". Once the
/// player holds <see cref="afterItem"/> and comes near, the wall phone rings. Reach a hand to it (or stand right
/// at it) to answer: breathing, then the caller speaks with the player's voice, and the line goes dead. Once.
/// </summary>
public class VCPhoneCall : MonoBehaviour
{
    public const string Item = "scare.phone";

    [SerializeField] private string afterItem = "memory.3";
    [SerializeField] private float ringRange = 7f;
    [SerializeField] private float answerRange = 0.45f;
    [SerializeField] private AudioSource ringer;
    [SerializeField] private AudioSource line;
    [SerializeField] private AudioClip breathClip, deadClip;
    [SerializeField] private Transform[] hands;
    [SerializeField, TextArea] private string[] words =
    {
        "\"...hello?\"\nThe voice on the line is yours.",
        "\"You're already inside. You never left this house.\"",
        "\"He's been counting for you. Tick. Tock.\"",
    };

    Transform head;
    bool ringing, done;

    void Start() { done = VCPlayerState.Count(Item) > 0; }

    void Update()
    {
        if (done) return;
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (head == null) return;
        float d = Vector3.Distance(head.position, transform.position);
        if (!ringing)
        {
            if (VCPlayerState.Count(afterItem) > 0 && d < ringRange) { ringing = true; if (ringer != null) ringer.Play(); }
            return;
        }
        bool answered = d < 0.8f;
        if (hands != null) foreach (Transform h in hands) if (h != null && h.gameObject.activeInHierarchy && Vector3.Distance(h.position, transform.position) < answerRange) answered = true;
        if (answered) StartCoroutine(Answer());
    }

    IEnumerator Answer()
    {
        done = true;
        VCPlayerState.AddItem(Item);
        if (ringer != null) ringer.Stop();
        VCHaptics.Pulse(0.4f, 0.1f);
        if (line != null && breathClip != null) line.PlayOneShot(breathClip, 1f);
        yield return new WaitForSeconds(1.8f);
        foreach (string w in words)
        {
            if (VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(w, "PHONE", 3.8f);
            yield return new WaitForSeconds(4f);
        }
        if (line != null && deadClip != null) line.PlayOneShot(deadClip, 0.8f);
        if (VCCurse.Active) VCPlayerState.SetCurse(VCPlayerState.Curse + 15f);
    }
}
