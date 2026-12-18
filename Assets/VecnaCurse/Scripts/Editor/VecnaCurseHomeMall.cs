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
/// Milestone 12c: the Home scene's 1980s mall after closing time. A two-level concourse under a skylight with a red sky,
/// neon store signs (some failing), half-closed roll-down grates, a still fountain, palms, benches, escalators up to a
/// bridge, and the Upside Down creeping over one storefront. The mall and every store name are original.
/// The menu is a neon sign.
/// </summary>
public static partial class VecnaCurseHomeBuilder
{
    // Concourse: storefronts at x = +-6, balconies at y 4.2, roof at y 9, z from -3 (behind the player) to 24.
    const float MHalf = 6f, MBalcony = 4.2f, MRoof = 9f, MBack = -3f, MFar = 24f, MRail = 3.5f;
    static TMP_FontAsset neonFont, wideFont;

    static Material MLit(string name, Color colour) => RK.ColourMaterial("VC_Mall_" + name, colour, RK.SimpleLit, MaterialFolder);
    static Material MGlow(string name, Color colour) => RK.ColourMaterial("VC_Mall_" + name, colour, RK.Unlit, MaterialFolder);

    static Transform BuildMall(Camera camera)
    {
        neonFont = MakeFont("Monoton-Regular.ttf", "Monoton");
        wideFont = MakeFont("Audiowide-Regular.ttf", "Audiowide");
        var root = new GameObject("VC_HomeMall").transform;
        var lights = new List<Renderer>();
        var flickers = new List<Behaviour>();

        parts = new Dictionary<Material, List<CombineInstance>>();
        MallShell();
        MallFurniture();
        RK.WriteCombined(RK.Group(root, "Shell"), parts, MeshFolder, "VC_Mall_");
        RK.AddBox(root, "FloorCollider", new Vector3(0f, -0.05f, 10f), Quaternion.identity, new Vector3(12f, 0.1f, 27f));

        Storefronts(root, lights, flickers);
        NeonStrips(root, lights, flickers);
        Skylight(root, camera);
        MallRift(root);

        Transform dust = RK.Group(root, "Dust");
        dust.localPosition = new Vector3(0f, -1f, 8f);
        IB.AddSpores(dust);
        var spores = dust.GetComponentInChildren<ParticleSystem>();
        ParticleSystem.ShapeModule shape = spores.shape;
        shape.scale = new Vector3(11f, 4f, 20f);
        ParticleSystem.EmissionModule emission = spores.emission;
        emission.rateOverTime = 14f;

        AudioSource room = IB.AudioChild(root, "RoomTone");
        room.clip = IB.LoadClip("VC_Intro_Drone.wav");
        room.loop = true;
        room.playOnAwake = true;
        room.volume = 0.14f;
        AudioSource effect = IB.AudioChild(root, "LightsOutAudio");
        effect.playOnAwake = false;

        CanvasGroup menuGroup = BuildNeonMenu(root, out VCHomeMenu menu);
        var lightsOut = root.gameObject.AddComponent<VCLightsOut>();
        var so = new SerializedObject(lightsOut);
        SetArray(so.FindProperty("lights"), lights.Cast<Object>().ToList());
        SetArray(so.FindProperty("stopDuring"), flickers.Cast<Object>().ToList());
        so.FindProperty("menu").objectReferenceValue = menuGroup;
        so.FindProperty("source").objectReferenceValue = effect;
        SetArray(so.FindProperty("clips"), new List<Object> { IB.LoadClip("VC_Intro_Buzz.wav"), IB.LoadClip("VC_Intro_Snap.wav") });
        so.ApplyModifiedPropertiesWithoutUndo();
        var mso = new SerializedObject(menu);
        mso.FindProperty("startEffect").objectReferenceValue = lightsOut;
        mso.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    // ---------- Shell ----------

    static void MallShell()
    {
        Material tiles = BTexMall("FloorTile", MakeTexture("VC_Home_MallTile", 128, 128, (x, y) =>
        {
            bool dark = ((x / 32) + (y / 32)) % 2 == 0;
            float n = 0.92f + 0.08f * Mathf.PerlinNoise(x * 0.2f, y * 0.2f);
            Color c = dark ? new Color(0.42f, 0.2f, 0.16f) : new Color(0.78f, 0.72f, 0.62f);
            if (x % 32 == 0 || y % 32 == 0) c *= 0.7f;
            return c * n;
        }), new Vector2(MHalf, (MFar - MBack) * 0.5f));
        Material wall = MLit("Wall", new Color(0.55f, 0.5f, 0.46f));
        Material fascia = MLit("Fascia", new Color(0.12f, 0.1f, 0.12f));
        Material concrete = MLit("Slab", new Color(0.45f, 0.42f, 0.4f));
        Material brass = MLit("Brass", new Color(0.55f, 0.42f, 0.2f));
        Material glass = MLit("RailGlass", new Color(0.2f, 0.25f, 0.28f));
        Material roof = MLit("Roof", new Color(0.18f, 0.17f, 0.2f));
        Material beam = MLit("Beam", new Color(0.3f, 0.3f, 0.33f));

        Span(tiles, new Vector3(-MHalf, -0.1f, MBack), new Vector3(MHalf, 0f, MFar));
        // Store floors inside the recesses.
        Span(MLit("StoreFloor", new Color(0.2f, 0.18f, 0.2f)), new Vector3(-MHalf - 2.1f, -0.1f, MBack), new Vector3(-MHalf, -0.002f, MFar));
        Span(MLit("StoreFloor", new Color(0.2f, 0.18f, 0.2f)), new Vector3(MHalf, -0.1f, MBack), new Vector3(MHalf + 2.1f, -0.002f, MFar));
        // End walls; the back one has glass entrance doors with streetlight behind them.
        Span(wall, new Vector3(-MHalf - 2.2f, 0f, MBack - 0.2f), new Vector3(MHalf + 2.2f, MRoof + 1f, MBack));
        Span(wall, new Vector3(-MHalf - 2.2f, 0f, MFar), new Vector3(MHalf + 2.2f, MRoof + 1f, MFar + 0.2f));
        // Outer walls behind the store recesses, and solid wall where there is no store.
        foreach (float s in new[] { -1f, 1f })
        {
            Span(wall, new Vector3(s * (MHalf + 2.1f) - 0.1f, 0f, MBack), new Vector3(s * (MHalf + 2.1f) + 0.1f, MRoof, MFar));
            Box(wall, new Vector3(s * (MHalf + 1f), 1.6f, (MBack - 1f) * 0.5f), new Vector3(2.2f, 3.2f, -1f - MBack));
            Box(wall, new Vector3(s * (MHalf + 1f), 1.6f, (22f + MFar) * 0.5f), new Vector3(2.2f, 3.2f, MFar - 22f));
            Box(wall, new Vector3(s * MHalf, 1.6f, 22f), new Vector3(0.3f, 3.2f, 0.4f));
        }
        // Balcony slabs, glass balustrades with brass rails, and columns.
        foreach (float s in new[] { -1f, 1f })
        {
            float inner = s * MRail, outer = s * MHalf;
            Span(concrete, new Vector3(Mathf.Min(inner, outer), MBalcony - 0.35f, MBack), new Vector3(Mathf.Max(inner, outer), MBalcony, MFar));
            Span(fascia, new Vector3(inner - s * 0.02f - 0.01f, MBalcony - 0.6f, MBack), new Vector3(inner - s * 0.02f + 0.01f, MBalcony, MFar));
            Box(glass, new Vector3(inner, MBalcony + 0.5f, (MBack + MFar) * 0.5f), new Vector3(0.03f, 1f, MFar - MBack));
            Box(brass, new Vector3(inner, MBalcony + 1.02f, (MBack + MFar) * 0.5f), new Vector3(0.08f, 0.05f, MFar - MBack));
            for (float z = 3f; z <= 21f; z += 6f)
            {
                Box(wall, new Vector3(inner + s * 0.3f, MBalcony * 0.5f - 0.2f, z), new Vector3(0.5f, MBalcony - 0.35f, 0.5f));
                Box(wall, new Vector3(inner + s * 0.3f, (MBalcony + MRoof) * 0.5f, z), new Vector3(0.4f, MRoof - MBalcony, 0.4f));
            }
            // Roof over the balconies and storefront fascias on the upper level.
            Span(roof, new Vector3(Mathf.Min(s * 3f, outer), MRoof, MBack), new Vector3(Mathf.Max(s * 3f, outer), MRoof + 0.2f, MFar));
        }
        // Skylight frame across the middle of the roof.
        for (float z = MBack; z <= MFar; z += 3f)
            Span(beam, new Vector3(-3f, MRoof - 0.15f, z - 0.08f), new Vector3(3f, MRoof + 0.05f, z + 0.08f));
        foreach (float x in new[] { -3f, 0f, 3f })
            Span(beam, new Vector3(x - 0.08f, MRoof - 0.15f, MBack), new Vector3(x + 0.08f, MRoof + 0.05f, MFar));

        // Escalators up to a bridge across the far end.
        Material steel = MLit("Steel", new Color(0.5f, 0.52f, 0.55f));
        Material rubber = MLit("Handrail", new Color(0.05f, 0.05f, 0.05f));
        float zs = 15.5f, ze = 21f;
        float slope = Mathf.Atan2(MBalcony, ze - zs) * Mathf.Rad2Deg;
        float length = Mathf.Sqrt(MBalcony * MBalcony + (ze - zs) * (ze - zs));
        Vector3 mid = new Vector3(0f, MBalcony * 0.5f, (zs + ze) * 0.5f);
        foreach (float x in new[] { -0.75f, 0.75f })
        {
            Box(steel, mid + new Vector3(x, -0.15f, 0f), new Vector3(1.1f, 0.3f, length), new Vector3(-slope, 0f, 0f));
            foreach (float side in new[] { -0.58f, 0.58f })
            {
                Box(glass, mid + new Vector3(x + side, 0.45f, 0f), new Vector3(0.04f, 0.9f, length), new Vector3(-slope, 0f, 0f));
                Box(rubber, mid + new Vector3(x + side, 0.92f, 0f), new Vector3(0.09f, 0.06f, length), new Vector3(-slope, 0f, 0f));
            }
        }
        Span(concrete, new Vector3(-MHalf, MBalcony - 0.35f, ze), new Vector3(MHalf, MBalcony, MFar));
        Box(glass, new Vector3(-2.3f, MBalcony + 0.5f, ze), new Vector3(2.4f, 1f, 0.03f));
        Box(glass, new Vector3(2.3f, MBalcony + 0.5f, ze), new Vector3(2.4f, 1f, 0.03f));
        Box(brass, new Vector3(-2.3f, MBalcony + 1.02f, ze), new Vector3(2.4f, 0.05f, 0.08f));
        Box(brass, new Vector3(2.3f, MBalcony + 1.02f, ze), new Vector3(2.4f, 0.05f, 0.08f));
    }

    static Material BTexMall(string name, Texture2D texture, Vector2 tiling)
    {
        Material m = MLit(name, Color.white);
        m.SetTexture("_BaseMap", texture);
        m.SetTextureScale("_BaseMap", tiling);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void MallFurniture()
    {
        // Still fountain in the middle of the concourse.
        Material stone = MLit("FountainStone", new Color(0.6f, 0.56f, 0.5f));
        Material water = MLit("Water", new Color(0.06f, 0.12f, 0.14f));
        Vector3 f = new Vector3(0f, 0f, 9f);
        Cyl(stone, f + Vector3.up * 0.25f, 4f, 0.5f, Quaternion.identity);
        Cyl(water, f + Vector3.up * 0.5f, 3.7f, 0.02f, Quaternion.identity);
        Cyl(stone, f + Vector3.up * 0.8f, 0.5f, 1.6f, Quaternion.identity);
        Cyl(stone, f + Vector3.up * 1.6f, 1.4f, 0.12f, Quaternion.identity);
        Cyl(stone, f + Vector3.up * 2.05f, 0.25f, 0.9f, Quaternion.identity);

        // Planters with palms.
        Material planter = MLit("Planter", new Color(0.5f, 0.32f, 0.22f));
        Material trunk = MLit("PalmTrunk", new Color(0.35f, 0.26f, 0.16f));
        Material leaf = MLit("PalmLeaf", new Color(0.18f, 0.32f, 0.15f));
        foreach (Vector3 p in new[] { new Vector3(-2.2f, 0f, 5.5f), new Vector3(2.2f, 0f, 5.5f), new Vector3(-2.2f, 0f, 13f), new Vector3(2.2f, 0f, 13f) })
        {
            Box(planter, p + Vector3.up * 0.3f, new Vector3(1.1f, 0.6f, 1.1f));
            Cyl(trunk, p + Vector3.up * 2.4f, 0.22f, 3.8f, Quaternion.identity);
            for (int k = 0; k < 7; k++)
            {
                Quaternion q = Quaternion.Euler(0f, k * 360f / 7f + p.z * 10f, 0f);
                Box(leaf, p + Vector3.up * 4.2f + q * new Vector3(0f, -0.15f, 0.65f), new Vector3(0.28f, 0.03f, 1.4f), (q * Quaternion.Euler(28f, 0f, 0f)).eulerAngles);
            }
        }
        // Benches.
        Material wood = MLit("BenchWood", new Color(0.4f, 0.26f, 0.15f));
        Material leg = MLit("BenchLeg", new Color(0.15f, 0.15f, 0.16f));
        foreach (Vector3 p in new[] { new Vector3(-2.2f, 0f, 3.2f), new Vector3(2.2f, 0f, 3.2f), new Vector3(-2.2f, 0f, 10.5f), new Vector3(2.2f, 0f, 10.5f) })
        {
            Box(wood, p + Vector3.up * 0.45f, new Vector3(0.5f, 0.06f, 1.8f));
            foreach (float z in new[] { -0.75f, 0.75f }) Box(leg, p + new Vector3(0f, 0.22f, z), new Vector3(0.45f, 0.44f, 0.06f));
        }
        // Trash bins, a phone booth and a store directory board.
        Material bin = MLit("Bin", new Color(0.3f, 0.2f, 0.12f));
        foreach (Vector3 p in new[] { new Vector3(-2.4f, 0f, 8.3f), new Vector3(2.4f, 0f, 9.8f) })
            Cyl(bin, p + Vector3.up * 0.45f, 0.5f, 0.9f, Quaternion.identity);
        Box(MLit("Directory", new Color(0.15f, 0.12f, 0.2f)), new Vector3(-4.9f, 1.1f, 1.2f), new Vector3(0.12f, 2.2f, 0.9f));
        Box(leg, new Vector3(-5.3f, 1.05f, 23.5f), new Vector3(0.8f, 2.1f, 0.6f));
    }

    // ---------- Stores and signs ----------

    struct Store { public string Name; public Color Colour; public float Grate; }

    static void Storefronts(Transform root, List<Renderer> lights, List<Behaviour> flickers)
    {
        Store[] left =
        {
            new Store { Name = "MOONLIGHT VIDEO", Colour = new Color(0.3f, 0.45f, 1f), Grate = 0.4f },
            new Store { Name = "CHERRY BOMB RECORDS", Colour = new Color(1f, 0.15f, 0.35f), Grate = 1f },
            new Store { Name = "GALAXY ARCADE", Colour = new Color(0.65f, 0.25f, 1f), Grate = 0f },
            new Store { Name = "SUNSET SHOES", Colour = new Color(1f, 0.5f, 0.15f), Grate = 1f },
            new Store { Name = "BOOK NOOK", Colour = new Color(0.3f, 1f, 0.5f), Grate = 0.7f },
        };
        Store[] right =
        {
            new Store { Name = "TONY'S PIZZA", Colour = new Color(1f, 0.25f, 0.1f), Grate = 0.6f },
            new Store { Name = "FROSTY CONES", Colour = new Color(0.4f, 0.9f, 1f), Grate = 1f },
            new Store { Name = "VOLT ELECTRONICS", Colour = new Color(1f, 0.95f, 0.3f), Grate = 0.3f },
            new Store { Name = "TOTALLY TUBULAR", Colour = new Color(1f, 0.35f, 0.85f), Grate = 1f },
            new Store { Name = "MALL CINEMA", Colour = new Color(1f, 0.8f, 0.3f), Grate = 0.5f },
        };
        Transform group = RK.Group(root, "VC_Mall_Stores");
        Material pilaster = MLit("Pilaster", new Color(0.62f, 0.58f, 0.52f));
        Material fascia = MLit("Fascia", new Color(0.12f, 0.1f, 0.12f));
        Material slat = MLit("Grate", new Color(0.42f, 0.43f, 0.45f));
        Material divider = MLit("StoreDivider", new Color(0.08f, 0.07f, 0.08f));
        var mesh = new Dictionary<Material, List<CombineInstance>>();
        void Add(Material m, Vector3 c, Vector3 s)
        {
            if (!mesh.TryGetValue(m, out var l)) mesh[m] = l = new List<CombineInstance>();
            l.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(c, Quaternion.identity, s) });
        }
        var steadyGlow = new List<Renderer>();
        var failing = new List<Renderer>();
        int broken = 0;
        foreach (float s in new[] { -1f, 1f })
        {
            Store[] stores = s < 0f ? left : right;
            Quaternion facing = Quaternion.Euler(0f, s < 0f ? -90f : 90f, 0f);
            for (int i = 0; i < stores.Length; i++)
            {
                float z0 = -1f + i * 4.6f, z1 = z0 + 4.6f, zc = (z0 + z1) * 0.5f;
                Store st = stores[i];
                // Pilasters, store depth dividers, the fascia band and a lintel above the opening.
                Add(pilaster, new Vector3(s * MHalf, 1.6f, z0), new Vector3(0.3f, 3.2f, 0.4f));
                Add(divider, new Vector3(s * (MHalf + 1f), 1.6f, z0), new Vector3(2f, 3.2f, 0.1f));
                Add(fascia, new Vector3(s * MHalf, (3.2f + MBalcony - 0.6f) * 0.5f, zc), new Vector3(0.3f, MBalcony - 0.6f - 3.2f, 4.6f));
                Add(divider, new Vector3(s * (MHalf + 2f), 1.6f, zc), new Vector3(0.1f, 3.2f, 4.6f));
                Add(divider, new Vector3(s * (MHalf + 1f), 3.25f, zc), new Vector3(2f, 0.1f, 4.6f));
                // Roll-down grate: horizontal slats from the top down to the given fraction.
                float bottom = 3.2f - 3.2f * st.Grate;
                for (float y = 3.15f; y > bottom; y -= 0.12f)
                    Add(slat, new Vector3(s * (MHalf - 0.05f), y, zc), new Vector3(0.03f, 0.08f, 4.2f));
                // Dim interior light behind the grate.
                Renderer inside = Quad(group, "Inside" + st.Name, new Vector3(s * (MHalf + 1.95f), 1.6f, zc), facing, new Vector2(4.4f, 3.2f),
                    MGlow("Inside" + i + (s < 0 ? "L" : "R"), st.Colour * 0.16f));
                // Neon name on the fascia, plus coloured light on the floor in front.
                Material text = TextMaterial(neonFont, $"VC_Mall_Sign{(s < 0 ? "L" : "R")}{i}", Color.Lerp(st.Colour, Color.white, 0.55f),
                    new Color(st.Colour.r, st.Colour.g, st.Colour.b, 0.75f), null);
                TextMeshPro sign = WorldText(group, "Sign " + st.Name, neonFont, text, st.Name, 4.2f,
                    new Vector3(s * (MHalf - 0.17f), 3.42f, zc), facing, new Vector2(4f, 0.6f));
                sign.alignment = TextAlignmentOptions.Center;
                sign.enableAutoSizing = true;
                sign.fontSizeMin = 0.8f;
                sign.fontSizeMax = 4.2f;
                Renderer pool = RK.AddPool(group, "Pool" + st.Name, new Vector3(s * (MHalf - 1.2f), 0.012f, zc), 3.2f,
                    RK.PoolMaterial($"VC_Mall_Pool{(s < 0 ? "L" : "R")}{i}", st.Colour * 0.22f));
                Renderer wash = Quad(group, "Wash" + st.Name, new Vector3(s * (MHalf - 0.16f), 3.42f, zc), facing, new Vector2(5f, 1.6f),
                    RK.PoolMaterial($"VC_Mall_Wash{(s < 0 ? "L" : "R")}{i}", st.Colour * 0.25f));
                wash.transform.localPosition += facing * Vector3.forward * -0.005f;
                var signRenderer = sign.GetComponent<MeshRenderer>();
                lights.AddRange(new[] { inside, pool, wash, signRenderer });
                // Two signs are failing: they blink with a buzz.
                if ((s < 0f && i == 3) || (s > 0f && i == 1))
                {
                    failing.Add(signRenderer);
                    failing.Add(wash);
                    var blink = sign.gameObject.AddComponent<VCBlink>();
                    var bso = new SerializedObject(blink);
                    SetArray(bso.FindProperty("targets"), new List<Object> { signRenderer, wash, pool });
                    bso.FindProperty("onSeconds").floatValue = broken == 0 ? 2.5f : 0.35f;
                    bso.FindProperty("offSeconds").floatValue = broken == 0 ? 0.12f : 0.5f;
                    bso.ApplyModifiedPropertiesWithoutUndo();
                    flickers.Add(blink);
                    AudioSource buzz = IB.AudioChild(sign.transform, "Buzz");
                    buzz.clip = IB.LoadClip("VC_Intro_Buzz.wav");
                    buzz.loop = true;
                    buzz.playOnAwake = true;
                    buzz.volume = 0.12f;
                    buzz.spatialBlend = 1f;
                    buzz.maxDistance = 8f;
                    broken++;
                }
                else steadyGlow.AddRange(new[] { inside, pool, wash });
            }
            // Upper-level storefronts: dark glass with a few lit windows.
            Add(fascia, new Vector3(s * (MHalf + 0.1f), (MBalcony + MRoof) * 0.5f, (MBack + MFar) * 0.5f), new Vector3(0.1f, MRoof - MBalcony, MFar - MBack));
            Add(pilaster, new Vector3(s * MHalf, MBalcony + 3.3f, (MBack + MFar) * 0.5f), new Vector3(0.2f, 0.25f, MFar - MBack));
        }
        // Mall name over the far wall.
        Material nameMat = TextMaterial(neonFont, "VC_Mall_Name", new Color(1f, 0.7f, 0.9f), new Color(1f, 0.1f, 0.6f, 0.8f), null);
        TextMeshPro mallName = WorldText(group, "Sign MAPLEWOOD MALL", neonFont, nameMat, "MAPLEWOOD MALL", 9f,
            new Vector3(0f, 6.8f, MFar - 0.05f), Quaternion.identity, new Vector2(10f, 1.4f));
        mallName.alignment = TextAlignmentOptions.Center;
        mallName.enableAutoSizing = true;
        mallName.fontSizeMin = 3f;
        mallName.fontSizeMax = 9f;
        Renderer nameWash = Quad(group, "NameWash", new Vector3(0f, 6.8f, MFar - 0.03f), Quaternion.identity, new Vector2(11f, 2.6f),
            RK.PoolMaterial("VC_Mall_NameWash", new Color(0.3f, 0.04f, 0.2f)));
        lights.Add(mallName.GetComponent<MeshRenderer>());
        lights.Add(nameWash);
        steadyGlow.Add(nameWash);
        // Exit doors behind the player: streetlight through the glass.
        Renderer doors = Quad(group, "ExitDoors", new Vector3(0f, 1.3f, MBack + 0.02f), Quaternion.Euler(0f, 180f, 0f), new Vector2(4f, 2.6f),
            MGlow("ExitDoors", new Color(0.1f, 0.13f, 0.2f)));
        Material exitText = TextMaterial(wideFont, "VC_Mall_ExitText", new Color(1f, 0.3f, 0.25f), new Color(1f, 0f, 0f, 0.6f), null);
        WorldText(group, "ExitSign", wideFont, exitText, "EXIT", 3f, new Vector3(0f, 3f, MBack + 0.03f), Quaternion.Euler(0f, 180f, 0f), new Vector2(2f, 0.5f)).alignment = TextAlignmentOptions.Center;
        lights.Add(doors);

        RK.WriteCombined(RK.Group(group, "Fronts"), mesh, MeshFolder, "VC_Mall_Fronts");
        var steady = new GameObject("SignHum");
        steady.transform.SetParent(group, false);
        RK.AddFlicker(steady, steadyGlow, EmissiveFlicker.Pattern.Pulse, 0.75f);
        flickers.Add(steady.GetComponent<EmissiveFlicker>());
    }

