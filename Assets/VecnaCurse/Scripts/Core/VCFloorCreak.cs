using UnityEngine;

/// <summary>
/// Loose floorboards: when the player's feet pass within <see cref="radius"/> of one of the spots, a creak
/// plays there (each spot rests a few seconds before it can creak again). Creaks also make a little noise for
/// the creatures (<see cref="VCNoise"/>).
/// </summary>
public class VCFloorCreak : MonoBehaviour
{
    [SerializeField] private Vector3[] spots;
    [SerializeField] private float radius = 0.45f;
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip[] clips;
    [SerializeField] private float rest = 6f;

    Transform head;
    float[] ready;
    int inside = -1;

    void Awake() { ready = new float[spots != null ? spots.Length : 0]; }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (head == null || source == null || clips == null || clips.Length == 0) return;
        int now = -1;
        for (int i = 0; i < spots.Length; i++)
        {
            Vector3 d = head.position - spots[i];
            if (d.y < 0.5f || d.y > 2.3f) continue;
            d.y = 0f;
            if (d.sqrMagnitude < radius * radius) { now = i; break; }
        }
        if (now >= 0 && now != inside && Time.time >= ready[now])
        {
            ready[now] = Time.time + rest;
            source.transform.position = spots[now];
            source.pitch = Random.Range(0.85f, 1.15f);
            source.PlayOneShot(clips[Random.Range(0, clips.Length)], 0.8f);
            VCNoise.Make(spots[now], 4f);
        }
        inside = now;
    }
}
