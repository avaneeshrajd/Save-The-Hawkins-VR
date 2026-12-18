using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's state for the current chapter: health, curse, telekinesis energy, inventory and the
/// current objective. Static so any system can read or change it; Changed fires on every change so the
/// wrist panel (and later systems) can refresh. Reset when a chapter scene starts.
/// </summary>
public static class VCPlayerState
{
    public const float MaxHealth = 100f, MaxCurse = 100f, MaxEnergy = 100f;

    public static event Action Changed;
    /// <summary>Raised with the new text when the objective changes.</summary>
    public static event Action<string> ObjectiveChanged;

    public static float Health { get; private set; } = MaxHealth;
    public static float Curse { get; private set; }
    public static float Energy { get; private set; } = MaxEnergy;
    /// <summary>False until the chapter's telekinesis power unlocks (60% of checkpoints).</summary>
    public static bool PowerUnlocked { get; private set; }
    /// <summary>Milestone 18: the player has found the flashlight.</summary>
    public static bool HasFlashlight { get; private set; }
    /// <summary>Flashlight battery charge, 0 to 100.</summary>
    public static float LightCharge { get; private set; } = 100f;
    public static string Objective { get; private set; } = "";

    static readonly Dictionary<string, int> items = new();
    public static IReadOnlyDictionary<string, int> Items => items;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearStatics() { Changed = null; ObjectiveChanged = null; Reset(); }

    public static void Reset()
    {
        Health = MaxHealth; Curse = 0f; Energy = MaxEnergy; PowerUnlocked = false; Objective = "";
        HasFlashlight = false; LightCharge = 100f;
        items.Clear();
        Changed?.Invoke();
    }

    public static void SetHealth(float value) { Health = Mathf.Clamp(value, 0f, MaxHealth); Changed?.Invoke(); }
    public static void SetCurse(float value) { Curse = Mathf.Clamp(value, 0f, MaxCurse); Changed?.Invoke(); }
    public static void SetEnergy(float value) { Energy = Mathf.Clamp(value, 0f, MaxEnergy); Changed?.Invoke(); }
    public static void UnlockPower() { PowerUnlocked = true; Changed?.Invoke(); }
    public static void GiveFlashlight() { HasFlashlight = true; Changed?.Invoke(); }

    /// <summary>Sets the flashlight charge; Changed only fires when the whole-percent value changes.</summary>
    public static void SetLightCharge(float value)
    {
        value = Mathf.Clamp(value, 0f, 100f);
        bool step = Mathf.CeilToInt(value) != Mathf.CeilToInt(LightCharge);
        LightCharge = value;
        if (step) Changed?.Invoke();
    }

    /// <summary>Checkpoint save of what the player carries: "curse=..;power=..;flashlight=..;charge=..;item=n;...".</summary>
    public static string Save()
    {
        var text = new System.Text.StringBuilder();
        text.Append("curse=").Append(Mathf.RoundToInt(Curse)).Append(";power=").Append(PowerUnlocked ? 1 : 0)
            .Append(";flashlight=").Append(HasFlashlight ? 1 : 0).Append(";charge=").Append(Mathf.RoundToInt(LightCharge));
        foreach (var pair in items) text.Append(";item.").Append(pair.Key).Append('=').Append(pair.Value);
        return text.ToString();
    }

    public static void Load(string saved)
    {
        if (string.IsNullOrEmpty(saved)) return;
        foreach (string part in saved.Split(';'))
        {
            int eq = part.IndexOf('=');
            if (eq <= 0 || !int.TryParse(part.Substring(eq + 1), out int value)) continue;
            string key = part.Substring(0, eq);
            if (key == "curse") Curse = value;
            else if (key == "power") PowerUnlocked = value == 1;
            else if (key == "flashlight") HasFlashlight = value == 1;
            else if (key == "charge") LightCharge = value;
            else if (key.StartsWith("item.")) items[key.Substring(5)] = value;
        }
        Changed?.Invoke();
    }

    public static void SetObjective(string text)
    {
        if (text == Objective) return;
        Objective = text;
        ObjectiveChanged?.Invoke(text);
        Changed?.Invoke();
    }

    public static int Count(string item) => items.TryGetValue(item, out int n) ? n : 0;

    public static void AddItem(string item, int amount = 1)
    {
        items[item] = Mathf.Max(0, Count(item) + amount);
        Changed?.Invoke();
    }

    /// <summary>Removes one or more of an item; false (and nothing removed) if there are not enough.</summary>
    public static bool UseItem(string item, int amount = 1)
    {
        if (Count(item) < amount) return false;
        items[item] = Count(item) - amount;
        Changed?.Invoke();
        return true;
    }
}
