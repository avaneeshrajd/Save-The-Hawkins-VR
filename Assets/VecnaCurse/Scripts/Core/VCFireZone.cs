using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A patch of fire (a burning flare, later anything else that burns). Monsters ask <see cref="Near"/> to keep
/// away from fire; vines (Milestone 28) burn inside it. Active only while the component is enabled.
/// </summary>
public class VCFireZone : MonoBehaviour
{
    [SerializeField] private float radius = 3f;

    public float Radius => radius;

    static readonly List<VCFireZone> active = new List<VCFireZone>();
    public static IReadOnlyList<VCFireZone> Active => active;

    void OnEnable() => active.Add(this);
    void OnDisable() => active.Remove(this);

    /// <summary>The closest burning zone that covers this point, if any.</summary>
    public static bool Near(Vector3 point, out VCFireZone zone)
    {
        zone = null;
        float best = float.MaxValue;
        foreach (VCFireZone z in active)
        {
            float d = (z.transform.position - point).sqrMagnitude;
            if (d < z.radius * z.radius && d < best) { best = d; zone = z; }
        }
        return zone != null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => active.Clear();
}
