using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using AB = VecnaCurseAmbienceBuilder;
using Acts = VecnaCurseActsBuilder;
using DB = VecnaCurseDemodogBuilder;
using IB = VecnaCurseIntroBuilder;
using Loot = VecnaCurseLoot;

/// <summary>
/// Milestones 33 to 35: the end of Chapter 1.
/// - 33, Act 4 (Upside Down): three pulsing anchors on the street, each waking a demodog pair as it dies; the rift
///   to the Mindscape stays shut until all three are destroyed; rings 10 to 12.
/// - 34, Act 5 (Mindscape): four clocks on posts round the arena, two vine traps, Vecna's levitation finale that only
///   the Walkman breaks, the exit rift gated on it, rings 13 and 14, and the chapter-end card back to Home.
/// - 35: a chapter audit (rings, gates, wake items, resources, Quest render budget per area) logged to the console.
/// </summary>
public static class VecnaCurseFinaleBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string Chapter1 = "Assets/VecnaCurse/Prefabs/Chapter1/";
    const string Flesh = "Assets/VecnaCurse/Materials/UpsideDown/VC_UD_CreelVineFlesh.mat";

    // ================= Milestone 33: Act 4 =================

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 33 Act 4 Setup")]
    public static void Act4()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        Transform root = Acts.Fresh("VC_Act4");
        Material flesh = AssetDatabase.LoadAssetAtPath<Material>(Flesh);
        AudioClip beat = AB.Clip("VC_Anchor_Heartbeat", Heartbeat);
        AudioClip squelch = AB.Clip("VC_Anchor_Hit", () => DB.Screech(101, 0.4f, 600f, 250f));
        AudioClip burst = AB.Clip("VC_Anchor_Burst", () => DB.Screech(102, 1.6f, 900f, 120f));

        Vector3[] anchors = { new Vector3(-6f, 0f, -612f), new Vector3(6.5f, 0f, -650f), new Vector3(-5.5f, 0f, -686f) };
        for (int i = 0; i < anchors.Length; i++)
        {
            Vector3 g = Acts.Ground(anchors[i], 6f);
            var a = new GameObject("VC_Anchor" + (i + 1)).transform;
            a.SetParent(root, false);
            a.position = g;
            var visual = new GameObject("Visual").transform;
            visual.SetParent(a, false);
            Prim(visual, PrimitiveType.Sphere, "Heart", new Vector3(0f, 1.05f, 0f), new Vector3(0.9f, 1.15f, 0.85f), flesh);
            for (int r = 0; r < 5; r++)
            {
                var root2 = Prim(visual, PrimitiveType.Cylinder, "Root" + r, Vector3.zero, new Vector3(0.12f, 0.55f, 0.12f), flesh);
                root2.localRotation = Quaternion.Euler(0f, r * 72f, 0f) * Quaternion.Euler(40f, 0f, 0f);
                root2.localPosition = root2.localRotation * new Vector3(0f, 0.45f, 0f);
            }
            var col = a.gameObject.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 1.05f, 0f);
            col.radius = 0.55f;
            var l = new GameObject("Glow").AddComponent<Light>();
            l.transform.SetParent(a, false);
            l.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            l.type = LightType.Point;
            l.color = new Color(1f, 0.12f, 0.08f);
            l.range = 6f;
            l.intensity = 2f;
            l.shadows = LightShadows.None;
            Target(a.gameObject, "ud_anchor" + (i + 1), "anchor", 60f, visual, l, beat, squelch, burst,
                "It's alive. It's holding the gate shut.\nKeep hitting it: bat, gun, or Push.");
        }

        // Each destroyed anchor wakes a pair of demodogs further down the street.
        var live = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter1 + "VC_DemodogLive.prefab");
        var pairs = new[]
        {
            (new Vector3(-10f, 0f, -644f), "destroyed.ud_anchor1", "ud_pack_1a"), (new Vector3(10f, 0f, -638f), "destroyed.ud_anchor1", "ud_pack_1b"),
            (new Vector3(-9f, 0f, -680f), "destroyed.ud_anchor2", "ud_pack_2a"), (new Vector3(9f, 0f, -672f), "destroyed.ud_anchor2", "ud_pack_2b"),
            (new Vector3(-6f, 0f, -702f), "destroyed.ud_anchor3", "ud_pack_3a"), (new Vector3(6f, 0f, -700f), "destroyed.ud_anchor3", "ud_pack_3b"),
        };
        foreach (var (at, wake, id) in pairs)
        {
            var dog = (GameObject)PrefabUtility.InstantiatePrefab(live, root);
            dog.name = "VC_Demodog_" + id;
            Vector3 p = UnityEngine.AI.NavMesh.SamplePosition(at, out UnityEngine.AI.NavMeshHit h, 5f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : at;
            dog.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 0f, 0f));
            var so = new SerializedObject(dog.GetComponent<VCDemodog>());
            so.FindProperty("id").stringValue = id;
            so.FindProperty("wakeItem").stringValue = wake;
            so.FindProperty("wakeRange").floatValue = 45f;
            so.FindProperty("wakeDelay").floatValue = 1.2f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Scarce supplies: one battery, two flares and one medkit along the street.
        Acts.Pickup(root, "VC_UD_Battery", "ud_battery", "battery", Acts.Ground(new Vector3(3.5f, 0f, -592f), 6f),
            AssetDatabase.LoadAssetAtPath<GameObject>(Chapter1 + "VC_Battery.prefab"), 1f, "A battery. The only one you'll find down here.", "FOUND");
        Acts.Pickup(root, "VC_UD_Flares", "ud_flares", "flare", Acts.Ground(new Vector3(-3.5f, 0f, -640f), 6f),
            AssetDatabase.LoadAssetAtPath<GameObject>(Chapter1 + "VC_Flare.prefab"), 1f, "Road flares. The thing that hunts here hates fire.", "FOUND");
        Acts.Pickup(root, "VC_UD_Medkit", "ud_medkit", "medkit", Acts.Ground(new Vector3(4f, 0f, -676f), 6f),
            AssetDatabase.LoadAssetAtPath<GameObject>(Chapter1 + "VC_FirstAid.prefab"), 0.5f, "A first-aid kit.", "FOUND");

        Gate(root, "VC_UDRiftGate", "anchor", 3, new[] { "VC_Portal_UD_Rift", "VC_Portal_UD_Rift_Gate", "VC_Portal_UD_Rift_Glow" },
            "The last anchor bursts. At the end of the street the rift tears open.", "The rift is open. Go through it.");

        Acts.AddRing(10, new Vector3(0f, 0f, -582f), 10f, "Go down to the Creel basement. The gate is in the secret room.");
        Acts.AddRing(11, new Vector3(0f, 0f, -628f), 10f, "Destroy the three pulsing anchors. Stay quiet: something here hunts by sound.");
        Acts.AddRing(12, new Vector3(0f, 0f, -697f), 10f, "Destroy the anchors, then reach the rift at the end of the street.");
        Acts.Save(scene, "Milestone 33: Act 4 anchors, demodog pairs, rift gate, rings 10 to 12.");
    }

    // ================= Milestone 34: Act 5 =================

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 34 Act 5 Setup")]
    public static void Act5()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        Transform root = Acts.Fresh("VC_Act5");
        AudioClip tick = AB.Clip("VC_Clock_TickLoop", TickLoop);
        AudioClip clang = AB.Clip("VC_Clock_Hit", () => DB.Screech(103, 0.35f, 2200f, 1500f));
        AudioClip shatter = AB.Clip("VC_Clock_Shatter", () => DB.Screech(104, 1.2f, 3200f, 700f));
        var clockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VecnaCurse/Prefabs/Props/VC_Prop_WallClock.prefab");
        Material wood = Loot.Lit("VC_ClockPost", new Color(0.18f, 0.1f, 0.07f));

        Vector3[] clocks = { new Vector3(-692f, 0f, -7f), new Vector3(-708f, 0f, -7f), new Vector3(-692f, 0f, 4f), new Vector3(-708f, 0f, 4f) };
        for (int i = 0; i < clocks.Length; i++)
        {
            Vector3 g = Acts.Ground(clocks[i], 6f);
            var c = new GameObject("VC_VecnaClock" + (i + 1)).transform;
            c.SetParent(root, false);
            c.position = g;
            Vector3 toCentre = new Vector3(-700f, g.y, -1.5f) - g;
            c.rotation = Quaternion.LookRotation(toCentre.normalized, Vector3.up);
            Prim(c, PrimitiveType.Cylinder, "Post", new Vector3(0f, 0.7f, -0.1f), new Vector3(0.12f, 0.7f, 0.12f), wood);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(c, false);
            visual.localPosition = new Vector3(0f, 1.55f, 0f);
            var m = (GameObject)PrefabUtility.InstantiatePrefab(clockPrefab, visual);
            PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            m.transform.localScale *= 2.2f;
            m.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var box = c.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.55f, 0f);
            box.size = new Vector3(1f, 1f, 0.3f);
            var l = new GameObject("Glow").AddComponent<Light>();
            l.transform.SetParent(c, false);
            l.transform.localPosition = new Vector3(0f, 1.55f, 0.6f);
            l.type = LightType.Point;
            l.color = new Color(1f, 0.25f, 0.15f);
            l.range = 4f;
            l.intensity = 1.2f;
            Target(c.gameObject, "ms_clock" + (i + 1), "clock", 40f, visual, l, tick, clang, shatter,
                "Vecna's clock. Smash all four to break his hold on this place.");
        }

        // Vines guard the clocks.
        var trap = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter1 + "VC_VineTrap.prefab");
        foreach (Vector3 at in new[] { new Vector3(-700f, 0f, -6.5f), new Vector3(-700f, 0f, 3.5f), new Vector3(-696f, 0f, -1.5f) })
        {
            var t = (GameObject)PrefabUtility.InstantiatePrefab(trap, root);
            t.transform.position = Acts.Ground(at, 6f) + Vector3.up * 0.01f;
        }

        // Vecna at the boss spawn, hidden until the last clock breaks.
        Transform spawn = GameObject.Find("VC_BossSpawn").transform;
        var vecna = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Chapter1 + "VC_Vecna.prefab"), root);
        vecna.name = "VC_VecnaFinale";
        vecna.transform.SetPositionAndRotation(Acts.Ground(spawn.position, 6f), Quaternion.Euler(0f, 180f, 0f));
        vecna.transform.localScale *= 1.25f;
        var vl = new GameObject("VecnaLight").AddComponent<Light>();
        vl.transform.SetParent(vecna.transform, false);
        vl.transform.localPosition = new Vector3(0f, 2.2f, 1.2f);
        vl.type = LightType.Point;
        vl.color = new Color(1f, 0.1f, 0.06f);
        vl.range = 10f;
        vl.intensity = 0f;
        AudioSource voice = IB.AudioChild(vecna.transform, "Voice");
        voice.transform.localPosition = new Vector3(0f, 2f, 0f);
        voice.playOnAwake = false;
        voice.spatialBlend = 0.6f;
        voice.maxDistance = 60f;

        var finale = root.gameObject.AddComponent<VCFinale>();
        var fso = new SerializedObject(finale);
        fso.FindProperty("vecna").objectReferenceValue = vecna;
        fso.FindProperty("vecnaLight").objectReferenceValue = vl;
        fso.FindProperty("voice").objectReferenceValue = voice;
        fso.FindProperty("roarClip").objectReferenceValue = AB.Clip("VC_Vecna_Roar", () => DB.Screech(105, 2.8f, 260f, 70f));
        fso.FindProperty("screamClip").objectReferenceValue = AB.Clip("VC_Vecna_Scream", () => DB.Screech(106, 2.2f, 1500f, 200f));
        fso.ApplyModifiedPropertiesWithoutUndo();

        Gate(root, "VC_MSExitGate", VCFinale.DoneItem, 1, new[] { "VC_Portal_MS_Exit", "VC_Portal_MS_Exit_Gate", "VC_Portal_MS_Exit_Glow" },
            "His hold breaks. Behind where he stood, the rift home opens.", "");

        // The end of the chapter: card, fade, back Home.
        AudioSource endMusic = IB.AudioChild(root, "EndSting");
        endMusic.clip = AB.Clip("VC_Chapter_EndSting", () => DB.Screech(107, 3f, 180f, 90f));
        endMusic.playOnAwake = false;
        endMusic.spatialBlend = 0f;
        var end = root.gameObject.AddComponent<VCChapterEnd>();
        var eso = new SerializedObject(end);
        eso.FindProperty("music").objectReferenceValue = endMusic;
        eso.ApplyModifiedPropertiesWithoutUndo();

        Acts.AddRing(13, new Vector3(-700f, 0f, -34f), 10f, "Go through the rift.");
        Acts.AddRing(14, new Vector3(0f, 0f, -704.5f), 10f, "Smash Vecna's four clocks.");
        Acts.Save(scene, "Milestone 34: Act 5 clocks, vines, Vecna finale, exit gate, rings 13 and 14, chapter end.");
    }

    // ================= Milestone 35: audit =================

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 35 Chapter 1 Audit")]
    public static void Audit()
    {
        foreach (string part in Report().Split(new[] { "\n\n" }, System.StringSplitOptions.None)) Debug.Log(part);
    }

    /// <summary>The audit text (also used by tests).</summary>
    internal static string Report()
    {
        var sb = new StringBuilder("[VecnaCurse] Chapter 1 audit\n");
        int problems = 0;
        void Bad(string m) { problems++; sb.Append("  PROBLEM: ").Append(m).Append('\n'); }

        // Rings.
        var cp = Object.FindFirstObjectByType<VCCheckpoints>();
        var cso = new SerializedObject(cp);
        var rings = cso.FindProperty("rings");
        int planned = cso.FindProperty("plannedRings").intValue;
        sb.Append($"Rings: {rings.arraySize} of {planned} planned\n");
        if (rings.arraySize != planned) Bad("ring count differs from plannedRings");
        for (int i = 0; i < rings.arraySize; i++)
        {
            var r = rings.GetArrayElementAtIndex(i).objectReferenceValue as VCCheckpointRing;
            if (r == null) { Bad($"ring slot {i + 1} empty"); continue; }
            if (r.name != "Checkpoint" + (i + 1)) Bad($"slot {i + 1} holds {r.name}");
            if (string.IsNullOrEmpty(r.Objective)) Bad($"{r.name} has no objective");
            if (!Physics.Raycast(r.transform.position + Vector3.up * 1f, Vector3.down, 1.6f, ~0, QueryTriggerInteraction.Ignore)) Bad($"{r.name} is not on a floor");
            sb.Append($"  {i + 1,2}. {r.transform.position:F0}  {r.Objective}\n");
        }

        // Key objects.
        foreach (string n in new[] { "VC_Walkie", "VC_LookBackScare", "VC_HallPhone", "VC_FakeRing", "VC_LightsWall", "VC_Revolver", "VC_Walkman",
                     "VC_Demogorgon_Street", "VC_Anchor1", "VC_Anchor2", "VC_Anchor3", "VC_UDRiftGate", "VC_VecnaFinale", "VC_MSExitGate",
                     "VC_Portal_MemoryGate", "VC_Portal_UD_Rift", "VC_Portal_MS_Exit", "VC_NavMesh_Creel", "VC_NavMesh_UpsideDown", "VC_NavMesh_Hawkins" })
            if (GameObject.Find(n) == null) Bad("missing " + n);

        // Every wake item must be something the game can give.
        var known = new HashSet<string> { "memory.3", "lights.spelled", "destroyed.ud_anchor1", "destroyed.ud_anchor2", "destroyed.ud_anchor3" };
        foreach (VCDemodog d in Object.FindObjectsByType<VCDemodog>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string w = new SerializedObject(d).FindProperty("wakeItem").stringValue;
            if (!string.IsNullOrEmpty(w) && !known.Contains(w)) Bad($"{d.name} waits for unknown item {w}");
        }

        sb.Append('\n');
        // Resources per area.
        var areas = new (string name, Bounds b)[]
        {
            ("Hawkins street", new Bounds(new Vector3(0f, 0f, 70f), new Vector3(80f, 40f, 200f))),
            ("Creel House", new Bounds(new Vector3(408f, 0f, 9f), new Vector3(50f, 20f, 30f))),
            ("Upside Down", new Bounds(new Vector3(0f, 0f, -640f), new Vector3(240f, 60f, 260f))),
            ("Mindscape", new Bounds(new Vector3(-700f, 0f, 0f), new Vector3(140f, 120f, 140f))),
        };
        var pickups = Object.FindObjectsByType<VCPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var (name, b) in areas)
        {
            var totals = new SortedDictionary<string, int>();
            foreach (VCPickup p in pickups)
            {
                if (!b.Contains(p.transform.position)) continue;
                var so = new SerializedObject(p);
                string item = so.FindProperty("item").stringValue;
                totals.TryGetValue(item, out int n);
                totals[item] = n + so.FindProperty("amount").intValue;
            }
            int tris = 0, renderers = 0, lights = 0, shadowLights = 0, skinned = 0;
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !b.Contains(r.bounds.center) || !DrawnLod(r)) continue;
                renderers++;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : mf != null ? mf.sharedMesh : null;
                if (r is SkinnedMeshRenderer) skinned++;
                if (m != null) tris += (int)(m.GetIndexCount(0) / 3);
                for (int k = 1; m != null && k < m.subMeshCount; k++) tris += (int)(m.GetIndexCount(k) / 3);
            }
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (!l.enabled || l.type == LightType.Directional || !b.Contains(l.transform.position)) continue;
                lights++;
                if (l.shadows != LightShadows.None) shadowLights++;
            }
            sb.Append($"{name}: {renderers} renderers, {tris / 1000}k tris, {skinned} skinned, {lights} point/spot lights ({shadowLights} with shadows). Loot:");
            foreach (var kv in totals) sb.Append($" {kv.Key} {kv.Value}");
            sb.Append('\n');
            if (tris > 400000) Bad($"{name} has {tris / 1000}k triangles (Quest budget about 400k for a whole area)");
            if (shadowLights > 1) Bad($"{name} has {shadowLights} shadow-casting lights (keep to 1 on Quest)");
        }
        sb.Append(problems == 0 ? "No problems found." : $"{problems} problem(s).");
        return sb.ToString();
    }

    // ================= Helpers =================

    /// <summary>False for renderers in a LOD group's lower levels (only one level draws at a time).</summary>
    static bool DrawnLod(Renderer r)
    {
        LODGroup g = r.GetComponentInParent<LODGroup>();
        if (g == null) return true;
        LOD[] lods = g.GetLODs();
        return lods.Length == 0 || System.Array.IndexOf(lods[0].renderers, r) >= 0;
    }

    static void Target(GameObject g, string id, string item, float hp, Transform visual, Light light, AudioClip loop, AudioClip hit, AudioClip brk, string note)
    {
        var health = g.AddComponent<VCDamageable>();
        var hso = new SerializedObject(health);
        hso.FindProperty("maxHealth").floatValue = hp;
        hso.ApplyModifiedPropertiesWithoutUndo();
        AudioSource src = IB.AudioChild(g.transform, "Sound");
        src.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        src.playOnAwake = false;
        src.spatialBlend = 1f;
        src.maxDistance = 25f;
        src.rolloffMode = AudioRolloffMode.Linear;
        var t = g.AddComponent<VCTarget>();
        var so = new SerializedObject(t);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("item").stringValue = item;
        so.FindProperty("visual").objectReferenceValue = visual;
        so.FindProperty("pulseLight").objectReferenceValue = light;
        so.FindProperty("source").objectReferenceValue = src;
        so.FindProperty("loopClip").objectReferenceValue = loop;
        so.FindProperty("hitClip").objectReferenceValue = hit;
        so.FindProperty("breakClip").objectReferenceValue = brk;
        so.FindProperty("firstHitNote").stringValue = note;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Gate(Transform root, string name, string item, int count, string[] parts, string note, string objective)
    {
        var g = new GameObject(name);
        g.transform.SetParent(root, false);
        AudioSource open = IB.AudioChild(g.transform, "Open");
        open.clip = AB.Clip("VC_Rift_Open", () => DB.Screech(108, 2.5f, 120f, 600f));
        open.playOnAwake = false;
        open.spatialBlend = 0f;
        var gate = g.AddComponent<VCPortalGate>();
        var so = new SerializedObject(gate);
        var list = so.FindProperty("parts");
        var found = new List<GameObject>();
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (System.Array.IndexOf(parts, t.name) >= 0) found.Add(t.gameObject);
        list.arraySize = found.Count;
        for (int i = 0; i < found.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = found[i];
        so.FindProperty("item").stringValue = item;
        so.FindProperty("needCount").intValue = count;
        so.FindProperty("openSound").objectReferenceValue = open;
        so.FindProperty("openNote").stringValue = note;
        so.FindProperty("openObjective").stringValue = objective;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (found.Count != parts.Length) Debug.LogWarning($"[VecnaCurse] {name}: found {found.Count} of {parts.Length} parts.");
    }

    static Transform Prim(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var p = GameObject.CreatePrimitive(type);
        p.name = name;
        Object.DestroyImmediate(p.GetComponent<Collider>());
        p.transform.SetParent(parent, false);
        p.transform.localPosition = pos;
        p.transform.localScale = scale;
        var r = p.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return p.transform;
    }

    /// <summary>A slow double heartbeat: two low thumps a second.</summary>
    static float[] Heartbeat()
    {
        int n = AB.Rate * 2;
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float local = Mathf.Repeat(t, 1f);
            float a = local < 0.15f ? Mathf.Sin(Mathf.PI * local / 0.15f) : 0f;
            float b = local > 0.25f && local < 0.38f ? Mathf.Sin(Mathf.PI * (local - 0.25f) / 0.13f) * 0.7f : 0f;
            d[i] = Mathf.Sin(2f * Mathf.PI * 52f * t) * (a + b) * 0.8f;
        }
        return d;
    }

    /// <summary>A loud mechanical tick-tock, one per second, for two seconds.</summary>
    static float[] TickLoop()
    {
        var rnd = new System.Random(109);
        int n = AB.Rate * 2;
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)AB.Rate;
            float local = Mathf.Repeat(t, 1f);
            float env = Mathf.Exp(-local * 60f);
            float f = t < 1f ? 2600f : 1900f;
            d[i] = (Mathf.Sin(2f * Mathf.PI * f * local) * 0.6f + ((float)rnd.NextDouble() * 2f - 1f) * 0.4f) * env * 0.7f;
        }
        return d;
    }
}
