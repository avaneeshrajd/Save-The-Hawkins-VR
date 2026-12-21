using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// A first-aid kit drawn from the pouch behind the left hip. Squeeze the trigger to use it: it heals
/// <see cref="heal"/> health over <see cref="seconds"/> with a green flash, then it is gone. Letting go of an
/// unused kit puts it back in the pouch.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class VCMedkit : MonoBehaviour
{
    public const string Item = "medkit";

    [SerializeField] private float heal = 40f;
    [SerializeField] private float seconds = 2f;
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip useClip;
    [SerializeField] private Renderer glow;

    XRGrabInteractable grab;
    bool used;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        grab.activated.AddListener(_ => Use());
        grab.selectExited.AddListener(_ =>
        {
            if (used) return;
            used = true;
            VCPlayerState.AddItem(Item); // back in the pouch
            Destroy(gameObject);
        });
        if (glow != null) glow.enabled = false;
    }

    public void Use()
    {
        if (used) return;
        used = true;
        StartCoroutine(Heal());
    }

    IEnumerator Heal()
    {
        if (source != null && useClip != null) source.PlayOneShot(useClip, 0.9f);
        if (glow != null) glow.enabled = true;
        if (VCMemoryFlash.Instance != null) VCMemoryFlash.Instance.Flash(0.25f, 0.6f);
        if (VCWristPanel.Instance != null) VCWristPanel.Instance.ShowTag("+" + Mathf.RoundToInt(heal) + " HP");
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            VCPlayerHealth.Heal(heal * Time.deltaTime / seconds);
            VCHaptics.Pulse(0.15f, 0.03f);
            yield return null;
        }
        if (grab.isSelected) grab.interactionManager.SelectExit(grab.interactorsSelecting[0], grab);
        Destroy(gameObject);
    }
}