    static void NeonStrips(Transform root, List<Renderer> lights, List<Behaviour> flickers)
    {
        Transform group = RK.Group(root, "VC_Mall_Neon");
        Material pink = MGlow("NeonPink", new Color(1f, 0.25f, 0.75f));
        Material cyan = MGlow("NeonCyan", new Color(0.2f, 0.95f, 1f));
        var strips = new List<Renderer>();
        foreach (float s in new[] { -1f, 1f })
        {
            Material m = s < 0f ? pink : cyan;
            float x = s * (MRail - 0.04f);
            strips.Add(Piece(group, "Strip", cube, new Vector3(x, MBalcony - 0.12f, (MBack + MFar) * 0.5f), Quaternion.identity, new Vector3(0.03f, 0.03f, MFar - MBack), m));
            strips.Add(Piece(group, "Strip", cube, new Vector3(x, MBalcony - 0.5f, (MBack + MFar) * 0.5f), Quaternion.identity, new Vector3(0.03f, 0.03f, MFar - MBack), m));
            strips.Add(RK.AddPool(group, "UnderGlow", new Vector3(s * 4.2f, 0.01f, 10f), 1f, RK.PoolMaterial(s < 0f ? "VC_Mall_PinkPool" : "VC_Mall_CyanPool",
                s < 0f ? new Color(0.14f, 0.02f, 0.1f) : new Color(0.02f, 0.1f, 0.13f))));
            strips[strips.Count - 1].transform.localScale = new Vector3(3f, 26f, 1f);
        }
        // Fountain under-light.
        strips.Add(RK.AddPool(group, "FountainGlow", new Vector3(0f, 0.53f, 9f), 3.6f, RK.PoolMaterial("VC_Mall_FountainGlow", new Color(0.05f, 0.15f, 0.2f))));
        RK.AddFlicker(group.gameObject, strips, EmissiveFlicker.Pattern.Pulse, 0.7f);
        lights.AddRange(strips);
        flickers.Add(group.GetComponent<EmissiveFlicker>());
    }

