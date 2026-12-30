using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using IB = VecnaCurseIntroBuilder;
using AB = VecnaCurseAmbienceBuilder;

/// <summary>
/// Milestone 24: the Walkman (basement table, tape 1 inside) and tape 2 (bedroom nightstand). Composes and
/// renders two original synth songs for the tapes, so no outside music is used, plus the button clicks.
/// Run after the milestone 23 setup.
/// </summary>
public static class VecnaCurseWalkmanBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string WalkmanModel = "Assets/VecnaCurse/Prefabs/Chapter1/VC_Walkman.prefab";
    const string TapeModel = "Assets/VecnaCurse/Prefabs/Chapter1/VC_Cassette.prefab";

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 24 Walkman Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_WalkmanSetup");
        if (old != null) Object.DestroyImmediate(old);
        var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        Transform oldSlot = origin.transform.Find("VC_WalkmanBelt");
        if (oldSlot != null) Object.DestroyImmediate(oldSlot.gameObject);
        var root = new GameObject("VC_WalkmanSetup").transform;

        AudioClip song1 = Song("VC_Tape1_HawkinsNights", 100f, 16, 71,
            new[] { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 } }, new[] { 0, 1, 2, 1, 0, 2, 1, 2 }, false);
        AudioClip song2 = Song("VC_Tape2_RunningUp", 124f, 20, 72,
            new[] { new[] { 50, 53, 57 }, new[] { 46, 50, 53 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 } }, new[] { 0, 2, 1, 2, 0, 1, 2, 0 }, true);
        // Tape 1 is the owner's song; the two original synth songs are tapes 2 and 3 (tape 3 is for Act 3).
        // Tape 1 is a mixtape of the owner's two songs, played in turn, each from 10 s in (Session 29).
        string[] mixPaths = { "Assets/Audio/15 - Limahl - Never Ending Story (1).mp3", "Assets/Audio/Kate Bush - Running Up That Hill - Official Music Video.mp3" };
        var mix = new AudioClip[mixPaths.Length];
        for (int i = 0; i < mixPaths.Length; i++) { AB.Stream(mixPaths[i]); mix[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(mixPaths[i]); }
        AudioClip song0 = mix[0];
        foreach (AudioClip song in new[] { song1, song2 }) AB.Stream(AssetDatabase.GetAssetPath(song)); // long: stream as Vorbis
        AudioClip button = AB.Clip("VC_Walkman_Button", () => Click(71, 0.09f, 1800f));
        AudioClip stop = AB.Clip("VC_Walkman_Stop", () => Click(72, 0.14f, 900f));

        // ---- Walkman ----
        var walkman = new GameObject("VC_Walkman", typeof(Rigidbody), typeof(BoxCollider)).transform;
        walkman.SetParent(root, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WalkmanModel), walkman);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Model";
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            if (t.name == "Kopfhörer" || t.name == "Bügel") t.gameObject.SetActive(false); // headphones are "on" the player
            // These parts are modelled for a Walkman lying flat and stick out of the upright body (Session 29
            // headset test); the body's texture already shows the buttons and the cassette window.
            else if (t.name == "Buttons" || t.name == "Slider" || t.name == "Window") t.gameObject.SetActive(false);
        Renderer led = null;
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true)) if (r.name == "Light") led = r;
        if (led != null)
        {
            led.sharedMaterial = IB.UnlitMaterial("VC_WalkmanLED", new Color(1f, 0.15f, 0.1f), false);
            led.transform.localScale *= 2.4f;
            // On the front face, top right corner (the front faces -Z before the Walkman is placed).
            Renderer body = led.transform.parent.GetComponent<Renderer>();
            if (body != null)
            {
                Bounds b = body.bounds;
                led.transform.position = b.center + new Vector3(b.extents.x - 0.012f, b.extents.y - 0.014f, -b.extents.z - 0.0008f);
            }
        }
        var box = walkman.GetComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.052f, -0.004f);
        box.size = new Vector3(0.07f, 0.106f, 0.034f);
        var rb = walkman.GetComponent<Rigidbody>();
        rb.mass = 0.3f;
        rb.isKinematic = true;
        var attach = new GameObject("Attach").transform;
        attach.SetParent(walkman, false);
        attach.localPosition = new Vector3(0f, 0.05f, 0f);
        attach.localRotation = Quaternion.Euler(-70f, 180f, 0f); // face toward the player when held

        AudioSource music = IB.AudioChild(walkman, "Music");
        music.spatialBlend = 0f; // headphones
        music.volume = 0.5f;
        music.playOnAwake = false;
        AudioSource clicks = IB.AudioChild(walkman, "Clicks");
        clicks.spatialBlend = 0.5f;

        var grab = walkman.gameObject.AddComponent<XRGrabInteractable>();
        grab.attachTransform = attach;
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.retainTransformParent = false;
        grab.throwOnDetach = false;
        grab.useDynamicAttach = false;
        grab.colliders.Clear();
        grab.colliders.Add(box);
        walkman.gameObject.AddComponent<VCSingleHolder>();

        var belt = new GameObject("VC_WalkmanBelt").transform;
        belt.SetParent(origin.transform, false);

        var wm = walkman.gameObject.AddComponent<VCWalkman>();
        var so = new SerializedObject(wm);
        SerializedProperty tapes = so.FindProperty("tapes");
        tapes.arraySize = 3;
        tapes.GetArrayElementAtIndex(0).objectReferenceValue = song0;
        var mixProp = so.FindProperty("mixtape");
        mixProp.arraySize = mix.Length;
        for (int i = 0; i < mix.Length; i++) mixProp.GetArrayElementAtIndex(i).objectReferenceValue = mix[i];
        var mixNames = so.FindProperty("mixtapeNames");
        mixNames.arraySize = 2;
        mixNames.GetArrayElementAtIndex(0).stringValue = "NEVER ENDING STORY";
        mixNames.GetArrayElementAtIndex(1).stringValue = "RUNNING UP THAT HILL";
        so.FindProperty("mixtapeStart").floatValue = 10f;
        tapes.GetArrayElementAtIndex(1).objectReferenceValue = song1;
        tapes.GetArrayElementAtIndex(2).objectReferenceValue = song2;
        SerializedProperty names = so.FindProperty("tapeNames");
        names.arraySize = 3;
        names.GetArrayElementAtIndex(0).stringValue = "RUNNING UP THAT HILL";
        names.GetArrayElementAtIndex(1).stringValue = "HAWKINS NIGHTS";
        names.GetArrayElementAtIndex(2).stringValue = "RUNNING UP";
        so.FindProperty("music").objectReferenceValue = music;
        so.FindProperty("clicks").objectReferenceValue = clicks;
        so.FindProperty("buttonClip").objectReferenceValue = button;
        so.FindProperty("stopClip").objectReferenceValue = stop;
        so.FindProperty("led").objectReferenceValue = led;
        so.FindProperty("beltSlot").objectReferenceValue = belt;
        so.FindProperty("firstGrabNote").stringValue =
            "Someone left a mixtape in it.\nMusic pushes Vecna out of your head: while it plays the curse drains away.\nTrigger plays or stops. B (or Y) changes tape. Let go and it clips to your belt, still playing.\nIt eats batteries, the same ones as the flashlight.";
        so.ApplyModifiedPropertiesWithoutUndo();

        // West end of the basement table, standing up, beside memory photo 3.
        Vector3 shelf = VecnaCurseSlingshotBuilder.TopAt(new Vector3(414.2f, -2f, 17.05f), -4f);
        walkman.SetPositionAndRotation(shelf + Vector3.up * 0.002f, Quaternion.Euler(0f, 160f, 0f));
        VCCollectableMarker marker = VecnaCurseCheckpointBuilder.AddCollectableMarker(walkman, shelf + Vector3.up * 0.003f, 0.25f);
        marker.transform.rotation = Quaternion.identity;
        Transform beam = marker.transform.Find("Beam");
        if (beam != null) Object.DestroyImmediate(beam.gameObject);

        // ---- Tape 2 on the bedroom's right nightstand ----
        Tape(root, 2, VecnaCurseSlingshotBuilder.TopAt(new Vector3(397.45f, 2f, 15.5f), 0f), "HAWKINS NIGHTS");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[VecnaCurse] Milestone 24: Walkman at {walkman.position}, tape 2, songs {song1.length:F1}s and {song2.length:F1}s.");
    }

    internal static void Tape(Transform root, int number, Vector3 at, string title)
    {
        var pick = new GameObject("VC_Tape" + number, typeof(Rigidbody), typeof(BoxCollider)).transform;
        pick.SetParent(root, false);
        pick.position = at + Vector3.up * 0.02f;
        pick.rotation = Quaternion.Euler(0f, 35f, 0f);
        var visual = new GameObject("Visual").transform;
        visual.SetParent(pick, false);
        var m = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(TapeModel), visual);
        PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        m.transform.localPosition = new Vector3(0f, -0.004f, 0f);
        var col = pick.GetComponent<BoxCollider>();
        col.size = new Vector3(0.11f, 0.03f, 0.07f);
        pick.GetComponent<Rigidbody>().isKinematic = true;
        var grab = pick.gameObject.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.throwOnDetach = false;
        var pu = pick.gameObject.AddComponent<VCPickup>();
        var so = new SerializedObject(pu);
        so.FindProperty("id").stringValue = "tape" + number;
        so.FindProperty("item").stringValue = "cassette";
        so.FindProperty("amount").intValue = 1;
        so.FindProperty("visual").objectReferenceValue = visual;
        so.FindProperty("noteTag").stringValue = "TAPE " + number;
        so.FindProperty("note").stringValue = "A mixtape: \"" + title + "\". Press B (or Y) on the Walkman to switch to it.";
        so.FindProperty("pickClip").objectReferenceValue = IB.LoadClip("VC_Intro_Tick.wav");
        VCCollectableMarker marker = VecnaCurseCheckpointBuilder.AddCollectableMarker(pick, at + Vector3.up * 0.003f, 0.22f);
        Transform beam = marker.transform.Find("Beam");
        if (beam != null) Object.DestroyImmediate(beam.gameObject);
        so.FindProperty("marker").objectReferenceValue = marker;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Original music ----------

    static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

    /// <summary>
    /// A looping synth song: detuned-saw pad on each chord (two bars each), a square arpeggio in sixteenths, an
    /// eighth-note bass, kick and noise snare (the snare comes in after the first four bars), and on the fast
    /// song a closed hi-hat. Ends exactly on the bar line so it loops cleanly.
    /// </summary>
    internal static AudioClip Song(string name, float bpm, int bars, int seed, int[][] chords, int[] arp, bool driving)
    {
        return AB.Clip(name, () =>
        {
            var rnd = new System.Random(seed);
            float beat = 60f / bpm;
            float bar = beat * 4f;
            int n = Mathf.RoundToInt(bar * bars * AB.Rate);
            var d = new float[n];
            float padLp = 0f, arpLp = 0f;
            float[] padPhase = new float[6];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)AB.Rate;
                int barIndex = Mathf.FloorToInt(t / bar);
                int[] chord = chords[(barIndex / 2) % chords.Length];
                float inBar = t - barIndex * bar;

                // Pad: three chord tones, each two slightly detuned saws, low-passed.
                float pad = 0f;
                for (int v = 0; v < 6; v++)
                {
                    float f = Hz(chord[v / 2] - 12) * (v % 2 == 0 ? 1.003f : 0.997f);
                    padPhase[v] += f / AB.Rate;
                    padPhase[v] -= Mathf.Floor(padPhase[v]);
                    pad += padPhase[v] * 2f - 1f;
                }
                padLp += (pad / 6f - padLp) * 0.06f;
                float chordT = t - (barIndex / 2) * 2f * bar;
                float padEnv = Mathf.Clamp01(chordT / 0.4f);

                // Arpeggio: sixteenth notes walking the chord.
                float sixteenth = beat / 4f;
                int step = Mathf.FloorToInt(t / sixteenth);
                float stepT = t - step * sixteenth;
                int note = chord[arp[step % arp.Length] % 3] + 12 + (step % 8 >= 6 ? 12 : 0);
                float sq = Mathf.Sin(2f * Mathf.PI * Hz(note) * t) > 0f ? 1f : -1f;
                arpLp += (sq - arpLp) * 0.25f;
                float arpEnv = Mathf.Exp(-stepT * (driving ? 22f : 14f));

                // Bass: eighth notes on the root.
                float eighth = beat / 2f;
                float eighthT = t - Mathf.Floor(t / eighth) * eighth;
                float bassF = Hz(chord[0] - 24);
                float bass = (Mathf.Sin(2f * Mathf.PI * bassF * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * bassF * t)) * Mathf.Exp(-eighthT * (driving ? 7f : 4f));

                // Drums.
                float beatT = t - Mathf.Floor(t / beat) * beat;
                int beatNo = Mathf.FloorToInt(inBar / beat);
                float kick = (beatNo == 0 || beatNo == 2 || driving) ? Mathf.Sin(2f * Mathf.PI * (50f + 90f * Mathf.Exp(-beatT * 35f)) * beatT) * Mathf.Exp(-beatT * 12f) : 0f;
                float noise = (float)rnd.NextDouble() * 2f - 1f;
                float snare = (barIndex >= 4 && (beatNo == 1 || beatNo == 3)) ? noise * Mathf.Exp(-beatT * 18f) * 0.5f : 0f;
                float hat = driving ? noise * Mathf.Exp(-eighthT * 60f) * 0.12f : 0f;

                d[i] = padLp * 0.55f * padEnv + arpLp * 0.16f * arpEnv + bass * 0.3f + kick * 0.45f + snare * 0.35f + hat;
            }
            float peak = 0.001f;
            foreach (float v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < n; i++) d[i] = d[i] / peak * 0.85f;
            return d;
        });
    }

    static float[] Click(int seed, float length, float freq)
    {
        var rnd = new System.Random(seed);
        int n = (int)(AB.Rate * length);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            d[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.5f + ((float)rnd.NextDouble() * 2f - 1f) * 0.5f) * Mathf.Exp(-t * 70f) * 0.6f;
        }
        return d;
    }
}
