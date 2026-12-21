using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// A framed memory photo of the Creel family. Pick it up and the memory panel pops up in front of you with the
/// photo shown large, what happened and any writing on its back. The first time, the view flashes red, the house
/// grows tenser and a shadow may run behind you. Let go and it goes back where it was. Seen photos are saved as
/// items ("memory.N") and can set the next objective.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class VCMemoryPhoto : MonoBehaviour
{
    [SerializeField] private int number = 1;
    [SerializeField, TextArea(3, 6)] private string memory = "";
    [SerializeField, TextArea] private string objective = "";
    [Tooltip("Optional: if the player already holds this item, set objectiveWithItem instead.")]
    [SerializeField] private string ifItem = "";
    [SerializeField, TextArea] private string objectiveWithItem = "";
    [SerializeField, TextArea] private string backText = "";
    [SerializeField] private Material panelPicture;
    [SerializeField] private AudioClip pickClip;

    /// <summary>Raised the first time this photo's memory plays.</summary>
    public static event System.Action<int> Seen;

    Transform head;
    Vector3 homePos;
    Quaternion homeRot;
    Transform homeParent;
    bool held, returning;

    string Key => "memory." + number;

    void Awake()
    {
        var grab = GetComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(_ =>
        {
            held = true;
            returning = false;
            if (pickClip != null) AudioSource.PlayClipAtPoint(pickClip, transform.position, 0.6f);
            if (VCMemoryPanel.Instance != null)
                VCMemoryPanel.Instance.Show(panelPicture, "MEMORY " + number + " / 4", memory, backText);
            if (VCPlayerState.Count(Key) == 0) Remember();
        });
        grab.selectExited.AddListener(_ => { held = false; returning = true; });
        homeParent = transform.parent;
        homePos = transform.localPosition;
        homeRot = transform.localRotation;
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (returning)
        {
            if (transform.parent != homeParent) transform.SetParent(homeParent, true);
            transform.localPosition = Vector3.Lerp(transform.localPosition, homePos, Time.deltaTime * 6f);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, homeRot, Time.deltaTime * 6f);
            if ((transform.localPosition - homePos).sqrMagnitude < 1e-5f) returning = false;
        }
        if (held && VCMemoryPanel.Instance != null) VCMemoryPanel.Instance.KeepOpen();
    }

    void Remember()
    {
        VCPlayerState.AddItem(Key);
        if (VCMemoryFlash.Instance != null) VCMemoryFlash.Instance.Flash(0.65f, 1.5f);
        VCAmbience.Scare(40f);
        VCShadowRunner.Trigger(number == 3 ? 4f : 8f);
        string next = !string.IsNullOrEmpty(ifItem) && VCPlayerState.Count(ifItem) > 0 ? objectiveWithItem : objective;
        if (!string.IsNullOrEmpty(next)) VCPlayerState.SetObjective(next);
        Seen?.Invoke(number);
    }
}
