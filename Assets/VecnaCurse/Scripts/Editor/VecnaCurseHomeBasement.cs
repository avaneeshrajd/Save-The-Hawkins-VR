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
/// Milestone 12b: the Home scene's basement game table. A wood-panelled 1980s basement at night:
/// a tabletop fantasy game laid out under a hanging lamp (map, miniatures, dice, a game master screen,
/// character sheets), string lights, walkie-talkies, a sofa, an old TV, stairs up to a lit doorway,
/// and the Upside Down creeping in through a cracked corner. The menu is a page from a campaign notebook.
/// Everything is original: no real game names, logos or artwork.
/// </summary>
public static partial class VecnaCurseHomeBuilder
{
    // Room: x -3.5..3.5, z -2.5..4.5, ceiling 2.4. The player stands at (0, 0, 0.2) facing the table (+Z).
    const float BHalf = 3.5f, BBack = 4.5f, BFront = -2.5f, BTop = 2.4f;
    static readonly Vector3 TableCentre = new Vector3(0f, 0f, 2.45f);
    const float TableTop = 0.745f;
    static Mesh sphereMesh, icosahedron;

    static Material BLit(string name, Color colour) => RK.ColourMaterial("VC_Base_" + name, colour, RK.SimpleLit, MaterialFolder);
    static Material BGlow(string name, Color colour) => RK.ColourMaterial("VC_Base_" + name, colour, RK.Unlit, MaterialFolder);

