using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using HB = VecnaCurseHawkinsBuilder;
using RK = VecnaCurseRealmKit;
using Module = VecnaCurseRealmKit.Module;

/// <summary>
/// Milestones 7 and 10: Creel House interior as a separate modular set, entered from the front door with a fade.
/// - Kit models come from Tools/Blender/creel_interior.py (CreelInterior.fbx); the rift gate, clock face,
///   veins and pedestal come from Tools/Blender/vecna_realms.py (RealmsKit.fbx).
/// - Rooms are laid out on a 2 m grid. Ground floor: foyer with stairs, living room, dining room, hall,
///   clock room and bedroom. Basement level (reached through a door in the hall): basement and the
///   secret memory room, whose rift gate leads to the Upside Down.
/// - Walls, floors and ceilings are placed per grid segment, then merged into one mesh per material.
///   Basement and memory room swap some materials (stone, concrete, dark red walls).
/// - The set stands far from the street (InteriorOrigin), beyond the camera far clip, so only one
///   side is ever drawn. VCDoorPortal triggers fade and move the rig between doors.
/// Safe to run more than once.
/// </summary>
public static class VecnaCurseCreelInteriorBuilder
{
    const string ModelPath = "Assets/VecnaCurse/Environments/CreelHouse/CreelInterior.fbx";
    const string MeshFolder = "Assets/VecnaCurse/Environments/CreelHouse/Interior";
    const string MaterialFolder = "Assets/VecnaCurse/Materials/Interior";
    const string TextureFolder = "Assets/VecnaCurse/Textures";
    const string PropFolder = "Assets/VecnaCurse/Prefabs/Props/";
    const string RootName = "VC_CreelInterior";
    const string HouseInstanceName = "VC_CreelHouse_Exterior";
    const string SimpleLit = "Universal Render Pipeline/Simple Lit";
    const string Unlit = "Universal Render Pipeline/Unlit";

    /// <summary>World position of the interior's local origin: the middle of the front door, at floor level.</summary>
    internal static readonly Vector3 InteriorOrigin = new Vector3(400f, 0f, 0f);

    // Kit dimensions (match creel_interior.py).
    const float Seg = 2f;
    const float Height = 3.2f;
    const float WallT = 0.12f;
    const float DoorW = 1.1f;
    const float DoorH = 2.3f;
    /// <summary>Floor height of the basement level.</summary>
    const float B = -4f;
    /// <summary>Floor height of the upper floor: 0.2 m above the ground-floor ceiling, so the floor tiles (0.1 m
    /// thick, below their top) never overlap the ceiling tiles (0.1 m thick, above their bottom).</summary>
    internal const float U = Height + 0.2f;

    // Porch measurements in house-prefab space (match VecnaCurseCreelGroundsBuilder).
    const float DeckTop = 1.65f;
    const float BayFrontZ = -2.94f;

    enum Opening { Wall, Door, Window }
    enum Theme { House, Basement, Memory }

    struct Room
    {
        public string Name;
        public float X0, Z0, X1, Z1, Y;
        public Theme Theme;
        public Room(string name, float x0, float z0, float x1, float z1, float y = 0f, Theme theme = Theme.House)
        {
            Name = name; X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Y = y; Theme = theme;
        }
        public bool Contains(Vector2 p) => p.x > X0 && p.x < X1 && p.y > Z0 && p.y < Z1;
    }

    // Interior-local layout, metres. +Z runs from the front door toward the back of the house.
    // Basement-level rooms sit at their own X so no wall segment is shared with the ground floor.
    static readonly Room[] Rooms =
    {
        new Room("Foyer", -3f, 0f, 3f, 8f),
        new Room("LivingRoom", -11f, 0f, -3f, 8f),
        new Room("DiningRoom", 3f, 0f, 9f, 8f),
        new Room("Hall", -1f, 8f, 1f, 16f),
        new Room("ClockRoom", 1f, 10f, 7f, 16f),
        new Room("Bedroom", -7f, 10f, -1f, 16f),
        new Room("StairBottom", 8f, 8f, 12f, 14f, B, Theme.Basement), // foot of the basement stairs
        new Room("Basement", 12f, 10f, 20f, 18f, B, Theme.Basement),
        new Room("MemoryRoom", 20f, 10f, 26f, 16f, B, Theme.Memory),
        // Upper floor (Session 28), reached by the foyer stairs.
        new Room("UpperHall", -3f, 0f, 3f, 8f, U),
        new Room("DaughterRoom", -9f, 0f, -3f, 8f, U),
        new Room("MasterBedroom", 3f, 0f, 9f, 8f, U),
        new Room("UpperCorridor", -1f, 8f, 1f, 16f, U),
        new Room("Bathroom", 1f, 10f, 5f, 14f, U),
        new Room("StoreRoom", -5f, 10f, -1f, 14f, U),
    };

    /// <summary>Openings on the upper floor, keyed the same way (the two floors share wall midpoints).</summary>
    static readonly Dictionary<Vector2, Opening> UpperOpenings = new Dictionary<Vector2, Opening>
    {
        { new Vector2(-3f, 5f), Opening.Door },    // landing to the daughter's room
        { new Vector2(3f, 5f), Opening.Door },     // landing to the master bedroom
        { new Vector2(0f, 8f), Opening.Door },     // landing to the corridor
        { new Vector2(1f, 13f), Opening.Door },    // corridor to the bathroom
        { new Vector2(-1f, 11f), Opening.Door },   // corridor to the store room
        { new Vector2(2f, 0f), Opening.Window },
        { new Vector2(-6f, 0f), Opening.Window }, { new Vector2(-9f, 3f), Opening.Window },
        { new Vector2(6f, 0f), Opening.Window }, { new Vector2(9f, 5f), Opening.Window },
        { new Vector2(5f, 11f), Opening.Window }, { new Vector2(0f, 16f), Opening.Window },
    };

    /// <summary>Stairwell from the foyer: no ground-floor ceiling and no upper floor over these 2 m tiles.</summary>
    static bool InStairHole(float x, float z) => x >= -3f - 0.01f && x + Seg <= -1f + 0.01f && z >= -0.01f && z + Seg <= 6f + 0.01f;

    /// <summary>Openings keyed by the midpoint of the wall segment they sit in.</summary>
    static readonly Dictionary<Vector2, Opening> Openings = new Dictionary<Vector2, Opening>
    {
        { new Vector2(0f, 0f), Opening.Door },     // front door
        { new Vector2(-3f, 5f), Opening.Door },    // foyer to living room
        { new Vector2(3f, 5f), Opening.Door },     // foyer to dining room
        { new Vector2(0f, 8f), Opening.Door },     // foyer to hall
        { new Vector2(0f, 16f), Opening.Door },    // hall end, locked door
        { new Vector2(1f, 13f), Opening.Door },    // hall to clock room
        { new Vector2(-1f, 13f), Opening.Door },   // hall to bedroom
        { new Vector2(1f, 9f), Opening.Door },     // hall, basement door: top of the stairs
        { new Vector2(8f, 9f), Opening.Door },     // foot of the stairs into the stair-bottom landing
        { new Vector2(12f, 13f), Opening.Door },   // stair-bottom landing to basement
        { new Vector2(20f, 13f), Opening.Door },   // basement to memory room
        { new Vector2(-2f, 0f), Opening.Window }, { new Vector2(2f, 0f), Opening.Window },
        { new Vector2(-10f, 0f), Opening.Window }, { new Vector2(-4f, 0f), Opening.Window },
        { new Vector2(-11f, 3f), Opening.Window }, { new Vector2(-11f, 5f), Opening.Window },
        { new Vector2(6f, 0f), Opening.Window },
        { new Vector2(9f, 3f), Opening.Window }, { new Vector2(9f, 5f), Opening.Window },
        { new Vector2(7f, 13f), Opening.Window }, { new Vector2(-7f, 13f), Opening.Window },
    };

