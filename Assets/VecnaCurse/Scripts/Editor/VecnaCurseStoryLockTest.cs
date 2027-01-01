using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Play Mode check of Chapter 1's story order: the basement gate and the Act 3 finds stay hidden until their
/// checkpoints, and a vine trap never kills the player. Keeps the developer's saved progress.
/// Command line (no -quit): -batchmode -buildTarget Android -executeMethod VecnaCurseStoryLockTest.Run
/// </summary>
public static class VecnaCurseStoryLockTest
{
    const string Flag = "VC_StoryLockTest";
    static readonly string[] Keys = { "VC_Ch1_State" };
    static double wait;
    static int step;
    static int failures;

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Save The Hawkins/Scenes/Vecna Curse.unity");
        SessionState.SetInt(Flag + "_cp", PlayerPrefs.GetInt("VC_Ch1_Checkpoint", -1));
        foreach (string k in Keys) SessionState.SetString(Flag + k, PlayerPrefs.GetString(k, ""));
        PlayerPrefs.DeleteKey("VC_Ch1_Checkpoint");
        PlayerPrefs.DeleteKey("VC_Ch1_State");
        SessionState.SetBool(Flag, true);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void Hook()
    {
        if (SessionState.GetBool(Flag, false)) EditorApplication.update += Tick;
    }

    static void Expect(string what, bool ok)
    {
        if (!ok) failures++;
        Debug.Log($"[StoryTest] {(ok ? "PASS" : "FAIL")} {what}");
    }

    static bool Shown(string name)
    {
        foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == name && (t.parent == null || t.parent.name != name)) return t.gameObject.activeInHierarchy;
        throw new Exception("not in the scene: " + name);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < wait) return;
        try { Step(); }
        catch (Exception e) { Debug.LogException(e); failures++; Finish(); }
    }

    static void ReachUpTo(int last)
    {
        for (int i = VCCheckpoints.Instance.Last + 1; i <= last; i++) VCCheckpoints.Instance.Reach(i);
    }

    static void Step()
    {
        wait = EditorApplication.timeSinceStartup + 1.0;
        switch (step++)
        {
            case 0: wait += 2; return;
            case 1:
                Expect("new game: gate hidden", !Shown("VC_Portal_MemoryGate") && !Shown("VC_Portal_MemoryGate_Gate"));
                Expect("new game: revolver, ammo and tape pieces hidden", !Shown("VC_Revolver") && !Shown("VC_AmmoBox1") && !Shown("VC_TapePart1"));
                ReachUpTo(5);
                return;
            case 2:
                Expect("checkpoint 5: gate and Act 3 finds still hidden", !Shown("VC_Portal_MemoryGate") && !Shown("VC_Revolver"));
                ReachUpTo(6);
                return;
            case 3:
                Expect("checkpoint 6: Act 3 finds appear", Shown("VC_Revolver") && Shown("VC_AmmoBox1") && Shown("VC_TapePart1") && Shown("VC_TapePart3"));
                Expect("checkpoint 6: gate still hidden", !Shown("VC_Portal_MemoryGate"));
                ReachUpTo(9);
                return;
            case 4:
                Expect("checkpoint 9: gate opens", Shown("VC_Portal_MemoryGate") && Shown("VC_Portal_MemoryGate_Gate"));
                // Stand in the memory room's vine trap, already weak.
                Transform trap = null;
                foreach (VCVineTrap t in UnityEngine.Object.FindObjectsByType<VCVineTrap>(FindObjectsSortMode.None))
                    if (t.transform.position.x > 400f) trap = t.transform;
                Expect("trap is clear of the gate path", Mathf.Abs(trap.position.z - 13f) > 1.5f);
                VCPlayerState.SetHealth(22f);
                VCDoorPortal.MoveRig(UnityEngine.Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>(), trap.position, 0f);
                return;
            case 5: Expect("trap grabs", VCVineTrap.AnyHolding); wait += 13; return;
            case 6:
                Expect($"trap lets go without killing (health {VCPlayerState.Health:0})", !VCVineTrap.AnyHolding && VCPlayerState.Health >= 10f);
                Finish();
                return;
        }
    }

    static void Finish()
    {
        EditorApplication.update -= Tick;
        SessionState.SetBool(Flag, false);
        int cp = SessionState.GetInt(Flag + "_cp", -1);
        if (cp >= 0) PlayerPrefs.SetInt("VC_Ch1_Checkpoint", cp); else PlayerPrefs.DeleteKey("VC_Ch1_Checkpoint");
        string state = SessionState.GetString(Flag + "VC_Ch1_State", "");
        if (state != "") PlayerPrefs.SetString("VC_Ch1_State", state); else PlayerPrefs.DeleteKey("VC_Ch1_State");
        PlayerPrefs.Save();
        Debug.Log($"[StoryTest] finished, {failures} failed");
        if (Application.isBatchMode) EditorApplication.Exit(failures == 0 ? 0 : 1);
    }
}
