using UnityEngine;

/// <summary>
/// A slingshot pebble in flight. On its first impact it does light damage to anything with
/// <see cref="VCDamageable"/>, clacks, and makes a noise enemies can hear; then it lies still and disappears.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class VCPebble : MonoBehaviour
{
    [SerializeField] private Vector2 damage = new Vector2(5f, 12f);
    [SerializeField] private float fullSpeed = 30f;
    [SerializeField] private float noiseLoudness = 14f;
    [SerializeField] private AudioClip clack;

    bool landed;

    void Start() => Destroy(gameObject, 6f);

    void OnCollisionEnter(Collision collision)
    {
        if (landed) return;
        landed = true;
        float speed = collision.relativeVelocity.magnitude;
        Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
        var target = collision.collider.GetComponentInParent<VCDamageable>();
        if (target != null)
            target.TakeHit(Mathf.Lerp(damage.x, damage.y, speed / fullSpeed), point, collision.relativeVelocity.normalized * -1f);
        if (clack != null) AudioSource.PlayClipAtPoint(clack, point, Mathf.Clamp01(speed / 15f) * 0.8f + 0.2f);
        VCNoise.Make(point, noiseLoudness);
    }
}
