using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds Chapter 1's stuck-player hints (VCHints): three hints per search or puzzle objective, the last with a
/// yellow beacon at the thing to find. Run after the Act 2 setup. Add an entry here for each new objective.
/// </summary>
public static class VecnaCurseHintsBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";

    [MenuItem("Save The Hawkins/Vecna Curse/Run Chapter 1 Hints Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_Hints");
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("VC_Hints").transform;
        var hints = root.gameObject.AddComponent<VCHints>();

        var list = new[]
        {
            E(new[] { "Walk down the street", "Follow the walkie static", "Reach the porch" }, null, null,
                "Follow the glowing blue ring. It always marks where to go next.",
                "Walk right into the blue ring to save your progress.",
                "Keep going down the street toward the big old house at the end."),
            E(new[] { "Go inside the Creel House" }, null, null,
                "The old house's front door is open.",
                "Climb the porch steps and walk through the front door."),
            E(new[] { "Find the flashlight" }, null, Beacon(root, "Flashlight", "VC_Flashlight"),
                "It's too dark to search. Check the rooms next to the front door.",
                "Look in the dining room, to the right as you come in.",
                "The flashlight is in the dining room. Follow the yellow light."),
            E(new[] { "Search the Creel House", "The basement door is locked" }, "memory.1", Beacon(root, "Photo1", "VC_MemoryPhoto1"),
                "Old photos remember. Look along the walls of the hallway.",
                "A framed photo hangs in the hallway behind the front rooms. Pick it up.",
                "The photo is on the hallway wall. Follow the yellow light."),
            E(new[] { "Search the Creel House", "The basement door is locked" }, "memory.2", Beacon(root, "Photo2", "VC_Act2/VC_Dresser"),
                "His mother kept another photo of her son. Search the furniture.",
                "Open the drawers of the dresser in the clock room.",
                "It's in the dresser under the big round wall clock. Follow the yellow light."),
            E(new[] { "A music box is playing upstairs", "Search the Creel House" }, "memory.4", Beacon(root, "Photo4", "VC_MemoryPhoto4"),
                "Follow the music. It's coming from upstairs.",
                "Climb the staircase by the front door and go into the room on the left at the top.",
                "The photo lies on the little girl's bed. Follow the yellow light."),
            E(new[] { "Fight off the demodog" }, null, null,
                "Keep moving and keep it in front of you.",
                "Shine your flashlight in its face to stun it, then swing the bat or shoot.",
                "A burning flare keeps it away while you fight. Your bat is over your right shoulder."),
            E(new[] { "Set the grandfather clock" }, null, Beacon(root, "Clock", "VC_Act2/VC_GrandfatherClock"),
                "The back of the son's photo has a time written on it.",
                "Grab the grandfather clock's hands and turn them to 7:15.",
                "Short hand just past the 7, long hand on the 3. The clock stands by the front door."),
            E(new[] { "Take the key from inside the clock" }, null, Beacon(root, "Key", "VC_BasementKey"),
                "The clock's lower door is open now.",
                "Reach inside the grandfather clock and take the brass key."),
            E(new[] { "Unlock the basement door" }, null, Beacon(root, "Door", "VC_LockedBasementDoor"),
                "Red light leaks from a door in the hallway.",
                "Carry the brass key to the red-glowing door in the hallway and grab the door.",
                "The locked door is in the hallway, glowing red. Follow the yellow light."),
            E(new[] { "Go down into the basement" }, null, null,
                "The basement door is open.",
                "Walk through the red door in the hallway and down the stairs."),
            E(new[] { "Search the basement" }, null, Beacon(root, "Photo3", "VC_MemoryPhoto3"),
                "Someone left something on a table down here.",
                "Look on the table at the far end of the basement.",
                "The last photo is on the basement table. Follow the yellow light."),
        };

        var so = new SerializedObject(hints);
        SerializedProperty entries = so.FindProperty("entries");
        entries.arraySize = list.Length;
        for (int i = 0; i < list.Length; i++)
        {
            SerializedProperty e = entries.GetArrayElementAtIndex(i);
            Strings(e.FindPropertyRelative("objectives"), list[i].objectives);
            e.FindPropertyRelative("unlessItem").stringValue = list[i].unlessItem ?? "";
            Strings(e.FindPropertyRelative("hints"), list[i].hints);
            e.FindPropertyRelative("beacon").objectReferenceValue = list[i].beacon;
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[VecnaCurse] Chapter 1 hints built: {list.Length} entries.");
    }

    static VCHints.Entry E(string[] objectives, string unlessItem, GameObject beacon, params string[] hints) =>
        new VCHints.Entry { objectives = objectives, unlessItem = unlessItem, beacon = beacon, hints = hints };

    static void Strings(SerializedProperty array, string[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).stringValue = values[i];
    }

    /// <summary>A yellow beacon on the floor under the target, hidden until the last hint.</summary>
    static GameObject Beacon(Transform root, string name, string targetPath)
    {
        GameObject target = GameObject.Find(targetPath);
        if (target == null)
        {
            Debug.LogWarning($"[VecnaCurse] Hint beacon target {targetPath} not found.");
            return null;
        }
        Vector3 at = target.transform.position;
        Renderer r = target.GetComponentInChildren<Renderer>();
        if (r != null) at = r.bounds.center;
        // Stand it on the floor just in front of things inside furniture or on walls.
        // The floor is the lowest upward-facing surface below (tables and shelves sit above it).
        float floor = float.MaxValue;
        foreach (RaycastHit h in Physics.RaycastAll(at + Vector3.up * 0.2f, Vector3.down, 3f))
            if (h.normal.y > 0.7f && h.point.y < floor) floor = h.point.y;
        at.y = floor < float.MaxValue ? floor : at.y - 1f;
        var holder = new GameObject("VC_HintBeacon_" + name).transform;
        holder.SetParent(root, false);
        VCCollectableMarker marker = VecnaCurseCheckpointBuilder.AddCollectableMarker(holder, at + Vector3.up * 0.02f, 0.5f);
        marker.name = "Beacon";
        holder.gameObject.SetActive(false);
        return holder.gameObject;
    }
}