    /// <summary>Closed doors that show a prop instead of the kit door leaf.</summary>
    static readonly HashSet<Vector2> NoLeaf = new HashSet<Vector2> { new Vector2(0f, 16f), new Vector2(1f, 9f) }; // (1, 9): the locked basement door is built by VecnaCurseAct2Builder

    /// <summary>Doorways onto the basement stairwell: open, even though no room lies behind them.</summary>
    static readonly HashSet<Vector2> StairDoors = new HashSet<Vector2> { new Vector2(1f, 9f), new Vector2(8f, 9f) };

    // Basement stairwell, interior-local: from the hall door (x 1) a top landing to x 2, then 20 steps of
    // 0.3 m x 0.2 m down to the basement level at x 8, inside a 1.2 m wide passage centred on z 9.
    const float StairTopX = 2f, StairBottomX = 8f, StairZ = 9f, StairWidth = 1.2f;

    struct Placement
    {
        public string Module;
        public Vector3 Position;
        public float Yaw;
        public Vector3 Scale;
        public bool Solid;
        public Placement(string module, float x, float y, float z, float yaw, bool solid = true, float scale = 1f)
            : this(module, x, y, z, yaw, new Vector3(scale, scale, scale), solid) { }
        public Placement(string module, float x, float y, float z, float yaw, Vector3 scale, bool solid)
        {
            Module = module; Position = new Vector3(x, y, z); Yaw = yaw; Scale = scale; Solid = solid;
        }
    }

    // Act 2 (Session 27): the dining sideboard, clock-room sideboard, bedroom wardrobe and the old grandfather
    // clock prop were removed; VecnaCurseAct2Builder places the owner's openable furniture and puzzle clock.
    // Kit furniture. Pivot at the back centre on the floor, front toward local +Z; yaw turns it.
    static readonly Placement[] Furniture =
    {
        // Foyer
        // Session 29: the kit "Stairs" module stopped at a 1.6 m landing; BuildUpperStairs builds the full flight.
        new Placement("VineMass", 2.5f, 0f, 0.7f, 200f, false, 0.55f),
        new Placement("Rug", 0.4f, 0.005f, 4.2f, 90f, new Vector3(1f, 1f, 0.6f), false),
        new Placement("SideTable", 2.6f, 0f, 7.0f, -90f),
        new Placement("Mirror", 2.87f, 1.1f, 7.0f, -90f, false),
        new Placement("Chandelier", 0.4f, Height, 4.2f, 0f, false, 0.8f),
        // Living room
        new Placement("Fireplace", -7f, 0f, 8f - WallT, 180f),
        new Placement("Rug", -7f, 0.005f, 4.4f, 0f, false),
        new Placement("Sofa", -7f, 0f, 2.1f, 0f),
        new Placement("CoffeeTable", -7f, 0f, 3.75f, 0f),
        new Placement("Armchair", -9.7f, 0f, 4.6f, 90f),
        new Placement("Armchair", -4.3f, 0f, 4.9f, -90f),
        new Placement("SideTable", -10.5f, 0f, 6.4f, 90f),
        new Placement("FloorLamp", -3.8f, 0f, 7.4f, 0f),
        new Placement("PictureFrame", -7f, 1.55f, WallT + 0.03f, 0f, false),
        new Placement("PictureFrame", -3.13f, 1.6f, 2.2f, -90f, false),
        // Dining room
        new Placement("DiningTable", 5.48f, 0f, 4f, 90f),
        new Placement("DiningChair", 4.85f, 0f, 3.2f, 90f), new Placement("DiningChair", 4.85f, 0f, 4.0f, 90f),
        new Placement("DiningChair", 4.85f, 0f, 4.8f, 70f),
        new Placement("DiningChair", 7.15f, 0f, 3.2f, -90f), new Placement("DiningChair", 7.4f, 0f, 4.3f, -115f),
        new Placement("DiningChair", 6.0f, 0f, 2.05f, 0f), new Placement("DiningChair", 6.0f, 0f, 5.95f, 180f),
        new Placement("Mirror", 3f + WallT, 1.0f, 2f, 90f, false),
        new Placement("Chandelier", 6f, Height, 4f, 0f, false),
        // Hall
        new Placement("PictureFrame", -1f + WallT, 1.5f, 10.5f, 90f, false),
        new Placement("PictureFrame", 1f - WallT, 1.6f, 15.0f, -90f, false),
        new Placement("PictureFrame", -1f + WallT, 1.45f, 14.6f, 90f, false),
        // Clock room: the puzzle clock face on the back wall, a workbench of clock parts, clocks everywhere.
        new Placement("ClockFace", 4f, 1.95f, 16f - WallT, 180f, false, 1.2f),
        new Placement("VeinPatch", 2.3f, 0.2f, 16f - WallT, 180f, false),
        new Placement("VeinPatch", 5.7f, 0.9f, 16f - WallT, 180f, false, 0.8f),
        new Placement("DiningTable", 4f, 0f, 10f + WallT + 0.08f, 0f),
        new Placement("DiningChair", 4f, 0f, 11.9f, 180f),
        new Placement("Chandelier", 4f, Height, 13f, 0f, false, 0.8f),
        new Placement("Rug", 4f, 0.005f, 13.4f, 90f, new Vector3(0.8f, 1f, 0.7f), false),
        // Bedroom
        new Placement("Bed", -4f, 0f, 16f - WallT, 180f),
        new Placement("SideTable", -5.4f, 0f, 16f - WallT, 180f),
        new Placement("SideTable", -2.6f, 0f, 16f - WallT, 180f),
        new Placement("Rug", -4f, 0.005f, 12.6f, 0f, new Vector3(0.75f, 1f, 0.75f), false),
        new Placement("FloorLamp", -1.55f, 0f, 15.4f, 0f),
        new Placement("Mirror", -1f - WallT, 1.0f, 11f, -90f, false),
        new Placement("PictureFrame", -4f, 1.5f, 10f + WallT + 0.03f, 0f, false),
        new Placement("VineMass", -6.4f, 0f, 15.4f, 45f, false, 0.7f),
        new Placement("VeinPatch", -4f, 1.4f, 16f - WallT, 180f, false, 0.8f),
        // Basement
        new Placement("Furnace", 18.5f, B, 18f - WallT, 180f),
        new Placement("Shelf", 12f + WallT, B, 16f, 90f),
        new Placement("Shelf", 12f + WallT, B, 11f, 90f),
        new Placement("DiningTable", 15f, B, 18f - WallT, 180f),
        new Placement("Crate", 14.2f, B, 10.6f, 10f), new Placement("Crate", 14.9f, B, 10.5f, -15f),
        new Placement("Crate", 14.5f, B + 0.6f, 10.6f, 30f), new Placement("Crate", 19.2f, B, 10.7f, 5f),
        new Placement("VineMass", 19.6f, B, 14.6f, -90f, false, 0.8f),
        new Placement("Chandelier", 16f, B + Height, 14f, 0f, false, 0.45f),
        // Secret memory room: veins, a pedestal for a memory fragment, the rift gate on the far wall.
        new Placement("Pedestal", 23f, B, 11.2f, 0f),
        new Placement("VeinPatch", 22f, B + 0.2f, 16f - WallT, 180f, false),
        new Placement("VeinPatch", 24.2f, B + 0.9f, 16f - WallT, 180f, false, 0.9f),
        new Placement("VeinPatch", 23f, B + 0.3f, 10f + WallT, 0f, false),
        new Placement("VeinPatch", 26f - WallT, B + 0.2f, 10.9f, -90f, false),
        new Placement("VeinPatch", 26f - WallT, B + 0.5f, 15.1f, -90f, false),
        new Placement("PictureFrame", 21.2f, B + 1.5f, 10f + WallT + 0.03f, 0f, false),
        new Placement("PictureFrame", 24.8f, B + 1.7f, 10f + WallT + 0.03f, 0f, false),
        new Placement("Mirror", 20f + WallT, B + 1.0f, 11f, 90f, false),
        new Placement("VineMass", 20.6f, B, 15.4f, 120f, false, 0.6f),
        // ---- Upper floor (Session 28). Owner furniture, the toy chest, bathroom fittings and loot come from
        // VecnaCurseUpperFloorBuilder. ----
        // Landing
        new Placement("Rug", 1.2f, U + 0.005f, 4.6f, 0f, new Vector3(0.55f, 1f, 1.4f), false),
        new Placement("SideTable", 2.6f, U, 7.3f, -90f),
        new Placement("PictureFrame", 3f - WallT, U + 1.55f, 2.2f, -90f, false),
        new Placement("PictureFrame", 1.9f, U + 1.5f, 8f - WallT - 0.03f, 180f, false), // clear of the corridor door at x 0
        new Placement("Chandelier", 1f, U + Height, 4.5f, 0f, false, 0.7f),
        new Placement("VineMass", 2.4f, U, 0.6f, 200f, false, 0.6f),
        // Daughter's room (photo 4 was taken here)
        new Placement("Bed", -6.3f, U, 8f - WallT, 180f, false, 0.8f),
        new Placement("SideTable", -7.55f, U, 8f - WallT, 180f),
        new Placement("Rug", -6f, U + 0.005f, 4.4f, 0f, new Vector3(0.7f, 1f, 0.7f), false),
        new Placement("PictureFrame", -4.1f, U + 1.6f, WallT + 0.03f, 0f, false), // clear of the window at x -6
        new Placement("VineMass", -8.4f, U, 0.7f, 30f, false, 0.5f),
        new Placement("VeinPatch", -3f - WallT, U + 0.8f, 1.6f, -90f, false, 0.7f),
        // Master bedroom
        new Placement("Bed", 6.4f, U, 8f - WallT, 180f),
        new Placement("SideTable", 5.0f, U, 8f - WallT, 180f),
        new Placement("SideTable", 7.8f, U, 8f - WallT, 180f),
        new Placement("Rug", 6.4f, U + 0.005f, 4.6f, 0f, new Vector3(0.8f, 1f, 0.8f), false),
        new Placement("Mirror", 3f + WallT, U + 1.0f, 1.9f, 90f, false),
        new Placement("Chandelier", 6f, U + Height, 4.2f, 0f, false, 0.75f),
        new Placement("FloorLamp", 8.5f, U, 7.3f, 0f),
        // Corridor
        new Placement("Rug", 0f, U + 0.005f, 12f, 0f, new Vector3(0.45f, 1f, 1.8f), false),
        new Placement("PictureFrame", -1f + WallT, U + 1.5f, 9.1f, 90f, false),
        new Placement("PictureFrame", 1f - WallT, U + 1.55f, 15f, -90f, false),
        new Placement("VeinPatch", 0f, U + 0.4f, 16f - WallT, 180f, false, 0.8f),
        // Store room
        new Placement("Shelf", -5f + WallT, U, 11.1f, 90f),
        new Placement("Shelf", -5f + WallT, U, 12.9f, 90f),
        new Placement("Crate", -1.6f, U, 13.4f, 12f), new Placement("Crate", -1.7f, U + 0.6f, 13.4f, -20f),
        new Placement("Crate", -2.4f, U, 13.5f, 40f),
    };

