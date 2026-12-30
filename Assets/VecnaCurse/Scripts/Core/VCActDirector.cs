using UnityEngine;

/// <summary>
/// Milestones 31 and 32: small story glue for Acts 2 and 3, driven by inventory items.
/// - Three "tapepart" items combine into tape 4 (a new Walkman tape) with a note and a new objective.
/// - When every storm-pack demodog listed in <see cref="packIds"/> is killed, the objective points back to the
///   Creel House (and the next checkpoint ring takes over).
/// </summary>
public class VCActDirector : MonoBehaviour
{
    [SerializeField] private string partItem = "tapepart";
    [SerializeField] private int partsNeeded = 3;
    [SerializeField] private string tapeItem = "tape.4";
    [SerializeField, TextArea] private string tapeNote = "The three pieces click together into one tape: \"THE GATE\".\nPress B (or Y) on the Walkman to play it. Then find the lights.";
    [SerializeField, TextArea] private string tapeObjective = "Somewhere down the street, the Christmas lights are flickering. Find them.";
    [SerializeField] private string[] packIds = { "storm_pack_a", "storm_pack_b" };
    [SerializeField] private string packStartItem = "lights.spelled";
    [SerializeField, TextArea] private string packDoneObjective = "The lights said the gate is under the Creel House. Go back to the porch.";

    bool packDone;

    void OnEnable() { VCPlayerState.Changed += Check; }
    void OnDisable() { VCPlayerState.Changed -= Check; }
    void Start() { packDone = PackDead(); }

    void Check()
    {
        if (VCPlayerState.Count(partItem) >= partsNeeded && VCPlayerState.Count(tapeItem) == 0)
        {
            VCPlayerState.AddItem(tapeItem);
            VCPlayerState.AddItem("cassette");
            if (VCBriefing.Instance != null) VCBriefing.Instance.ShowLead(tapeNote, "TAPE 4", 9f);
            VCPlayerState.SetObjective(tapeObjective);
        }
        if (!packDone && VCPlayerState.Count(packStartItem) > 0 && PackDead())
        {
            packDone = true;
            VCPlayerState.SetObjective(packDoneObjective);
        }
    }

    bool PackDead()
    {
        foreach (string id in packIds) if (VCPlayerState.Count("killed." + id) == 0) return false;
        return true;
    }
}
