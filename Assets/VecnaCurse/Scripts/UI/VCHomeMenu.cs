using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The Home menu: Start, Guide and Settings (volume, turn mode, replay intro).
/// Buttons are found by name under the panels and wired in Awake. If a gate surge is set,
/// Start plays it before loading the game; otherwise the view fades to black.
/// </summary>
public class VCHomeMenu : MonoBehaviour
{
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject guidePanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject chaptersPanel;
    [Tooltip("Scene for each chapter; empty means not built yet.")]
    [SerializeField] private string[] chapterScenes = { "Vecna Curse", "", "", "", "" };
    [SerializeField] private TMP_Text volumeLabel;
    [SerializeField] private TMP_Text turnLabel;
    [SerializeField] private AudioSource clickSource;
    [SerializeField] private string nextScene = "Vecna Curse";
    [SerializeField] private float startFadeSeconds = 1.2f;
    [UnityEngine.Serialization.FormerlySerializedAs("surge")]
    [SerializeField] private VCHomeStartEffect startEffect;
    [Tooltip("Panel switch: true for a CRT stutter, false for a soft fade.")]
    [SerializeField] private bool stutterSwitch = true;
    [SerializeField] private string dimColour = "#5A2A26";
    [SerializeField] private float nextSceneFadeInSeconds = 1.5f;

    bool starting;

    void Awake()
    {
        Wire("Start", () => Show(chaptersPanel != null ? chaptersPanel : mainPanel));
        WireChapters();
        Wire("Guide", () => Show(guidePanel));
        Wire("Settings", () => Show(settingsPanel));
        Wire("VolumeDown", () => ChangeVolume(-0.1f));
        Wire("VolumeUp", () => ChangeVolume(0.1f));
        Wire("Turn", () => { VCComfortSettings.SmoothTurn = !VCComfortSettings.SmoothTurn; Refresh(); });
        Wire("Quit", QuitGame);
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

    /// <summary>True while the player is reading Guide or Settings, or the game is starting: the room should not switch then.</summary>
    public bool Busy => starting || (guidePanel != null && guidePanel.activeSelf) || (settingsPanel != null && settingsPanel.activeSelf)
        || (chaptersPanel != null && chaptersPanel.activeSelf);

    void WireChapters()
    {
        if (chaptersPanel == null || !chaptersPanel.TryGetComponent(out VCChapterCarousel carousel)) return;
        int unlocked = VCChapterProgress.Unlocked;
        var open = new bool[VCChapterProgress.ChapterCount];
        for (int n = 1; n <= open.Length; n++)
            open[n - 1] = n <= unlocked && n <= chapterScenes.Length && !string.IsNullOrEmpty(chapterScenes[n - 1]);
        carousel.Init(open, i => { Click(); nextScene = chapterScenes[i]; StartGame(); });
    }

    void Show(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        guidePanel.SetActive(panel == guidePanel);
        settingsPanel.SetActive(panel == settingsPanel);
        if (chaptersPanel != null) chaptersPanel.SetActive(panel == chaptersPanel);
        if (panel.TryGetComponent(out CanvasGroup group)) StartCoroutine(SwitchIn(group));
    }

    /// <summary>CRT-style switch: the new panel stutters in over a quarter second.</summary>
    IEnumerator SwitchIn(CanvasGroup group)
    {
        if (stutterSwitch)
        {
            float[] steps = { 0.25f, 0f, 0.6f, 0.2f, 1f };
            foreach (float a in steps)
            {
                group.alpha = a;
                yield return new WaitForSecondsRealtime(0.05f);
            }
        }
        else
        {
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                group.alpha = t / 0.3f;
                yield return null;
            }
        }
        group.alpha = 1f;
    }

    void ChangeVolume(float step)
    {
        VCComfortSettings.Volume = Mathf.Round((VCComfortSettings.Volume + step) * 10f) / 10f;
        Refresh();
    }

    void Refresh()
    {
        if (volumeLabel != null)
        {
            int blocks = Mathf.RoundToInt(VCComfortSettings.Volume * 10f);
            volumeLabel.text = $"VOLUME [{new string('#', blocks)}<color={dimColour}>{new string('-', 10 - blocks)}</color>] {blocks * 10}%";
        }
        if (turnLabel != null)
            turnLabel.text = VCComfortSettings.SmoothTurn
                ? $"TURN  <color={dimColour}>SNAP</color>  [SMOOTH]"
                : $"TURN  [SNAP]  <color={dimColour}>SMOOTH</color>";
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

    void QuitGame()
    {
        if (starting) return;
        starting = true;
        StartCoroutine(QuitRoutine());
    }

    /// <summary>Fades to black, then closes the app (in the editor, leaves Play Mode).</summary>
    IEnumerator QuitRoutine()
    {
        VCScreenFader fader = VCScreenFader.Instance;
        if (fader != null)
        {
            fader.SetColour(Color.black);
            yield return fader.FadeTo(1f, 0.6f);
        }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    IEnumerator StartRoutine()
    {
        VCScreenFader fader = VCScreenFader.Instance;
        if (startEffect != null)
        {
            yield return startEffect.Play();
        }
        else if (fader != null)
        {
            fader.SetColour(Color.black);
            yield return fader.FadeTo(1f, startFadeSeconds);
        }
        // The next scene fades in from the flash colour, whether or not it has its own fader.
        if (fader != null) fader.CarryIntoNextScene(nextSceneFadeInSeconds);
        SceneManager.LoadScene(nextScene);
    }
}