    // Downloaded props from Milestone 2 (prefabs carry their own colliders).
    static readonly Placement[] Props =
    {
        new Placement("Flashlight", 2.6f, 0.72f, 7.0f, 30f),
        new Placement("CRTTelevision", -10.3f, 0f, 7.3f, 135f),
        new Placement("CassettePlayer", -7.2f, 0.45f, 3.95f, 160f),
        new Placement("WallClock", 6f, 2.05f, 8f - WallT - 0.02f, 180f),
        new Placement("LockedDoor", 0f, 0f, 16f, 180f),
        // Clock room
        new Placement("WallClock", 1f + WallT + 0.02f, 2.0f, 15f, 90f),
        new Placement("WallClock", 7f - WallT - 0.02f, 2.2f, 11f, -90f),
        new Placement("WallClock", 2.5f, 2.3f, 10f + WallT + 0.02f, 0f),
        new Placement("WallClock", 6.2f, 2.4f, 16f - WallT - 0.02f, 180f),
    };

    struct Pool
    {
        public Vector3 Position;
        public float Size;
        public string Kind;
        public Pool(float x, float y, float z, float size, string kind) { Position = new Vector3(x, y + 0.02f, z); Size = size; Kind = kind; }
    }

    static readonly Pool[] Pools =
    {
        new Pool(0.4f, 0f, 4.2f, 4.2f, "Warm"), new Pool(6f, 0f, 4f, 4.6f, "Warm"), new Pool(-3.8f, 0f, 7.1f, 2.4f, "Warm"),
        new Pool(-7f, 0f, 7.0f, 3.6f, "Fire"),
        new Pool(4f, 0f, 13f, 4.2f, "Warm"), new Pool(-1.6f, 0f, 15.1f, 2.6f, "Warm"),
        new Pool(16f, B, 14f, 3.6f, "Warm"), new Pool(18.5f, B, 16.7f, 2.2f, "Fire"),
        new Pool(23f, B, 11.2f, 2.6f, "Vein"),
        new Pool(1f, U, 5.2f, 3.6f, "Warm"), new Pool(6f, U, 4.2f, 4f, "Warm"), new Pool(8.4f, U, 7.0f, 2f, "Warm"),
        new Pool(-6f, U, 5f, 2.6f, "Warm"), new Pool(0f, U, 12f, 2f, "Warm"), new Pool(3f, U, 12f, 2.4f, "Warm"),
    };

    static Dictionary<Theme, Dictionary<Material, Material>> themes;

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 7 Creel Interior Build")]
    public static void Run() => Build("Milestone 7");

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 10 Creel Rooms Build")]
    public static void RunRooms() => Build("Milestone 10");

    /// <summary>One builder makes every room; Milestone 10 added the clock room, bedroom, basement and memory room.</summary>
    static void Build(string label)
    {
        if (!RK.BeginBuild("Creel interior")) return;

        Dictionary<string, Material> materials = PrepareMaterials();
        Dictionary<string, Module> kit = LoadInteriorKit(materials);
        Dictionary<string, Module> realm = RK.PrepareRealmKit();
        if (kit == null || realm == null) return;
        foreach (var pair in realm)
        {
            if (!kit.ContainsKey(pair.Key)) kit[pair.Key] = pair.Value;
        }
        themes = BuildThemes(materials);

        Scene scene = RK.OpenVecnaScene();
        Transform house = FindHouse(scene);
        if (house == null)
        {
            Debug.LogError($"[VecnaCurse] {HouseInstanceName} not found in the scene. Run the Milestone 3 build first.");
            return;
        }

        HB.RemoveRoot(scene, RootName);
        var root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, scene);

        var interior = new GameObject("VC_InteriorSet").transform;
        interior.SetParent(root.transform, false);
        interior.position = InteriorOrigin;
        Transform collision = RK.Group(interior, "VC_Collision");

