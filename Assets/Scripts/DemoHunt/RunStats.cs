using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Per-run stats for the end-of-run screen: kills by type, accuracy, sword kills,
/// best combo, damage taken and a 1-3 star rating per sealed gate.
/// </summary>
public static class RunStats
{
    public static int ShotsFired, ShotsHit, SwordKills, BestCombo;
    public static float DamageTaken;
    public static readonly Dictionary<DemogorgonType, int> Kills = new Dictionary<DemogorgonType, int>();
    public static readonly List<int> GateStars = new List<int>();
    /// <summary>True while the sword is applying damage (so a resulting death counts as a sword kill).</summary>
    public static bool SwordHitting;

    public static void Reset()
    {
        ShotsFired = ShotsHit = SwordKills = BestCombo = 0;
        DamageTaken = 0f;
        Kills.Clear();
        GateStars.Clear();
        SwordHitting = false;
    }

    public static int TotalKills { get { int n = 0; foreach (var k in Kills.Values) n += k; return n; } }
    public static int Accuracy => ShotsFired > 0 ? Mathf.RoundToInt(100f * ShotsHit / ShotsFired) : 0;

    public static void Kill(DemogorgonType type)
    {
        Kills.TryGetValue(type, out int n);
        Kills[type] = n + 1;
        if (SwordHitting) SwordKills++;
    }

    /// <summary>Stars from how fast the gate was sealed and how much damage was taken holding it.</summary>
    public static int RateGate(float secondsOpen, float damageWhileHolding)
    {
        int stars = 1;
        if (secondsOpen < 180f) stars++;
        if (secondsOpen < 100f && damageWhileHolding < 30f) stars++;
        GateStars.Add(stars);
        return stars;
    }

    public static string Stars(int n) => new string('*', n) + new string('-', 3 - n);
}
