using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Fades the player's view to a colour and back. Works in XR because it draws a quad just in front
/// of the main camera instead of using a screen-space canvas. One per scene; find it with Instance.
/// </summary>
public class VCScreenFader : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    public static VCScreenFader Instance { get; private set; }

    [Tooltip("Unlit, transparent material. Its colour is the fade colour; alpha is driven at runtime.")]
    [SerializeField] private Material fadeMaterial;
    [Tooltip("Start fully faded and fade in when the scene starts.")]
    [SerializeField] private bool fadeInOnStart;
    [SerializeField] private float fadeInOnStartSeconds = 1.5f;

    private MeshRenderer quad;
    private Material fadeCopy;
    private float carryFadeSeconds;
    private MaterialPropertyBlock block;
    private Color colour = Color.black;
    private float alpha;

    /// <summary>Current fade amount, 0 clear to 1 fully covered.</summary>
    public float Alpha => alpha;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[VecnaCurse] More than one VCScreenFader in the scene. Extra one disabled.", this);
            enabled = false;
            return;
        }
        Instance = this;
        block = new MaterialPropertyBlock();
        if (fadeMaterial != null && fadeMaterial.HasProperty(BaseColorId))
            colour = fadeMaterial.GetColor(BaseColorId);
        if (fadeInOnStart) SetAlpha(1f);
    }

    IEnumerator Start()
    {
        if (fadeInOnStart)
            yield return FadeTo(0f, fadeInOnStartSeconds);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (fadeCopy != null) Destroy(fadeCopy);
        SceneManager.sceneLoaded -= OnNextSceneLoaded;
    }

    /// <summary>Fades to the given alpha over the given time, in unscaled time.</summary>
    public IEnumerator FadeTo(float target, float seconds)
    {
        float start = alpha;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            SetAlpha(Mathf.Lerp(start, target, t / seconds));
            yield return null;
        }
        SetAlpha(target);
    }

    /// <summary>
    /// Keeps this fader alive through the next scene load, then fades that scene in from the
    /// current colour and removes itself. For scenes that have no fader of their own.
    /// </summary>
    public void CarryIntoNextScene(float fadeInSeconds)
    {
        carryFadeSeconds = fadeInSeconds;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        // Release the singleton now, so a fader in the next scene can take over as usual.
        if (Instance == this) Instance = null;
        SceneManager.sceneLoaded += OnNextSceneLoaded;
    }

    void OnNextSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= OnNextSceneLoaded;
        StartCoroutine(FadeInNextScene());
    }

    IEnumerator FadeInNextScene()
    {
        // The old quad went with the old camera; a new one is made on the new scene's camera.
        quad = null;
        SetAlpha(1f);
        yield return null;
        SetAlpha(1f);
        yield return FadeTo(0f, carryFadeSeconds);
        Destroy(gameObject);
    }

    /// <summary>Changes the fade colour, keeping the current alpha. Used for coloured flashes.</summary>
    public void SetColour(Color value)
    {
        colour = value;
        SetAlpha(alpha);
    }

    public void SetAlpha(float value)
    {
        alpha = Mathf.Clamp01(value);
        if (!EnsureQuad()) return;
        quad.enabled = alpha > 0.001f;
        block.SetColor(BaseColorId, new Color(colour.r, colour.g, colour.b, alpha));
        quad.SetPropertyBlock(block);
    }

    /// <summary>Creates the fade quad under the main camera the first time it is needed.</summary>
    bool EnsureQuad()
    {
        if (quad != null) return true;
        Camera cam = Camera.main;
        if (cam == null || fadeMaterial == null) return false;

        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "VC_FadeQuad";
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(cam.transform, false);
        // Just past the near plane, and big enough to cover a wide XR field of view.
        float distance = Mathf.Max(cam.nearClipPlane * 2f, 0.03f);
        go.transform.localPosition = new Vector3(0f, 0f, distance);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * distance * 8f;
        quad = go.GetComponent<MeshRenderer>();
        // A private copy drawn last: Unity's material validation can reset the asset's queue to
        // Transparent (3000), and then particles or text could draw over a full fade.
        if (fadeCopy == null)
            fadeCopy = new Material(fadeMaterial) { renderQueue = (int)UnityEngine.Rendering.RenderQueue.Overlay };
        quad.sharedMaterial = fadeCopy;
        quad.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quad.receiveShadows = false;
        quad.enabled = false;
        return true;
    }
}
