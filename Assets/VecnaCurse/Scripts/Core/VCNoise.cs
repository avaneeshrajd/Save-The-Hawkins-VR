using System;
using UnityEngine;

/// <summary>
/// Sounds enemies can hear: a pebble landing, a crate breaking, a dropped object. Enemy AI (demodogs, the
/// Demogorgon) listens to <see cref="Made"/> and turns toward or investigates the loudest recent noise.
/// Loudness is roughly how many metres away it can be heard.
/// </summary>
public static class VCNoise
{
    public static event Action<Vector3, float> Made;

    public static void Make(Vector3 position, float loudness) => Made?.Invoke(position, loudness);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Made = null;
}
