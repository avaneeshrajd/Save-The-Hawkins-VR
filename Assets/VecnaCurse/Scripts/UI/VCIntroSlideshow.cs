using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// The game entry story intro: a world-locked "memory slideshow" of image and caption slides.
///
/// The panel floats in front of the player, fixed in the world. When the player turns more than
/// followAngle degrees away, it glides back in front of them (lazy-follow). It is never parented
/// to the camera, because head-locked panels are uncomfortable in VR.
///
/// Controls (either hand, keyboard in the editor):
/// - Trigger tap (Space or left mouse): next slide.
/// - Trigger held (Space held): stay on the current slide while held.
/// - A or X (P): pause or resume the auto-advance.
/// - B or Y held for skipHoldSeconds (Escape held): skip the whole intro.
///
/// It plays automatically on first launch only. Call Replay() from a menu to watch it again.
/// </summary>
public class VCIntroSlideshow : MonoBehaviour
{
    [Serializable]
    public class Slide
    {
        public Texture2D image;
        public string title;
        [TextArea(3, 12)] public string body;
    }

    /// <summary>Saved once the intro has been watched or skipped.</summary>
    public const string SeenKey = "VC_IntroSeen";
    /// <summary>The old Home menu's own story flag. Set too, so Home does not show its old story panels.</summary>
    const string LegacyHomeKey = "IntroSeen";

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

    static bool forcePlay;

    [Header("Content")]
    [SerializeField] private Slide[] slides = Array.Empty<Slide>();
    [SerializeField] private string nextScene = "Home";

    [Header("Scene parts")]
    [Tooltip("Player head. Uses Camera.main when empty.")]
    [SerializeField] private Transform head;
    [Tooltip("The part that lazy-follows the player. Its forward faces away from the player.")]
    [SerializeField] private Transform panel;
    [SerializeField] private Renderer imageA;
    [SerializeField] private Renderer imageB;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Renderer[] progressDots = Array.Empty<Renderer>();
    [SerializeField] private Transform skipBarFill;
    [SerializeField] private GameObject skipBar;

    [Header("Layout")]
    [SerializeField] private float distance = 2.5f;
    [Tooltip("Panel centre height relative to the eyes.")]
    [SerializeField] private float heightOffset = -0.1f;
    [Tooltip("Eye height used when no headset is tracked (editor).")]
    [SerializeField] private float fallbackEyeHeight = 1.6f;
    [Tooltip("Space between the title's last line and the body text, in metres.")]
    [SerializeField] private float titleGap = 0.07f;
    [SerializeField] private float followAngle = 40f;
    [SerializeField] private float followSeconds = 0.6f;

    [Header("Timing")]
    [SerializeField] private float minSlideSeconds = 12f;
    [SerializeField] private float maxSlideSeconds = 16f;
    [Tooltip("Slide time is about baseSeconds plus secondsPerWord for each word, clamped to min and max.")]
    [SerializeField] private float baseSeconds = 3f;
    [SerializeField] private float secondsPerWord = 0.17f;
    [SerializeField] private float charactersPerSecond = 55f;
    [SerializeField] private float crossfadeSeconds = 1.2f;
    [SerializeField] private float zoomAmount = 0.12f;
    [SerializeField] private float tapSeconds = 0.35f;
    [SerializeField] private float skipHoldSeconds = 2f;

    [Header("Audio")]
    [SerializeField] private AudioSource ambience;
    [SerializeField] private AudioSource effects;
    [SerializeField] private AudioClip hitClip;
    [SerializeField] private AudioClip tickClip;
    [SerializeField] private AudioClip flashClip;
    [SerializeField] private float ambienceVolume = 0.55f;
    [Tooltip("Story music (the owner's theme). Starts when the story panel appears, fades out at the end.")]
    [SerializeField] private AudioSource music;
    [SerializeField] private float musicVolume = 0.6f;
    [SerializeField] private float homeFadeInSeconds = 1.5f;

    [Header("Colours")]
    [SerializeField] private Color dotOn = new Color(0.95f, 0.12f, 0.1f, 1f);
    [SerializeField] private Color dotOff = new Color(0.25f, 0.08f, 0.08f, 1f);
    [SerializeField] private Color flashColour = new Color(0.75f, 0.02f, 0.02f, 1f);

