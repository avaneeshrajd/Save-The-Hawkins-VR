using UnityEngine;

/// <summary>
/// Background sound for Chapter 1. Outside on the street: the owner's night sound, once the sky has turned to night. Inside the Creel
/// House: a low drone with creaks, knocks and whispers at random spots around the player, which get louder and
/// more frequent for a while after a scare (see <see cref="Scare"/>), with a heartbeat. In the Upside Down and the
/// Mindscape: Vecna's theme. Each bed crossfades as the player moves between places.
/// </summary>
public class VCAmbience : MonoBehaviour
{
    public static VCAmbience Instance { get; private set; }

    [SerializeField] private AudioSource night;
    [SerializeField] private AudioSource house;
    [Tooltip("The owner's Creel House recording, played under the drone inside the house.")]
    [SerializeField] private AudioSource houseRecording;
    [SerializeField] private float houseRecordingVolume = 0.5f;
    [SerializeField] private AudioSource upside;
    [SerializeField] private AudioSource heartbeat;
    [SerializeField] private AudioSource oneShot;
    [SerializeField] private AudioClip[] houseSounds;
    [SerializeField] private float nightVolume = 0.45f;
    [SerializeField] private float houseVolume = 0.3f;
    [SerializeField] private float upsideVolume = 0.55f;
    [SerializeField] private float heartbeatVolume = 0.7f;
    [Tooltip("World box around the Creel House interior.")]
    [SerializeField] private Bounds houseBounds = new Bounds(new Vector3(407f, 0f, 9f), new Vector3(42f, 12f, 24f));

    Transform head;
    float scare, nextSound;

    /// <summary>True while the player is inside the Creel House.</summary>
    public static bool InHouse { get; private set; }

    /// <summary>Raises the house's tension for this many seconds.</summary>
    public static void Scare(float seconds)
    {
        if (Instance != null) Instance.scare = Mathf.Max(Instance.scare, seconds);
        if (Instance != null) Instance.nextSound = Mathf.Min(Instance.nextSound, Time.time + 2f);
    }

    void Awake()
    {
        Instance = this;
        InHouse = false;
        foreach (AudioSource s in new[] { night, house, houseRecording, upside, heartbeat })
            if (s != null) { s.volume = 0f; s.loop = true; s.Play(); }
        nextSound = Time.time + 8f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (head == null) return;
        VCAtmosphereZone zone = VCAtmosphereZone.Current;
        bool realm = zone != null && zone.name != "VC_Atmosphere_Hawkins";
        InHouse = !realm && houseBounds.Contains(head.position);
        bool scared = scare > 0f;
        scare -= Time.deltaTime;

        // The night sound starts as the opening day sky turns to night.
        float dark = Mathf.Clamp01((1f - VCChapterWelcome.Day) * 1.5f - 0.5f);
        Fade(night, realm ? 0f : (InHouse ? nightVolume * 0.12f : nightVolume) * dark);
        Fade(house, InHouse ? houseVolume * (scared ? 2f : 1f) : 0f);
        Fade(houseRecording, InHouse ? houseRecordingVolume * (scared ? 1.4f : 1f) : 0f);
        Fade(upside, realm ? upsideVolume : 0f);
        Fade(heartbeat, InHouse && scared ? heartbeatVolume : 0f);

        if (InHouse && houseSounds != null && houseSounds.Length > 0 && Time.time > nextSound)
        {
            // A creak or knock somewhere around the player, never right in front.
            Vector3 dir = Quaternion.Euler(0f, Random.Range(100f, 260f), 0f) * Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            oneShot.transform.position = head.position + dir * Random.Range(2.5f, 5f) + Vector3.up * Random.Range(-0.8f, 1f);
            oneShot.pitch = Random.Range(0.85f, 1.1f);
            oneShot.PlayOneShot(houseSounds[Random.Range(0, houseSounds.Length)], Random.Range(0.45f, 0.8f) * (scared ? 1.3f : 1f));
            nextSound = Time.time + Random.Range(14f, 32f) / (scared ? 3f : 1f);
        }
    }

    /// <summary>Set while the Walkman plays: the beds drop to 35% so the music sits on top.</summary>
    public static bool Ducked { get; set; }

    static void Fade(AudioSource s, float target)
    {
        if (s == null) return;
        if (Ducked) target *= 0.35f;
        s.volume = Mathf.MoveTowards(s.volume, target, Time.deltaTime * 0.35f);
    }
}
