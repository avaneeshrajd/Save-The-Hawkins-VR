using UnityEngine;

/// <summary>Plays one of a few clips now and then (walkie-talkie static, house creaks).</summary>
public class VCRandomAudio : MonoBehaviour
{
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip[] clips = new AudioClip[0];
    [SerializeField] private Vector2 gapSeconds = new Vector2(6f, 14f);
    [SerializeField] private Vector2 volume = new Vector2(0.15f, 0.35f);

    float next;

    void OnEnable() => next = Time.time + Random.Range(gapSeconds.x, gapSeconds.y);

    void Update()
    {
        if (Time.time < next || source == null || clips.Length == 0) return;
        next = Time.time + Random.Range(gapSeconds.x, gapSeconds.y);
        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip != null) source.PlayOneShot(clip, Random.Range(volume.x, volume.y));
    }
}