    static void Skylight(Transform root, Camera camera)
    {
        Quad(root, "SkylightSky", new Vector3(0f, MRoof + 0.6f, (MBack + MFar) * 0.5f), Quaternion.Euler(-90f, 0f, 0f), new Vector2(8f, MFar - MBack + 1f),
            MGlow("SkylightSky", new Color(0.32f, 0.04f, 0.06f)));
        VCLightningFlash lightning = IB.AddLightning(root, camera);
        var so = new SerializedObject(lightning);
        so.FindProperty("firstStrikeDelay").floatValue = 6f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>The Upside Down taking over the far-left corner: vines over the storefronts and balcony, and a red glow.</summary>
    static void MallRift(Transform root)
    {
        Transform group = RK.Group(root, "VC_Mall_Rift");
        Renderer glow = Quad(group, "RiftGlow", new Vector3(-MHalf + 0.25f, 2.5f, 19.5f), Quaternion.Euler(0f, -90f, 0f), new Vector2(5f, 5f),
            RK.PoolMaterial("VC_Mall_RiftGlow", new Color(0.35f, 0.04f, 0.03f)));
        Renderer floor = RK.AddPool(group, "RiftFloor", new Vector3(-4.5f, 0.015f, 19.5f), 4f, RK.PoolMaterial("VC_Mall_RiftFloor", new Color(0.2f, 0.02f, 0.02f)));
        RK.AddFlicker(group.gameObject, new List<Renderer> { glow, floor }, EmissiveFlicker.Pattern.Smoulder, 0.5f);

        var rng = new System.Random(21);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var list = new List<CombineInstance>();
        var temp = new List<Mesh>();
        for (int i = 0; i < 18; i++)
        {
            var path = new List<Vector3>();
            bool onFloor = i % 3 == 0;
            Vector3 p = new Vector3(-MHalf + 0.18f, R(0.2f, 6f), 19.5f + R(-1f, 1f));
            float heading = R(0f, 360f);
            for (int k = 0; k <= 14; k++)
            {
                path.Add(p);
                heading += R(-30f, 30f);
                Vector2 d = new Vector2(Mathf.Cos(heading * Mathf.Deg2Rad), Mathf.Sin(heading * Mathf.Deg2Rad)) * R(0.2f, 0.35f);
                if (onFloor)
                {
                    if (p.y > 0.05f) p += new Vector3(0f, -0.4f, d.x * 0.5f);
                    else p += new Vector3(Mathf.Abs(d.y), 0f, d.x);
                    p.y = Mathf.Max(0.04f, p.y);
                }
                else p += new Vector3(0f, d.y, d.x);
                p.y = Mathf.Clamp(p.y, 0.04f, MRoof - 0.5f);
            }
            Mesh mesh = Tube(path, R(0.05f, 0.09f), 0.01f, 5);
            temp.Add(mesh);
            list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.identity });
        }
        RK.WriteCombined(group, new Dictionary<Material, List<CombineInstance>> { { MLit("Vine", new Color(0.13f, 0.035f, 0.04f)), list } }, MeshFolder, "VC_Mall_Rift");
        foreach (Mesh m in temp) Object.DestroyImmediate(m);
    }

    // ---------- Neon sign menu ----------

    static CanvasGroup BuildNeonMenu(Transform parent, out VCHomeMenu menu)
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

        Color pink = new Color(1f, 0.25f, 0.75f), cyan = new Color(0.25f, 0.95f, 1f);
        Panel(rect, "Backing", new Color(0.03f, 0.01f, 0.06f, 0.95f), Vector2.zero, new Vector2(900f, 700f)).raycastTarget = false;
        NeonFrame(rect, "OuterTube", pink, new Vector2(880f, 680f), 4f);
        NeonFrame(rect, "InnerTube", cyan, new Vector2(840f, 640f), 2f);

        Label(rect, "Header", "MAPLEWOOD MALL  *  LEVEL 1", wideFont, 24f, new Color(0.7f, 0.9f, 1f, 0.8f), new Vector2(0f, 290f), new Vector2(800f, 36f)).characterSpacing = 6f;
        TMP_Text footer = Label(rect, "Footer", "POINT + PULL TRIGGER", wideFont, 22f, new Color(1f, 0.6f, 0.85f, 0.75f), new Vector2(0f, -295f), new Vector2(800f, 34f));
        footer.characterSpacing = 6f;
        AddTerminalFx(footer.gameObject, VCTerminalFx.Mode.Blink, 1.4f);

        menu = canvasGo.AddComponent<VCHomeMenu>();
        AudioSource hover = IB.AudioChild(canvasGo.transform, "Hover");
        hover.clip = IB.LoadClip("VC_Intro_Click.wav");
        hover.playOnAwake = false;
        hover.volume = 0.3f;
        hover.spatialBlend = 0.5f;

        Material titleMat = TextMaterial(neonFont, "VC_Mall_MenuTitle", new Color(1f, 0.75f, 0.92f), new Color(1f, 0.1f, 0.6f, 0.7f), null);
        Material chapterMat = TextMaterial(wideFont, "VC_Mall_MenuChapter", new Color(0.75f, 1f, 1f), new Color(0f, 0.8f, 1f, 0.55f), null);
        Material headMat = TextMaterial(neonFont, "VC_Mall_MenuHeading", new Color(0.75f, 1f, 1f), new Color(0f, 0.8f, 1f, 0.6f), null);

        GameObject main = Group(rect, "Main");
        TMP_Text title = Label(main.transform, "Title", "HAWKINS : UPSIDE DOWN", neonFont, 64f, Color.white, new Vector2(0f, 200f), new Vector2(820f, 110f));
        title.fontSharedMaterial = titleMat;
        title.enableAutoSizing = true;
        title.fontSizeMin = 30f;
        title.fontSizeMax = 64f;
        AddTerminalFx(title.gameObject, VCTerminalFx.Mode.Neon, 6f);
        NeonButton(main.transform, "Start", "START", new Vector2(0f, 30f), hover, 420f);
        NeonButton(main.transform, "Guide", "HOW TO PLAY", new Vector2(0f, -50f), hover, 420f);
        NeonButton(main.transform, "Settings", "SETTINGS", new Vector2(0f, -130f), hover, 420f);
        NeonButton(main.transform, "Quit", "QUIT", new Vector2(0f, -210f), hover, 420f);

        GameObject guide = Group(rect, "GuidePanel");
        Label(guide.transform, "Heading", "HOW TO PLAY", neonFont, 48f, Color.white, new Vector2(0f, 220f), new Vector2(820f, 80f)).fontSharedMaterial = headMat;
        TMP_Text body = Label(guide.transform, "Body",
            "<color=#FF66CC>CONTROLS</color>\nLeft stick - walk      Right stick - turn\nTrigger - select / use      Grip - grab\nRaise left wrist - watch: objective, health, items\nTap watch - reread the case file\n\n" +
            "<color=#FF66CC>THE QUEST</color>\nA curse is spreading through Hawkins.\nFind the Creel House, follow the clues\nand break Vecna's curse.",
            wideFont, 28f, new Color(0.8f, 0.95f, 1f), new Vector2(0f, 10f), new Vector2(780f, 360f));
        body.lineSpacing = 10f;
        ScrollBody(body, new Vector2(0f, -5f), new Vector2(800f, 330f), new Color(0.25f, 0.95f, 1f));
        NeonButton(guide.transform, "Back", "BACK", new Vector2(0f, -230f), hover, 260f);

        GameObject settings = Group(rect, "SettingsPanel");
        Label(settings.transform, "Heading", "SETTINGS", neonFont, 48f, Color.white, new Vector2(0f, 220f), new Vector2(820f, 80f)).fontSharedMaterial = headMat;
        TMP_Text volume = Label(settings.transform, "VolumeLabel", "VOLUME", wideFont, 32f, new Color(0.8f, 0.95f, 1f), new Vector2(0f, 130f), new Vector2(520f, 54f));
        NeonButton(settings.transform, "VolumeDown", "-", new Vector2(-320f, 130f), hover, 90f);
        NeonButton(settings.transform, "VolumeUp", "+", new Vector2(320f, 130f), hover, 90f);
        NeonButton(settings.transform, "Turn", "", new Vector2(0f, 30f), hover, 560f);
        TMP_Text turn = settings.transform.Find("Turn/Label").GetComponent<TMP_Text>();
        NeonButton(settings.transform, "ReplayIntro", "REPLAY INTRO", new Vector2(0f, -70f), hover, 560f);
        NeonButton(settings.transform, "Back", "BACK", new Vector2(0f, -230f), hover, 260f);
        GameObject chapters = Group(rect, "ChaptersPanel");
        Label(chapters.transform, "Heading", "SELECT CHAPTER", neonFont, 40f, Color.white, new Vector2(0f, 245f), new Vector2(820f, 60f)).fontSharedMaterial = headMat;
        ChapterCards(chapters.transform, wideFont, 22f, new Color(0.25f, 0.95f, 1f), Color.white, new Color(0.6f, 0.97f, 1f), new Color(1f, 0.3f, 0.85f), new Color(1f, 0.2f, 0.7f), hover);
        NeonButton(chapters.transform, "Back", "BACK", new Vector2(0f, -238f), hover, 260f);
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
        so.FindProperty("dimColour").stringValue = "#3A5A66";
        so.ApplyModifiedPropertiesWithoutUndo();
        return group;
    }

    /// <summary>A neon tube rectangle: a bright core line with a wide faint halo either side.</summary>
    static List<Object> NeonFrame(Transform parent, string name, Color colour, Vector2 size, float core)
    {
        var holder = new GameObject(name, typeof(RectTransform));
        holder.transform.SetParent(parent, false);
        var list = new List<Object>();
        foreach ((float width, float alpha, string layer) in new[] { (core * 6f, 0.12f, "Halo"), (core * 2.5f, 0.3f, "Glow"), (core, 1f, "Core") })
        {
            Color c = layer == "Core" ? Color.Lerp(colour, Color.white, 0.5f) : new Color(colour.r, colour.g, colour.b, alpha);
            Image[] edges =
            {
                Panel(holder.transform, layer + "Top", c, new Vector2(0f, size.y * 0.5f), new Vector2(size.x + width, width)),
                Panel(holder.transform, layer + "Bottom", c, new Vector2(0f, -size.y * 0.5f), new Vector2(size.x + width, width)),
                Panel(holder.transform, layer + "Left", c, new Vector2(-size.x * 0.5f, 0f), new Vector2(width, size.y - width)),
                Panel(holder.transform, layer + "Right", c, new Vector2(size.x * 0.5f, 0f), new Vector2(width, size.y - width)),
            };
            foreach (Image e in edges) { e.raycastTarget = false; list.Add(e); }
        }
        return list;
    }

    /// <summary>A neon-outlined button: cyan tube at rest, pink and brighter on hover.</summary>
    static void NeonButton(Transform parent, string name, string text, Vector2 position, AudioSource hover, float width)
    {
        const float h = 68f;
        Image fill = Panel(parent, name, new Color(1f, 0.2f, 0.7f, 0.04f), position, new Vector2(width, h));
        var button = fill.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        var cyan = new Color(0.25f, 0.95f, 1f);
        List<Object> edges = NeonFrame(fill.transform, "Tube", cyan, new Vector2(width, h), 2.5f);
        TMP_Text label = Label(fill.transform, "Label", text, wideFont, 34f, cyan, Vector2.zero, new Vector2(width, h));
        label.characterSpacing = 5f;
        TMP_Text marker = Label(fill.transform, "Marker", ">", wideFont, 34f, new Color(1f, 0.4f, 0.8f), new Vector2(-width * 0.5f - 30f, 0f), new Vector2(30f, h));
        marker.gameObject.SetActive(false);

        var fx = fill.gameObject.AddComponent<VCMenuButtonFx>();
        var so = new SerializedObject(fx);
        so.FindProperty("fill").objectReferenceValue = fill;
        SetArray(so.FindProperty("edges"), edges.Skip(8).ToList());
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("marker").objectReferenceValue = marker.gameObject;
        so.FindProperty("hoverSource").objectReferenceValue = hover;
        so.FindProperty("fillColour").colorValue = new Color(1f, 0.2f, 0.7f, 1f);
        so.FindProperty("labelIdle").colorValue = cyan;
        so.FindProperty("labelHover").colorValue = Color.white;
        so.FindProperty("edgeIdle").colorValue = Color.Lerp(cyan, Color.white, 0.5f);
        so.FindProperty("edgeHover").colorValue = new Color(1f, 0.6f, 0.9f);
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
