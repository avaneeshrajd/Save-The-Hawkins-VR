using System.Collections;
using UnityEngine;

/// <summary>
/// A wooden crate or boarding that breaks apart when its <see cref="VCDamageable"/> runs out. Each hit shakes it
/// and cracks; on breaking, the intact model hides, loose planks fly away from the blow and fade, and anything
/// hidden inside (the "Contents" child) appears. Saved by id so a broken crate stays broken.
/// </summary>
[RequireComponent(typeof(VCDamageable))]
public class VCBreakable : MonoBehaviour
{
    [SerializeField] private string id = "";
    [SerializeField] private GameObject intact;
    [SerializeField] private Rigidbody[] debris;
    [SerializeField] private GameObject contents;
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip crackClip;
    [SerializeField] private AudioClip breakClip;
    [SerializeField] private ParticleSystem splinters;

    VCDamageable damageable;
    Vector3 intactHome;
    float shake;

    string Key => "broken." + id;

    void Awake()
    {
        damageable = GetComponent<VCDamageable>();
        damageable.Damaged += OnDamaged;
        damageable.Died += Break;
        if (intact != null) intactHome = intact.transform.localPosition;
        foreach (Rigidbody rb in debris) if (rb != null) rb.gameObject.SetActive(false);
        if (contents != null) contents.SetActive(false);
    }

    void Start()
    {
        // Broken before the last checkpoint: stay broken, contents out.
        if (!string.IsNullOrEmpty(id) && VCPlayerState.Count(Key) > 0)
        {
            if (intact != null) intact.SetActive(false);
            if (contents != null) contents.SetActive(true);
            foreach (Collider c in GetComponents<Collider>()) c.enabled = false;
            enabled = false;
        }
    }

    void OnDamaged(float damage, Vector3 point, Vector3 direction)
    {
        shake = 0.25f;
        if (splinters != null)
        {
            splinters.transform.position = point;
            splinters.Emit(8);
        }
        if (source != null && crackClip != null && !damageable.Dead) source.PlayOneShot(crackClip, 0.8f);
    }

    void Update()
    {
        if (intact == null || shake <= 0f) return;
        shake -= Time.deltaTime;
        intact.transform.localPosition = intactHome + (shake > 0f ? Random.insideUnitSphere * 0.015f : Vector3.zero);
    }

    void Break()
    {
        if (!string.IsNullOrEmpty(id)) VCPlayerState.AddItem(Key);
        if (intact != null) intact.SetActive(false);
        foreach (Collider c in GetComponents<Collider>()) c.enabled = false;
        if (contents != null) contents.SetActive(true);
        if (source != null && breakClip != null) source.PlayOneShot(breakClip, 1f);
        if (splinters != null) splinters.Emit(25);
        VCHaptics.Pulse(0.8f, 0.15f);
        Vector3 centre = transform.position + Vector3.up * 0.3f;
        foreach (Rigidbody rb in debris)
        {
            if (rb == null) continue;
            rb.gameObject.SetActive(true);
            rb.transform.SetParent(null, true);
            rb.AddExplosionForce(3.5f, centre - Vector3.up * 0.2f, 1.5f, 0.4f, ForceMode.Impulse);
            StartCoroutine(FadeOut(rb.transform, Random.Range(5f, 7f)));
        }
    }

    static IEnumerator FadeOut(Transform piece, float after)
    {
        yield return new WaitForSeconds(after);
        Vector3 start = piece.localScale;
        for (float t = 0f; t < 1f && piece != null; t += Time.deltaTime)
        {
            piece.localScale = start * (1f - t);
            yield return null;
        }
        if (piece != null) Destroy(piece.gameObject);
    }
}