    static Material BTex(string name, Texture2D texture, Color tint, Vector2 tiling = default)
    {
        Material m = BLit(name, tint);
        m.SetTexture("_BaseMap", texture);
        m.SetTextureScale("_BaseMap", tiling == default ? Vector2.one : tiling);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Transform BuildBasement(Camera camera)
    {
        var root = new GameObject("VC_HomeBasement").transform;
        sphereMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        icosahedron = Icosahedron();
        var lights = new List<Renderer>();
        var flickers = new List<Behaviour>();

        parts = new Dictionary<Material, List<CombineInstance>>();
        BasementShell();
        BasementFurniture();
        GameTable();
        RK.WriteCombined(RK.Group(root, "Shell"), parts, MeshFolder, "VC_Base_");
        RK.AddBox(root, "FloorCollider", new Vector3(0f, -0.05f, 1f), Quaternion.identity, new Vector3(7f, 0.1f, 7f));

        HangingLamp(root, lights, flickers);
        BasementStringLights(root, lights, flickers);
        BasementWindows(root, camera);
        BasementTv(root, lights, flickers);
        Walkies(root, lights);
        CornerRift(root);

        Transform dust = RK.Group(root, "Dust");
        dust.localPosition = new Vector3(0f, -1f, 0.5f);
        IB.AddSpores(dust);
        var spores = dust.GetComponentInChildren<ParticleSystem>();
        ParticleSystem.ShapeModule shape = spores.shape;
        shape.scale = new Vector3(6.5f, 2.2f, 6.5f);
        ParticleSystem.EmissionModule emission = spores.emission;
        emission.rateOverTime = 9f;

        AudioSource room = IB.AudioChild(root, "RoomTone");
        room.clip = IB.LoadClip("VC_Intro_Drone.wav");
        room.loop = true;
        room.playOnAwake = true;
        room.volume = 0.1f;
        AudioSource effect = IB.AudioChild(root, "LightsOutAudio");
        effect.playOnAwake = false;

        CanvasGroup menuGroup = BuildNotebookMenu(root, out VCHomeMenu menu);
        var lightsOut = root.gameObject.AddComponent<VCLightsOut>();
        var so = new SerializedObject(lightsOut);
        SetArray(so.FindProperty("lights"), lights.Cast<Object>().ToList());
        SetArray(so.FindProperty("stopDuring"), flickers.Cast<Object>().ToList());
        so.FindProperty("menu").objectReferenceValue = menuGroup;
        so.FindProperty("source").objectReferenceValue = effect;
        SetArray(so.FindProperty("clips"), new List<Object> { IB.LoadClip("VC_Intro_Crackle.wav"), IB.LoadClip("VC_Intro_Snap.wav") });
        so.ApplyModifiedPropertiesWithoutUndo();
        var mso = new SerializedObject(menu);
        mso.FindProperty("startEffect").objectReferenceValue = lightsOut;
        mso.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    // ---------- Shell ----------

    static void BasementShell()
    {
        Material wood = BTex("WoodPanel", MakeTexture("VC_Home_WoodPanel", 128, 256, (x, y) =>
        {
            int plank = x / 32;
            float tone = 0.82f + 0.18f * Mathf.PerlinNoise(plank * 3.1f, 0.5f);
            float grain = 0.8f + 0.2f * Mathf.PerlinNoise(x * 0.35f, y * 0.015f + plank * 7f) + 0.06f * Mathf.Sin(y * 0.2f + x * 0.9f);
            float groove = (x % 32) < 2 ? 0.35f : 1f;
            return new Color(0.46f, 0.29f, 0.16f) * tone * grain * groove;
        }), Color.white);
        Material carpet = BTex("Carpet", MakeTexture("VC_Home_Carpet", 128, 128, (x, y) =>
        {
            float n = Mathf.PerlinNoise(x * 0.9f, y * 0.9f) * 0.5f + Mathf.PerlinNoise(x * 0.11f, y * 0.11f) * 0.5f;
            return new Color(0.42f, 0.26f, 0.13f) * (0.7f + 0.5f * n);
        }), Color.white);
        Material trim = BLit("Trim", new Color(0.2f, 0.12f, 0.07f));
        Material board = BLit("CeilingBoard", new Color(0.3f, 0.24f, 0.18f));
        Material joist = BLit("Joist", new Color(0.36f, 0.27f, 0.17f));
        Material copper = BLit("Copper", new Color(0.5f, 0.3f, 0.18f));
        Material concrete = BLit("Concrete", new Color(0.3f, 0.3f, 0.29f));

        for (float x = -3f; x <= 3f; x += 1f)
            for (float z = -2f; z <= 4f; z += 1f)
                Box(carpet, new Vector3(x, -0.05f, z), new Vector3(1f, 0.1f, 1f));
        // Walls in 1 m panels; the left wall has two small high windows (z 1 and 3).
        for (float x = -3f; x <= 3f; x += 1f)
        {
            Box(wood, new Vector3(x, BTop * 0.5f, BBack + 0.05f), new Vector3(1f, BTop, 0.1f));
            Box(wood, new Vector3(x, BTop * 0.5f, BFront - 0.05f), new Vector3(1f, BTop, 0.1f));
        }
        for (float z = -2f; z <= 4f; z += 1f)
        {
            Box(wood, new Vector3(BHalf + 0.05f, BTop * 0.5f, z), new Vector3(0.1f, BTop, 1f));
            if (Mathf.Approximately(z, 1f) || Mathf.Approximately(z, 3f))
            {
                // Concrete window well: wall below and above, sides around a 0.6 m x 0.4 m opening.
                Box(wood, new Vector3(-BHalf - 0.05f, 0.925f, z), new Vector3(0.1f, 1.85f, 1f));
                Box(concrete, new Vector3(-BHalf - 0.05f, 2.325f, z), new Vector3(0.1f, 0.15f, 1f));
                Box(concrete, new Vector3(-BHalf - 0.05f, 2.05f, z - 0.4f), new Vector3(0.1f, 0.4f, 0.2f));
                Box(concrete, new Vector3(-BHalf - 0.05f, 2.05f, z + 0.4f), new Vector3(0.1f, 0.4f, 0.2f));
                Box(trim, new Vector3(-BHalf + 0.02f, 1.84f, z), new Vector3(0.08f, 0.03f, 0.66f));
            }
            else Box(wood, new Vector3(-BHalf - 0.05f, BTop * 0.5f, z), new Vector3(0.1f, BTop, 1f));
        }
        // Baseboards and a chair rail.
        Span(trim, new Vector3(-BHalf, 0f, BBack - 0.02f), new Vector3(BHalf, 0.1f, BBack));
        Span(trim, new Vector3(-BHalf, 0f, BFront), new Vector3(-BHalf + 0.02f, 0.1f, BBack));
        Span(trim, new Vector3(BHalf - 0.02f, 0f, BFront), new Vector3(BHalf, 0.1f, BBack));
        Span(trim, new Vector3(-BHalf, 0.9f, BBack - 0.025f), new Vector3(BHalf, 0.94f, BBack));
        // Ceiling boards, joists across the room and a copper pipe.
        Span(board, new Vector3(-BHalf, BTop, BFront), new Vector3(BHalf, BTop + 0.05f, BBack));
        for (float x = -3.2f; x <= 3.2f; x += 0.6f)
            Span(joist, new Vector3(x - 0.03f, BTop - 0.18f, BFront), new Vector3(x + 0.03f, BTop, BBack));
        Cyl(copper, new Vector3(-2f, BTop - 0.24f, 1f), 0.05f, BBack - BFront, AlongZ);
        Cyl(copper, new Vector3(-1.85f, BTop - 0.24f, 1f), 0.035f, BBack - BFront, AlongZ);

        // Stairs up along the back wall, rising to the right, with side stringer and handrail.
        Material step = BLit("StairWood", new Color(0.4f, 0.28f, 0.17f));
        const float run = 0.24f, rise = 0.218f, x0 = 0.75f;
        for (int i = 0; i < 11; i++)
        {
            float x = x0 + i * run + run * 0.5f;
            Box(step, new Vector3(x, (i + 1) * rise - 0.02f, 4.02f), new Vector3(run + 0.02f, 0.04f, 0.9f));
            Box(trim, new Vector3(x, (i + 1) * rise * 0.5f, 3.56f), new Vector3(run, (i + 1) * rise, 0.04f));
        }
        float slope = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
        float railLength = 11 * run / Mathf.Cos(slope * Mathf.Deg2Rad);
        Box(trim, new Vector3(x0 + 5.5f * run, 0.9f + 5.5f * rise, 3.52f), new Vector3(railLength, 0.05f, 0.05f), new Vector3(0f, 0f, slope));
        for (int i = 0; i <= 10; i += 5)
            Box(trim, new Vector3(x0 + i * run + 0.1f, (i * rise + 0.9f) * 0.5f + 0.2f, 3.52f), new Vector3(0.05f, i * rise + 0.5f, 0.05f));
    }

    static void BasementFurniture()
    {
        var rng = new System.Random(1984);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        Material frame = BLit("ShelfWood", new Color(0.32f, 0.22f, 0.13f));
        Material plaid = BTex("Plaid", MakeTexture("VC_Home_Plaid", 64, 64, (x, y) =>
        {
            Color c = new Color(0.4f, 0.22f, 0.12f);
            if ((x / 8) % 4 == 0) c = Color.Lerp(c, new Color(0.25f, 0.32f, 0.18f), 0.6f);
            if ((y / 8) % 4 == 0) c = Color.Lerp(c, new Color(0.25f, 0.32f, 0.18f), 0.6f);
            if (x % 16 == 3 || y % 16 == 3) c = Color.Lerp(c, new Color(0.8f, 0.72f, 0.5f), 0.5f);
            return c;
        }), Color.white, new Vector2(2f, 2f));

        // Shelf unit on the back wall with game boxes, books and clutter.
        Span(frame, new Vector3(-3.35f, 0f, 4.15f), new Vector3(-3.3f, 2f, 4.48f));
        Span(frame, new Vector3(-0.75f, 0f, 4.15f), new Vector3(-0.7f, 2f, 4.48f));
        Color[] palette = { new Color(0.55f, 0.12f, 0.1f), new Color(0.15f, 0.25f, 0.5f), new Color(0.2f, 0.4f, 0.2f), new Color(0.6f, 0.45f, 0.1f), new Color(0.35f, 0.15f, 0.4f), new Color(0.75f, 0.72f, 0.65f) };
        Material[] boxes = palette.Select((c, i) => BLit("GameBox" + i, c)).ToArray();
        foreach (float y in new[] { 0.35f, 0.85f, 1.35f, 1.85f })
        {
            Span(frame, new Vector3(-3.3f, y - 0.03f, 4.15f), new Vector3(-0.75f, y, 4.48f));
            float x = -3.25f;
            while (x < -0.85f)
            {
                if (rng.NextDouble() < 0.45)
                {
                    // A stack of flat game boxes.
                    float w = R(0.3f, 0.45f);
                    if (x + w > -0.8f) break;
                    float yy = y;
                    int count = rng.Next(1, 4);
                    for (int k = 0; k < count; k++)
                    {
                        float h = R(0.05f, 0.09f);
                        Box(boxes[rng.Next(boxes.Length)], new Vector3(x + w * 0.5f + R(-0.01f, 0.01f), yy + h * 0.5f, 4.32f), new Vector3(w, h, R(0.24f, 0.3f)), new Vector3(0f, R(-3f, 3f), 0f));
                        yy += h;
                    }
                    x += w + 0.03f;
                }
                else
                {
                    // A row of books.
                    int count = rng.Next(3, 8);
                    for (int k = 0; k < count && x < -0.9f; k++)
                    {
                        float w = R(0.03f, 0.06f), h = R(0.2f, 0.28f);
                        Box(boxes[rng.Next(boxes.Length)], new Vector3(x + w * 0.5f, y + h * 0.5f, 4.35f), new Vector3(w, h, 0.18f));
                        x += w + 0.004f;
                    }
                    x += 0.05f;
                }
            }
        }

        // Plaid sofa against the left wall, under the windows.
        Material sofaFrame = BLit("SofaFrame", new Color(0.22f, 0.13f, 0.08f));
        Box(plaid, new Vector3(-3.05f, 0.3f, 2f), new Vector3(0.85f, 0.25f, 2.1f));
        Box(plaid, new Vector3(-3.38f, 0.65f, 2f), new Vector3(0.22f, 0.65f, 2.1f));
        foreach (float z in new[] { 0.9f, 3.1f }) Box(plaid, new Vector3(-3.05f, 0.45f, z), new Vector3(0.85f, 0.4f, 0.2f));
        foreach (float z in new[] { 1.45f, 2.55f }) Box(plaid, new Vector3(-2.98f, 0.5f, z), new Vector3(0.7f, 0.13f, 1.02f), new Vector3(0f, 0f, -3f));
        Box(sofaFrame, new Vector3(-3.05f, 0.09f, 2f), new Vector3(0.88f, 0.18f, 2.42f));
        Box(BLit("Pillow", new Color(0.6f, 0.5f, 0.3f)), new Vector3(-3.15f, 0.7f, 1.2f), new Vector3(0.12f, 0.35f, 0.35f), new Vector3(0f, 10f, -15f));

        // Oval rug under the table.
        BoxCylinder(BLit("Rug", new Color(0.4f, 0.12f, 0.1f)), Matrix4x4.TRS(TableCentre + Vector3.up * 0.004f, Quaternion.identity, new Vector3(1.6f, 0.004f, 1.25f)));
        BoxCylinder(BLit("RugBand", new Color(0.65f, 0.5f, 0.25f)), Matrix4x4.TRS(TableCentre + Vector3.up * 0.002f, Quaternion.identity, new Vector3(1.7f, 0.004f, 1.35f)));

        // Water heater and cardboard boxes in the corners.
        Cyl(BLit("Heater", new Color(0.55f, 0.55f, 0.5f)), new Vector3(-3f, 0.8f, -2f), 0.55f, 1.6f, Quaternion.identity);
        Cyl(BLit("Copper", new Color(0.5f, 0.3f, 0.18f)), new Vector3(-3f, 1.95f, -2f), 0.05f, 0.75f, Quaternion.identity);
        Material cardboard = BLit("Cardboard", new Color(0.5f, 0.38f, 0.22f));
        foreach (Vector4 b in new[] { new Vector4(2.9f, -1.8f, 0.5f, 10f), new Vector4(2.6f, -1.2f, 0.45f, -15f), new Vector4(2.95f, -1.75f, 0.4f, 30f), new Vector4(1.4f, 4.1f, 0.4f, 5f) })
            Box(cardboard, new Vector3(b.x, b.z * 0.5f + (Mathf.Approximately(b.w, 30f) ? 0.5f : 0f), b.y), Vector3.one * b.z, new Vector3(0f, b.w, 0f));

        // Wooden chairs on three sides of the table; the near side is left open for the player.
        WoodChair(TableCentre + new Vector3(0f, 0f, 0.75f), 180f);
        WoodChair(TableCentre + new Vector3(-1.05f, 0f, 0.05f), 95f);
        WoodChair(TableCentre + new Vector3(1.1f, 0f, -0.05f), -80f);
    }

    static void WoodChair(Vector3 position, float yaw)
    {
        Material wood = BLit("ChairWood", new Color(0.38f, 0.25f, 0.14f));
        Matrix4x4 place = Matrix4x4.TRS(position, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
        void Part(Vector3 c, Vector3 s) => BoxM(wood, place * Matrix4x4.TRS(c, Quaternion.identity, s));
        Part(new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.04f, 0.42f));
        foreach (float x in new[] { -0.18f, 0.18f })
            foreach (float z in new[] { -0.18f, 0.18f })
                Part(new Vector3(x, 0.22f, z), new Vector3(0.035f, 0.45f, 0.035f));
        foreach (float x in new[] { -0.18f, 0.18f }) Part(new Vector3(x, 0.72f, 0.19f), new Vector3(0.035f, 0.55f, 0.035f));
        for (int k = 0; k < 3; k++) Part(new Vector3(0f, 0.62f + k * 0.13f, 0.19f), new Vector3(0.36f, 0.05f, 0.02f));
    }

    // ---------- The game table ----------

    static void GameTable()
    {
        var rng = new System.Random(1983);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        Vector3 c = TableCentre;
        Material wood = BLit("TableWood", new Color(0.36f, 0.22f, 0.12f));
        Span(wood, c + new Vector3(-0.8f, TableTop - 0.04f, -0.5f), c + new Vector3(0.8f, TableTop, 0.5f));
        Span(wood, c + new Vector3(-0.75f, TableTop - 0.13f, -0.45f), c + new Vector3(0.75f, TableTop - 0.04f, 0.45f));
        foreach (float x in new[] { -0.72f, 0.72f })
            foreach (float z in new[] { -0.42f, 0.42f })
                Box(wood, c + new Vector3(x, (TableTop - 0.04f) * 0.5f, z), new Vector3(0.06f, TableTop - 0.04f, 0.06f));

        // Hand-drawn dungeon map on parchment.
        // Trilinear + anisotropic filtering so the thin ink lines do not shimmer at a grazing angle in the headset.
        Texture2D mapTexture = MapTexture();
        var mapImporter = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(mapTexture));
        mapImporter.mipmapEnabled = true;
        mapImporter.filterMode = FilterMode.Trilinear;
        mapImporter.anisoLevel = 8;
        mapImporter.SaveAndReimport();
        Material map = BTex("Map", AssetDatabase.LoadAssetAtPath<Texture2D>(mapImporter.assetPath), Color.white);
        Box(map, c + new Vector3(0f, TableTop + 0.004f, -0.02f), new Vector3(0.95f, 0.004f, 0.62f));

        // Game master screen: three standing card panels on the far side.
        Material screen = BTex("GmScreen", MakeTexture("VC_Home_GmScreen", 64, 64, (x, y) =>
        {
            float border = (x < 3 || x > 60 || y < 3 || y > 60) ? 0.6f : 1f;
            float art = 0.75f + 0.25f * Mathf.PerlinNoise(x * 0.12f, y * 0.12f);
            return new Color(0.45f, 0.1f, 0.08f) * art * border + (Mathf.Abs(x - 32) + Mathf.Abs(y - 36) < 10 ? new Color(0.25f, 0.2f, 0.05f) : Color.clear);
        }), Color.white);
        Box(screen, c + new Vector3(-0.32f, TableTop + 0.13f, 0.3f), new Vector3(0.3f, 0.26f, 0.008f), new Vector3(0f, -28f, 0f));
        Box(screen, c + new Vector3(0f, TableTop + 0.13f, 0.36f), new Vector3(0.32f, 0.26f, 0.008f));
        Box(screen, c + new Vector3(0.32f, TableTop + 0.13f, 0.3f), new Vector3(0.3f, 0.26f, 0.008f), new Vector3(0f, 28f, 0f));

        // Rule books behind the screen.
        Color[] covers = { new Color(0.5f, 0.1f, 0.08f), new Color(0.12f, 0.2f, 0.45f), new Color(0.15f, 0.35f, 0.15f) };
        for (int i = 0; i < 3; i++)
            Box(BLit("Book" + i, covers[i]), c + new Vector3(0.6f, TableTop + 0.015f + i * 0.026f, 0.32f), new Vector3(0.22f, 0.025f, 0.28f), new Vector3(0f, R(-12f, 12f), 0f));

        // Character sheets with pencils, soda cans and a bowl of chips at the seats.
        Material sheet = BTex("Sheet", LinedPaper(), Color.white);
        Material pencil = BLit("Pencil", new Color(0.85f, 0.65f, 0.1f));
        Material[] cans = { BLit("CanRed", new Color(0.6f, 0.08f, 0.06f)), BLit("CanBlue", new Color(0.1f, 0.2f, 0.55f)), BLit("CanGreen", new Color(0.15f, 0.45f, 0.2f)) };
        Vector3[] seats = { new Vector3(-0.55f, 0f, -0.1f), new Vector3(0.55f, 0f, -0.15f), new Vector3(-0.35f, 0f, -0.38f) };
        for (int i = 0; i < seats.Length; i++)
        {
            Vector3 p = c + seats[i] + Vector3.up * (TableTop + 0.003f);
            float yaw = R(-25f, 25f);
            Box(sheet, p, new Vector3(0.21f, 0.002f, 0.28f), new Vector3(0f, yaw, 0f));
            Box(pencil, p + new Vector3(0.08f, 0.006f, 0f), new Vector3(0.008f, 0.008f, 0.17f), new Vector3(0f, yaw + 20f, 0f));
            Cyl(cans[i], p + new Vector3(i == 1 ? 0.2f : -0.18f, 0.06f, 0.1f), 0.066f, 0.12f, Quaternion.identity);
        }
        Cyl(BLit("Bowl", new Color(0.6f, 0.58f, 0.5f)), c + new Vector3(0.62f, TableTop + 0.03f, -0.33f), 0.24f, 0.06f, Quaternion.identity);
        for (int i = 0; i < 10; i++)
            Box(BLit("Chip", new Color(0.8f, 0.62f, 0.25f)), c + new Vector3(0.62f + R(-0.07f, 0.07f), TableTop + 0.065f, -0.33f + R(-0.07f, 0.07f)), new Vector3(0.04f, 0.004f, 0.035f), new Vector3(R(-30f, 30f), R(0f, 360f), R(-30f, 30f)));

        // Dice: a handful of twenty-sided and six-sided dice.
        Color[] diceColours = { new Color(0.8f, 0.1f, 0.1f), new Color(0.1f, 0.5f, 0.2f), new Color(0.15f, 0.2f, 0.7f), new Color(0.9f, 0.85f, 0.75f), new Color(0.5f, 0.1f, 0.6f) };
        for (int i = 0; i < 7; i++)
        {
            Material die = BLit("Die" + (i % diceColours.Length), diceColours[i % diceColours.Length]);
            Vector3 p = c + new Vector3(R(-0.45f, 0.45f), TableTop + 0.016f, R(-0.42f, -0.25f));
            Add(die, icosahedron, Matrix4x4.TRS(p, Quaternion.Euler(R(0f, 360f), R(0f, 360f), R(0f, 360f)), Vector3.one * 0.017f));
        }
        for (int i = 0; i < 4; i++)
            Box(BLit("Die" + (i + 1), diceColours[i + 1]), c + new Vector3(R(-0.4f, 0.4f), TableTop + 0.008f, R(-0.45f, -0.3f)), Vector3.one * 0.016f, new Vector3(0f, R(0f, 90f), 0f));

        // Painted miniatures on the map: heroes on round bases, and one large monster.
        Material baseMat = BLit("MiniBase", new Color(0.08f, 0.08f, 0.08f));
        Material skin = BLit("MiniSkin", new Color(0.75f, 0.6f, 0.48f));
        Material metal = BLit("MiniMetal", new Color(0.6f, 0.62f, 0.65f));
        Color[] cloaks = { new Color(0.15f, 0.3f, 0.6f), new Color(0.2f, 0.5f, 0.2f), new Color(0.6f, 0.15f, 0.1f), new Color(0.5f, 0.4f, 0.15f), new Color(0.4f, 0.2f, 0.5f) };
        for (int i = 0; i < 5; i++)
        {
            Vector3 p = c + new Vector3(-0.3f + i * 0.09f + R(-0.02f, 0.02f), TableTop + 0.004f, -0.05f + R(-0.08f, 0.08f));
            Cyl(baseMat, p + Vector3.up * 0.003f, 0.032f, 0.006f, Quaternion.identity);
            Cyl(BLit("MiniCloak" + i, cloaks[i]), p + Vector3.up * 0.03f, 0.022f, 0.045f, Quaternion.identity);
            Add(skin, sphereMesh, Matrix4x4.TRS(p + Vector3.up * 0.062f, Quaternion.identity, Vector3.one * 0.016f));
            if (i % 2 == 0) Box(metal, p + new Vector3(0.014f, 0.05f, 0f), new Vector3(0.004f, 0.06f, 0.004f), new Vector3(0f, 0f, -15f));
        }
        Vector3 m = c + new Vector3(0.15f, TableTop + 0.004f, 0.12f);
        Material monster = BLit("MiniMonster", new Color(0.35f, 0.08f, 0.06f));
        Cyl(baseMat, m + Vector3.up * 0.003f, 0.07f, 0.006f, Quaternion.identity);
        Add(monster, sphereMesh, Matrix4x4.TRS(m + new Vector3(0f, 0.045f, 0f), Quaternion.identity, new Vector3(0.06f, 0.07f, 0.055f)));
        Add(monster, sphereMesh, Matrix4x4.TRS(m + new Vector3(0f, 0.09f, -0.015f), Quaternion.identity, new Vector3(0.035f, 0.035f, 0.04f)));
        foreach (float s in new[] { -1f, 1f })
        {
            Box(monster, m + new Vector3(s * 0.035f, 0.07f, 0.01f), new Vector3(0.05f, 0.008f, 0.03f), new Vector3(0f, 0f, s * 35f));
            Box(metal, m + new Vector3(s * 0.012f, 0.11f, -0.01f), new Vector3(0.004f, 0.02f, 0.004f), new Vector3(0f, 0f, s * -20f));
        }
    }

    /// <summary>Parchment map: faint grid, hand-inked rooms joined by corridors, a river and a red X.</summary>
    static Texture2D MapTexture()
    {
        const int size = 256;
        var ink = new bool[size, size];
        var floor = new bool[size, size];
        var rng = new System.Random(7);
        var rooms = new List<RectInt>();
        for (int i = 0; i < 9; i++)
        {
            var r = new RectInt(rng.Next(14, 190), rng.Next(14, 190), rng.Next(26, 56), rng.Next(22, 48));
            rooms.Add(r);
        }
        void Fill(RectInt r)
        {
            for (int x = Mathf.Max(0, r.xMin); x < Mathf.Min(size, r.xMax); x++)
                for (int y = Mathf.Max(0, r.yMin); y < Mathf.Min(size, r.yMax); y++)
                    floor[x, y] = true;
        }
        foreach (RectInt r in rooms) Fill(r);
        for (int i = 1; i < rooms.Count; i++)
        {
            Vector2Int a = Vector2Int.RoundToInt(rooms[i - 1].center), b = Vector2Int.RoundToInt(rooms[i].center);
            Fill(new RectInt(Mathf.Min(a.x, b.x), a.y - 4, Mathf.Abs(a.x - b.x) + 8, 8));
            Fill(new RectInt(b.x - 4, Mathf.Min(a.y, b.y), 8, Mathf.Abs(a.y - b.y) + 8));
        }
        for (int x = 1; x < size - 1; x++)
            for (int y = 1; y < size - 1; y++)
                if (floor[x, y] && (!floor[x - 1, y] || !floor[x + 1, y] || !floor[x, y - 1] || !floor[x, y + 1])) ink[x, y] = true;
        Vector2Int target = Vector2Int.RoundToInt(rooms[rooms.Count - 1].center);
        return MakeTexture("VC_Home_Map", size, size, (x, y) =>
        {
            float n = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.6f + Mathf.PerlinNoise(x * 0.3f, y * 0.3f) * 0.4f;
            Color c = new Color(0.8f, 0.71f, 0.52f) * (0.82f + 0.22f * n);
            if (x % 16 == 0 || y % 16 == 0) c *= 0.93f;
            if (floor[x, y]) c = Color.Lerp(c, new Color(0.9f, 0.84f, 0.68f), 0.5f);
            float river = Mathf.Abs(y - (60f + 30f * Mathf.Sin(x * 0.04f)));
            if (river < 3f && !floor[x, y]) c = Color.Lerp(c, new Color(0.25f, 0.4f, 0.55f), 0.7f);
            if (ink[x, y]) c = new Color(0.22f, 0.14f, 0.08f);
            int dx = x - target.x, dy = y - target.y;
            if (Mathf.Abs(dx) < 7 && Mathf.Abs(dy) < 7 && (Mathf.Abs(dx - dy) < 2 || Mathf.Abs(dx + dy) < 2)) c = new Color(0.7f, 0.08f, 0.05f);
            if (x < 3 || y < 3 || x > size - 4 || y > size - 4) c *= 0.6f;
            return c;
        });
    }

    /// <summary>Notebook paper: blue rules, a red margin and punched holes down the left.</summary>
    static Texture2D LinedPaper() => MakeTexture("VC_Home_LinedPaper", 256, 320, (x, y) =>
    {
        Color c = new Color(0.94f, 0.92f, 0.85f) * (0.96f + 0.04f * Mathf.PerlinNoise(x * 0.08f, y * 0.08f));
        if (y < 280 && y % 16 == 0) c = Color.Lerp(c, new Color(0.45f, 0.6f, 0.85f), 0.6f);
        if (x == 40 || x == 41) c = Color.Lerp(c, new Color(0.85f, 0.3f, 0.3f), 0.7f);
        for (int k = 0; k < 3; k++)
            if (new Vector2(x - 16, y - (60 + k * 100)).magnitude < 7f) c = new Color(0.12f, 0.1f, 0.09f, 1f);
        return c;
    }, false);

    /// <summary>Unit icosahedron (radius 1), flat-shaded, for twenty-sided dice.</summary>
    static Mesh Icosahedron()
    {
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        Vector3[] p =
        {
            new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t),
            new(0, -1, -t), new(0, 1, -t), new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1),
        };
        int[] f =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
        };
        var v = new Vector3[f.Length];
        var tris = new int[f.Length];
        for (int i = 0; i < f.Length; i++) { v[i] = p[f[i]].normalized; tris[i] = i; }
        var mesh = new Mesh { vertices = v, triangles = tris, name = "VC_Icosahedron" };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // ---------- Lights and effects ----------

    static void HangingLamp(Transform root, List<Renderer> lights, List<Behaviour> flickers)
    {
        Transform lamp = RK.Group(root, "VC_Base_Lamp");
        lamp.localPosition = TableCentre + Vector3.up * 1.65f;
        Material cord = BLit("Cord", new Color(0.05f, 0.05f, 0.05f));
        Material shade = BLit("LampShade", new Color(0.2f, 0.35f, 0.22f));
        Piece(lamp, "Cord", cube, new Vector3(0f, (BTop - 1.65f) * 0.5f, 0f), Quaternion.identity, new Vector3(0.012f, BTop - 1.65f, 0.012f), cord);
        Piece(lamp, "Shade", cylinder, new Vector3(0f, 0.02f, 0f), Quaternion.identity, new Vector3(0.22f, 0.08f, 0.22f), shade);
        Piece(lamp, "ShadeTop", cylinder, new Vector3(0f, 0.11f, 0f), Quaternion.identity, new Vector3(0.08f, 0.03f, 0.08f), shade);
        var glows = new List<Renderer>
        {
            Piece(lamp, "Bulb", sphereMesh, new Vector3(0f, -0.06f, 0f), Quaternion.identity, Vector3.one * 0.09f, BGlow("Bulb", new Color(1f, 0.85f, 0.55f))),
            RK.AddPool(root, "TablePool", TableCentre + Vector3.up * (TableTop + 0.03f), 2.2f, RK.PoolMaterial("VC_Base_TablePool", new Color(0.42f, 0.3f, 0.16f))),
            RK.AddPool(root, "FloorPool", TableCentre + Vector3.up * 0.012f, 4.5f, RK.PoolMaterial("VC_Base_FloorPool", new Color(0.2f, 0.13f, 0.07f))),
        };
        RK.AddFlicker(lamp.gameObject, glows, EmissiveFlicker.Pattern.Flicker, 0.55f);
        var f = lamp.GetComponent<EmissiveFlicker>();
        var so = new SerializedObject(f);
        so.FindProperty("steadySeconds").vector2Value = new Vector2(6f, 15f);
        so.ApplyModifiedPropertiesWithoutUndo();
        lights.AddRange(glows);
        flickers.Add(f);
    }

    static void BasementStringLights(Transform root, List<Renderer> lights, List<Behaviour> flickers)
    {
        Transform group = RK.Group(root, "VC_Base_StringLights");
        Color[] colours = { new Color(1f, 0.15f, 0.1f), new Color(0.2f, 1f, 0.3f), new Color(0.25f, 0.45f, 1f), new Color(1f, 0.85f, 0.2f), new Color(1f, 0.45f, 0.1f) };
        Material[] mats = colours.Select((c, i) => BGlow("StringBulb" + i, c * 1.3f)).ToArray();
        Material wire = BLit("Wire", new Color(0.05f, 0.08f, 0.05f));
        var even = new List<Renderer>();
        var odd = new List<Renderer>();
        int n = 0;
        void Run(Vector3 a, Vector3 b, int count)
        {
            Vector3 prev = a;
            for (int i = 0; i <= count; i++)
            {
                float t = i / (float)count;
                Vector3 p = Vector3.Lerp(a, b, t) + Vector3.down * 0.07f * Mathf.Abs(Mathf.Sin(t * count * Mathf.PI / 3f));
                if (i > 0)
                    Piece(group, "Wire", cube, (prev + p) * 0.5f, Quaternion.LookRotation(p - prev), new Vector3(0.006f, 0.006f, Vector3.Distance(prev, p)), wire);
                Renderer r = Piece(group, "Bulb", sphereMesh, p + Vector3.down * 0.025f, Quaternion.identity, new Vector3(0.035f, 0.05f, 0.035f), mats[n % mats.Length]);
                (n % 2 == 0 ? even : odd).Add(r);
                n++;
                prev = p;
            }
        }
        float y = BTop - 0.06f;
        Run(new Vector3(-BHalf + 0.08f, y, BFront + 0.4f), new Vector3(-BHalf + 0.08f, y, BBack - 0.1f), 18);
        Run(new Vector3(-BHalf + 0.1f, y, BBack - 0.08f), new Vector3(0.6f, y, BBack - 0.08f), 12);
        Run(new Vector3(BHalf - 0.08f, y, BBack - 1.2f), new Vector3(BHalf - 0.08f, y, BFront + 0.4f), 16);
        var a = new GameObject("FlickerA"); a.transform.SetParent(group, false);
        var b = new GameObject("FlickerB"); b.transform.SetParent(group, false);
        RK.AddFlicker(a, even, EmissiveFlicker.Pattern.Pulse, 0.4f);
        RK.AddFlicker(b, odd, EmissiveFlicker.Pattern.Flicker, 0.35f);
        lights.AddRange(even);
        lights.AddRange(odd);
        flickers.Add(a.GetComponent<EmissiveFlicker>());
        flickers.Add(b.GetComponent<EmissiveFlicker>());
        // Soft coloured washes on the walls under the lights.
        Material warm = RK.PoolMaterial("VC_Base_WashWarm", new Color(0.22f, 0.1f, 0.06f));
        Material cool = RK.PoolMaterial("VC_Base_WashCool", new Color(0.06f, 0.08f, 0.16f));
        Quad(root, "WashBack", new Vector3(-1.5f, 1.9f, BBack - 0.02f), Quaternion.identity, new Vector2(4.5f, 1.6f), warm);
        Quad(root, "WashLeft", new Vector3(-BHalf + 0.02f, 1.9f, 0.5f), Quaternion.Euler(0f, -90f, 0f), new Vector2(5f, 1.6f), cool);
        Quad(root, "WashRight", new Vector3(BHalf - 0.02f, 1.9f, 0.8f), Quaternion.Euler(0f, 90f, 0f), new Vector2(5f, 1.6f), warm);
        // Light spilling down the stairs from the open door at the top.
        Quad(root, "DoorSpill", new Vector3(3f, 2f, BBack - 0.03f), Quaternion.identity, new Vector2(1.6f, 1.2f), RK.PoolMaterial("VC_Base_DoorSpill", new Color(0.45f, 0.35f, 0.2f)));
    }

    static void BasementWindows(Transform root, Camera camera)
    {
        Material sky = BGlow("WindowSky", new Color(0.3f, 0.04f, 0.05f));
        foreach (float z in new[] { 1f, 3f })
            Quad(root, "WindowSky", new Vector3(-BHalf - 0.2f, 2.05f, z), Quaternion.Euler(0f, -90f, 0f), new Vector2(0.8f, 0.6f), sky);
        VCLightningFlash lightning = IB.AddLightning(root, camera);
        var so = new SerializedObject(lightning);
        so.FindProperty("firstStrikeDelay").floatValue = 5f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BasementTv(Transform root, List<Renderer> lights, List<Behaviour> flickers)
    {
        Material cabinet = BLit("TvCabinet", new Color(0.28f, 0.18f, 0.1f));
        Transform tvGroup = RK.Group(root, "VC_Base_Tv");
        Piece(tvGroup, "Cabinet", cube, new Vector3(3.1f, 0.3f, 1.6f), Quaternion.identity, new Vector3(0.6f, 0.6f, 1.1f), cabinet);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PropFolder + "VC_Prop_CRTTelevision.prefab");
        if (prefab == null) return;
        var tv = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        tv.transform.SetParent(tvGroup, false);
        // Measure the model unrotated, scale it to 0.65 m wide, then turn its screen (+Z) toward the room (-X).
        Bounds b = new Bounds(tv.transform.position, Vector3.zero);
        foreach (Renderer r in tv.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        float scale = 0.65f / Mathf.Max(0.01f, b.size.x);
        Vector3 screenLocal = new Vector3(b.min.x + b.size.x * 0.4f, b.center.y, b.max.z + 0.01f) - tv.transform.position;
        Vector3 bottom = new Vector3(b.center.x, b.min.y, b.center.z) - tv.transform.position;
        Quaternion turn = Quaternion.Euler(0f, -90f, 0f);
        tv.transform.localScale *= scale;
        tv.transform.localRotation = turn;
        Vector3 basePoint = new Vector3(3.1f, 0.6f, 1.6f);
        tv.transform.localPosition = basePoint - turn * (bottom * scale);
        Vector3 screenPoint = tv.transform.localPosition + turn * (screenLocal * scale);
        // Fit the static to the model's own screen mesh (its "screen" material), just in front of the glass.
        Vector3 screenCentre = screenPoint + Vector3.left * 0.003f;
        Vector2 screenSize = new Vector2(b.size.x * scale * 0.55f, b.size.y * scale * 0.5f);
        foreach (Renderer r in tv.GetComponentsInChildren<Renderer>())
        {
            if (!r.sharedMaterials.Any(m => m != null && m.name.ToLower().Contains("screen"))) continue;
            Bounds sb = r.bounds;
            screenCentre = tvGroup.InverseTransformPoint(new Vector3(sb.min.x - 0.004f, sb.center.y, sb.center.z));
            screenSize = new Vector2(sb.size.z * 0.92f, sb.size.y * 0.92f);
            break;
        }
        Material staticMat = BGlow("TvStatic", new Color(0.55f, 0.62f, 0.75f));
        staticMat.SetTexture("_BaseMap", MakeTexture("VC_Home_TvStatic", 64, 64, (x, y) =>
        {
            float n = Mathf.PerlinNoise(x * 0.9f, y * 0.9f) * 0.5f + (float)new System.Random(x * 64 + y).NextDouble() * 0.5f;
            return new Color(n, n, n) * (y % 3 == 0 ? 0.7f : 1f);
        }));
        var glows = new List<Renderer>
        {
            Quad(tvGroup, "Screen", screenCentre, Quaternion.Euler(0f, 90f, 0f), screenSize, staticMat),
            RK.AddPool(tvGroup, "TvPool", new Vector3(2.4f, 0.012f, 1.6f), 2.6f, RK.PoolMaterial("VC_Base_TvPool", new Color(0.1f, 0.13f, 0.2f))),
        };
        RK.AddFlicker(tvGroup.gameObject, glows, EmissiveFlicker.Pattern.Smoulder, 0.6f);
        lights.AddRange(glows);
        flickers.Add(tvGroup.GetComponent<EmissiveFlicker>());
    }

    static void Walkies(Transform root, List<Renderer> lights)
    {
        Transform group = RK.Group(root, "VC_Base_Walkies");
        Material body = BLit("WalkieBody", new Color(0.12f, 0.12f, 0.13f));
        Material grill = BLit("WalkieGrill", new Color(0.05f, 0.05f, 0.05f));
        Material accent = BLit("WalkieAccent", new Color(0.55f, 0.45f, 0.1f));
        Material led = BGlow("WalkieLed", new Color(1f, 0.1f, 0.05f));
        var spots = new[]
        {
            (TableCentre + new Vector3(-0.68f, TableTop, 0.2f), 20f),
            (TableCentre + new Vector3(0.7f, TableTop, 0.05f), -35f),
            (new Vector3(-1.2f, 1.35f, 4.3f), 5f),
        };
        AudioSource staticSource = null;
        for (int i = 0; i < spots.Length; i++)
        {
            Transform w = RK.Group(group, "Walkie" + i);
            w.localPosition = spots[i].Item1;
            w.localRotation = Quaternion.Euler(0f, spots[i].Item2, 0f);
            Piece(w, "Body", cube, new Vector3(0f, 0.085f, 0f), Quaternion.identity, new Vector3(0.075f, 0.17f, 0.045f), body);
            Piece(w, "Grill", cube, new Vector3(0f, 0.06f, -0.024f), Quaternion.identity, new Vector3(0.055f, 0.07f, 0.004f), grill);
            Piece(w, "Antenna", cylinder, new Vector3(0.025f, 0.24f, 0f), Quaternion.identity, new Vector3(0.012f, 0.075f, 0.012f), grill);
            Piece(w, "Knob", cylinder, new Vector3(-0.02f, 0.18f, 0f), Quaternion.identity, new Vector3(0.016f, 0.01f, 0.016f), accent);
            Renderer light = Piece(w, "Led", cube, new Vector3(-0.022f, 0.15f, -0.024f), Quaternion.identity, Vector3.one * 0.008f, led);
            if (i == 0)
            {
                var blink = light.gameObject.AddComponent<VCBlink>();
                var so = new SerializedObject(blink);
                SetArray(so.FindProperty("targets"), new List<Object> { light });
                so.FindProperty("onSeconds").floatValue = 0.2f;
                so.FindProperty("offSeconds").floatValue = 1.2f;
                so.ApplyModifiedPropertiesWithoutUndo();
                staticSource = IB.AudioChild(w, "Static");
                staticSource.spatialBlend = 1f;
                staticSource.playOnAwake = false;
            }
            lights.Add(light);
        }
        // Now and then a burst of static from the walkie-talkie on the table.
        var random = group.gameObject.AddComponent<VCRandomAudio>();
        var rso = new SerializedObject(random);
        rso.FindProperty("source").objectReferenceValue = staticSource;
        SetArray(rso.FindProperty("clips"), new List<Object> { IB.LoadClip("VC_Intro_Crackle.wav") });
        rso.FindProperty("gapSeconds").vector2Value = new Vector2(8f, 18f);
        rso.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>The Upside Down getting in: a glowing crack in the back-left corner with vines spreading from it.</summary>
    static void CornerRift(Transform root)
    {
        Transform group = RK.Group(root, "VC_Base_Rift");
        Renderer crack = Piece(group, "Crack", cube, new Vector3(-BHalf + 0.03f, 1.1f, BBack - 0.03f), Quaternion.Euler(0f, 45f, 4f), new Vector3(0.05f, 1.5f, 0.02f), BGlow("Crack", new Color(0.9f, 0.15f, 0.06f)));
        Renderer glow = Quad(group, "CrackGlow", new Vector3(-BHalf + 0.25f, 1.1f, BBack - 0.25f), Quaternion.Euler(0f, -45f, 0f), new Vector2(1.6f, 2f), RK.PoolMaterial("VC_Base_CrackGlow", new Color(0.35f, 0.05f, 0.03f)));
        RK.AddFlicker(group.gameObject, new List<Renderer> { crack, glow }, EmissiveFlicker.Pattern.Smoulder, 0.5f);

        var rng = new System.Random(11);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var list = new List<CombineInstance>();
        var temp = new List<Mesh>();
        for (int i = 0; i < 12; i++)
        {
            bool backWall = i % 2 == 0;
            var path = new List<Vector3>();
            Vector2 p = new Vector2(0f, R(0.4f, 1.8f));
            float heading = R(-60f, 60f), len = R(0.8f, 2f);
            for (int k = 0; k <= 12; k++)
            {
                float along = p.x;
                Vector3 point = backWall ? new Vector3(-BHalf + 0.04f + along, p.y, BBack - 0.04f) : new Vector3(-BHalf + 0.04f, p.y, BBack - 0.04f - along);
                path.Add(point);
                heading += R(-25f, 25f);
                p += new Vector2(Mathf.Abs(Mathf.Cos(heading * Mathf.Deg2Rad)), Mathf.Sin(heading * Mathf.Deg2Rad)) * (len / 12f);
                p.y = Mathf.Clamp(p.y, 0.05f, BTop - 0.1f);
            }
            Mesh mesh = Tube(path, R(0.03f, 0.05f), 0.006f, 5);
            temp.Add(mesh);
            list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.identity });
        }
        RK.WriteCombined(group, new Dictionary<Material, List<CombineInstance>> { { BLit("Vine", new Color(0.13f, 0.035f, 0.04f)), list } }, MeshFolder, "VC_Base_Rift");
        foreach (Mesh m in temp) Object.DestroyImmediate(m);
    }

    // ---------- Notebook menu ----------

    static CanvasGroup BuildNotebookMenu(Transform parent, out VCHomeMenu menu)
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

        // A notebook page, tilted a little, with a shadow and two strips of tape.
        var page = new GameObject("Page", typeof(RectTransform));
        var pageRect = (RectTransform)page.transform;
        pageRect.SetParent(rect, false);
        pageRect.sizeDelta = rect.sizeDelta;
        pageRect.localRotation = Quaternion.Euler(0f, 0f, -1.5f);
        Panel(pageRect, "Shadow", new Color(0f, 0f, 0f, 0.45f), new Vector2(10f, -12f), new Vector2(900f, 700f)).raycastTarget = false;
        var paper = new GameObject("Paper", typeof(RectTransform), typeof(RawImage));
        var paperRect = (RectTransform)paper.transform;
        paperRect.SetParent(pageRect, false);
        paperRect.sizeDelta = new Vector2(900f, 700f);
        var paperImage = paper.GetComponent<RawImage>();
        paperImage.texture = LinedPaper();
        paperImage.raycastTarget = false;
        foreach (float side in new[] { -1f, 1f })
        {
            Image tape = Panel(pageRect, "Tape", new Color(0.85f, 0.8f, 0.6f, 0.75f), new Vector2(side * 400f, 330f), new Vector2(150f, 40f));
            tape.rectTransform.localRotation = Quaternion.Euler(0f, 0f, side * -30f);
            tape.raycastTarget = false;
        }

        var ink = new Color(0.13f, 0.18f, 0.42f);
        var pencil = new Color(0.35f, 0.35f, 0.38f);
        var marker = new Color(0.75f, 0.1f, 0.08f);
        TMP_Text header = Label(pageRect, "Header", "Campaign notes - session 1", handFont, 34f, ink, new Vector2(30f, 300f), new Vector2(760f, 44f));
        header.alignment = TextAlignmentOptions.Left;
        TMP_Text date = Label(pageRect, "Date", "Nov. 1986", handFont, 30f, pencil, new Vector2(330f, 300f), new Vector2(200f, 44f));
        date.alignment = TextAlignmentOptions.Right;
        TMP_Text footer = Label(pageRect, "Footer", "> point & pull the trigger to pick", handFont, 30f, pencil, new Vector2(40f, -310f), new Vector2(760f, 40f));
        footer.alignment = TextAlignmentOptions.Left;
        AddTerminalFx(footer.gameObject, VCTerminalFx.Mode.Cursor, 1.1f);

        menu = canvasGo.AddComponent<VCHomeMenu>();
        AudioSource hover = IB.AudioChild(canvasGo.transform, "Hover");
        hover.clip = IB.LoadClip("VC_Intro_Click.wav");
        hover.playOnAwake = false;
        hover.volume = 0.3f;
        hover.spatialBlend = 0.5f;
        Texture2D frame = RoughFrame();

        GameObject main = Group(pageRect, "Main");
        TMP_Text noteTitle = Label(main.transform, "Title", "HAWKINS : UPSIDE DOWN", markerFont, 76f, marker, new Vector2(20f, 205f), new Vector2(820f, 110f));
        noteTitle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 2f);
        noteTitle.enableAutoSizing = true;
        noteTitle.fontSizeMin = 30f;
        noteTitle.fontSizeMax = 76f;
        NoteButton(main.transform, "Start", "Start the game", new Vector2(20f, 40f), hover, frame, 420f);
        NoteButton(main.transform, "Guide", "How to play", new Vector2(20f, -40f), hover, frame, 420f);
        NoteButton(main.transform, "Settings", "Settings", new Vector2(20f, -120f), hover, frame, 420f);
        NoteButton(main.transform, "Quit", "Quit", new Vector2(20f, -200f), hover, frame, 420f);

        GameObject guide = Group(pageRect, "GuidePanel");
        Label(guide.transform, "Heading", "HOW TO PLAY", markerFont, 54f, marker, new Vector2(20f, 225f), new Vector2(820f, 80f));
        TMP_Text body = Label(guide.transform, "Body",
            "<u>Controls</u>\nLeft stick - walk\nRight stick - turn\nTrigger - select / use\nGrip - grab\nRaise left wrist - your watch\n(objective, health, curse, items)\nTap watch - reread the case file\n\n" +
            "<u>The quest</u>\nA curse is spreading through Hawkins.\nFind the Creel House, follow the clues\nand break Vecna's curse.",
            handFont, 36f, ink, new Vector2(40f, 0f), new Vector2(720f, 380f));
        body.alignment = TextAlignmentOptions.Left;
        ScrollBody(body, new Vector2(40f, -5f), new Vector2(740f, 330f), ink);
        NoteButton(guide.transform, "Back", "Back", new Vector2(20f, -230f), hover, frame, 260f);

        GameObject settings = Group(pageRect, "SettingsPanel");
        Label(settings.transform, "Heading", "SETTINGS", markerFont, 54f, marker, new Vector2(20f, 225f), new Vector2(820f, 80f));
        TMP_Text volume = Label(settings.transform, "VolumeLabel", "VOLUME", handFont, 42f, ink, new Vector2(20f, 130f), new Vector2(520f, 54f));
        NoteButton(settings.transform, "VolumeDown", "-", new Vector2(-300f, 130f), hover, frame, 90f);
        NoteButton(settings.transform, "VolumeUp", "+", new Vector2(340f, 130f), hover, frame, 90f);
        NoteButton(settings.transform, "Turn", "", new Vector2(20f, 30f), hover, frame, 520f);
        TMP_Text turn = settings.transform.Find("Turn/Label").GetComponent<TMP_Text>();
        NoteButton(settings.transform, "ReplayIntro", "Replay intro", new Vector2(20f, -70f), hover, frame, 520f);
        NoteButton(settings.transform, "Back", "Back", new Vector2(20f, -230f), hover, frame, 260f);
        GameObject chapters = Group(pageRect, "ChaptersPanel");
        Label(chapters.transform, "Heading", "Pick a chapter", markerFont, 48f, marker, new Vector2(20f, 245f), new Vector2(820f, 64f));
        ChapterCards(chapters.transform, handFont, 30f, ink, new Color(0.05f, 0.06f, 0.15f), new Color(0.13f, 0.18f, 0.42f, 0.9f), new Color(0.12f, 0.02f, 0.35f), new Color(1f, 0.9f, 0.15f), hover);
        NoteButton(chapters.transform, "Back", "Back", new Vector2(20f, -238f), hover, frame, 260f);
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
        so.FindProperty("stutterSwitch").boolValue = false;
        so.FindProperty("dimColour").stringValue = "#A0A6B8";
        so.ApplyModifiedPropertiesWithoutUndo();
        return group;
    }

    /// <summary>A button drawn on the page: a wobbly ink box, handwritten label, highlighter on hover.</summary>
    static void NoteButton(Transform parent, string name, string text, Vector2 position, AudioSource hover, Texture2D frame, float width)
    {
        const float h = 70f;
        Image fill = Panel(parent, name, new Color(1f, 0.92f, 0.2f, 0.06f), position, new Vector2(width, h));
        var button = fill.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        var box = new GameObject("Frame", typeof(RectTransform), typeof(RawImage));
        var boxRect = (RectTransform)box.transform;
        boxRect.SetParent(fill.transform, false);
        boxRect.sizeDelta = new Vector2(width + 16f, h + 14f);
        var boxImage = box.GetComponent<RawImage>();
        boxImage.texture = frame;
        boxImage.raycastTarget = false;
        TMP_Text label = Label(fill.transform, "Label", text, handFont, 44f, new Color(0.13f, 0.18f, 0.42f), Vector2.zero, new Vector2(width, h));
        TMP_Text arrow = Label(fill.transform, "Marker", ">", markerFont, 44f, new Color(0.75f, 0.1f, 0.08f), new Vector2(-width * 0.5f - 34f, 0f), new Vector2(40f, h));
        arrow.gameObject.SetActive(false);

        var fx = fill.gameObject.AddComponent<VCMenuButtonFx>();
        var so = new SerializedObject(fx);
        so.FindProperty("fill").objectReferenceValue = fill;
        SetArray(so.FindProperty("edges"), new List<Object> { boxImage });
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("marker").objectReferenceValue = arrow.gameObject;
        so.FindProperty("hoverSource").objectReferenceValue = hover;
        so.FindProperty("fillColour").colorValue = new Color(1f, 0.9f, 0.15f, 1f);
        so.FindProperty("labelIdle").colorValue = new Color(0.13f, 0.18f, 0.42f);
        so.FindProperty("labelHover").colorValue = new Color(0.05f, 0.06f, 0.15f);
        so.FindProperty("edgeIdle").colorValue = new Color(0.13f, 0.18f, 0.42f, 0.9f);
        so.FindProperty("edgeHover").colorValue = new Color(0.75f, 0.1f, 0.08f, 1f);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>White wobbly box outline on transparent, tinted by the image colour.</summary>
    static Texture2D RoughFrame() => MakeTexture("VC_Home_RoughFrame", 256, 72, (x, y) =>
    {
        float wobble = (Mathf.PerlinNoise(x * 0.07f, y * 0.07f) - 0.5f) * 3f;
        float dx = Mathf.Min(x - 6f, 249f - x) + wobble;
        float dy = Mathf.Min(y - 6f, 65f - y) + wobble;
        float d = Mathf.Min(Mathf.Abs(dx), Mathf.Abs(dy));
        bool inside = dx > -3f && dy > -3f;
        float a = inside ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3f, 5f, d)) : 0f;
        return new Color(1f, 1f, 1f, a * (0.8f + 0.2f * Mathf.PerlinNoise(x * 0.3f, y * 0.3f)));
    }, false);
}
