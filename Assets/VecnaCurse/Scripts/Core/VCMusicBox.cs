using UnityEngine;

/// <summary>
/// The daughter's music box upstairs in the Creel House. It is silent until the player first comes up the
/// stairs or the basement door refuses to open (<see cref="VCLockedDoor.Held"/>); then its lid lifts and it
/// plays a slow lullaby, audible from the stairs, leading the player to photo 4. Once memory 4 is seen it winds
/// down and stops for good.
/// </summary>
public class VCMusicBox : MonoBehaviour
{
    [SerializeField] private AudioSource source;
    [SerializeField] private Transform lid;
    [SerializeField] private float lidAngle = 70f;
    [Tooltip("The tiny dancer that turns while the tune plays.")]
    [SerializeField] private Transform dancer;
    [Tooltip("World box; the box starts when the player's head enters it (the upper floor).")]
    [SerializeField] private Bounds startZone = new Bounds(new Vector3(400f, 5f, 8f), new Vector3(20f, 2.5f, 17f));
    [SerializeField] private string stopItem = "memory.4";
    [SerializeField] private float volume = 0.8f;

    Transform head;
    Quaternion lidClosed;
    float open, windDown = -1f;
    bool playing, done;

    void Awake()
    {
        if (lid != null) lidClosed = lid.localRotation;
        VCLockedDoor.Held += Begin;
        VCMemoryPhoto.Seen += OnSeen;
    }

    void OnDestroy()
    {
        VCLockedDoor.Held -= Begin;
        VCMemoryPhoto.Seen -= OnSeen;
    }

    void Start()
    {
        done = VCPlayerState.Count(stopItem) > 0;
    }

    public void Begin()
    {
        if (playing || done || source == null) return;
        playing = true;
        source.volume = volume;
        source.pitch = 1f;
        source.Play();
        VCAmbience.Scare(25f);
    }

    void OnSeen(int number)
    {
        if (stopItem == "memory." + number && playing) windDown = 0f;
        if (stopItem == "memory." + number) done = true;
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (!playing && !done && head != null && startZone.Contains(head.position)) Begin();

        if (windDown >= 0f && source != null)
        {
            // The spring runs out: slower, lower, quieter.
            windDown += Time.deltaTime;
            source.pitch = Mathf.Lerp(1f, 0.55f, windDown / 4f);
            source.volume = Mathf.Lerp(volume, 0f, windDown / 4f);
            if (windDown >= 4f) { source.Stop(); playing = false; windDown = -1f; }
        }
        if (dancer != null && source != null && source.isPlaying) dancer.Rotate(0f, 50f * source.pitch * Time.deltaTime, 0f, Space.World);
        open = Mathf.MoveTowards(open, playing ? 1f : 0f, Time.deltaTime * 0.8f);
        if (lid != null) lid.localRotation = lidClosed * Quaternion.Euler(lidAngle * Mathf.SmoothStep(0f, 1f, open), 0f, 0f);
    }
}
