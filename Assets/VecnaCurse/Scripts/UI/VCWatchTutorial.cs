using System.Collections;
using UnityEngine;

/// <summary>
/// Milestone 17d: teaches the watch once. After the chapter case file closes for the first time, a note asks
/// the player to raise the left wrist, the watch beeps and buzzes every few seconds, and a floating tag over
/// the wrist says "RAISE LEFT WRIST". When the player first looks at the watch, a second note explains the
/// hologram and the tap. Saved in PlayerPrefs so it never repeats.
/// </summary>
public class VCWatchTutorial : MonoBehaviour
{
    public const string DoneKey = "VC_WatchTutorialDone";

    [SerializeField] private float nudgeSeconds = 3f;

    bool waiting;

    void OnEnable() { VCBriefing.CaseFileClosed += Begin; }
    void OnDisable() { VCBriefing.CaseFileClosed -= Begin; }

    void Begin()
    {
        if (waiting || PlayerPrefs.GetInt(DoneKey, 0) == 1) return;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        waiting = true;
        yield return new WaitForSeconds(0.8f);
        var briefing = VCBriefing.Instance;
        var watch = VCWristPanel.Instance;
        if (briefing != null)
            briefing.ShowLead("Your Hawkins Lab watch tracks everything.\nRaise your LEFT wrist and look at it.", "YOUR WATCH", 0f);
        if (watch != null) watch.ShowTag("RAISE\nLEFT WRIST");

        float nudge = 0f;
        while (!VCWristPanel.Raised)
        {
            nudge -= Time.deltaTime;
            if (nudge <= 0f)
            {
                nudge = nudgeSeconds;
                VCHaptics.Pulse(0.45f, 0.15f);
            }
            yield return null;
        }

        PlayerPrefs.SetInt(DoneKey, 1);
        PlayerPrefs.Save();
        if (briefing != null)
        {
            briefing.HideNote();
            yield return new WaitForSeconds(2.5f);
            briefing.ShowLead("The hologram shows your objective, health and curse.\nTap the watch with your right finger to see everything you carry.\nPress X while looking at it to reread the case file.", "WATCH", 7f);
        }
        waiting = false;
    }

    [ContextMenu("Test: reset watch tutorial")]
    void ResetTutorial() => PlayerPrefs.DeleteKey(DoneKey);
}
