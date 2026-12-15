using UnityEngine;

/// <summary>
/// Sky, fog, ambient light, key light and ash settings for one area (Hawkins, Upside Down, Mindscape).
/// The areas share one scene, so a VCDoorPortal applies the destination's zone while the view is black.
/// </summary>
public class VCAtmosphereZone : MonoBehaviour
{
    [SerializeField] private Material skybox;
    [SerializeField] private Color ambient = new Color(0.34f, 0.31f, 0.38f);
    [SerializeField] private Color fogColour = Color.black;
    [SerializeField] private float fogStart = 12f;
    [SerializeField] private float fogEnd = 135f;

    [Header("Key light (the scene's directional light)")]
    [SerializeField] private Light keyLight;
    [SerializeField] private Color keyColour = Color.white;
    [SerializeField] private float keyIntensity = 0.9f;
    [SerializeField] private Vector3 keyEuler = new Vector3(38f, 145f, 0f);

    [Header("Ash around the player's head (optional)")]
    [SerializeField] private ParticleSystem ash;
    [SerializeField] private float ashRate = 20f;
    [SerializeField] private Color ashColourA = new Color(0.55f, 0.45f, 0.4f, 0.6f);
    [SerializeField] private Color ashColourB = new Color(0.75f, 0.35f, 0.25f, 0.6f);

    /// <summary>The zone applied most recently, or null before the first portal crossing.</summary>
    public static VCAtmosphereZone Current { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Current = null;

    public void Apply()
    {
        if (skybox != null) RenderSettings.skybox = skybox;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = fogColour;
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = fogEnd;

        if (keyLight != null)
        {
            keyLight.color = keyColour;
            keyLight.intensity = keyIntensity;
            keyLight.transform.rotation = Quaternion.Euler(keyEuler);
        }

        if (ash != null)
        {
            ParticleSystem.MainModule main = ash.main;
            main.startColor = new ParticleSystem.MinMaxGradient(ashColourA, ashColourB);
            ParticleSystem.EmissionModule emission = ash.emission;
            emission.rateOverTime = ashRate;
        }
        Current = this;
    }
}
