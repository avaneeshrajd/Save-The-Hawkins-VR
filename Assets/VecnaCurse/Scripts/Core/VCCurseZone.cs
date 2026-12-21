using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A cursed place (the memory room, vine growths) where the curse meter rises twice as fast. A box in world
/// space around this object's position; no collider needed.
/// </summary>
public class VCCurseZone : MonoBehaviour
{
    [SerializeField] private Vector3 size = new Vector3(3f, 3f, 3f);

    static readonly List<VCCurseZone> zones = new List<VCCurseZone>();

    void OnEnable() => zones.Add(this);
    void OnDisable() => zones.Remove(this);

    public static bool Contains(Vector3 point)
    {
        foreach (VCCurseZone z in zones)
            if (new Bounds(z.transform.position, z.size).Contains(point)) return true;
        return false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => zones.Clear();
}
