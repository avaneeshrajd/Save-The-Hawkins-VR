using UnityEngine;

/// <summary>Which chapters are open. Chapter 1 is always open; finishing chapter N opens chapter N + 1.</summary>
public static class VCChapterProgress
{
    public const string Key = "VC_ChapterUnlocked";
    public const int ChapterCount = 5;

    /// <summary>The highest chapter the player may start (1 to 5).</summary>
    public static int Unlocked => Mathf.Clamp(PlayerPrefs.GetInt(Key, 1), 1, ChapterCount);

    /// <summary>Call when a chapter's final checkpoint is cleared.</summary>
    public static void Complete(int chapter)
    {
        int next = Mathf.Clamp(chapter + 1, 1, ChapterCount);
        if (next > Unlocked) { PlayerPrefs.SetInt(Key, next); PlayerPrefs.Save(); }
    }
}
