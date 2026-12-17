using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Turns on one Home environment and applies its look (ambient light, fog, key light, camera background).
/// All environments share the rig, the fader and the event system; only one is active at a time.
/// forceIndex picks one for testing; -1 rotates to the next environment on each visit.
/// While the Home scene stays open, the room changes every switchSeconds: the screen flickers, goes dark,
/// the next environment (with its own menu skin) comes up, and the screen fades back in. It waits while
/// the menu is busy (Guide or Settings open, or the game starting). quickTest uses 10 seconds for checks.
/// </summary>
public class VCHomeEnvironments : MonoBehaviour
{
    [Serializable]
    public class Environment
    {
        public string name;
        public GameObject root;
        public Color ambient = Color.gray;
        public Color fog = Color.black;
        public float fogStart = 10f, fogEnd = 40f;
        public Color cameraBackground = Color.black;
        public Color lightColour = Color.white;
        public float lightIntensity = 0.5f;
        public Vector3 lightEuler = new Vector3(40f, 200f, 0f);
    }

    public const string VisitKey = "VC_HomeEnvironmentVisit";

    [SerializeField] private Environment[] environments = new Environment[0];
    [SerializeField] private Light keyLight;
    [SerializeField] private Camera viewCamera;
    [SerializeField] private int forceIndex = -1;
    [SerializeField] private float switchSeconds = 90f;
    [SerializeField] private bool quickTest;
    [SerializeField] private AudioSource switchSource;
    [SerializeField] private AudioClip[] switchClips = new AudioClip[0];

    float timer;
    bool switching;

    public int Current { get; private set; } = -1;

    void Awake()
    {
        if (environments.Length == 0) return;
        int index = forceIndex;
        if (index < 0)
        {
            int visit = PlayerPrefs.GetInt(VisitKey, 0);
            index = visit % environments.Length;
            PlayerPrefs.SetInt(VisitKey, visit + 1);
        }
        Activate(Mathf.Clamp(index, 0, environments.Length - 1));
    }

    void Update()
    {
        if (switching || environments.Length < 2) return;
        timer += Time.deltaTime;
        if (timer < (quickTest ? 10f : switchSeconds)) return;
        VCHomeMenu menu = CurrentMenu();
        if (menu != null && menu.Busy) { timer -= 5f; return; }
        StartCoroutine(SwitchRoutine((Current + 1) % environments.Length));
    }

    VCHomeMenu CurrentMenu() =>
        Current >= 0 && environments[Current].root != null ? environments[Current].root.GetComponentInChildren<VCHomeMenu>() : null;

    /// <summary>Lights stutter (fader flicker with a crackle), black, swap rooms, fade back in.</summary>
    IEnumerator SwitchRoutine(int next)
    {
        switching = true;
        VCScreenFader fader = VCScreenFader.Instance;
        if (switchSource != null && switchClips.Length > 0)
            switchSource.PlayOneShot(switchClips[UnityEngine.Random.Range(0, switchClips.Length)]);
        if (fader != null)
        {
            fader.SetColour(Color.black);
            float[] steps = { 0.7f, 0f, 0.5f, 0.1f, 0.85f, 0.2f };
            foreach (float a in steps)
            {
                fader.SetAlpha(a);
                yield return new WaitForSeconds(UnityEngine.Random.Range(0.05f, 0.12f));
            }
            yield return fader.FadeTo(1f, 0.4f);
        }
        Activate(next);
        VCHomeMenu menu = CurrentMenu();
        if (menu != null && menu.TryGetComponent(out VCLazyFollow follow)) follow.Snap();
        yield return new WaitForSeconds(0.35f);
        if (fader != null) yield return fader.FadeTo(0f, 0.9f);
        timer = 0f;
        switching = false;
    }

    public void Activate(int index)
    {
        Environment e = environments[index];
        // The look goes first: effects in the environment read the camera background when they wake.
        RenderSettings.ambientLight = e.ambient;
        RenderSettings.fogColor = e.fog;
        RenderSettings.fogStartDistance = e.fogStart;
        RenderSettings.fogEndDistance = e.fogEnd;
        if (viewCamera != null) viewCamera.backgroundColor = e.cameraBackground;
        if (keyLight != null)
        {
            keyLight.color = e.lightColour;
            keyLight.intensity = e.lightIntensity;
            keyLight.transform.rotation = Quaternion.Euler(e.lightEuler);
        }
        for (int i = 0; i < environments.Length; i++)
            if (environments[i].root != null) environments[i].root.SetActive(i == index);
        Current = index;
    }
}
