using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Milestone 17b: the chapter case file and "new lead" notes. The case file (story and the chapter's three
/// goals) appears in front of the player once after the chapter welcome, and stays until a trigger is
/// pulled; it can be reopened with the X button while the wrist watch is raised. A lead note is a small
/// card that appears when an act starts and hides itself after a few seconds.
/// </summary>
public class VCBriefing : MonoBehaviour
{
    public static VCBriefing Instance { get; private set; }

    [SerializeField] private CanvasGroup caseFile;
    [SerializeField] private CanvasGroup leadNote;
    [SerializeField] private TMPro.TMP_Text leadText;
    [SerializeField] private TMPro.TMP_Text leadTag;
    [SerializeField] private AudioSource paper;
    [SerializeField] private float distance = 1.3f;
    [SerializeField] private float leadSeconds = 5f;

    InputAction close, reopen;
    Transform head;
    bool fileOpen;
    float openedAt;
    Coroutine leadRoutine;

    public bool CaseFileOpen => fileOpen;

    /// <summary>Raised once each time the case file closes.</summary>
    public static event Action CaseFileClosed;

    void Awake()
    {
        Instance = this;
        close = new InputAction("Close", InputActionType.Button);
        close.AddBinding("<XRController>{LeftHand}/triggerPressed");
        close.AddBinding("<XRController>{RightHand}/triggerPressed");
        reopen = new InputAction("CaseFile", InputActionType.Button, "<XRController>{LeftHand}/primaryButton");
        caseFile.alpha = 0f;
        caseFile.gameObject.SetActive(false);
        leadNote.alpha = 0f;
        leadNote.gameObject.SetActive(false);
    }

    void OnEnable() { close.Enable(); reopen.Enable(); VCWristPanel.Tapped += ToggleCaseFile; }
    void OnDisable() { close.Disable(); reopen.Disable(); VCWristPanel.Tapped -= ToggleCaseFile; }

    void ToggleCaseFile()
    {
        if (fileOpen) CloseCaseFile();
        else ShowCaseFile();
    }

    void CloseCaseFile()
    {
        if (!fileOpen) return;
        fileOpen = false;
        CaseFileClosed?.Invoke();
    }
    void OnDestroy() { if (Instance == this) Instance = null; }

    /// <summary>Shows the chapter case file in front of the player.</summary>
    public void ShowCaseFile()
    {
        if (fileOpen) return;
        fileOpen = true;
        openedAt = Time.time;
        PlaceInFront(caseFile.transform, 0f);
        caseFile.gameObject.SetActive(true);
        if (paper != null) paper.Play();
        VCHaptics.Pulse(0.2f, 0.05f);
    }

    /// <summary>
    /// Shows a note card: by default a "NEW LEAD" note that hides itself after a few seconds. A seconds value of
    /// zero or less keeps it up until HideNote is called (used by the watch tutorial).
    /// </summary>
    public void ShowLead(string text, string tag = "NEW LEAD", float seconds = -1f)
    {
        if (string.IsNullOrEmpty(text)) return;
        leadText.text = text;
        if (leadTag != null) leadTag.text = tag;
        if (leadRoutine != null) StopCoroutine(leadRoutine);
        leadRoutine = StartCoroutine(LeadRoutine(seconds < 0f ? leadSeconds : seconds));
    }

    public void HideNote()
    {
        if (leadRoutine != null) StopCoroutine(leadRoutine);
        leadRoutine = StartCoroutine(FadeNoteOut());
    }

    IEnumerator LeadRoutine(float seconds)
    {
        PlaceInFront(leadNote.transform, 0.35f);
        leadNote.gameObject.SetActive(true);
        if (paper != null) paper.Play();
        VCHaptics.Pulse(0.3f, 0.08f);
        for (float t = 0f; seconds <= 0f || t < seconds; t += Time.deltaTime)
        {
            leadNote.alpha = seconds <= 0f ? Mathf.Min(1f, t * 4f) : Mathf.Min(1f, t * 4f, (seconds - t) * 2f);
            yield return null;
        }
        leadNote.alpha = 0f;
        leadNote.gameObject.SetActive(false);
    }

    IEnumerator FadeNoteOut()
    {
        while (leadNote.alpha > 0f)
        {
            leadNote.alpha = Mathf.MoveTowards(leadNote.alpha, 0f, Time.deltaTime * 3f);
            yield return null;
        }
        leadNote.gameObject.SetActive(false);
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (fileOpen)
        {
            caseFile.alpha = Mathf.MoveTowards(caseFile.alpha, 1f, Time.deltaTime * 3f);
            // A short delay so the trigger pull that closed something else does not close this at once.
            if (Time.time - openedAt > 1.2f && close.WasPressedThisFrame()) CloseCaseFile();
        }
        else if (caseFile.gameObject.activeSelf)
        {
            caseFile.alpha = Mathf.MoveTowards(caseFile.alpha, 0f, Time.deltaTime * 4f);
            if (caseFile.alpha <= 0f) caseFile.gameObject.SetActive(false);
        }
        if (reopen.WasPressedThisFrame() && VCWristPanel.Raised) ShowCaseFile();
    }

    void PlaceInFront(Transform card, float drop)
    {
        if (head == null) return;
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();
        card.SetPositionAndRotation(head.position + forward * distance + Vector3.down * (0.1f + drop), Quaternion.LookRotation(forward));
    }
}
