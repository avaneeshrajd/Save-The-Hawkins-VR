using UnityEngine;

/// <summary>
/// Player settings saved in PlayerPrefs: master volume and snap or smooth turning.
/// Add one to each scene's rig; it applies the saved values on Awake. The Home menu changes them.
/// </summary>
public class VCComfortSettings : MonoBehaviour
{
    public const string VolumeKey = "VC_Volume";
    public const string SmoothTurnKey = "VC_SmoothTurn";

    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 1f);
        set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); AudioListener.volume = Mathf.Clamp01(value); }
    }

    public static bool SmoothTurn
    {
        get => PlayerPrefs.GetInt(SmoothTurnKey, 0) == 1;
        set { PlayerPrefs.SetInt(SmoothTurnKey, value ? 1 : 0); PlayerPrefs.Save(); ApplyTurn(); }
    }

    void Awake()
    {
        AudioListener.volume = Volume;
        ApplyTurn();
    }

    /// <summary>Enables the snap or the continuous turn provider on every rig in the scene.</summary>
    public static void ApplyTurn()
    {
        bool smooth = SmoothTurn;
        foreach (Behaviour b in FindObjectsByType<Behaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string type = b.GetType().Name;
            if (type == "SnapTurnProvider") b.enabled = !smooth;
            else if (type == "ContinuousTurnProvider") b.enabled = smooth;
        }
    }
}
