using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using IB = VecnaCurseIntroBuilder;
using RK = VecnaCurseRealmKit;

/// <summary>
/// Milestone 12d: the Home scene's school gym at night, after a spring dance. A basketball court between pull-out
/// bleachers, hoops, a dot-matrix scoreboard, caged high-bay lamps (one failing), dance streamers and balloons,
/// and the Upside Down breaking through the centre circle. The school, mascot and banners are original.
/// The menu is the scoreboard.
/// </summary>
public static partial class VecnaCurseHomeBuilder
{
    // Hall: x -9..9, z -3..21, roof at 7.5. The court runs between the bleachers (x -5..5).
    const float GHalf = 9f, GBack = -3f, GFar = 21f, GRoof = 7.5f, GCourt = 5f;
    static TMP_FontAsset dotFont;

    static Material GLit(string name, Color colour) => RK.ColourMaterial("VC_Gym_" + name, colour, RK.SimpleLit, MaterialFolder);
    static Material GGlow(string name, Color colour) => RK.ColourMaterial("VC_Gym_" + name, colour, RK.Unlit, MaterialFolder);

    static Transform BuildGym(Camera camera)
    {
        dotFont = MakeFont("DotGothic16-Regular.ttf", "DotGothic16");
        var root = new GameObject("VC_HomeGym").transform;
        var lights = new List<Renderer>();
        var flickers = new List<Behaviour>();

        parts = new Dictionary<Material, List<CombineInstance>>();
        GymShell();
        CourtLines();
        Bleachers();
        GymProps();
        RK.WriteCombined(RK.Group(root, "Shell"), parts, MeshFolder, "VC_Gym_");
        RK.AddBox(root, "FloorCollider", new Vector3(0f, -0.05f, 9f), Quaternion.identity, new Vector3(18f, 0.1f, 24f));

        HighBays(root, lights, flickers);
        Scoreboard(root, lights);
        Decorations(root, lights, flickers);
        GymRift(root, lights);
        Transform windows = RK.Group(root, "Windows");
        Material sky = GGlow("WindowSky", new Color(0.3f, 0.04f, 0.05f));
        foreach (float s in new[] { -1f, 1f })
            for (float z = 1f; z < GFar; z += 4f)
                Quad(windows, "Sky", new Vector3(s * (GHalf - 0.02f), 6f, z), Quaternion.Euler(0f, s < 0f ? -90f : 90f, 0f), new Vector2(2.4f, 1.2f), sky);
        VCLightningFlash lightning = IB.AddLightning(root, camera);
        var lso = new SerializedObject(lightning);
        lso.FindProperty("firstStrikeDelay").floatValue = 7f;
        lso.ApplyModifiedPropertiesWithoutUndo();

        Transform dust = RK.Group(root, "Dust");
        dust.localPosition = new Vector3(0f, -1f, 8f);
        IB.AddSpores(dust);
        var spores = dust.GetComponentInChildren<ParticleSystem>();
        ParticleSystem.ShapeModule shape = spores.shape;
        shape.scale = new Vector3(14f, 4f, 20f);
        ParticleSystem.EmissionModule emission = spores.emission;
        emission.rateOverTime = 14f;

        AudioSource room = IB.AudioChild(root, "RoomTone");
        room.clip = IB.LoadClip("VC_Intro_Drone.wav");
        room.loop = true;
        room.playOnAwake = true;
        room.volume = 0.14f;
        AudioSource effect = IB.AudioChild(root, "LightsOutAudio");
        effect.playOnAwake = false;

        CanvasGroup menuGroup = BuildScoreboardMenu(root, out VCHomeMenu menu);
        var lightsOut = root.gameObject.AddComponent<VCLightsOut>();
        var so = new SerializedObject(lightsOut);
        SetArray(so.FindProperty("lights"), lights.Cast<Object>().ToList());
        SetArray(so.FindProperty("stopDuring"), flickers.Cast<Object>().ToList());
        so.FindProperty("menu").objectReferenceValue = menuGroup;
        so.FindProperty("source").objectReferenceValue = effect;
        SetArray(so.FindProperty("clips"), new List<Object> { IB.LoadClip("VC_Intro_Buzz.wav"), IB.LoadClip("VC_Intro_Hit.wav") });
        so.ApplyModifiedPropertiesWithoutUndo();
        var mso = new SerializedObject(menu);
        mso.FindProperty("startEffect").objectReferenceValue = lightsOut;
        mso.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    // ---------- Shell ----------

    static void GymShell()
    {
        Material floor = GLit("Maple", Color.white);
        floor.SetTexture("_BaseMap", MakeTexture("VC_Home_GymFloor", 64, 256, (x, y) =>
        {
            int board = x / 8;
            float tone = 0.85f + 0.15f * Mathf.PerlinNoise(board * 2.3f, (y + board * 37) / 64 * 1.7f);
            float grain = 0.92f + 0.08f * Mathf.PerlinNoise(x * 0.5f, y * 0.04f + board);
            float seam = (x % 8 == 0 || (y + board * 37) % 64 == 0) ? 0.75f : 1f;
            return new Color(0.78f, 0.56f, 0.32f) * tone * grain * seam;
        }));
        floor.SetTextureScale("_BaseMap", new Vector2(GHalf, (GFar - GBack) * 0.25f));
        EditorUtility.SetDirty(floor);
        Material block = GLit("Block", Color.white);
        block.SetTexture("_BaseMap", MakeTexture("VC_Home_Cinderblock", 128, 128, (x, y) =>
        {
            int row = y / 32;
            int bx = (x + (row % 2) * 32) % 64;
            bool mortar = y % 32 < 2 || bx < 2;
            float n = 0.9f + 0.1f * Mathf.PerlinNoise(x * 0.3f, y * 0.3f);
            return (mortar ? new Color(0.52f, 0.5f, 0.47f) : new Color(0.72f, 0.7f, 0.64f)) * n;
        }));
        block.SetTextureScale("_BaseMap", new Vector2(6f, 2f));
        EditorUtility.SetDirty(block);
        Material paint = GLit("WallStripe", new Color(0.55f, 0.1f, 0.1f));
        Material ceiling = GLit("Ceiling", new Color(0.22f, 0.22f, 0.24f));
        Material truss = GLit("Truss", new Color(0.35f, 0.36f, 0.38f));

        Span(floor, new Vector3(-GHalf, -0.1f, GBack), new Vector3(GHalf, 0f, GFar));
        Span(block, new Vector3(-GHalf - 0.2f, 0f, GBack), new Vector3(-GHalf, GRoof, GFar));
        Span(block, new Vector3(GHalf, 0f, GBack), new Vector3(GHalf + 0.2f, GRoof, GFar));
        Span(block, new Vector3(-GHalf, 0f, GBack - 0.2f), new Vector3(GHalf, GRoof, GBack));
        Span(block, new Vector3(-GHalf, 0f, GFar), new Vector3(GHalf, GRoof, GFar + 0.2f));
        // School-colour stripe around the walls, and padded wall mats under the hoop.
        Span(paint, new Vector3(-GHalf + 0.01f, 2.6f, GBack), new Vector3(-GHalf + 0.02f, 3f, GFar));
        Span(paint, new Vector3(GHalf - 0.02f, 2.6f, GBack), new Vector3(GHalf - 0.01f, 3f, GFar));
        Span(paint, new Vector3(-GHalf, 2.6f, GFar - 0.02f), new Vector3(GHalf, 3f, GFar - 0.01f));
        Span(GLit("WallPad", new Color(0.12f, 0.15f, 0.35f)), new Vector3(-4f, 0f, GFar - 0.12f), new Vector3(4f, 2f, GFar));
        Span(ceiling, new Vector3(-GHalf, GRoof, GBack), new Vector3(GHalf, GRoof + 0.1f, GFar));
        for (float z = GBack + 1f; z < GFar; z += 4f)
        {
            Span(truss, new Vector3(-GHalf, GRoof - 0.12f, z - 0.06f), new Vector3(GHalf, GRoof - 0.02f, z + 0.06f));
            Span(truss, new Vector3(-GHalf, GRoof - 1.1f, z - 0.06f), new Vector3(GHalf, GRoof - 1f, z + 0.06f));
            for (float x = -GHalf + 1f; x < GHalf; x += 2f)
                Box(truss, new Vector3(x, GRoof - 0.56f, z), new Vector3(0.05f, 1.2f, 0.05f), new Vector3(0f, 0f, 40f));
        }
        // Window frames high on the side walls.
        Material frame = GLit("WindowFrame", new Color(0.2f, 0.2f, 0.22f));
        foreach (float s in new[] { -1f, 1f })
            for (float z = 1f; z < GFar; z += 4f)
            {
                Box(frame, new Vector3(s * (GHalf - 0.04f), 6f, z), new Vector3(0.06f, 1.3f, 0.08f));
                Box(frame, new Vector3(s * (GHalf - 0.04f), 6f, z), new Vector3(0.06f, 0.06f, 2.5f));
            }
        // Double doors behind the player, with a glowing exit sign handled in Decorations.
        Box(GLit("Door", new Color(0.35f, 0.12f, 0.1f)), new Vector3(0f, 1.1f, GBack + 0.04f), new Vector3(2.4f, 2.2f, 0.08f));
    }

    static void CourtLines()
    {
        Material line = GLit("CourtLine", new Color(0.85f, 0.85f, 0.82f));
        Material key = GLit("CourtKey", new Color(0.55f, 0.12f, 0.1f));
        const float y = 0.0015f, t = 0.05f;
        float near = -1f, far = 19f, mid = (near + far) * 0.5f;
        void Line(Vector3 a, Vector3 b, Material m = null)
        {
            Vector3 d = b - a;
            Box(m ?? line, (a + b) * 0.5f + Vector3.up * y, new Vector3(t, 0.003f, d.magnitude + t), Quaternion.LookRotation(d.normalized).eulerAngles);
        }
        void Arc(Vector3 c, float r, float from, float to, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a0 = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad, a1 = Mathf.Lerp(from, to, (i + 1) / (float)n) * Mathf.Deg2Rad;
                Line(c + new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0)) * r, c + new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1)) * r);
            }
        }
        Line(new Vector3(-GCourt + 0.3f, 0f, near), new Vector3(GCourt - 0.3f, 0f, near));
        Line(new Vector3(-GCourt + 0.3f, 0f, far), new Vector3(GCourt - 0.3f, 0f, far));
        Line(new Vector3(-GCourt + 0.3f, 0f, near), new Vector3(-GCourt + 0.3f, 0f, far));
        Line(new Vector3(GCourt - 0.3f, 0f, near), new Vector3(GCourt - 0.3f, 0f, far));
        Line(new Vector3(-GCourt + 0.3f, 0f, mid), new Vector3(GCourt - 0.3f, 0f, mid));
        Arc(new Vector3(0f, 0f, mid), 1.6f, 0f, 360f, 32);
        // Painted key and free-throw circle at the far end.
        Box(key, new Vector3(0f, 0.001f, far - 2.6f), new Vector3(3.6f, 0.002f, 5.2f));
        Arc(new Vector3(0f, 0f, far - 5.2f), 1.6f, -90f, 90f, 16);
        Arc(new Vector3(0f, 0f, far - 1.2f), 4.3f, 90f, 270f, 28);
        Box(key, new Vector3(0f, 0.001f, near + 2.6f), new Vector3(3.6f, 0.002f, 5.2f));
        Arc(new Vector3(0f, 0f, near + 5.2f), 1.6f, 90f, 270f, 16);
        Arc(new Vector3(0f, 0f, near + 1.2f), 4.3f, -90f, 90f, 28);
    }

    static void Bleachers()
    {
        Material seat = GLit("BleacherSeat", new Color(0.55f, 0.4f, 0.24f));
        Material riser = GLit("BleacherRiser", new Color(0.25f, 0.26f, 0.28f));
        Material rail = GLit("BleacherRail", new Color(0.6f, 0.6f, 0.62f));
        foreach (float s in new[] { -1f, 1f })
        {
            for (int r = 0; r < 6; r++)
            {
                float x = s * (GCourt + 0.4f + r * 0.65f), h = 0.42f * (r + 1);
                Box(riser, new Vector3(x, h * 0.5f, 9f), new Vector3(0.65f, h, 18f));
                Box(seat, new Vector3(x - s * 0.1f, h + 0.02f, 9f), new Vector3(0.32f, 0.04f, 18f));
            }
            for (float z = 0f; z <= 18f; z += 6f)
                Box(rail, new Vector3(s * (GCourt + 0.25f), 0.5f, z), new Vector3(0.04f, 1f, 0.04f));
            Box(rail, new Vector3(s * (GCourt + 0.25f), 1f, 9f), new Vector3(0.05f, 0.05f, 18.4f));
        }
    }

    static void GymProps()
    {
        // Hoops at both ends: pole, arm, backboard, rim and a few net strands.
        Material pole = GLit("HoopPole", new Color(0.2f, 0.25f, 0.5f));
        Material board = GLit("Backboard", new Color(0.85f, 0.85f, 0.85f));
        Material orange = GLit("Rim", new Color(0.9f, 0.35f, 0.05f));
        Material net = GLit("Net", new Color(0.9f, 0.9f, 0.88f));
        foreach (float end in new[] { 1f, -1f })
        {
            float zBoard = end > 0f ? 19.8f : -1.8f;
            float wall = end > 0f ? GFar : GBack;
            Box(pole, new Vector3(0f, 3.4f, (zBoard + wall) * 0.5f), new Vector3(0.12f, 0.12f, Mathf.Abs(wall - zBoard)));
            Box(board, new Vector3(0f, 3.35f, zBoard), new Vector3(1.8f, 1.05f, 0.04f));
            Box(orange, new Vector3(0f, 3.2f, zBoard - end * 0.03f), new Vector3(0.59f, 0.45f, 0.02f));
            Box(board, new Vector3(0f, 3.21f, zBoard - end * 0.04f), new Vector3(0.53f, 0.39f, 0.02f));
            Vector3 c = new Vector3(0f, 3.05f, zBoard - end * 0.3f);
            var ring = new List<Vector3>();
            for (int i = 0; i <= 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                ring.Add(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.23f);
            }
            for (int i = 0; i < 16; i++)
            {
                Vector3 a = ring[i], b = ring[i + 1];
                Box(orange, (a + b) * 0.5f, new Vector3(0.02f, 0.02f, Vector3.Distance(a, b) + 0.01f), Quaternion.LookRotation(b - a).eulerAngles);
                if (i % 2 == 0)
                {
                    Vector3 low = c + (a - c) * 0.6f + Vector3.down * 0.4f;
                    Box(net, (a + low) * 0.5f, new Vector3(0.008f, 0.008f, Vector3.Distance(a, low)), Quaternion.LookRotation(low - a).eulerAngles);
                }
            }
        }
        // Ball rack, loose basketballs, folded mats, a stack of folding chairs and a ladder left by the decorators.
        Material ball = BallMaterial();
        Mesh sphere = BallMesh() ?? Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        var spinRng = new System.Random(23);
        Quaternion Spin() => Quaternion.Euler(spinRng.Next(360), spinRng.Next(360), spinRng.Next(360));
        Material steel = GLit("Steel", new Color(0.5f, 0.5f, 0.52f));
        Vector3 rack = new Vector3(-4.2f, 0f, 1.5f);
        Box(steel, rack + new Vector3(0f, 0.45f, 0f), new Vector3(0.5f, 0.04f, 1.4f));
        Box(steel, rack + new Vector3(0f, 0.9f, 0f), new Vector3(0.5f, 0.04f, 1.4f));
        foreach (float z in new[] { -0.68f, 0.68f }) Box(steel, rack + new Vector3(0f, 0.6f, z), new Vector3(0.5f, 1.2f, 0.04f));
        for (int k = 0; k < 10; k++)
            Add(ball, sphere, Matrix4x4.TRS(rack + new Vector3(0f, k < 5 ? 0.6f : 1.05f, -0.52f + (k % 5) * 0.26f), Spin(), Vector3.one * 0.24f));
        foreach (Vector3 p in new[] { new Vector3(1.8f, 0.12f, 6.5f), new Vector3(-2.6f, 0.12f, 12f), new Vector3(3.2f, 0.12f, 15.5f) })
            Add(ball, sphere, Matrix4x4.TRS(p, Spin(), Vector3.one * 0.24f));
        Material mat = GLit("Mat", new Color(0.15f, 0.25f, 0.55f));
        for (int k = 0; k < 4; k++) Box(mat, new Vector3(4.2f, 0.06f + k * 0.11f, 1f), new Vector3(1.2f, 0.1f, 1.8f), new Vector3(0f, k * 3f, 0f));
        Material chair = GLit("FoldChair", new Color(0.3f, 0.3f, 0.32f));
        for (int k = 0; k < 8; k++) Box(chair, new Vector3(-4.2f, 0.45f, 17.5f + k * 0.05f), new Vector3(0.45f, 0.9f, 0.04f), new Vector3(-8f, 0f, 0f));
        Material ladder = GLit("Ladder", new Color(0.7f, 0.6f, 0.2f));
        foreach (float x in new[] { -0.25f, 0.25f })
        {
            Box(ladder, new Vector3(2.6f + x, 1.2f, 11.6f), new Vector3(0.05f, 2.5f, 0.05f), new Vector3(-12f, 0f, 0f));
            Box(ladder, new Vector3(2.6f + x, 1.2f, 12.4f), new Vector3(0.05f, 2.5f, 0.05f), new Vector3(12f, 0f, 0f));
        }
        for (int k = 1; k < 6; k++) Box(ladder, new Vector3(2.6f, k * 0.42f, 11.6f + k * 0.09f), new Vector3(0.5f, 0.03f, 0.08f));
    }

    const string BallFolder = "Assets/Resources/basketball";
    const string BallModel = BallFolder + "/source/Basketball_size6_SF/Basketball_size6_SF.obj";

    /// <summary>
    /// The owner's basketball model, cut down for Quest: Unity's Mesh LOD generator makes simpler versions of the
    /// 4,550-triangle source, and the coarsest one that still looks round (about 1/4 of the triangles) is saved as
    /// its own mesh, centred and scaled to 1 m across so it can be sized like the built-in sphere.
    /// </summary>
    static Mesh BallMesh()
    {
        string path = MeshFolder + "/VC_Gym_BallLow.asset";
        var importer = AssetImporter.GetAtPath(BallModel) as ModelImporter;
        if (importer == null) { Debug.LogWarning("[VecnaCurse] Basketball model missing: " + BallModel); return null; }
        if (!importer.generateMeshLods || !importer.isReadable)
        {
            importer.generateMeshLods = true;
            importer.isReadable = true;
            importer.importAnimation = false;
            importer.SaveAndReimport();
        }
        Mesh m = AssetDatabase.LoadAssetAtPath<GameObject>(BallModel).GetComponentInChildren<MeshFilter>().sharedMesh;
        int level = Mathf.Min(2, m.lodCount - 1);
        Vector3[] sv = m.vertices, sn = m.normals;
        Vector2[] suv = m.uv;
        var remap = new Dictionary<int, int>();
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var uv = new List<Vector2>();
        var tris = new List<int>();
        using (var data = Mesh.AcquireReadOnlyMeshData(m))
        {
            bool wide = data[0].indexFormat == UnityEngine.Rendering.IndexFormat.UInt32;
            var i32 = wide ? data[0].GetIndexData<uint>() : default;
            var i16 = wide ? default : data[0].GetIndexData<ushort>();
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var sub = m.GetSubMesh(s);
                var lod = m.GetLod(s, level);
                for (int k = 0; k < lod.indexCount; k++)
                {
                    int at = (int)(sub.indexStart + lod.indexStart + k);
                    int src = (wide ? (int)i32[at] : i16[at]) + sub.baseVertex;
                    if (!remap.TryGetValue(src, out int dst))
                    {
                        dst = v.Count;
                        remap[src] = dst;
                        v.Add(sv[src]);
                        n.Add(sn[src]);
                        uv.Add(suv[src]);
                    }
                    tris.Add(dst);
                }
            }
        }
        var bounds = new Bounds(v[0], Vector3.zero);
        foreach (Vector3 p in v) bounds.Encapsulate(p);
        float scale = 1f / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        for (int i = 0; i < v.Count; i++) v[i] = (v[i] - bounds.center) * scale;
        var low = new Mesh { name = "VC_Gym_BallLow" };
        low.SetVertices(v);
        low.SetNormals(n);
        low.SetUVs(0, uv);
        low.SetTriangles(tris, 0);
        low.RecalculateBounds();
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) { existing.Clear(); EditorUtility.CopySerialized(low, existing); low = existing; }
        else AssetDatabase.CreateAsset(low, path);
        Debug.Log($"[VecnaCurse] Basketball: source {m.triangles.Length / 3} triangles, LOD {level} saved with {tris.Count / 3}.");
        return low;
    }

    /// <summary>Ball material from the model's colour and normal maps, imported at 1024 px for Quest.</summary>
    static Material BallMaterial()
    {
        Material m = GLit("Ball", Color.white);
        Texture2D Tex(string file, bool normal)
        {
            string p = BallFolder + "/textures/" + file;
            if (AssetImporter.GetAtPath(p) is TextureImporter ti && (ti.maxTextureSize != 1024 || (normal && ti.textureType != TextureImporterType.NormalMap)))
            {
                ti.maxTextureSize = 1024;
                if (normal) ti.textureType = TextureImporterType.NormalMap;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        Texture2D colour = Tex("Basketball_size6.jpeg", false);
        Texture2D normalMap = Tex("Basketball_size6_normal.jpeg", true);
        if (colour != null) m.SetTexture("_BaseMap", colour);
        if (normalMap != null && m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", normalMap); m.EnableKeyword("_NORMALMAP"); }
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Lights, scoreboard, decorations ----------

    static void HighBays(Transform root, List<Renderer> lights, List<Behaviour> flickers)
    {
        Transform group = RK.Group(root, "VC_Gym_Lamps");
        Material housing = GLit("LampHousing", new Color(0.25f, 0.25f, 0.27f));
        Material lamp = GGlow("LampGlow", new Color(1f, 0.85f, 0.6f));
        Material pool = RK.PoolMaterial("VC_Gym_LampPool", new Color(0.16f, 0.12f, 0.08f));
        var steady = new List<Renderer>();
        var failing = new List<Renderer>();
        int n = 0;
        foreach (float x in new[] { -3f, 3f })
            for (float z = 1f; z < 19f; z += 4.5f)
            {
                Vector3 p = new Vector3(x, GRoof - 1.6f, z);
                Piece(group, "Cord", cube, p + Vector3.up * 0.8f, Quaternion.identity, new Vector3(0.02f, 1.6f, 0.02f), housing);
                Piece(group, "Housing", cylinder, p + Vector3.up * 0.12f, Quaternion.identity, new Vector3(0.6f, 0.12f, 0.6f), housing);
                Renderer glow = Piece(group, "Lens", cylinder, p, Quaternion.identity, new Vector3(0.5f, 0.01f, 0.5f), lamp);
                Renderer floorPool = RK.AddPool(group, "Pool", new Vector3(x, 0.01f, z), 5f, pool);
                bool bad = n == 5;
                bool dead = n == 2;
                if (dead) { glow.enabled = false; floorPool.enabled = false; }
                else (bad ? failing : steady).AddRange(new[] { glow, floorPool });
                if (!dead) lights.AddRange(new[] { glow, floorPool });
                n++;
            }
        var a = new GameObject("Steady"); a.transform.SetParent(group, false);
        RK.AddFlicker(a, steady, EmissiveFlicker.Pattern.Pulse, 0.85f);
        var b = new GameObject("Failing"); b.transform.SetParent(group, false);
        RK.AddFlicker(b, failing, EmissiveFlicker.Pattern.Flicker, 0.1f);
        flickers.Add(a.GetComponent<EmissiveFlicker>());
        flickers.Add(b.GetComponent<EmissiveFlicker>());
    }

    static void Scoreboard(Transform root, List<Renderer> lights)
    {
        Transform group = RK.Group(root, "VC_Gym_Scoreboard");
        group.localPosition = new Vector3(0f, 5.2f, GFar - 0.12f);
        group.localRotation = Quaternion.identity;
        Piece(group, "Housing", cube, Vector3.zero, Quaternion.identity, new Vector3(4.4f, 1.8f, 0.2f), GLit("BoardHousing", new Color(0.05f, 0.05f, 0.06f)));
        Piece(group, "Trim", cube, new Vector3(0f, 1f, 0f), Quaternion.identity, new Vector3(4.4f, 0.22f, 0.22f), GLit("BoardTrim", new Color(0.55f, 0.1f, 0.1f)));
        Material amber = TextMaterial(dotFont, "VC_Gym_BoardAmber", new Color(1f, 0.7f, 0.2f), new Color(1f, 0.45f, 0f, 0.6f), null);
        Material red = TextMaterial(dotFont, "VC_Gym_BoardRed", new Color(1f, 0.3f, 0.2f), new Color(1f, 0.05f, 0f, 0.6f), null);
        Material white = TextMaterial(dotFont, "VC_Gym_BoardWhite", new Color(1f, 0.95f, 0.85f), new Color(0f, 0f, 0f, 0f), null);
        var texts = new List<TextMeshPro>
        {
            WorldText(group, "School", dotFont, white, "HAWKINS COMETS", 3f, new Vector3(0f, 1f, -0.12f), Quaternion.identity, new Vector2(4f, 0.22f)),
            WorldText(group, "HomeLabel", dotFont, white, "HOME", 2.6f, new Vector3(-1.5f, 0.55f, -0.11f), Quaternion.identity, new Vector2(1.2f, 0.3f)),
            WorldText(group, "GuestLabel", dotFont, white, "GUEST", 2.6f, new Vector3(1.5f, 0.55f, -0.11f), Quaternion.identity, new Vector2(1.2f, 0.3f)),
            WorldText(group, "HomeScore", dotFont, red, "00", 7f, new Vector3(-1.5f, -0.1f, -0.11f), Quaternion.identity, new Vector2(1.2f, 0.8f)),
            WorldText(group, "GuestScore", dotFont, red, "00", 7f, new Vector3(1.5f, -0.1f, -0.11f), Quaternion.identity, new Vector2(1.2f, 0.8f)),
            WorldText(group, "Clock", dotFont, amber, "00:00", 5f, new Vector3(0f, 0.25f, -0.11f), Quaternion.identity, new Vector2(1.6f, 0.6f)),
            WorldText(group, "Period", dotFont, amber, "PERIOD 4", 2.2f, new Vector3(0f, -0.55f, -0.11f), Quaternion.identity, new Vector2(1.6f, 0.3f)),
        };
        foreach (TextMeshPro t in texts)
        {
            t.alignment = TextAlignmentOptions.Center;
            lights.Add(t.GetComponent<MeshRenderer>());
        }
        // The clock blinks at zero, as if the game never ended.
        var blink = texts[5].gameObject.AddComponent<VCBlink>();
        var so = new SerializedObject(blink);
        SetArray(so.FindProperty("targets"), new List<Object> { texts[5].GetComponent<MeshRenderer>() });
        so.FindProperty("onSeconds").floatValue = 0.7f;
        so.FindProperty("offSeconds").floatValue = 0.5f;
        so.FindProperty("randomPhase").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
        Renderer wash = Quad(group, "Wash", new Vector3(0f, 0f, 0.08f), Quaternion.identity, new Vector2(6f, 3f), RK.PoolMaterial("VC_Gym_BoardWash", new Color(0.18f, 0.08f, 0.02f)));
        lights.Add(wash);
    }

    static void Decorations(Transform root, List<Renderer> lights, List<Behaviour> flickers)
    {
        Transform group = RK.Group(root, "VC_Gym_Dance");
        // Banners on the side walls (original school and slogans).
        Material bannerText = TextMaterial(wideFont, "VC_Gym_BannerText", new Color(1f, 0.9f, 0.4f), new Color(0f, 0f, 0f, 0f), null);
        Material bannerCloth = GLit("Banner", new Color(0.5f, 0.08f, 0.08f));
        var banners = new[] { ("SPRING FLING '86", -1f, 5f), ("GO COMETS!", 1f, 5f), ("CLASS OF '87", -1f, 13f), ("STATE CHAMPS 1982", 1f, 13f) };
        foreach ((string text, float s, float z) in banners)
        {
            Quaternion facing = Quaternion.Euler(0f, s < 0f ? -90f : 90f, 0f);
            Piece(group, "Banner", cube, new Vector3(s * (GHalf - 0.03f), 4.3f, z), Quaternion.identity, new Vector3(0.02f, 1f, 4.6f), bannerCloth);
            WorldText(group, "BannerText", wideFont, bannerText, text, 4f, new Vector3(s * (GHalf - 0.05f), 4.3f, z), facing, new Vector2(4.4f, 0.9f)).alignment = TextAlignmentOptions.Center;
        }
        // Crepe-paper streamers swagged across the hall, and balloons (some fallen, some stuck to the trusses).
        Color[] colours = { new Color(1f, 0.3f, 0.6f), new Color(0.3f, 0.7f, 1f), new Color(1f, 0.85f, 0.3f), new Color(0.6f, 0.4f, 1f) };
        Material[] paper = colours.Select((c, i) => GLit("Streamer" + i, c * 0.8f)).ToArray();
        Mesh sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        var rng = new System.Random(86);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        int n = 0;
        for (float z = 2f; z < 19f; z += 2.2f)
        {
            Vector3 prev = new Vector3(-GHalf + 0.1f, 5f, z);
            for (int i = 1; i <= 12; i++)
            {
                float t = i / 12f;
                Vector3 p = new Vector3(Mathf.Lerp(-GHalf + 0.1f, GHalf - 0.1f, t), 5f - Mathf.Sin(t * Mathf.PI) * 1.3f, z + Mathf.Sin(t * 9f) * 0.1f);
                Piece(group, "Streamer", cube, (prev + p) * 0.5f, Quaternion.LookRotation(p - prev) * Quaternion.Euler(0f, 0f, t * 400f), new Vector3(0.07f, 0.004f, Vector3.Distance(prev, p) + 0.02f), paper[n % paper.Length]);
                prev = p;
            }
            n++;
        }
        for (int i = 0; i < 26; i++)
        {
            bool fallen = i % 2 == 0;
            Vector3 p = fallen ? new Vector3(R(-4.5f, 4.5f), 0.13f, R(5f, 18f)) : new Vector3(R(-8f, 8f), GRoof - R(0.3f, 0.5f), R(-2f, 20f));
            Piece(group, "Balloon", sphere, p, Quaternion.Euler(R(-10f, 10f), 0f, R(-10f, 10f)), new Vector3(0.26f, 0.31f, 0.26f), GLit("Balloon" + (i % 4), colours[i % 4]));
        }
        // A mirror ball over centre court, catching the lamps.
        Renderer ball = Piece(group, "MirrorBall", sphere, new Vector3(0f, 5.2f, 9f), Quaternion.identity, Vector3.one * 0.5f, GGlow("MirrorBall", new Color(0.55f, 0.55f, 0.6f)));
        Piece(group, "BallCord", cube, new Vector3(0f, 6.3f, 9f), Quaternion.identity, new Vector3(0.015f, 2.2f, 0.015f), GLit("LampHousing", new Color(0.25f, 0.25f, 0.27f)));
        var spin = ball.gameObject.AddComponent<VCSpin>();
        var sso = new SerializedObject(spin);
        sso.FindProperty("axis").vector3Value = Vector3.up;
        sso.FindProperty("degreesPerSecond").floatValue = 12f;
        sso.ApplyModifiedPropertiesWithoutUndo();
        lights.Add(ball);
        // Exit sign over the doors behind the player.
        Material exitText = TextMaterial(wideFont, "VC_Gym_ExitText", new Color(1f, 0.3f, 0.25f), new Color(1f, 0f, 0f, 0.6f), null);
        lights.Add(WorldText(group, "ExitSign", wideFont, exitText, "EXIT", 3f, new Vector3(0f, 2.6f, GBack + 0.03f), Quaternion.Euler(0f, 180f, 0f), new Vector2(2f, 0.5f)).GetComponent<MeshRenderer>());
    }

    /// <summary>The Upside Down breaking through the centre circle: a glowing split in the floor and vines climbing the bleachers.</summary>
    static void GymRift(Transform root, List<Renderer> lights)
    {
        Transform group = RK.Group(root, "VC_Gym_Rift");
        Vector3 c = new Vector3(0f, 0f, 9f);
        var rng = new System.Random(4);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        // Jagged crack across the circle.
        var crack = new List<Renderer>();
        Vector3 prev = c + new Vector3(-2.5f, 0.004f, -0.6f);
        for (int i = 1; i <= 10; i++)
        {
            Vector3 p = c + new Vector3(-2.5f + i * 0.5f, 0.004f, R(-0.5f, 0.5f));
            crack.Add(Piece(group, "Crack", cube, (prev + p) * 0.5f, Quaternion.LookRotation(p - prev), new Vector3(R(0.04f, 0.1f), 0.006f, Vector3.Distance(prev, p) + 0.04f), GGlow("Crack", new Color(0.95f, 0.18f, 0.06f))));
            prev = p;
        }
        crack.Add(RK.AddPool(group, "RiftGlow", c + Vector3.up * 0.02f, 5f, RK.PoolMaterial("VC_Gym_RiftGlow", new Color(0.3f, 0.04f, 0.03f))));
        RK.AddFlicker(group.gameObject, crack, EmissiveFlicker.Pattern.Smoulder, 0.5f);
        lights.AddRange(crack);

        var list = new List<CombineInstance>();
        var temp = new List<Mesh>();
        for (int i = 0; i < 14; i++)
        {
            var path = new List<Vector3>();
            float side = i % 2 == 0 ? -1f : 1f;
            Vector3 p = c + new Vector3(R(-2f, 2f), 0.03f, R(-0.4f, 0.4f));
            float dz = R(-0.25f, 0.25f);
            for (int k = 0; k <= 16; k++)
            {
                path.Add(p);
                p += new Vector3(side * R(0.25f, 0.4f), 0f, dz + R(-0.15f, 0.15f));
                float bx = Mathf.Abs(p.x) - (GCourt + 0.4f);
                p.y = bx > 0f ? 0.42f * Mathf.Min(6f, Mathf.Floor(bx / 0.65f) + 1f) + 0.05f : 0.03f;
            }
            Mesh mesh = Tube(path, R(0.05f, 0.08f), 0.01f, 5);
            temp.Add(mesh);
            list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.identity });
        }
        RK.WriteCombined(group, new Dictionary<Material, List<CombineInstance>> { { GLit("Vine", new Color(0.13f, 0.035f, 0.04f)), list } }, MeshFolder, "VC_Gym_Rift");
        foreach (Mesh m in temp) Object.DestroyImmediate(m);
    }

    // ---------- Scoreboard menu ----------

    static CanvasGroup BuildScoreboardMenu(Transform parent, out VCHomeMenu menu)
    {
        var canvasGo = new GameObject("VC_HomeMenu", typeof(RectTransform));
        canvasGo.transform.SetParent(parent, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGo.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;
        canvasGo.AddComponent<TrackedDeviceGraphicRaycaster>();
        var group = canvasGo.AddComponent<CanvasGroup>();
        var rect = (RectTransform)canvasGo.transform;
        rect.sizeDelta = new Vector2(900f, 700f);
        rect.localScale = Vector3.one * MenuScale;
        rect.SetPositionAndRotation(new Vector3(0f, 1.45f, 1.65f), Quaternion.identity);
        var follow = canvasGo.AddComponent<VCLazyFollow>();
        var fso = new SerializedObject(follow);
        fso.FindProperty("distance").floatValue = 1.45f;
        fso.FindProperty("heightOffset").floatValue = -0.18f;
        fso.FindProperty("minHeight").floatValue = 1.3f;
        fso.ApplyModifiedPropertiesWithoutUndo();

        Color amber = new Color(1f, 0.68f, 0.18f), red = new Color(1f, 0.25f, 0.15f), white = new Color(1f, 0.95f, 0.85f);
        // Scoreboard housing: red trim, black face with a faint grid of unlit LED dots.
        Panel(rect, "Trim", new Color(0.5f, 0.08f, 0.07f, 1f), Vector2.zero, new Vector2(900f, 700f)).raycastTarget = false;
        Panel(rect, "Face", new Color(0.02f, 0.02f, 0.025f, 1f), Vector2.zero, new Vector2(868f, 668f)).raycastTarget = false;
        var dots = new GameObject("Dots", typeof(RectTransform), typeof(RawImage));
        var dotsRect = (RectTransform)dots.transform;
        dotsRect.SetParent(rect, false);
        dotsRect.sizeDelta = new Vector2(868f, 668f);
        var dotsImage = dots.GetComponent<RawImage>();
        dotsImage.texture = MakeTexture("VC_Home_UnlitDots", 16, 16, (x, y) =>
        {
            float d = new Vector2(x - 7.5f, y - 7.5f).magnitude;
            return new Color(1f, 1f, 1f, d < 4f ? 0.06f : 0f);
        });
        dotsImage.uvRect = new Rect(0f, 0f, 868f / 12f, 668f / 12f);
        dotsImage.raycastTarget = false;
        // Bolts in the corners.
        foreach (Vector2 b in new[] { new Vector2(-430f, 330f), new Vector2(430f, 330f), new Vector2(-430f, -330f), new Vector2(430f, -330f) })
            Panel(rect, "Bolt", new Color(0.6f, 0.6f, 0.62f), b, new Vector2(12f, 12f)).raycastTarget = false;

        Material amberMat = TextMaterial(dotFont, "VC_Gym_MenuAmber", amber, new Color(1f, 0.4f, 0f, 0.55f), null);
        Material redMat = TextMaterial(dotFont, "VC_Gym_MenuRed", red, new Color(1f, 0.05f, 0f, 0.6f), null);
        Material whiteMat = TextMaterial(dotFont, "VC_Gym_MenuWhite", white, new Color(1f, 0.6f, 0.2f, 0.3f), null);
        TMP_Text Dot(Transform p, string name, string text, float size, Material m, Vector2 pos, Vector2 box)
        {
            TMP_Text t = Label(p, name, text, dotFont, size, Color.white, pos, box);
            t.fontSharedMaterial = m;
            return t;
        }
        Dot(rect, "Home", "HOME 00", 30f, redMat, new Vector2(-300f, 290f), new Vector2(240f, 40f));
        TMP_Text clock = Dot(rect, "Clock", "00:00", 34f, amberMat, new Vector2(0f, 290f), new Vector2(200f, 44f));
        AddTerminalFx(clock.gameObject, VCTerminalFx.Mode.Blink, 1.2f);
        Dot(rect, "Guest", "GUEST 00", 30f, redMat, new Vector2(300f, 290f), new Vector2(240f, 40f));
        Panel(rect, "Rule", new Color(0.5f, 0.08f, 0.07f), new Vector2(0f, 258f), new Vector2(868f, 4f)).raycastTarget = false;
        Panel(rect, "RuleLow", new Color(0.5f, 0.08f, 0.07f), new Vector2(0f, -268f), new Vector2(868f, 4f)).raycastTarget = false;
        TMP_Text footer = Dot(rect, "Footer", "PERIOD 4   POINT + TRIGGER", 24f, amberMat, new Vector2(0f, -300f), new Vector2(800f, 36f));
        footer.characterSpacing = 4f;

        menu = canvasGo.AddComponent<VCHomeMenu>();
        AudioSource hover = IB.AudioChild(canvasGo.transform, "Hover");
        hover.clip = IB.LoadClip("VC_Intro_Tick.wav");
        hover.playOnAwake = false;
        hover.volume = 0.35f;
        hover.spatialBlend = 0.5f;

        GameObject main = Group(rect, "Main");
        TMP_Text title = Dot(main.transform, "Title", "HAWKINS : UPSIDE DOWN", 70f, whiteMat, new Vector2(0f, 180f), new Vector2(840f, 100f));
        title.characterSpacing = 6f;
        title.enableAutoSizing = true;
        title.fontSizeMin = 30f;
        title.fontSizeMax = 70f;
        AddTerminalFx(title.gameObject, VCTerminalFx.Mode.Neon, 7f);
        BoardButton(main.transform, "Start", "START", new Vector2(0f, 15f), hover, 420f);
        BoardButton(main.transform, "Guide", "HOW TO PLAY", new Vector2(0f, -65f), hover, 420f);
        BoardButton(main.transform, "Settings", "SETTINGS", new Vector2(0f, -145f), hover, 420f);
        BoardButton(main.transform, "Quit", "QUIT", new Vector2(0f, -225f), hover, 420f);

        GameObject guide = Group(rect, "GuidePanel");
        Dot(guide.transform, "Heading", "HOW TO PLAY", 48f, whiteMat, new Vector2(0f, 200f), new Vector2(820f, 70f));
        TMP_Text body = Dot(guide.transform, "Body",
            "<color=#FF4030>CONTROLS</color>\nLEFT STICK - WALK    RIGHT STICK - TURN\nTRIGGER - SELECT / USE    GRIP - GRAB\nRAISE LEFT WRIST - WATCH: OBJECTIVE, HEALTH, ITEMS\nTAP WATCH - REREAD THE CASE FILE\n\n" +
            "<color=#FF4030>THE QUEST</color>\nA CURSE IS SPREADING THROUGH HAWKINS.\nFIND THE CREEL HOUSE, FOLLOW THE CLUES\nAND BREAK VECNA'S CURSE.",
            26f, amberMat, new Vector2(0f, 0f), new Vector2(800f, 340f));
        body.lineSpacing = 8f;
        ScrollBody(body, new Vector2(0f, -5f), new Vector2(820f, 320f), new Color(1f, 0.68f, 0.18f));
        BoardButton(guide.transform, "Back", "BACK", new Vector2(0f, -215f), hover, 260f);

        GameObject settings = Group(rect, "SettingsPanel");
        Dot(settings.transform, "Heading", "SETTINGS", 48f, whiteMat, new Vector2(0f, 200f), new Vector2(820f, 70f));
        TMP_Text volume = Dot(settings.transform, "VolumeLabel", "VOLUME", 30f, amberMat, new Vector2(0f, 120f), new Vector2(520f, 54f));
        BoardButton(settings.transform, "VolumeDown", "-", new Vector2(-320f, 120f), hover, 90f);
        BoardButton(settings.transform, "VolumeUp", "+", new Vector2(320f, 120f), hover, 90f);
        BoardButton(settings.transform, "Turn", "", new Vector2(0f, 25f), hover, 560f);
        TMP_Text turn = settings.transform.Find("Turn/Label").GetComponent<TMP_Text>();
        BoardButton(settings.transform, "ReplayIntro", "REPLAY INTRO", new Vector2(0f, -70f), hover, 560f);
        BoardButton(settings.transform, "Back", "BACK", new Vector2(0f, -215f), hover, 260f);
        GameObject chapters = Group(rect, "ChaptersPanel");
        Dot(chapters.transform, "Heading", "SELECT CHAPTER", 40f, whiteMat, new Vector2(0f, 232f), new Vector2(820f, 50f));
        ChapterCards(chapters.transform, dotFont, 22f, new Color(1f, 0.68f, 0.18f), Color.white, new Color(1f, 0.6f, 0.15f, 0.7f), new Color(1f, 0.95f, 0.55f), new Color(1f, 0.25f, 0.1f), hover);
        BoardButton(chapters.transform, "Back", "BACK", new Vector2(0f, -238f), hover, 260f);
        foreach (GameObject panel in new[] { main, guide, settings, chapters }) panel.AddComponent<CanvasGroup>();

        AudioSource click = IB.AudioChild(canvasGo.transform, "Click");
        click.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickClipPath);
        click.playOnAwake = false;
        click.spatialBlend = 0.5f;

        var so = new SerializedObject(menu);
        so.FindProperty("mainPanel").objectReferenceValue = main;
        so.FindProperty("guidePanel").objectReferenceValue = guide;
        so.FindProperty("settingsPanel").objectReferenceValue = settings;
        so.FindProperty("chaptersPanel").objectReferenceValue = chapters;
        so.FindProperty("volumeLabel").objectReferenceValue = volume;
        so.FindProperty("turnLabel").objectReferenceValue = turn;
        so.FindProperty("clickSource").objectReferenceValue = click;
        so.FindProperty("stutterSwitch").boolValue = true;
        so.FindProperty("dimColour").stringValue = "#5A3A10";
        so.ApplyModifiedPropertiesWithoutUndo();
        return group;
    }

    /// <summary>A scoreboard-style button: amber dot lettering in a dark cell with a thin amber frame; red and brighter on hover.</summary>
    static void BoardButton(Transform parent, string name, string text, Vector2 position, AudioSource hover, float width)
    {
        const float h = 66f;
        var amber = new Color(1f, 0.68f, 0.18f);
        Image fill = Panel(parent, name, new Color(1f, 0.25f, 0.1f, 0.05f), position, new Vector2(width, h));
        var button = fill.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        var edges = new List<Object>
        {
            Panel(fill.transform, "EdgeTop", Color.white, new Vector2(0f, h * 0.5f - 1.5f), new Vector2(width, 3f)),
            Panel(fill.transform, "EdgeBottom", Color.white, new Vector2(0f, -h * 0.5f + 1.5f), new Vector2(width, 3f)),
            Panel(fill.transform, "EdgeLeft", Color.white, new Vector2(-width * 0.5f + 1.5f, 0f), new Vector2(3f, h)),
            Panel(fill.transform, "EdgeRight", Color.white, new Vector2(width * 0.5f - 1.5f, 0f), new Vector2(3f, h)),
        };
        foreach (Object e in edges) ((Image)e).raycastTarget = false;
        TMP_Text label = Label(fill.transform, "Label", text, dotFont, 36f, amber, Vector2.zero, new Vector2(width, h));
        label.characterSpacing = 6f;
        TMP_Text marker = Label(fill.transform, "Marker", ">", dotFont, 36f, new Color(1f, 0.3f, 0.2f), new Vector2(-width * 0.5f - 28f, 0f), new Vector2(30f, h));
        marker.gameObject.SetActive(false);

        var fx = fill.gameObject.AddComponent<VCMenuButtonFx>();
        var so = new SerializedObject(fx);
        so.FindProperty("fill").objectReferenceValue = fill;
        SetArray(so.FindProperty("edges"), edges);
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("marker").objectReferenceValue = marker.gameObject;
        so.FindProperty("hoverSource").objectReferenceValue = hover;
        so.FindProperty("fillColour").colorValue = new Color(1f, 0.25f, 0.1f, 1f);
        so.FindProperty("labelIdle").colorValue = amber;
        so.FindProperty("labelHover").colorValue = Color.white;
        so.FindProperty("edgeIdle").colorValue = new Color(1f, 0.6f, 0.15f, 0.7f);
        so.FindProperty("edgeHover").colorValue = new Color(1f, 0.3f, 0.2f, 1f);
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