    [Header("Welcome card (before the slides)")]
    [SerializeField] private string[] welcomeLines = Array.Empty<string>();
    [SerializeField] private TMP_Text cardText;
    [SerializeField] private Color cardColour = new Color(0.92f, 0.88f, 0.84f, 1f);
    [Tooltip("Colour of the last welcome line.")]
    [SerializeField] private Color cardLastColour = new Color(1f, 0.2f, 0.15f, 1f);
    [SerializeField] private float cardCharactersPerSecond = 24f;
    [SerializeField] private float cardHoldSeconds = 2.2f;
    [Tooltip("Welcome line on which distant thunder sounds and the bulb lights; the world fades in after it.")]
    [SerializeField] private int cardLightningLine = 2;
    [SerializeField] private AudioClip distantThunder;
    [Tooltip("Fade material for the darkness quad that hides the world until the bulb lights.")]
    [SerializeField] private Material darknessMaterial;
    [SerializeField] private float revealSeconds = 3f;
    [Tooltip("Drawn above the darkness: spores, card text, halo, hint, skip bar.")]
    [SerializeField] private Renderer[] aboveDarkness;
    [Tooltip("Neon text materials (TextMeshPro Distance Field with glow) for the white and red lines.")]
    [SerializeField] private Material neonWhite;
    [SerializeField] private Material neonRed;
    [Tooltip("Soft additive glow behind the welcome line, the wide part of the neon look.")]
    [SerializeField] private Renderer cardHalo;
    [SerializeField] private Color haloWhite = new Color(0.1f, 0.11f, 0.15f, 1f);
    [SerializeField] private Color haloRed = new Color(0.28f, 0.03f, 0.02f, 1f);
    [SerializeField] private AudioClip neonBuzzClip;
    [Tooltip("Shown only during the story slides (image frame, progress dots).")]
    [SerializeField] private GameObject[] slideOnlyParts = Array.Empty<GameObject>();

    [Header("Effects")]
    [Tooltip("Additive static-noise quad over the image, shown during the slide-change glitch.")]
    [SerializeField] private Renderer staticOverlay;
    [SerializeField] private float glitchSeconds = 0.22f;
    [Tooltip("Separate source for typing clicks, so their random pitch does not affect other sounds.")]
    [SerializeField] private AudioSource typing;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip crackleClip;
    [SerializeField] private AudioClip heartbeatClip;
    [SerializeField] private float clickInterval = 0.06f;
    [SerializeField] private float clickVolume = 0.25f;
    [SerializeField] private VCLightningFlash lightning;
    [SerializeField] private VCFlickerBulb bulb;
    [Tooltip("Pivot at the player holding the ceiling fragment and bulb; it turns with the panel.")]
    [SerializeField] private Transform overhead;
    [SerializeField] private VCVineGrowth vines;
    [Tooltip("The bulb flickers when this word appears in a title or body.")]
    [SerializeField] private string bulbTriggerWord = "Vecna";
    [Tooltip("Share of the vine growth used by the welcome card; the slides use the rest.")]
    [SerializeField] private float cardVineShare = 0.06f;

    InputAction triggerAction;
    InputAction pauseAction;
    InputAction skipAction;

    MaterialPropertyBlock block;
    Renderer front;
    Renderer back;
    Vector2 panFrom, panTo;
    float zoomFrom, zoomTo;
    Vector2 crop = Vector2.one;
    float slideClock;
    Vector2 glitchJitter;
    Color glitchTint = Color.white;
    float lastClick = -1f;
    float lastBulb = -10f;

    float triggerDownTime = -1f;
    bool nextRequested;
    bool holding;
    bool paused;
    float skipHeld;
    bool ending;
    Renderer darkness;
    const int AboveDarknessQueue = 3100;
    bool facePlayer;
    bool following;
    float panelYaw;
    Vector3 panelVelocity;
    float yawVelocity;

    /// <summary>Loads the intro scene and plays it even if it was seen before.</summary>
    public static void Replay(string introScene = "Intro")
    {
        forcePlay = true;
        SceneManager.LoadScene(introScene);
    }

    /// <summary>True once the player has watched or skipped the intro.</summary>
    public static bool HasBeenSeen => PlayerPrefs.GetInt(SeenKey, 0) == 1;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        if (head == null && Camera.main != null) head = Camera.main.transform;

        triggerAction = new InputAction("IntroTrigger", InputActionType.Button);
        triggerAction.AddBinding("<XRController>/{TriggerButton}");
        triggerAction.AddBinding("<Keyboard>/space");
        triggerAction.AddBinding("<Mouse>/leftButton");

        pauseAction = new InputAction("IntroPause", InputActionType.Button);
        pauseAction.AddBinding("<XRController>/{PrimaryButton}");
        pauseAction.AddBinding("<Keyboard>/p");

