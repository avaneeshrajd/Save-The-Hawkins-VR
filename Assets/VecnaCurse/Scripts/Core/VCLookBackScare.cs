using System.Collections;
using UnityEngine;

/// <summary>
/// Milestone 30 (Act 1): "the player looks back and the street has silently become the Upside Down". Once the
/// player has walked past <see cref="armZ"/>, the first time they turn round to look back down the street the
/// street lights die, the fog turns blood red and thick, and a low rumble swells for a couple of seconds; then it
/// all snaps back as if nothing happened. Happens once per playthrough (saved as an item).
/// </summary>
public class VCLookBackScare : MonoBehaviour
{
    public const string Item = "scare.lookback";

    [SerializeField] private float armZ = 70f;
    [SerializeField] private float maxZ = 118f;
    [SerializeField] private Transform lightsRoot;
    [SerializeField] private AudioSource rumble;
    [SerializeField] private float seconds = 2.2f;
    [SerializeField] private Color fogColour = new Color(0.35f, 0.02f, 0.02f);

    Transform head;
    bool running;

    void Update()
    {
        if (running || VCPlayerState.Count(Item) > 0) return;
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (head == null) return;
        if (head.position.z < armZ || head.position.z > maxZ || head.position.y > 10f || head.position.y < -2f) return;
        if (Vector3.Dot(head.forward, Vector3.back) < 0.75f) return;
        StartCoroutine(Scare());
    }

    IEnumerator Scare()
    {
        running = true;
        VCPlayerState.AddItem(Item);
        Light[] lights = lightsRoot != null ? lightsRoot.GetComponentsInChildren<Light>() : new Light[0];
        foreach (Light l in lights) l.enabled = false;
        bool fog = RenderSettings.fog;
        Color colour = RenderSettings.fogColor;
        float density = RenderSettings.fogDensity;
        float end = RenderSettings.fogEndDistance;
        RenderSettings.fog = true;
        RenderSettings.fogColor = fogColour;
        RenderSettings.fogDensity = Mathf.Max(density, 0.06f);
        RenderSettings.fogEndDistance = Mathf.Min(end, 25f);
        if (rumble != null) rumble.Play();
        VCHaptics.Pulse(0.5f, seconds);
        yield return new WaitForSeconds(seconds);
        RenderSettings.fog = fog;
        RenderSettings.fogColor = colour;
        RenderSettings.fogDensity = density;
        RenderSettings.fogEndDistance = end;
        foreach (Light l in lights) l.enabled = true;
        if (rumble != null) rumble.Stop();
        running = false;
    }
}
