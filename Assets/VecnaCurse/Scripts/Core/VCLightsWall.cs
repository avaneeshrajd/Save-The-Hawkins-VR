using System.Collections;
using UnityEngine;

/// <summary>
/// Milestone 32 (Act 3): the Christmas-lights wall. A wall painted with the alphabet, a bulb over each letter.
/// Once the player holds <see cref="armItem"/> (the assembled tape) and comes close, the bulbs flash one letter at
/// a time to spell <see cref="message"/> (where the gate is), pause, then all of them blaze and stutter to spell
/// "RUN". After that it gives <see cref="doneItem"/>, which wakes the storm pack, and sets the objective.
/// </summary>
public class VCLightsWall : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [Tooltip("Bulbs in alphabet order, A to Z.")]
    [SerializeField] private Renderer[] bulbs;
    [SerializeField] private Light glow;
    [SerializeField] private AudioSource buzz;
    [SerializeField] private string armItem = "tape.4";
    [SerializeField] private string doneItem = "lights.spelled";
    [SerializeField] private float range = 9f;
    [SerializeField] private string message = "GATE UNDER CREEL";
    [SerializeField, TextArea] private string objective = "RUN! Fight off the demodogs.";

    static readonly Color[] Colours =
    {
        new Color(1f, 0.15f, 0.1f), new Color(0.2f, 1f, 0.3f), new Color(0.25f, 0.45f, 1f), new Color(1f, 0.8f, 0.15f),
    };

    MaterialPropertyBlock block;
    Transform head;
    bool running;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        SetAll(0.08f);
    }

    void Update()
    {
        if (running || VCPlayerState.Count(doneItem) > 0 || VCPlayerState.Count(armItem) == 0) return;
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (head != null && Vector3.Distance(head.position, transform.position) < range) StartCoroutine(Spell());
    }

    IEnumerator Spell()
    {
        running = true;
        VCPlayerState.SetObjective("Watch the lights.");
        yield return new WaitForSeconds(1f);
        foreach (char ch in message.ToUpperInvariant())
        {
            if (ch == ' ') { yield return new WaitForSeconds(0.9f); continue; }
            int i = ch - 'A';
            if (i < 0 || i >= bulbs.Length) continue;
            Set(i, 1f);
            if (buzz != null) buzz.Play();
            yield return new WaitForSeconds(0.75f);
            Set(i, 0.08f);
            yield return new WaitForSeconds(0.25f);
        }
        if (VCBriefing.Instance != null) VCBriefing.Instance.ShowLead("The lights spelled it out:\n" + message, "THE LIGHTS", 5f);
        yield return new WaitForSeconds(2f);
        // R... U... N, then everything.
        foreach (char ch in "RUN") { Set(ch - 'A', 1f); yield return new WaitForSeconds(0.35f); }
        for (int k = 0; k < 10; k++) { SetAll(k % 2 == 0 ? 1f : 0.1f); yield return new WaitForSeconds(0.09f); }
        SetAll(0.08f);
        VCHaptics.Pulse(0.9f, 0.4f);
        VCPlayerState.AddItem(doneItem);
        VCPlayerState.SetObjective(objective);
    }

    void Set(int i, float k)
    {
        if (i < 0 || i >= bulbs.Length || bulbs[i] == null) return;
        Color c = Colours[i % Colours.Length] * Mathf.Lerp(0.15f, 3f, k);
        block.SetColor(BaseColorId, c);
        bulbs[i].SetPropertyBlock(block);
        if (glow != null && k > 0.5f) { glow.color = Colours[i % Colours.Length]; glow.intensity = 2.5f; }
        else if (glow != null) glow.intensity = 0f;
    }

    void SetAll(float k)
    {
        for (int i = 0; i < bulbs.Length; i++) Set(i, k);
        if (glow != null) glow.intensity = k > 0.5f ? 4f : 0f;
    }
}