        skipAction = new InputAction("IntroSkip", InputActionType.Button);
        skipAction.AddBinding("<XRController>/{SecondaryButton}");
        skipAction.AddBinding("<Keyboard>/escape");
    }

    void OnEnable()
    {
        triggerAction.Enable();
        pauseAction.Enable();
        skipAction.Enable();
    }

    void OnDisable()
    {
        triggerAction.Disable();
        pauseAction.Disable();
        skipAction.Disable();
    }

    void OnDestroy()
    {
        triggerAction.Dispose();
        pauseAction.Dispose();
        skipAction.Dispose();
    }

    IEnumerator Start()
    {
        VCScreenFader fader = VCScreenFader.Instance;
        if (fader != null) fader.SetAlpha(1f);

        bool play = forcePlay || !HasBeenSeen;
        forcePlay = false;
        if (!play || slides.Length == 0)
        {
            LoadNextScene();
            yield break;
        }

        front = imageA;
        back = imageB;
        if (staticOverlay != null) staticOverlay.enabled = false;
        if (cardText != null) cardText.text = "";
        SetSlidePartsVisible(welcomeLines.Length == 0);
        SetImageAlpha(imageA, 0f);
        SetImageAlpha(imageB, 0f);
        SetTextAlpha(titleText, 0f);
        bodyText.text = "";
        if (statusText != null) statusText.text = "";
        if (skipBar != null) skipBar.SetActive(false);
        if (hintText != null)
            hintText.text = "Trigger: next    Hold: stay    A/X: pause    Hold B/Y: skip";

        MakeDarkness();

        // Give head tracking a moment to settle before placing the panel in front of the player.
        yield return new WaitForSecondsRealtime(0.4f);
        SnapPanelToHead();

        if (ambience != null)
        {
            ambience.volume = 0f;
            ambience.loop = true;
            ambience.Play();
            StartCoroutine(FadeVolume(ambience, ambienceVolume, 2.5f));
        }
        if (music != null && music.clip != null)
        {
            music.volume = 0f;
            music.loop = true;
            music.Play();
            StartCoroutine(FadeVolume(music, musicVolume, 1.5f));
        }
        if (fader != null) yield return fader.FadeTo(0f, 1.8f);

        yield return WelcomeCard();

        for (int i = 0; i < slides.Length && !ending; i++)
            yield return PlaySlide(i);

        if (!ending) yield return End(true);
    }

    IEnumerator PlaySlide(int index)
    {
        Slide slide = slides[index];
        nextRequested = false;

        for (int d = 0; d < progressDots.Length; d++)
            SetColour(progressDots[d], d <= index ? dotOn : dotOff);

        // Swap the image layers and start the new image's slow zoom and pan.
        (front, back) = (back, front);
        float backStart = index == 0 ? 0f : 1f;
        PrepareImage(front, slide.image);
        if (effects != null && hitClip != null) effects.PlayOneShot(hitClip, 0.9f);
        if (index > 0) StartCoroutine(Glitch());
        VCHaptics.Pulse(0.3f, 0.08f);

        // Where the bulb trigger word appears, so the bulb flickers as the word is typed.
        bool titleHasWord = Contains(slide.title, bulbTriggerWord);
        var wordHits = WordPositions(slide.body, bulbTriggerWord);
        int nextHit = 0;
        bool titleFlickered = false;

        titleText.text = slide.title;
        bodyText.text = slide.body;
        PlaceBodyUnderTitle();
        bodyText.maxVisibleCharacters = 0;

        int words = slide.body.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length;
        float duration = Mathf.Clamp(baseSeconds + words * secondsPerWord, minSlideSeconds, maxSlideSeconds);
        bool last = index == slides.Length - 1;
        float nextTick = 0f;
        float nextBeat = 0f;
        int visible = 0;

        float elapsed = 0f;
        float shown = 0f;
        slideClock = 0f;
        while (!ending)
        {
            float dt = Time.unscaledDeltaTime;
            slideClock += dt;
            if (!paused && !holding) elapsed += dt;

            // Image crossfade, title fade and typewriter body.
            float fade = Mathf.Clamp01(slideClock / crossfadeSeconds);
            SetImageAlpha(front, Mathf.SmoothStep(0f, 1f, fade));
            SetImageAlpha(back, Mathf.SmoothStep(backStart, 0f, fade));
            SetTextAlpha(titleText, Mathf.Clamp01((slideClock - 0.3f) / 0.8f));
            if (slideClock > 0.6f) shown += dt * charactersPerSecond;
            int nowVisible = Mathf.Min(Mathf.FloorToInt(shown), slide.body.Length);
            TypeClick(visible, nowVisible, slide.body);
            visible = nowVisible;
            bodyText.maxVisibleCharacters = visible;
            UpdateKenBurns(front, slideClock / (duration + crossfadeSeconds));

            if (bulb != null)
            {
                if (titleHasWord && !titleFlickered && slideClock > 0.8f)
                {
                    titleFlickered = true;
                    FlickerBulb();
                }
                while (nextHit < wordHits.Count && visible > wordHits[nextHit])
                {
                    nextHit++;
                    FlickerBulb();
                }
            }

            if (vines != null)
                vines.SetProgress(cardVineShare + (1f - cardVineShare) * (index + Mathf.Clamp01(elapsed / duration)) / slides.Length);

            // Heartbeat under the last slide, speeding up with the clock ticks.
            if (last && heartbeatClip != null && effects != null && slideClock >= nextBeat)
            {
                effects.PlayOneShot(heartbeatClip, 0.9f);
                VCHaptics.Pulse(0.15f, 0.05f);
                float progress = Mathf.Clamp01(elapsed / duration);
                nextBeat = slideClock + Mathf.Lerp(1.15f, 0.5f, progress * progress);
            }

            // Clock ticks on the last slide, speeding up towards the end.
            if (last && tickClip != null && effects != null && slideClock >= nextTick)
            {
                effects.PlayOneShot(tickClip, 0.6f);
                float progress = Mathf.Clamp01(elapsed / duration);
                nextTick = slideClock + Mathf.Lerp(1.0f, 0.18f, progress * progress);
            }

            if (statusText != null)
                statusText.text = paused ? "PAUSED" : holding ? "HOLDING" : "";

            if (nextRequested || elapsed >= duration) break;
            yield return null;
        }

        SetImageAlpha(front, 1f);
        SetImageAlpha(back, 0f);
        bodyText.maxVisibleCharacters = int.MaxValue;
    }

    void Update()
    {
        if (ending) return;

        // Trigger: a tap moves on, a hold stays on the current slide.
        if (triggerAction.WasPressedThisFrame()) triggerDownTime = Time.unscaledTime;
        if (triggerDownTime >= 0f)
        {
            float held = Time.unscaledTime - triggerDownTime;
            holding = held > tapSeconds && triggerAction.IsPressed();
            if (triggerAction.WasReleasedThisFrame())
            {
                if (held <= tapSeconds) nextRequested = true;
                triggerDownTime = -1f;
                holding = false;
            }
        }

        if (pauseAction.WasPressedThisFrame()) paused = !paused;

        if (skipAction.IsPressed())
        {
            skipHeld += Time.unscaledDeltaTime;
            if (skipBar != null) skipBar.SetActive(true);
            if (skipBarFill != null)
            {
                float k = Mathf.Clamp01(skipHeld / skipHoldSeconds);
                skipBarFill.localScale = new Vector3(k, 1f, 1f);
            }
            if (skipHeld >= skipHoldSeconds) Skip();
        }
        else if (skipHeld > 0f)
        {
            skipHeld = 0f;
            if (skipBar != null) skipBar.SetActive(false);
        }
    }

    void LateUpdate()
    {
        if (head == null || panel == null) return;
        float headYaw = FlatYaw(head.forward, panelYaw);
        float offset = Mathf.Abs(Mathf.DeltaAngle(panelYaw, headYaw));
        if (offset > followAngle || facePlayer) following = true;
        if (following)
        {
            panelYaw = Mathf.SmoothDampAngle(panelYaw, headYaw, ref yawVelocity, facePlayer ? 0.2f : followSeconds, Mathf.Infinity, Time.unscaledDeltaTime);
            if (Mathf.Abs(Mathf.DeltaAngle(panelYaw, headYaw)) < 2f) following = false;
        }
        Vector3 target = PanelPosition(panelYaw);
        panel.position = Vector3.SmoothDamp(panel.position, target, ref panelVelocity, 0.35f, Mathf.Infinity, Time.unscaledDeltaTime);
        panel.rotation = Quaternion.Euler(0f, panelYaw, 0f);
        if (overhead != null) overhead.rotation = Quaternion.Euler(0f, panelYaw, 0f);
    }

    /// <summary>
    /// The welcome lines on the empty panel before the story slides, in neon: white lines are typed
    /// letter by letter, the last (red) line lights up all at once like a neon sign switching on.
    /// While shown, the neon hums and now and then drops out for a moment.
    /// </summary>
    IEnumerator WelcomeCard()
    {
        if (welcomeLines.Length == 0 || cardText == null) yield break;
        SetSlidePartsVisible(false);
        titleText.text = "";
        bodyText.text = "";

        for (int i = 0; i < welcomeLines.Length && !ending; i++)
        {
            bool lastLine = i == welcomeLines.Length - 1;
            Material neon = lastLine ? neonRed : neonWhite;
            if (neon != null) cardText.fontSharedMaterial = neon;
            cardText.text = welcomeLines[i];
            cardText.color = lastLine ? cardLastColour : cardColour;
            cardText.maxVisibleCharacters = 0;
            cardText.ForceMeshUpdate();
            string parsed = cardText.GetParsedText();
            int total = cardText.textInfo.characterCount;
            Color halo = lastLine ? haloRed : haloWhite;
            PlaceHalo();
            nextRequested = false;

            if (i == cardLightningLine && darkness != null) StartCoroutine(Awaken());

            float shown = 0f, held = 0f, dropout = 0f;
            int visible = 0;
            if (lastLine)
            {
                // Neon sign switching on: the whole line flickers into life with a buzz and a hit.
                visible = total;
                cardText.maxVisibleCharacters = total;
                if (effects != null && hitClip != null) effects.PlayOneShot(hitClip, 0.7f);
                if (effects != null && neonBuzzClip != null) effects.PlayOneShot(neonBuzzClip, 0.6f);
                float[] steps = { 0.05f, 0.12f, 0.04f, 0.2f, 0.09f, 0.07f, 0.06f };
                for (int k = 0; k < steps.Length && !ending; k++)
                {
                    SetNeon(k % 2 == 0 ? 1f : 0.08f, halo);
                    yield return new WaitForSecondsRealtime(steps[k]);
                }
            }

            float hold = lastLine ? cardHoldSeconds + 1f : cardHoldSeconds;
            while (!ending)
            {
                float dt = Time.unscaledDeltaTime;
                if (!lastLine)
                {
                    shown += dt * cardCharactersPerSecond;
                    int nowVisible = Mathf.Min(Mathf.FloorToInt(shown), total);
                    TypeClick(visible, nowVisible, parsed);
                    visible = nowVisible;
                    cardText.maxVisibleCharacters = visible;
                }

                // Neon hum, with a rare short drop-out once the line is complete.
                float brightness = 0.88f + 0.12f * Mathf.PerlinNoise(Time.unscaledTime * 6f, i);
                if (dropout > 0f) { dropout -= dt; brightness = 0.25f; }
                else if (visible >= total && UnityEngine.Random.value < dt * 0.35f) dropout = 0.07f;
                float reveal = total > 0 ? (float)visible / total : 1f;
                SetNeon(brightness, halo * reveal);

                if (vines != null)
                    vines.SetProgress(cardVineShare * (i + reveal) / welcomeLines.Length);
                if (nextRequested) break;
                if (visible >= total && !paused && !holding) held += dt;
                if (held >= hold) break;
                yield return null;
            }

            for (float t = 0f; t < 0.6f && !ending; t += Time.unscaledDeltaTime)
            {
                SetNeon(1f - t / 0.6f, halo * (1f - t / 0.6f));
                yield return null;
            }
        }
        cardText.text = "";
        SetNeon(0f, Color.black);
        SetSlidePartsVisible(true);
    }

    /// <summary>
    /// The intro starts in darkness: a black quad in front of the eyes, drawn after the world but
    /// before the spores, text and bulb. Lightning waits until the world is revealed.
    /// </summary>
    void MakeDarkness()
    {
        if (darknessMaterial == null || head == null) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "VC_IntroDarkness";
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(head, false);
        go.transform.localPosition = new Vector3(0f, 0f, 0.08f);
        go.transform.localScale = new Vector3(2f, 2f, 1f);
        darkness = go.GetComponent<Renderer>();
        darkness.material = new Material(darknessMaterial) { renderQueue = 3050 };
        SetDarkness(1f);
        if (bulb != null)
        {
            bulb.SetDark();
            foreach (Renderer r in bulb.GlowRenderers) Raise(r);
        }
        foreach (Renderer r in aboveDarkness) Raise(r);
        // Runtime copies: the asset's queue is reset by validation, so it is set here.
        if (neonWhite != null) neonWhite = new Material(neonWhite) { renderQueue = AboveDarknessQueue };
        if (neonRed != null) neonRed = new Material(neonRed) { renderQueue = AboveDarknessQueue };
        if (lightning != null) lightning.enabled = false;
    }

    static void Raise(Renderer r)
    {
        if (r == null) return;
        var tmp = r.GetComponent<TMP_Text>();
        if (tmp != null) tmp.fontMaterial.renderQueue = AboveDarknessQueue;
        else r.material.renderQueue = AboveDarknessQueue;
    }

    void SetDarkness(float alpha)
    {
        if (darkness == null) return;
        darkness.enabled = alpha > 0.001f;
        darkness.material.SetColor(BaseColorId, new Color(0f, 0f, 0f, alpha));
    }

    /// <summary>Distant thunder, the bulb lights, then the world fades in around it.</summary>
    IEnumerator Awaken()
    {
        if (effects != null && distantThunder != null) effects.PlayOneShot(distantThunder, 0.45f);
        VCHaptics.Pulse(0.25f, 0.3f);
        yield return new WaitForSecondsRealtime(1.2f);
        if (bulb != null) yield return bulb.Ignite();
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Reveal(revealSeconds);
    }

    IEnumerator Reveal(float seconds)
    {
        if (darkness == null) yield break;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = t / seconds;
            SetDarkness(1f - k * k * (3f - 2f * k));
            yield return null;
        }
        SetDarkness(0f);
        Destroy(darkness.gameObject);
        darkness = null;
        if (lightning != null) lightning.enabled = true;
    }

    /// <summary>Neon brightness: the text's alpha and the halo's colour.</summary>
    void SetNeon(float brightness, Color halo)
    {
        cardText.alpha = Mathf.Clamp01(brightness);
        if (cardHalo == null) return;
        cardHalo.enabled = brightness > 0.01f;
        cardHalo.GetPropertyBlock(block);
        Color c = halo * Mathf.Clamp01(brightness);
        c.a = 1f;
        block.SetColor(BaseColorId, c);
        cardHalo.SetPropertyBlock(block);
    }

    /// <summary>Fits the halo behind the current welcome line.</summary>
    void PlaceHalo()
    {
        if (cardHalo == null) return;
        Bounds bounds = cardText.textBounds;
        Transform text = cardText.transform;
        cardHalo.transform.position = text.TransformPoint(bounds.center) + text.forward * 0.02f;
        cardHalo.transform.rotation = text.rotation;
        cardHalo.transform.localScale = new Vector3(bounds.size.x * 1.3f + 0.4f, bounds.size.y * 1.8f + 0.3f, 1f);
    }

    void SetSlidePartsVisible(bool visible)
    {
        foreach (GameObject part in slideOnlyParts)
            if (part != null) part.SetActive(visible);
    }

    /// <summary>A soft click as letters appear, at most one per clickInterval, skipping spaces.</summary>
    void TypeClick(int before, int after, string text)
    {
        if (typing == null || clickClip == null || after <= before || string.IsNullOrEmpty(text)) return;
        if (Time.unscaledTime - lastClick < clickInterval) return;
        char c = text[Mathf.Clamp(after - 1, 0, text.Length - 1)];
        if (char.IsWhiteSpace(c)) return;
        lastClick = Time.unscaledTime;
        typing.pitch = UnityEngine.Random.Range(0.9f, 1.15f);
        typing.PlayOneShot(clickClip, clickVolume);
    }

    void FlickerBulb()
    {
        // One flicker per mention, but not back to back.
        if (Time.unscaledTime - lastBulb < 1.6f) return;
        lastBulb = Time.unscaledTime;
        bulb.Flicker(1.3f);
        VCHaptics.Pulse(0.2f, 0.1f);
    }

    /// <summary>A short VHS-style flicker and static over the image as a new slide comes in.</summary>
    IEnumerator Glitch()
    {
        if (effects != null && crackleClip != null) effects.PlayOneShot(crackleClip, 0.55f);
        if (staticOverlay != null) staticOverlay.enabled = true;
        for (float t = 0f; t < glitchSeconds; t += Time.unscaledDeltaTime)
        {
            glitchJitter = new Vector2(UnityEngine.Random.Range(-0.025f, 0.025f), UnityEngine.Random.Range(-0.01f, 0.01f));
            glitchTint = UnityEngine.Random.value > 0.5f ? new Color(1f, 0.55f, 0.55f) : new Color(0.65f, 1f, 1f);
            if (staticOverlay != null)
            {
                staticOverlay.GetPropertyBlock(block);
                block.SetVector(BaseMapStId, new Vector4(1f, 1f, UnityEngine.Random.value, UnityEngine.Random.value));
                block.SetColor(BaseColorId, Color.white * UnityEngine.Random.Range(0.25f, 0.6f));
                staticOverlay.SetPropertyBlock(block);
            }
            yield return null;
        }
        glitchJitter = Vector2.zero;
        glitchTint = Color.white;
        if (staticOverlay != null) staticOverlay.enabled = false;
    }

    static bool Contains(string text, string word) =>
        !string.IsNullOrEmpty(word) && text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;

    static System.Collections.Generic.List<int> WordPositions(string text, string word)
    {
        var hits = new System.Collections.Generic.List<int>();
        if (string.IsNullOrEmpty(word)) return hits;
        for (int i = text.IndexOf(word, StringComparison.OrdinalIgnoreCase); i >= 0;
             i = text.IndexOf(word, i + word.Length, StringComparison.OrdinalIgnoreCase))
            hits.Add(i);
        return hits;
    }

    /// <summary>Moves on to the next slide. Same as a trigger tap.</summary>
    public void Next() => nextRequested = true;

    /// <summary>Pauses or resumes the auto-advance.</summary>
    public void TogglePause() => paused = !paused;

    /// <summary>Ends the intro at once and goes to the next scene.</summary>
    public void Skip()
    {
        if (ending) return;
        ending = true;
        StopAllCoroutines();
        StartCoroutine(End(false));
    }

    /// <summary>
    /// Ending. Natural end (withFlash): the panel glitches away, the flash swell builds, red lightning
    /// strikes, then the hanging bulb flickers, snaps off, falls in front of the player and shatters,
    /// and everything goes dark. Skip: the same bulb fall, but quick. Then silence and Home.
    /// </summary>
    IEnumerator End(bool withFlash)
    {
        ending = true;
        if (skipBar != null) skipBar.SetActive(false);
        PlayerPrefs.SetInt(SeenKey, 1);
        PlayerPrefs.SetInt(LegacyHomeKey, 1);
        PlayerPrefs.Save();

        // Start loading behind the ending so the switch is quick.
        AsyncOperation load = SceneManager.LoadSceneAsync(nextScene);
        if (load != null) load.allowSceneActivation = false;

        VCScreenFader fader = VCScreenFader.Instance;
        // A skip during the opening fade-in would hide the bulb fall behind black; clear it first.
        if (fader != null && fader.Alpha > 0.01f) StartCoroutine(fader.FadeTo(0f, 0.3f));
        if (darkness != null) StartCoroutine(Reveal(0.4f));
        if (music != null && music.isPlaying) StartCoroutine(FadeVolume(music, 0f, 2.5f));
        yield return HidePanel(withFlash ? 0.8f : 0.3f);

        if (withFlash)
        {
            if (ambience != null) StartCoroutine(FadeVolume(ambience, ambienceVolume * 0.5f, 1.2f));
            if (effects != null && flashClip != null) effects.PlayOneShot(flashClip, 1f);
            // The flash clip swells for 1.4 s before its hit; the strike lands on the hit.
            yield return new WaitForSecondsRealtime(1.35f);
            VCHaptics.Pulse(0.6f, 0.3f);
            if (lightning != null) lightning.Strike(1.6f);
            if (fader != null)
            {
                fader.SetColour(flashColour);
                yield return fader.FadeTo(0.55f, 0.06f);
                yield return fader.FadeTo(0f, 0.4f);
                fader.SetColour(Color.black);
            }
        }

        if (bulb != null)
        {
            // Bring the bulb round to where the player is looking right now, so the fall is seen.
            facePlayer = true;
            for (float t = 0f; t < 0.8f && head != null; t += Time.unscaledDeltaTime)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(panelYaw, FlatYaw(head.forward, panelYaw))) < 4f) break;
                yield return null;
            }
            yield return bulb.FallAndBreak(LandingPoint(), withFlash ? 0.9f : 0.25f);
        }

        // Impact: everything goes dark and silent.
        VCHaptics.Pulse(1f, 0.35f);
        if (ambience != null) StartCoroutine(FadeVolume(ambience, 0f, 0.3f));
        if (lightning != null) lightning.enabled = false;
        if (fader != null)
        {
            fader.SetColour(Color.black);
            yield return fader.FadeTo(1f, 0.25f);
        }
        yield return new WaitForSecondsRealtime(withFlash ? 1.5f : 0.8f);

        // Home has no fader of its own; this one fades it in, then removes itself.
        if (fader != null) fader.CarryIntoNextScene(homeFadeInSeconds);
        if (load != null) load.allowSceneActivation = true;
        else LoadNextScene();
    }

    /// <summary>Fades the panel's image and text, glitches it, and switches the panel off.</summary>
    IEnumerator HidePanel(float seconds)
    {
        float titleStart = titleText.alpha, bodyStart = bodyText.alpha;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / seconds;
            SetImageAlpha(front, k);
            SetImageAlpha(back, 0f);
            titleText.alpha = titleStart * k;
            bodyText.alpha = bodyStart * k;
            if (cardText != null && cardText.text.Length > 0) SetNeon(k, Color.black);
            yield return null;
        }
        yield return Glitch();
        if (staticOverlay != null) staticOverlay.enabled = false;
        if (panel != null) panel.gameObject.SetActive(false);
    }

    /// <summary>Where the bulb lands: on the floor about 1.9 m in front of the player, a little to the right.</summary>
    Vector3 LandingPoint()
    {
        Vector3 forward = Quaternion.Euler(0f, panelYaw, 0f) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0f, panelYaw, 0f) * Vector3.right;
        Vector3 origin = head != null ? head.position : transform.position;
        Vector3 point = new Vector3(origin.x, transform.position.y, origin.z) + forward * 1.9f + right * 0.35f;
        return point;
    }

    void LoadNextScene()
    {
        SceneManager.LoadScene(nextScene);
    }

    // ---------- Panel placement ----------

    void SnapPanelToHead()
    {
        if (head == null || panel == null) return;
        panelYaw = FlatYaw(head.forward, 0f);
        panel.position = PanelPosition(panelYaw);
        panel.rotation = Quaternion.Euler(0f, panelYaw, 0f);
        panelVelocity = Vector3.zero;
    }

    Vector3 PanelPosition(float yaw)
    {
        Vector3 eye = head.position;
        // Without a tracked headset the camera sits at floor level; use a standing eye height then.
        float eyeHeight = eye.y - transform.position.y < 0.5f ? transform.position.y + fallbackEyeHeight : eye.y;
        Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        return new Vector3(eye.x, eyeHeight + heightOffset, eye.z) + forward * distance;
    }

    /// <summary>Titles wrap to one, two or three lines; the body starts just below the last one.</summary>
    void PlaceBodyUnderTitle()
    {
        if (titleText == null || bodyText == null) return;
        titleText.ForceMeshUpdate();
        float drop = titleText.textBounds.size.y + titleGap;
        // World space, so it works whatever holders the two texts sit under. Both share the same left edge.
        Transform title = titleText.transform;
        bodyText.transform.position = title.position - title.up * drop * title.lossyScale.y;
    }

    static float FlatYaw(Vector3 forward, float fallback)
    {
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) return fallback;
        return Quaternion.LookRotation(forward).eulerAngles.y;
    }

    // ---------- Image and text helpers ----------

    void PrepareImage(Renderer target, Texture2D image)
    {
        if (target == null) return;
        // The image quad keeps a fixed size; the image is cropped to fill it (like CSS "cover").
        crop = Vector2.one;
        if (image != null)
        {
            Vector3 size = target.transform.localScale;
            float quadAspect = size.x / Mathf.Max(0.0001f, size.y);
            float imageAspect = (float)image.width / image.height;
            crop = imageAspect > quadAspect
                ? new Vector2(quadAspect / imageAspect, 1f)
                : new Vector2(1f, imageAspect / quadAspect);
        }
        target.GetPropertyBlock(block);
        if (image != null) block.SetTexture(BaseMapId, image);
        target.SetPropertyBlock(block);

        // Alternate zooming in and out, and pan towards a random corner, like a documentary.
        bool zoomIn = UnityEngine.Random.value > 0.35f;
        zoomFrom = zoomIn ? 1f : 1f + zoomAmount;
        zoomTo = zoomIn ? 1f + zoomAmount : 1f;
        panFrom = new Vector2(UnityEngine.Random.Range(0.3f, 0.7f), UnityEngine.Random.Range(0.3f, 0.7f));
        panTo = new Vector2(UnityEngine.Random.Range(0.15f, 0.85f), UnityEngine.Random.Range(0.15f, 0.85f));
        UpdateKenBurns(target, 0f);
    }

    void UpdateKenBurns(Renderer target, float t)
    {
        if (target == null) return;
        t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        float zoom = Mathf.Lerp(zoomFrom, zoomTo, t);
        Vector2 tiling = crop / zoom;
        Vector2 pan = Vector2.Lerp(panFrom, panTo, t);
        Vector2 offset = new Vector2((1f - tiling.x) * pan.x, (1f - tiling.y) * pan.y) + glitchJitter;
        target.GetPropertyBlock(block);
        block.SetVector(BaseMapStId, new Vector4(tiling.x, tiling.y, offset.x, offset.y));
        target.SetPropertyBlock(block);
    }

    void SetImageAlpha(Renderer target, float alpha)
    {
        if (target == null) return;
        target.enabled = alpha > 0.001f;
        target.GetPropertyBlock(block);
        Color tint = target == front ? glitchTint : Color.white;
        block.SetColor(BaseColorId, new Color(tint.r, tint.g, tint.b, alpha));
        target.SetPropertyBlock(block);
    }

    void SetColour(Renderer target, Color colour)
    {
        if (target == null) return;
        target.GetPropertyBlock(block);
        block.SetColor(BaseColorId, colour);
        target.SetPropertyBlock(block);
    }

    static void SetTextAlpha(TMP_Text text, float alpha)
    {
        if (text == null) return;
        text.alpha = alpha;
    }

    static IEnumerator FadeVolume(AudioSource source, float target, float seconds)
    {
        float start = source.volume;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            source.volume = Mathf.Lerp(start, target, t / seconds);
            yield return null;
        }
        source.volume = target;
    }
}