        var parts = new Dictionary<Material, List<CombineInstance>>();
        BuildShell(kit, parts, collision);
        BuildFurniture(kit, parts, collision);
        BuildStairwell(interior, collision, materials);
        BuildUpperStairs(interior, collision, materials);
        Dictionary<Material, MeshRenderer> renderers = RK.WriteCombined(RK.Group(interior, "VC_InteriorMeshes"), parts, MeshFolder, "VC_Interior_");
        PlaceProps(interior);
        BuildPoolsAndFlicker(interior, renderers, materials);
        BuildDoorways(interior, house, root.transform, realm);

        RK.FinishBuild(scene);
        RK.LogStats(interior, "Interior");
        Debug.Log($"[VecnaCurse] {label} Creel interior build finished ({Rooms.Length} rooms).");
    }

    /// <summary>Refreshes the merged house meshes from the current kit without touching the scene's objects.</summary>
    internal static void RefreshMeshes(Scene scene)
    {
        Dictionary<string, Material> materials = PrepareMaterials();
        Dictionary<string, Module> kit = LoadInteriorKit(materials);
        foreach (var pair in RK.PrepareRealmKit()) if (!kit.ContainsKey(pair.Key)) kit[pair.Key] = pair.Value;
        themes = BuildThemes(materials);
        var scratch = new GameObject("VC_Scratch").transform; // takes the colliders the placement code adds
        var parts = new Dictionary<Material, List<CombineInstance>>();
        BuildShell(kit, parts, RK.Group(scratch, "Collision"));
        BuildFurniture(kit, parts, RK.Group(scratch, "Collision2"));
        Object.DestroyImmediate(scratch.gameObject);
        RK.RefreshCombined(RK.FindInScene(scene, "VC_InteriorMeshes"), parts, MeshFolder, "VC_Interior_");
    }

    /// <summary>Interior kit with its materials, for other builders that borrow modules (walls, vines, stairs).</summary>
    internal static Dictionary<string, Module> PrepareKit() => LoadInteriorKit(PrepareMaterials());

    static Dictionary<string, Material> PrepareMaterials()
    {
        RK.CreateFolder("Assets/VecnaCurse/Environments/CreelHouse", "Interior");
        RK.CreateFolder("Assets/VecnaCurse/Materials", "Interior");
        return CreateMaterials();
    }

    static Dictionary<string, Module> LoadInteriorKit(Dictionary<string, Material> materials)
    {
        if (!HB.ConfigureModel(ModelPath, materials)) return null;
        return RK.LoadKit(ModelPath, "Wall_Plain", "Wall_Door", "Wall_Window", "Floor_Tile", "Ceiling_Tile", "DoorLeaf",
            "VineMass", "Stairs", "Bed", "Wardrobe", "Crate", "Shelf", "Furnace");
    }

    static Dictionary<Theme, Dictionary<Material, Material>> BuildThemes(Dictionary<string, Material> m)
    {
        return new Dictionary<Theme, Dictionary<Material, Material>>
        {
            [Theme.House] = new Dictionary<Material, Material>(),
            [Theme.Basement] = new Dictionary<Material, Material>
            {
                [m["VC_Int_Wallpaper"]] = m["VC_Int_Stone"], [m["VC_Int_Wainscot"]] = m["VC_Int_Stone"],
                [m["VC_Int_Floor"]] = m["VC_Int_Concrete"], [m["VC_Int_Ceiling"]] = m["VC_Int_Concrete"],
            },
            [Theme.Memory] = new Dictionary<Material, Material>
            {
                [m["VC_Int_Wallpaper"]] = m["VC_Int_MemoryWall"], [m["VC_Int_Ceiling"]] = m["VC_Int_Soot"],
            },
        };
    }

    static System.Func<Material, Material> Remap(Theme theme)
    {
        Dictionary<Material, Material> map = themes[theme];
        if (map.Count == 0) return null;
        return material => map.TryGetValue(material, out Material swapped) ? swapped : material;
    }

    // ---------- Shell: walls, floors, ceilings ----------

    static void BuildShell(Dictionary<string, Module> kit, Dictionary<Material, List<CombineInstance>> parts, Transform collision)
    {
        foreach (Room room in Rooms)
        {
            System.Func<Material, Material> remap = Remap(room.Theme);
            // Floor and ceiling tiles.
            for (float x = room.X0; x < room.X1 - 0.01f; x += Seg)
            {
                for (float z = room.Z0; z < room.Z1 - 0.01f; z += Seg)
                {
                    Matrix4x4 at = Matrix4x4.Translate(new Vector3(x, room.Y, z));
                    bool hole = InStairHole(x, z);
                    if (!(hole && room.Y > 0.1f)) RK.Add(parts, kit["Floor_Tile"], at, remap);
                    if (!(hole && Mathf.Abs(room.Y) < 0.01f)) RK.Add(parts, kit["Ceiling_Tile"], at, remap);
                    if (room.Y > 0.1f && !hole)
                        RK.AddBox(collision, $"{room.Name}_Floor_{x:0}_{z:0}", new Vector3(x + Seg * 0.5f, room.Y - 0.1f, z + Seg * 0.5f), Quaternion.identity, new Vector3(Seg, 0.2f, Seg));
                }
            }
            Vector3 size = new Vector3(room.X1 - room.X0, 0.2f, room.Z1 - room.Z0);
            if (room.Y < 0.1f)
                RK.AddBox(collision, room.Name + "_Floor", new Vector3((room.X0 + room.X1) * 0.5f, room.Y - 0.1f, (room.Z0 + room.Z1) * 0.5f), Quaternion.identity, size);

            // Walls: each edge split into 2 m segments, room face inward.
            for (float x = room.X0; x < room.X1 - 0.01f; x += Seg)
            {
                AddWall(kit, parts, collision, room, new Vector2(x + 1f, room.Z0), Vector3.forward, remap);
                AddWall(kit, parts, collision, room, new Vector2(x + 1f, room.Z1), Vector3.back, remap);
            }
            for (float z = room.Z0; z < room.Z1 - 0.01f; z += Seg)
            {
                AddWall(kit, parts, collision, room, new Vector2(room.X0, z + 1f), Vector3.right, remap);
                AddWall(kit, parts, collision, room, new Vector2(room.X1, z + 1f), Vector3.left, remap);
            }
        }
    }

    /// <summary>Placement of a wall segment: x 0..2 along the wall, room face toward local +Z.</summary>
    static Matrix4x4 WallFrame(Vector2 mid, Vector3 inward, float y)
    {
        Quaternion rotation = Quaternion.LookRotation(inward, Vector3.up);
        Vector3 start = new Vector3(mid.x, y, mid.y) - rotation * Vector3.right * (Seg * 0.5f);
        return Matrix4x4.TRS(start, rotation, Vector3.one);
    }

    static void AddWall(Dictionary<string, Module> kit, Dictionary<Material, List<CombineInstance>> parts, Transform collision,
        Room room, Vector2 mid, Vector3 inward, System.Func<Material, Material> remap)
    {
        bool upper = room.Y > 0.1f;
        (upper ? UpperOpenings : Openings).TryGetValue(mid, out Opening opening);
        string module = opening == Opening.Door ? "Wall_Door" : opening == Opening.Window ? "Wall_Window" : "Wall_Plain";

        Quaternion rotation = Quaternion.LookRotation(inward, Vector3.up);
        Matrix4x4 place = WallFrame(mid, inward, room.Y);
        RK.Add(parts, kit[module], place, remap);

        string name = $"{room.Name}_Wall_{mid.x:0.#}_{mid.y:0.#}";
        const float depth = WallT + 0.04f;
        if (opening == Opening.Door)
        {
            float side = (Seg - DoorW) * 0.5f;
            RK.AddBox(collision, name + "_L", place.MultiplyPoint3x4(new Vector3(side * 0.5f, Height * 0.5f, depth * 0.5f)), rotation, new Vector3(side, Height, depth));
            RK.AddBox(collision, name + "_R", place.MultiplyPoint3x4(new Vector3(Seg - side * 0.5f, Height * 0.5f, depth * 0.5f)), rotation, new Vector3(side, Height, depth));

            // A door with no room behind it is closed: block it, show a leaf and hide the void behind the gaps.
            Vector2 behind = mid - new Vector2(inward.x, inward.z) * 0.5f;
            if (!InAnyRoom(behind, room.Y) && !(!upper && StairDoors.Contains(mid)))
            {
                RK.AddBox(collision, name + "_Closed", place.MultiplyPoint3x4(new Vector3(Seg * 0.5f, DoorH * 0.5f, depth * 0.5f)), rotation, new Vector3(DoorW, DoorH, depth));
                AddVoidBacking(collision.parent, name + "_Void", place.MultiplyPoint3x4(new Vector3(Seg * 0.5f, DoorH * 0.5f, -0.02f)), rotation);
                if (upper || !NoLeaf.Contains(mid))
                    RK.Add(parts, kit["DoorLeaf"], place * Matrix4x4.Translate(new Vector3(Seg * 0.5f - 0.53f, 0f, 0.035f)));
            }
        }
        else
        {
            RK.AddBox(collision, name, place.MultiplyPoint3x4(new Vector3(Seg * 0.5f, Height * 0.5f, depth * 0.5f)), rotation, new Vector3(Seg, Height, depth));
        }
    }

    static bool InAnyRoom(Vector2 p, float y)
    {
        foreach (Room room in Rooms)
        {
            if (Mathf.Abs(room.Y - y) < 0.01f && room.Contains(p)) return true;
        }
        return false;
    }

    /// <summary>Black card behind a closed door, so the gaps round the leaf never show the void.</summary>
    static void AddVoidBacking(Transform parent, string name, Vector3 localPosition, Quaternion rotation)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        // The built-in quad faces -Z; turn it to face into the room.
        go.transform.localRotation = rotation * Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = new Vector3(DoorW + 0.3f, DoorH + 0.3f, 1f);
        go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = ColourMaterial("VC_Int_Void", Color.black, Unlit);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.isStatic = true;
    }

    // ---------- Furniture ----------

    static void BuildFurniture(Dictionary<string, Module> kit, Dictionary<Material, List<CombineInstance>> parts, Transform collision)
    {
        foreach (Placement p in Furniture)
        {
            if (!kit.TryGetValue(p.Module, out Module module))
            {
                Debug.LogWarning($"[VecnaCurse] Kit module {p.Module} missing; skipped.");
                continue;
            }
            Quaternion rotation = Quaternion.Euler(0f, p.Yaw, 0f);
            Matrix4x4 place = Matrix4x4.TRS(p.Position, rotation, p.Scale);
            RK.Add(parts, module, place);
            if (p.Solid) RK.AddModuleBox(collision, module, place, p.Yaw, p.Scale);
        }

    }

    static void PlaceProps(Transform interior)
    {
        Transform group = RK.Group(interior, "VC_InteriorProps");
        foreach (Placement p in Props)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropFolder}VC_Prop_{p.Module}.prefab");
            if (prefab == null)
            {
                Debug.LogWarning($"[VecnaCurse] Prop VC_Prop_{p.Module} missing. Run the Milestone 2 build.");
                continue;
            }
            var prop = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
            prop.transform.SetLocalPositionAndRotation(p.Position, Quaternion.Euler(0f, p.Yaw, 0f));
        }
    }

    // ---------- Light pools and flicker ----------

    static void BuildPoolsAndFlicker(Transform interior, Dictionary<Material, MeshRenderer> renderers, Dictionary<string, Material> materials)
    {
        Transform group = RK.Group(interior, "VC_LightPools");
        var warm = new List<Renderer>();
        var fire = new List<Renderer>();
        var vein = new List<Renderer>();
        foreach (Pool pool in Pools)
        {
            Renderer r = RK.AddPool(group, "Pool_" + pool.Kind, pool.Position, pool.Size, PoolMaterial(pool.Kind));
            (pool.Kind == "Fire" ? fire : pool.Kind == "Vein" ? vein : warm).Add(r);
        }

        // Moonlight on the floor under each window.
        foreach (var floor in new[] { Openings, UpperOpenings })
        foreach (var pair in floor)
        {
            if (pair.Value != Opening.Window) continue;
            Vector2 mid = pair.Key;
            Vector3 inward = Vector3.zero;
            float y = 0f;
            bool upperFloor = floor == UpperOpenings;
            foreach (Room room in Rooms)
            {
                if ((room.Y > 0.1f) != upperFloor) continue;
                Vector3 before = inward;
                if (Mathf.Approximately(mid.y, room.Z0) && mid.x > room.X0 && mid.x < room.X1) inward = Vector3.forward;
                else if (Mathf.Approximately(mid.y, room.Z1) && mid.x > room.X0 && mid.x < room.X1) inward = Vector3.back;
                else if (Mathf.Approximately(mid.x, room.X0) && mid.y > room.Z0 && mid.y < room.Z1) inward = Vector3.right;
                else if (Mathf.Approximately(mid.x, room.X1) && mid.y > room.Z0 && mid.y < room.Z1) inward = Vector3.left;
                if (inward != before) y = room.Y;
            }
            Vector3 at = new Vector3(mid.x, y + 0.021f, mid.y) + inward * 1.0f;
            RK.AddPool(group, "Pool_Moon", at, 1.9f, PoolMaterial("Moon"));
        }

        if (renderers.TryGetValue(materials["VC_Int_Ember"], out MeshRenderer embers))
        {
            fire.Add(embers);
            RK.AddFlicker(embers.gameObject, fire, EmissiveFlicker.Pattern.Smoulder, 0.45f);
        }
        if (renderers.TryGetValue(materials["VC_Int_Glow"], out MeshRenderer bulbs))
        {
            warm.Add(bulbs);
            RK.AddFlicker(bulbs.gameObject, warm, EmissiveFlicker.Pattern.Flicker, 0.35f);
        }
        Material crack = AssetDatabase.LoadAssetAtPath<Material>($"{RK.MaterialFolder}/VC_Realm_Crack.mat");
        if (crack != null && renderers.TryGetValue(crack, out MeshRenderer veins))
        {
            vein.Add(veins);
            RK.AddFlicker(veins.gameObject, vein, EmissiveFlicker.Pattern.Smoulder, 0.4f);
        }
    }

    // ---------- Door transitions ----------

    static void BuildDoorways(Transform interior, Transform house, Transform root, Dictionary<string, Module> realm)
    {
        if ((house.lossyScale - Vector3.one).sqrMagnitude > 0.0001f)
            Debug.LogWarning($"[VecnaCurse] {HouseInstanceName} is scaled {house.lossyScale}; porch trigger sizes assume scale 1.");

        Transform portals = RK.Group(root, "VC_DoorPortals");

        // Fader shared by every portal in the scene.
        var faderGo = new GameObject("VC_ScreenFader");
        faderGo.transform.SetParent(root, false);
        var fader = faderGo.AddComponent<VCScreenFader>();
        var faderSo = new SerializedObject(fader);
        faderSo.FindProperty("fadeMaterial").objectReferenceValue = FadeMaterial();
        faderSo.ApplyModifiedPropertiesWithoutUndo();

        // Front door. Interior arrival: just inside the door, facing into the house.
        Transform inside = RK.Marker(interior, "VC_Arrival_Inside", new Vector3(0f, 0f, 1.7f), 0f);
        // Exterior arrival: on the porch landing, facing away from the door (the door faces house -Z).
        var porch = new GameObject("VC_Arrival_Porch").transform;
        porch.SetParent(portals, false);
        porch.SetPositionAndRotation(house.TransformPoint(new Vector3(0f, DeckTop, -5.0f)), house.rotation * Quaternion.Euler(0f, 180f, 0f));

        RK.AddPortal(portals, "VC_Portal_FrontDoorOutside",
            house.TransformPoint(new Vector3(0f, DeckTop + 1.0f, BayFrontZ - 0.3f)), house.rotation, new Vector3(1.6f, 2.0f, 0.6f), inside);
        RK.AddPortal(portals, "VC_Portal_FrontDoorInside",
            interior.TransformPoint(new Vector3(0f, 1.0f, WallT + 0.35f)), interior.rotation, new Vector3(1.3f, 2.0f, 0.5f), porch);

        // The basement is reached by walking down the stairwell behind the hall door (BuildStairwell); no portal.

        // Memory room rift to the Upside Down (destination linked by VecnaCurseRealmKit.LinkRealms).
        RK.Marker(interior, "VC_Arrival_MemoryRoom", new Vector3(23.6f, B, 13f), -90f);
        RK.AddGate(interior, realm, "VC_Portal_MemoryGate", new Vector3(26f - WallT - 0.25f, B, 13f), -90f, 0.85f);
    }

    // ---------- Basement stairwell ----------

    static void BuildStairwell(Transform interior, Transform collision, Dictionary<string, Material> m)
    {
        Transform group = RK.Group(interior, "VC_Stairwell");
        float z0 = StairZ - StairWidth * 0.5f, z1 = StairZ + StairWidth * 0.5f;
        float drop = -B;
        const int steps = 20;
        float tread = (StairBottomX - StairTopX) / steps, rise = drop / steps;

        // Top landing, from the hall doorway to the first step.
        Slab(group, "TopLanding", new Vector3((1f + StairTopX) * 0.5f, -0.1f, StairZ), new Vector3(StairTopX - 1f + 0.1f, 0.2f, StairWidth), m["VC_Int_Floor"]);
        RK.AddBox(collision, "Stair_TopLanding", new Vector3((1f + StairTopX) * 0.5f, -0.1f, StairZ), Quaternion.identity, new Vector3(StairTopX - 1f + 0.2f, 0.2f, StairWidth));
        // Steps: each a block down to the one below, so no gap shows.
        for (int i = 0; i < steps; i++)
        {
            float top = -rise * (i + 1);
            float x = StairTopX + tread * (i + 0.5f);
            Slab(group, "Step" + i, new Vector3(x, top - rise, StairZ), new Vector3(tread, rise * 2f, StairWidth), m["VC_Int_Boards"]);
            Slab(group, "Nosing" + i, new Vector3(x - tread * 0.5f + 0.02f, top - 0.015f, StairZ), new Vector3(0.05f, 0.03f, StairWidth), m["VC_Int_Trim"]);
        }
        // Walkable ramp through the tread middles (about 34 degrees, under the CharacterController's 45 degree limit).
        float run = StairBottomX - StairTopX;
        float angle = Mathf.Atan2(drop, run) * Mathf.Rad2Deg;
        Vector3 mid = new Vector3((StairTopX + StairBottomX) * 0.5f, -drop * 0.5f - rise * 0.5f, StairZ);
        Quaternion tilt = Quaternion.Euler(0f, 0f, -angle);
        RK.AddBox(collision, "Stair_Ramp", mid - tilt * Vector3.up * 0.1f, tilt, new Vector3(Mathf.Sqrt(run * run + drop * drop) + 0.2f, 0.2f, StairWidth));

        // Side walls (plaster above ground level, stone below), a sloped ceiling and a handrail.
        float wallX = (1f + StairBottomX) * 0.5f, wallLen = StairBottomX - 1f;
        foreach (float z in new[] { z0 - 0.06f, z1 + 0.06f })
        {
            Slab(group, "WallUpper", new Vector3(wallX, 1.6f, z), new Vector3(wallLen, 3.2f, 0.12f), m["VC_Int_Plaster"]);
            Slab(group, "WallLower", new Vector3(wallX, B * 0.5f, z), new Vector3(wallLen, -B, 0.12f), m["VC_Int_Stone"]);
            RK.AddBox(collision, "Stair_Wall", new Vector3(wallX, (B + Height) * 0.5f, z), Quaternion.identity, new Vector3(wallLen, Height - B, 0.12f));
        }
        Slab(group, "CeilingTop", new Vector3((1f + StairTopX) * 0.5f + 0.25f, 2.45f, StairZ), new Vector3(StairTopX - 1f + 0.5f, 0.1f, StairWidth + 0.24f), m["VC_Int_Ceiling"]);
        Transform ceiling = Slab(group, "CeilingSlope", mid + Vector3.up * 2.55f, new Vector3(Mathf.Sqrt(run * run + drop * drop) + 0.4f, 0.1f, StairWidth + 0.24f), m["VC_Int_Ceiling"]);
        ceiling.localRotation = tilt;
        Transform rail = Slab(group, "Handrail", mid + Vector3.up * 0.9f + Vector3.forward * (StairWidth * 0.5f - 0.06f), new Vector3(Mathf.Sqrt(run * run + drop * drop), 0.05f, 0.05f), m["VC_Int_Wood"]);
        rail.localRotation = tilt;
        // Above the foot-of-stairs doorway: fill from the door lintel up to the sloped ceiling.
        Slab(group, "BottomHeader", new Vector3(StairBottomX - 0.06f, B + DoorH + 0.6f, StairZ), new Vector3(0.12f, 1.2f, StairWidth + 0.24f), m["VC_Int_Stone"]);

        // One weak bare bulb halfway down.
        var bulb = Slab(group, "Bulb", new Vector3(5f, mid.y + 2.35f, StairZ), new Vector3(0.07f, 0.1f, 0.07f), m["VC_Int_Glow"]);
        var lightGo = new GameObject("StairLight");
        lightGo.transform.SetParent(group, false);
        lightGo.transform.localPosition = bulb.localPosition - Vector3.up * 0.15f;
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.7f, 0.42f);
        light.intensity = 1.4f;
        light.range = 6.5f;
        light.shadows = LightShadows.None;
    }

    // ---------- Foyer stairs to the upper floor ----------

    /// <summary>
    /// The kit staircase in the foyer (x -2.9..-1.7, rising toward +Z from z 0.9 to 2.75 m at z 4.2) is made
    /// walkable: one ramp collider through it, two extra steps and a landing slab up to the upper floor at U, a
    /// railing round the stairwell hole, a beam along the hole's open edge and filler strips over the 0.2 m gap
    /// between the ground-floor walls and the upper walls.
    /// </summary>
    static void BuildUpperStairs(Transform interior, Transform collision, Dictionary<string, Material> m)
    {
        Transform group = RK.Group(interior, "VC_UpperStairs");
        const float x0 = -3f, x1 = -1f, kitTopZ = 4.17f, landingZ = 4.63f, holeZ = 6f, startZ = 0.87f;
        float midX = (x0 + x1) * 0.5f;

        // The full flight: 17 steps of 0.2 m from the foyer floor to the landing, each a block down to the one
        // below so no gap shows, with a dark nosing, and a closed side (stringer) on the open edge.
        const int steps = 17;
        float tread = (landingZ - startZ) / steps, riseStep = U / steps;
        const float sx0 = -2.95f, sx1 = -1.65f;
        float sMid = (sx0 + sx1) * 0.5f, sWide = sx1 - sx0;
        for (int i = 0; i < steps; i++)
        {
            float top = riseStep * (i + 1);
            float z = startZ + tread * (i + 0.5f);
            float depth = Mathf.Min(top, 0.6f);
            Slab(group, "UpperStep" + i, new Vector3(sMid, top - depth * 0.5f, z), new Vector3(sWide, depth, tread + 0.005f), m["VC_Int_Boards"]);
            Slab(group, "UpperNosing" + i, new Vector3(sMid, top - 0.015f, z - tread * 0.5f + 0.02f), new Vector3(sWide, 0.03f, 0.05f), m["VC_Int_Trim"]);
        }
        float flight = Mathf.Sqrt((landingZ - startZ) * (landingZ - startZ) + U * U);
        Transform stringer = Slab(group, "Stringer", new Vector3(sx1 + 0.03f, U * 0.5f - 0.2f, (startZ + landingZ) * 0.5f), new Vector3(0.06f, 0.45f, flight), m["VC_Int_Wood"]);
        stringer.localRotation = Quaternion.Euler(-Mathf.Atan2(U, landingZ - startZ) * Mathf.Rad2Deg, 0f, 0f);
        Slab(group, "Landing", new Vector3(midX, U - 0.15f, (landingZ + holeZ) * 0.5f), new Vector3(x1 - x0, 0.3f, holeZ - landingZ), m["VC_Int_Boards"]);
        RK.AddBox(collision, "UpperLanding", new Vector3(midX, U - 0.15f, (landingZ + holeZ) * 0.5f), Quaternion.identity, new Vector3(x1 - x0, 0.3f, holeZ - landingZ));

        // Walkable ramp from the foot of the kit stairs to the landing edge (about 42 degrees, under the
        // CharacterController's 45 degree limit).
        float run = landingZ - startZ, rise = U;
        float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
        Quaternion tilt = Quaternion.Euler(-angle, 0f, 0f);
        Vector3 mid = new Vector3(-2.3f, rise * 0.5f, (startZ + landingZ) * 0.5f);
        // Raised 0.1 m so its surface runs through the middle of each step, not along the step fronts.
        RK.AddBox(collision, "UpperStair_Ramp", mid + Vector3.up * 0.1f - tilt * Vector3.up * 0.1f, tilt, new Vector3(1.25f, 0.2f, Mathf.Sqrt(run * run + rise * rise) + 0.1f));
        // A wall beside the stairs' open side stops a sideways fall from the ramp.
        RK.AddBox(collision, "UpperStair_Side", new Vector3(-1.62f, 1.6f, (startZ + kitTopZ) * 0.5f + 0.4f), Quaternion.identity, new Vector3(0.05f, 3.2f, kitTopZ - startZ - 0.8f));

        // Handrail on the open side of the stairs.
        Transform rail = Slab(group, "StairRail", new Vector3(-1.66f, 0.95f + rise * 0.5f, (startZ + landingZ) * 0.5f), new Vector3(0.05f, 0.05f, Mathf.Sqrt(run * run + rise * rise)), m["VC_Int_Wood"]);
        rail.localRotation = tilt;
        for (int i = 0; i < 4; i++)
        {
            float z = Mathf.Lerp(startZ + 0.15f, kitTopZ - 0.1f, i / 3f);
            float y = Mathf.Lerp(0f, rise, (z - startZ) / run);
            Slab(group, "StairPost" + i, new Vector3(-1.66f, y + 0.475f, z), new Vector3(0.05f, 0.95f, 0.05f), m["VC_Int_Wood"]);
        }

        // Upper railing along the hole's open edge (x = -1), with a beam under it seen from the foyer.
        float railLen = landingZ - WallT;
        float railMidZ = (WallT + landingZ) * 0.5f;
        Slab(group, "HoleBeam", new Vector3(x1 - 0.06f, U - 0.25f, railMidZ), new Vector3(0.14f, 0.5f, railLen), m["VC_Int_Trim"]);
        Slab(group, "LandingRail", new Vector3(x1 - 0.06f, U + 0.92f, railMidZ), new Vector3(0.07f, 0.06f, railLen), m["VC_Int_Wood"]);
        for (int i = 0; i < 6; i++)
            Slab(group, "LandingPost" + i, new Vector3(x1 - 0.06f, U + 0.46f, Mathf.Lerp(WallT + 0.05f, landingZ - 0.05f, i / 5f)), new Vector3(0.05f, 0.92f, 0.05f), m["VC_Int_Wood"]);
        RK.AddBox(collision, "UpperRail", new Vector3(x1 - 0.06f, U + 0.5f, railMidZ), Quaternion.identity, new Vector3(0.1f, 1.0f, railLen));

        // Filler strips over the gap between the ground walls (top at Height) and the upper walls (from U).
        Slab(group, "GapWest", new Vector3(x0 + WallT * 0.5f, (Height + U) * 0.5f, holeZ * 0.5f), new Vector3(WallT, U - Height + 0.02f, holeZ), m["VC_Int_Wallpaper"]);
        Slab(group, "GapFront", new Vector3(midX, (Height + U) * 0.5f, WallT * 0.5f), new Vector3(x1 - x0, U - Height + 0.02f, WallT), m["VC_Int_Wallpaper"]);

        // A bare bulb over the stairwell.
        var bulb = Slab(group, "Bulb", new Vector3(-2f, U + Height - 0.35f, 2.6f), new Vector3(0.07f, 0.1f, 0.07f), m["VC_Int_Glow"]);
        var lightGo = new GameObject("StairLight");
        lightGo.transform.SetParent(group, false);
        lightGo.transform.localPosition = bulb.localPosition - Vector3.up * 0.15f;
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.7f, 0.42f);
        light.intensity = 1.2f;
        light.range = 6.5f;
        light.shadows = LightShadows.None;
    }

    static Transform Slab(Transform parent, string name, Vector3 localCentre, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localCentre;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = material;
        go.isStatic = true;
        return go.transform;
    }

    static void DoorTrigger(Transform interior, Transform parent, string name, Vector2 mid, Vector3 inward, float y, Transform destination)
    {
        Matrix4x4 place = WallFrame(mid, inward, y);
        Vector3 centre = place.MultiplyPoint3x4(new Vector3(Seg * 0.5f, 1.0f, WallT + 0.15f));
        RK.AddPortal(parent, name, interior.TransformPoint(centre), interior.rotation * Quaternion.LookRotation(inward, Vector3.up),
            new Vector3(DoorW, 2.0f, 0.3f), destination);
    }

    // ---------- Materials and textures ----------

    static Dictionary<string, Material> CreateMaterials()
    {
        var m = new Dictionary<string, Material>
        {
            ["VC_Int_Wallpaper"] = TexturedMaterial("VC_Int_Wallpaper", WallpaperTexture(), new Color(0.9f, 0.88f, 0.85f)),
            ["VC_Int_Floor"] = TexturedMaterial("VC_Int_Floor", FloorTexture(), Color.white),
            ["VC_Int_Wainscot"] = ColourMaterial("VC_Int_Wainscot", new Color(0.16f, 0.09f, 0.05f)),
            ["VC_Int_Trim"] = ColourMaterial("VC_Int_Trim", new Color(0.1f, 0.055f, 0.03f)),
            ["VC_Int_Plaster"] = ColourMaterial("VC_Int_Plaster", new Color(0.3f, 0.28f, 0.25f)),
            ["VC_Int_Ceiling"] = ColourMaterial("VC_Int_Ceiling", new Color(0.3f, 0.28f, 0.25f)),
            ["VC_Int_Boards"] = ColourMaterial("VC_Int_Boards", new Color(0.24f, 0.18f, 0.12f)),
            ["VC_Int_Fabric"] = ColourMaterial("VC_Int_Fabric", new Color(0.26f, 0.07f, 0.07f)),
            ["VC_Int_Wood"] = ColourMaterial("VC_Int_Wood", new Color(0.14f, 0.08f, 0.045f)),
            ["VC_Int_Brick"] = ColourMaterial("VC_Int_Brick", new Color(0.3f, 0.13f, 0.09f)),
            ["VC_Int_Soot"] = ColourMaterial("VC_Int_Soot", new Color(0.02f, 0.02f, 0.02f)),
            ["VC_Int_Brass"] = ColourMaterial("VC_Int_Brass", new Color(0.45f, 0.35f, 0.15f)),
            ["VC_Int_Rug"] = ColourMaterial("VC_Int_Rug", new Color(0.25f, 0.08f, 0.1f)),
            ["VC_Int_Mirror"] = ColourMaterial("VC_Int_Mirror", new Color(0.08f, 0.09f, 0.1f)),
            ["VC_Int_Linen"] = ColourMaterial("VC_Int_Linen", new Color(0.42f, 0.39f, 0.33f)),
            ["VC_Int_Metal"] = ColourMaterial("VC_Int_Metal", new Color(0.13f, 0.13f, 0.14f)),
            ["VC_Int_MoonGlass"] = ColourMaterial("VC_Int_MoonGlass", new Color(0.2f, 0.27f, 0.42f), Unlit),
            ["VC_Int_Ember"] = ColourMaterial("VC_Int_Ember", new Color(1f, 0.38f, 0.1f), Unlit),
            ["VC_Int_Glow"] = ColourMaterial("VC_Int_Glow", new Color(1f, 0.72f, 0.4f), Unlit),
            // Theme swaps (not in the FBX).
            ["VC_Int_Stone"] = ColourMaterial("VC_Int_Stone", new Color(0.23f, 0.21f, 0.19f)),
            ["VC_Int_Concrete"] = ColourMaterial("VC_Int_Concrete", new Color(0.2f, 0.19f, 0.18f)),
            ["VC_Int_MemoryWall"] = ColourMaterial("VC_Int_MemoryWall", new Color(0.22f, 0.05f, 0.05f)),
        };
        Material vine = AssetDatabase.LoadAssetAtPath<Material>(RK.VineMaterialPath);
        if (vine == null)
        {
            Debug.LogWarning("[VecnaCurse] Vine material missing (run the Milestone 6 build). Using a plain colour.");
            vine = ColourMaterial("VC_Int_VineFallback", new Color(0.16f, 0.035f, 0.04f));
        }
        m["VC_Creel_VineFlesh"] = vine;
        return m;
    }

    static Material ColourMaterial(string name, Color colour, string shader = SimpleLit)
    {
        return RK.ColourMaterial(name, colour, shader, MaterialFolder);
    }

    static Material TexturedMaterial(string name, Texture2D texture, Color tint)
    {
        Material material = ColourMaterial(name, tint);
        material.SetTexture("_BaseMap", texture);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material PoolMaterial(string kind)
    {
        Material source = HB.LightPoolMaterial();
        string path = $"{MaterialFolder}/VC_Int_Pool{kind}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source);
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.shader = source.shader;
            material.CopyPropertiesFromMaterial(source);
        }
        Color colour = kind == "Fire" ? new Color(0.55f, 0.2f, 0.06f)
            : kind == "Moon" ? new Color(0.09f, 0.12f, 0.2f)
            : kind == "Vein" ? new Color(0.5f, 0.06f, 0.04f)
            : new Color(0.32f, 0.22f, 0.11f);
        material.SetColor("_BaseColor", colour);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material FadeMaterial()
    {
        Material material = HB.GetMaterial($"{MaterialFolder}/VC_ScreenFade.mat", Unlit);
        material.SetColor("_BaseColor", Color.black);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Overlay;
        EditorUtility.SetDirty(material);
        return material;
    }

    /// <summary>Faded olive damask stripe, one tile per metre.</summary>
    static Texture2D WallpaperTexture()
    {
        return MakeTexture("VC_Int_Wallpaper.png", 256, (x, y, rng) =>
        {
            var baseColour = new Color(0.25f, 0.23f, 0.15f);
            var stripe = new Color(0.17f, 0.15f, 0.1f);
            var motif = new Color(0.31f, 0.28f, 0.18f);
            var gilt = new Color(0.36f, 0.3f, 0.16f);
            int sx = x % 64;
            Color c = baseColour;
            if (sx < 7) c = stripe;
            else if (sx == 8 || sx == 9) c = gilt;
            else
            {
                // Diamond with a hollow centre, offset every other row.
                int cx = 36, cy = (y / 64) * 64 + 32;
                int dx = Mathf.Abs(sx - cx), dy = Mathf.Abs(y - cy);
                int d = dx + dy;
                if (d < 15 && d > 8) c = motif;
                else if (d <= 3) c = gilt;
                int ty = (y + 32) % 64;
                if (Mathf.Abs(sx - cx) + Mathf.Abs(ty - 32) < 4) c = motif;
            }
            // Low-frequency fading that still tiles.
            float fade = 0.9f + 0.1f * Mathf.Sin(x * Mathf.PI * 2f / 256f) * Mathf.Sin(y * Mathf.PI * 4f / 256f);
            float n = (float)rng.NextDouble() * 0.04f - 0.02f;
            return new Color(c.r * fade + n, c.g * fade + n, c.b * fade + n, 1f);
        });
    }

    /// <summary>Worn dark floorboards, 16 boards across a 2 m tile, staggered joints.</summary>
    static Texture2D FloorTexture()
    {
        var plankShade = new float[16, 2];
        var seam = new int[16];
        var r = new System.Random(77);
        for (int i = 0; i < 16; i++)
        {
            seam[i] = r.Next(0, 128);
            plankShade[i, 0] = 0.78f + (float)r.NextDouble() * 0.4f;
            plankShade[i, 1] = 0.78f + (float)r.NextDouble() * 0.4f;
        }
        return MakeTexture("VC_Int_FloorPlanks.png", 256, (x, y, rng) =>
        {
            int plank = x / 16;
            int px = x % 16;
            int along = (y - seam[plank] + 256) % 256;
            bool gap = px == 0 || along == 0 || along == 128;
            if (gap) return new Color(0.05f, 0.035f, 0.025f, 1f);
            float shade = plankShade[plank, along < 128 ? 0 : 1];
            float grain = 0.92f + 0.08f * Mathf.Sin((y * 0.21f) + px * 0.9f + plank * 3.1f + Mathf.Sin(y * 0.05f + plank) * 2f);
            float n = (float)rng.NextDouble() * 0.03f;
            var wood = new Color(0.27f, 0.17f, 0.1f);
            return new Color(wood.r * shade * grain + n, wood.g * shade * grain + n, wood.b * shade * grain + n, 1f);
        });
    }

    static Texture2D MakeTexture(string file, int size, System.Func<int, int, System.Random, Color> pixel)
    {
        string path = $"{TextureFolder}/{file}";
        if (!File.Exists(path))
        {
            var rng = new System.Random(file.Length * 31);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                    texture.SetPixel(x, y, pixel(x, y, rng));
            }
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
        }
        if (AssetImporter.GetAtPath(path) is TextureImporter importer)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            HB.SetAndroidFormat(importer, size, TextureImporterFormat.ASTC_6x6);
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ---------- Helpers ----------

    static Transform FindHouse(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == HouseInstanceName) return root.transform;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == HouseInstanceName) return t;
            }
        }
        return null;
    }
}
