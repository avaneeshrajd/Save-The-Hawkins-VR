using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Milestone 34: the end of Chapter 1. When the last checkpoint is reached (VCCheckpoints has already marked the
/// chapter complete and unlocked the next one), it shows the ending card, then fades to black and returns to the
/// Home scene, where Chapter 2 is now unlocked on the chapter panel.
/// </summary>
public class VCChapterEnd : MonoBehaviour
{
    [SerializeField] private int finalCheckpoint = 14;
    [SerializeField] private string homeScene = "Home";
    [SerializeField] private float cardSeconds = 9f;
    [SerializeField] private AudioSource music;
    [SerializeField, TextArea] private string card =
        "You tore free of Vecna's mind and made it back through the rift.\nThe clocks have stopped. For now.\n\nCHAPTER 1: VECNA'S CURSE — COMPLETE\nChapter 2 is unlocked.";

    void OnEnable() => VCCheckpoints.Reached += OnReached;
    void OnDisable() => VCCheckpoints.Reached -= OnReached;

    void OnReached(int n)
    {
        if (n >= finalCheckpoint) StartCoroutine(End());
    }

    IEnumerator End()
    {
        if (music != null) music.Play();
        if (VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(card, "THE END", cardSeconds);
        VCPlayerState.SetObjective("Chapter complete");
        yield return new WaitForSeconds(cardSeconds);
        var fader = VCScreenFader.Instance;
        if (fader != null)
        {
            fader.SetColour(Color.black);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { fader.SetAlpha(t / 1.5f); yield return null; }
            fader.SetAlpha(1f);
            fader.CarryIntoNextScene(1.5f);
        }
        SceneManager.LoadScene(homeScene);
    }
}
