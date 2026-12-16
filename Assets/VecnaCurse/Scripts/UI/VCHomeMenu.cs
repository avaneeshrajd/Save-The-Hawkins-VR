using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The menu on the bedroom TV: Start, Guide and Settings (volume, turn mode, replay intro).
/// Buttons are found by name under the panels and wired in Awake.
/// </summary>
public class VCHomeMenu : MonoBehaviour
{
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject guidePanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private TMP_Text volumeLabel;
    [SerializeField] private TMP_Text turnLabel;
    [SerializeField] private AudioSource clickSource;
    [SerializeField] private string nextScene = "Vecna Curse";
    [SerializeField] private float startFadeSeconds = 1.2f;

    bool starting;

    void Awake()
    {
        Wire("Start", StartGame);
        Wire("Guide", () => Show(guidePanel));
        Wire("Settings", () => Show(settingsPanel));
        Wire("VolumeDown", () => ChangeVolume(-0.1f));
        Wire("VolumeUp", () => ChangeVolume(0.1f));
        Wire("Turn", () => { VCComfortSettings.SmoothTurn = !VCComfortSettings.SmoothTurn; Refresh(); });
        Wire("ReplayIntro", () => { if (!starting) { starting = true; VCIntroSlideshow.Replay(); } });
        foreach (Button back in GetComponentsInChildren<Button>(true))
            if (back.name == "Back") back.onClick.AddListener(() => { Click(); Show(mainPanel); });
        Show(mainPanel);
        Refresh();
    }

    void Wire(string name, UnityEngine.Events.UnityAction action)
    {
        foreach (Button b in GetComponentsInChildren<Button>(true))
        {
            if (b.name != name) continue;
            b.onClick.AddListener(Click);
            b.onClick.AddListener(action);
            return;
        }
        Debug.LogWarning($"[VecnaCurse] Home menu button '{name}' not found.");
    }

    void Show(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        guidePanel.SetActive(panel == guidePanel);
        settingsPanel.SetActive(panel == settingsPanel);
    }

    void ChangeVolume(float step)
    {
        VCComfortSettings.Volume = Mathf.Round((VCComfortSettings.Volume + step) * 10f) / 10f;
        Refresh();
    }

    void Refresh()
    {
        if (volumeLabel != null) volumeLabel.text = $"Volume: {Mathf.RoundToInt(VCComfortSettings.Volume * 100f)}%";
        if (turnLabel != null) turnLabel.text = VCComfortSettings.SmoothTurn ? "Turning: Smooth" : "Turning: Snap";
    }

    void Click()
    {
        if (clickSource != null) clickSource.Play();
    }

    void StartGame()
    {
        if (starting) return;
        starting = true;
        StartCoroutine(StartRoutine());
    }

    IEnumerator StartRoutine()
    {
        VCScreenFader fader = VCScreenFader.Instance;
        if (fader != null)
        {
            fader.SetColour(Color.black);
            yield return fader.FadeTo(1f, startFadeSeconds);
        }
        SceneManager.LoadScene(nextScene);
    }
}
