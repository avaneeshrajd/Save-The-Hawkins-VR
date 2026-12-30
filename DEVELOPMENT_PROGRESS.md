# Vecna's Curse (Part 2): Development Progress

Overall estimated progress: **about 30%** (environment foundation through Creel House grounds; no gameplay built).
Current phase: **Phase 2. Milestones 1 to 11 built; the intro (Milestone 11) is tested in VR by the owner. Rule: finish each scene completely before the next. Next: Milestone 12, the Home scene with four switching environments (12a lab gate room first).**

## Session log

### Session 1 (2026-11-05): Phase 1 audit

- Milestone completed: read-only audit of project, scenes, scripts, settings and downloaded assets.
- Assets imported or created: none.
- Scripts created or modified: none. Scenes and project settings: unchanged.
- Files created: this file.
- Testing performed: static inspection of files and of `~/Library/Logs/Unity/Editor.log`. Nothing was run in Play Mode or on a Quest. Editor.log showed no `error CS` or compilation failure lines.

### Session 2 (2026-11-05): Milestone 1, scene setup

Status: **setup run in the Editor and saved results verified. Play Mode and headset behavior not yet confirmed.**

Verified from `Editor.log` and saved files:

- Log shows `Scene checks passed: XROrigin=1, AudioListener=1, EventSystem=1` and `Milestone 1 setup finished`, with no `error CS` lines.
- Scene is `Vecna Curse.unity`, with its GUID unchanged. It holds one XR rig prefab instance plus the expected objects.
- Rig overrides saved: floor tracking, far clip 200, solid dark background.
- Build Settings lists Home, Hawkin City and Vecna Curse at current paths.
- Home tile has one Button calling `OnVecnaCurseClick` on the same `StartGame` object as Demo Hunt. Its `Wait` overlay is inactive.

Not yet confirmed: tile click loads the scene, and move and turn work in the scene.

Details of the work:

- Decisions used (recommended defaults): editor builder script instead of MCP; rename scene to `Vecna Curse`.
- No commit made. No files deleted.
- Script created: `Assets/VecnaCurse/Scripts/Editor/VecnaCurseSceneSetup.cs` (menu: `Save The Hawkins > Vecna Curse > Run Milestone 1 Setup`). It can run more than once.
- Script modified: `Assets/Scripts/StartGame.cs` (added `OnVecnaCurseClick`).
- Backup created: `Backups/Milestone1/Home.unity`.
- Testing performed: script compile check, Editor run of the setup, and inspection of saved files.
- The setup did the following:
  - Creates the `Assets/VecnaCurse/` folders.
  - Renames the scene to `Vecna Curse.unity`.
  - Adds a Button to the Home `Vecna's Curse` tile, targeting `StartGame.OnVecnaCurseClick`, and hides its `Wait` overlay.
  - Lists Home, Hawkin City and Vecna Curse in Build Settings.
  - In Vecna Curse: removes the default camera; adds the XR rig prefab (floor tracking, far clip 200), `VC_PlayerSpawn`, XR Interaction Manager and EventSystem with XRUIInputModule.
  - Adds `TEMP_SpawnGround_Placeholder` (60 x 60 m, temporary) and dark placeholder lighting.
- Known limits: no gun in this scene yet, no in-scene way back to Home, and the player can walk off the placeholder ground.

### Session 3 (2026-11-05): Milestone 2, small prop setup

Status: **builder run in the Editor and saved results verified. One re-run needed for the door yaw fix. Owner visual check reported only as "done".**

Verified from `Editor.log` and saved files:

- Log shows `Milestone 2 prop build finished: 6 prefabs`, and 6 prefabs and 12 materials exist. The scene holds the rig plus 6 lineup instances.
- Final sizes in metres: door 0.139 x 2.05 x 0.967, wall clock 0.45 x 0.45 x 0.036, flashlight 0.066 x 0.066 x 0.24, CRT 0.6 x 0.39 x 0.318, grandfather clock 0.422 x 2.2 x 0.345, cassette player 0.229 x 0.25 x 0.06.
- Triangles as built: door 1,580, wall clock 640, flashlight 688, CRT 3,812, grandfather clock 40,722, cassette player 4,487 (brand text meshes hidden).
- Sampled imports confirm cameras, lights and blend shapes off, and door albedo at Android ASTC 6x6, max 1024.
- `Editor.log` also shows terrain template shader dependency lines from URP and Shader Graph packages. They do not come from this work.

Door yaw fix: the log showed the door's broad face along X, so `ModelYaw = 90` was added and compile-checked. It takes effect after the next builder run. Which side is the front is unverified.

Build details:

- Milestone 1 test: owner replied "done"; treated as passed, without detail on tile click or locomotion.
- Unity MCP: `claude mcp list` shows `UnityMCP` connected at `http://127.0.0.1:8080/mcp`, and `com.coplaydev.unity-mcp` is installed. Its tools are not loaded in this Claude Code session, so a restart is needed before they can be used.
- The package tracks the moving `#main` branch. Pin a release before relying on it.
- Script created: `Assets/VecnaCurse/Scripts/Editor/VecnaCursePropBuilder.cs` (menu: `Save The Hawkins > Vecna Curse > Run Milestone 2 Prop Build`).
- The builder did the following:
  - Sets model import options: no cameras, lights, animation or blend shapes; not readable; low mesh compression.
  - Sets Android texture overrides on used textures: ASTC 6x6, max 512 or 1024.
  - Creates Simple Lit materials in `Assets/VecnaCurse/Materials/Props/`.
  - Creates six prefabs in `Assets/VecnaCurse/Prefabs/Props/`, each scaled to real-world size with a box collider.
  - Hides the wall clock glass and the third-party brand text meshes on the cassette player.
  - Adds `TEMP_PropLineup` to the Vecna Curse scene for a visual check.
- Unverified until viewed: FBX orientation; CRT and cassette material-to-slot mapping (inferred, not read from FBX connections).
- Still heavy, not reduced: grandfather clock (40,722 triangles).
- Not done: LOD groups, Rigidbody and grab setup (planned with gameplay), door hinge pivot.

### Session 4 (2026-11-05): Milestone 3, Creel House exterior

Status: **builder run in the Editor and saved results verified. Owner visual check reported only as "done". Not tested in a headset.**

Verified from `Editor.log` and saved files:

- Log shows `Milestone 3 Creel House build finished`, with no builder errors and no `error CS` lines.
- Imported triangles: LOD0 65,602, LOD1 38,126, LOD2 8,155. LODGroup present.
- Size 13.18 x 17.12 x 16 m, lowest point y 0. Door marker (0, 1.70, -2.94), so the door side faces -Z.
- 10 materials created and remapped. Base diffuse confirmed at Android ASTC 8x8, max 1024.
- Door fix applied: door is now 0.967 x 2.05 x 0.139 m.
- Scene holds `VC_CreelHouse_Exterior` at z = 15, plus the rig and prop lineup.

Build details:

- Owner decisions: Blender yes, commit yes, cleanup yes, original boss. The downloaded Vecna model stays out of Part 2 and remains on disk. The two mp3 files were not touched.
- Commits: work is on branch `vecna-curse`, created from `main`. Not pushed. The owner had already committed the folder move and Milestones 1 and 2 to `main`.
- Cleanup: 40 files removed (182 MB): zips, `hauntedhouse.blend`, `hauntedhouse.obj`, `.DS_Store`, same-named duplicate textures. Also removed `Backups/`. Tracked files can be restored from git history.
- Blender 5.2.3 installed with Homebrew.
- Finding: the model is a hollow shell with no interior rooms, 16 x 13.18 x 17.12 m, with its front along Blender +X.
- Interior decision (recommended default, reversible): build the seven rooms as a separate modular set, entered from the front door with a fade transition. The exterior can then be disabled while inside.
- Created `Tools/Blender/creel_reduce.py`, which outputs `Assets/VecnaCurse/Environments/CreelHouse/CreelHouse.fbx`:
  - Triangles: source 216,735; LOD0 65,625; LOD1 38,145; LOD2 8,173. LOD1 is higher than planned.
  - Roof fence removed to avoid alpha cutout. Lowest point at ground level. Door marker included.
- Created `Assets/VecnaCurse/Scripts/Editor/VecnaCurseCreelBuilder.cs` (menu: `Save The Hawkins > Vecna Curse > Run Milestone 3 Creel House Build`). It re-runs the prop build for the door yaw fix.
- Not done: walkable porch and stairs (body box collider only), lighting, license verification of the house model.

### Session 5 (2026-11-05): Milestone 4, Hawkins street foundation

Status: **built and checked through UnityMCP in the Editor, including a Play Mode collision test. Not tested in a headset. No Quest measurements.**

- UnityMCP: connected to this project and used for builds, console checks, screenshots and Play Mode.
- Built by `VecnaCurseHawkinsBuilder.cs` (menu: `Save The Hawkins > Vecna Curse > Run Milestone 4 Hawkins Build`), with models from `Tools/Blender/hawkins_env.py`.
- Terrain: `VC_Terrain`, 7,200-triangle mesh with collider, flat in the play area, rising to hills. A mesh was used instead of Unity Terrain to keep rendering cheap.
- Sky: original procedural night sky with moon, stars, cloud and low red glow, as a cubemap skybox.
- Atmosphere: linear fog 12 to 135 m. Moon directional light without shadows. Flat ambient.
- Street, running along +Z from spawn to the Creel House (moved to z = 138):
  - Road, sidewalks and dirt path.
  - 6 reused American houses, reduced from 16,951 to LOD0 7,000 and LOD1 1,500 triangles, facing the road. Decal faces removed to avoid alpha cutout.
  - 5 original streetlights with emissive lens and additive ground glow. They do not cast real light.
  - 34 original dead trees, 454 triangles each.
  - Invisible play bounds.
- Removed `TEMP_SpawnGround_Placeholder` and `TEMP_PropLineup`. The prop prefabs remain but are not placed. The prop builder no longer creates the lineup.
- Bug found and fixed: streetlights were upside down because of a 180-degree rotation case.

Testing performed:

- Console: no errors after the final build.
- Scene counts: XROrigin 1, AudioListener 1, EventSystem 1.
- Play Mode with direct `CharacterController.Move` calls: rig stays on terrain; moves along road; stops at house collider (x = -9.49), left bound (x = -23.32) and Creel body (z = 134.88). Controller input not tested.
- Ground raycasts hit `VC_Terrain` at four sampled points.
- Screenshots checked from several street positions, using desktop cameras.
- Worst-case triangles if every LOD0 were visible at once: 144,372. Actual frame cost and draw calls not measured.

Side effect on Part 1: Android overrides were set on textures shared with Hawkin City: `american_house_DIFF` (max 1024, ASTC 8x8), `RoadLines` (max 1024), `Grass02` and `Sidewalk01` (max 512). Check Demo Hunt visuals on Quest.

Not done yet: abandoned cars, bicycles, poles and wires, broken windows, leaves, newspapers, posters, radios, floating particles, red emergency lighting, red lightning, light flicker. Baked lighting not attempted.

### Session 6 (2026-11-16): Milestone 5, Hawkins set dressing

Status: **the owner ran the builder and committed it as `f04a552`. I did not review the Milestone 5 output in detail; barriers and flashers appear in Session 7 screenshots.**

- Restored work: the project folder had been re-cloned on `main`, which stopped at Milestone 2. Milestones 3 and 4 were on `vecna-curse`.
  - Switched to `vecna-curse`, fast-forwarded `main` to it, and deleted the local branch.
  - The owner pushed `main`. From now on, work goes directly on `main`.
  - Unity re-import changes from the old checkout are kept in `stash@{0}`.
- UnityMCP is connected only to the Jurassic OW project, so it was not used this session.
- Created `Tools/Blender/hawkins_dressing.py`, which outputs `Environments/Hawkins/Dressing.fbx`. All meshes are original:
  - sedan 172 triangles
  - bicycle 244
  - telephone pole 68
  - road barrier 144
  - red flasher lamp 40
  - dead-leaf cluster 36
- Created `Tools/Textures/make_print_textures.py`, which writes original `VC_Poster_Missing.png` and `VC_Newspaper.png`. The names, phone number and silhouette are invented.
- Created runtime script `Assets/VecnaCurse/Scripts/VFX/EmissiveFlicker.cs`: flicker or pulse of emissive surfaces using MaterialPropertyBlocks. No real lights.
- Created `VecnaCurseHawkinsDressingBuilder.cs` (menu: `Save The Hawkins > Vecna Curse > Run Milestone 5 Hawkins Dressing Build`). It builds `VC_HawkinsDressing`:
  - 3 abandoned cars and 2 dropped bicycles.
  - 7 telephone poles with one combined wire mesh, and missing posters on 4 poles.
  - 8 newspapers and one combined dead-leaf mesh.
  - 2 road barriers with blinking red flashers and red ground glow before the Creel House path.
  - CRT TV and cassette player placed on the sidewalk.
  - Flicker on streetlights 2 and 4.
  - World-space ash particles on the XR camera, max 220.
- Modified `VecnaCurseHawkinsBuilder.cs`: shared helpers made `internal` for reuse. No behaviour change.
- Dependency: rerunning the Milestone 4 build rebuilds the streetlights and removes their flicker. Run the Milestone 5 build after it.
- Known risk: thin wires may shimmer in VR with 2x MSAA. Check in headset.

### Session 7 (2026-11-16): Milestone 6, Creel House grounds and walkable porch

Status: **built and checked through UnityMCP, including a Play Mode walk test. Not tested in a headset.**

- Porch measured with Blender raycasts on the reduced model: deck top 1.65 m, deck 2.5 m deep and 12.4 m wide, stairs 2.25 m run and 5.16 m wide, wall 1.73 m and door bay 2.94 m in front of the house origin.
- `VecnaCurseCreelGroundsBuilder.cs` (menu: `Save The Hawkins > Vecna Curse > Run Milestone 6 Creel Grounds Build`) does the following:
  - Replaces the single house body collider with body, door bay, deck, landing, a 36-degree stair ramp and invisible rails, in `VC_Collision` on the house prefab.
  - Adds facade vines (`VC_Vines`, 3,008 triangles, dark red with faint glow), generated by raycasting onto the house so they hug walls, porch skirt and door frame.
  - Builds `VC_CreelGrounds`:
    - wrought-iron fence around the lot (x ±16, z 121 to 156) with stone pillars, a gate at the path and invisible fence walls
    - 46 dead shrubs and 90 dry grass clumps, merged into two meshes
    - 6 large dead trees
    - 10 floating planks and rocks driven by one `FloatingDebrisField` component
- `VecnaCurseCreelBuilder.cs` now calls the same porch and vine setup, so a Creel House rebuild keeps them.
- Assets: `Tools/Blender/creel_grounds.py` writes `CreelGrounds.fbx`. All meshes are original.
- New runtime script: `Assets/VecnaCurse/Scripts/VFX/FloatingDebrisField.cs`.

Testing performed:

- Console: no errors. Scene saved, not dirty.
- Play Mode, `CharacterController.Move` in steps:
  - Reaches the stairs foot at z 129.5 and climbs to the deck at y 1.65.
  - Stops at the door bay at z 134.88.
  - Walks along the deck; stopped by the front rail and side rail.
  - Stopped by the left fence at x -15.67 and the front fence at z 120.67.
  - Passes through the gate.
- Debris moves in Play Mode. Vine bounds line up with the house front.
- Screenshots from the path and the stairs look right.
- Grounds cost: 20 renderers, 30,004 triangles in total, of which shrubs are about 14,000. Vines add 3,008. No device measurement.

Not done: door entry and interior (Milestone 7), red lightning and ground mist (VFX phase), broken window glass.

### Session 8 (2026-12-15): Milestone 7, Creel House interior

Status: **code and kit written. Both assemblies compile with Unity's Roslyn outside the editor. The builder has not been run in Unity yet, and nothing was tested in Play Mode or in a headset.** The Unity MCP server is set up only for the old project path (`~/Desktop/Unity/Save The Hawkins`), so this session had no editor access.

- Compile break found: the uncommitted `com.xorin.brain` package (git URL `lysto-gg/xorin-dist`, not from this project) ships `Xorin.Editor.dll`. That DLL defines a global type `H`, which broke `using H = VecnaCurseHawkinsBuilder;` with `CS0576`. The alias is now `HB` in `VecnaCurseCreelGroundsBuilder.cs` and `VecnaCurseHawkinsDressingBuilder.cs`. The package itself was left in place, pending the owner's decision.
- Kit: `Tools/Blender/creel_interior.py` writes `Assets/VecnaCurse/Environments/CreelHouse/CreelInterior.fbx` (21 modules, 4,132 triangles), all original:
  - walls (plain, door, window), floor and ceiling tiles
  - stairs, front door leaf, vine mass
  - sofa, armchair, coffee table, side table, fireplace with embers, dining table and chair, sideboard, chandelier, floor lamp, rug, mirror, picture frame
  - an `AxisMarker` the builder uses to detect and correct the FBX axis conversion
- Builder: `VecnaCurseCreelInteriorBuilder.cs` (menu: `Save The Hawkins > Vecna Curse > Run Milestone 7 Creel Interior Build`) builds `VC_CreelInterior`:
  - The set stands at world (400, 0, 0), beyond the 200 m far clip from the street, so only one side is drawn.
  - Rooms on a 2 m grid: foyer 6 x 8 m with stairs, living room 8 x 8 m, dining room 6 x 8 m, hall 2 x 8 m. Ceilings are 3.2 m.
  - Walls are placed per segment and merged into one mesh per material. There is a box collider per wall, floor and furniture piece.
  - The stairs are blocked by vines and a collider; the upper floor comes later.
  - Props from Milestone 2: grandfather clock, flashlight, CRT TV, cassette player, wall clock, and the locked door at the hall end.
  - Generated textures: `VC_Int_Wallpaper.png` and `VC_Int_FloorPlanks.png` (256 px, ASTC 6x6).
  - No real lights: additive light pools under the chandeliers, the lamp, the fireplace and each window. The embers smoulder and the bulbs flicker.
  - Door transition: `VC_Portal_FrontDoorOutside` (porch, in front of the door bay) and `VC_Portal_FrontDoorInside` (foyer). Walking into one fades to black, moves the rig and fades back in.
- New runtime scripts:
  - `Scripts/Core/VCScreenFader.cs`: a camera-attached quad fade that works in XR.
  - `Scripts/Core/VCDoorPortal.cs`: a trigger that moves the rig so the head lands at the destination, with the CharacterController paused during the move.
- `EmissiveFlicker.cs`: added a `Smoulder` pattern (smooth noise), appended to the enum so existing serialized values keep their meaning.
- Checked: a Blender layout preview, made from the same tables as the builder (top-down plus 4 eye-level views), shows walls, openings and furniture in place.

To test:
1. Focus Unity and wait for compile; check the Console has no errors.
2. Run the Milestone 7 menu item. Check the Console shows `Interior kit loaded` and `Interior stats`.
3. In Play Mode, walk up the porch into the front door. Expect a fade, then arrival in the foyer facing the hall. Walk back into the front door to return to the porch.
4. Check: the orientation of the downloaded props (clock, TV, wall clock, locked door), the ambient-only interior brightness, and the fade in the headset.

Follow-up (same day): the owner ran the builder and found no floors or walls inside the house. The cause: the builder switched each combined mesh to 16-bit indices after combining, and that dropped every triangle. The saved meshes had 1,268 or more vertices but `indexCount: 0`. The fix picks the index format before combining and logs an error if a combined mesh is empty. The builder must be run again. The log also reported 51,959 triangles, almost all from the downloaded props; this needs checking after the rerun.

Known gaps: the props' front sides are unverified; the interior uses the scene's flat ambient only; there is no door sound yet; the trigger fires on walk-in, without a button press.

### Session 9 (2026-12-15): Milestones 8, 9 and 10

Status: **code and kits written, and both assemblies compile with Unity's Roslyn outside the editor. No builder has been run in Unity, and nothing was tested in Play Mode or in a headset.** As in Session 8, there was no editor access. The owner asked for all three milestones in one session.

Milestone 10 was not defined before. It was set to the Creel House rooms the brief lists that were still missing: Clock Room, Bedroom, Basement and Secret Memory Room.

- New kit `Tools/Blender/vecna_realms.py` writes `Assets/VecnaCurse/Environments/Realms/RealmsKit.fbx` (16 modules, 8,536 triangles), all original:
  - giant dead trees (two variants), a root arch, creeping vines
  - floating rock platforms (arena radius 14, small radius 5), a root bridge and a broken plank bridge
  - rift gate, clock face, glowing veins, glowing ground cracks, pedestal, debris rocks and plank
- `creel_interior.py` gained a bed, wardrobe, crate, shelf and furnace (kit now 4,984 triangles).
- New shared editor code `VecnaCurseRealmKit.cs`:
  - kit loading with the axis check, mesh merging, generated skies, atmosphere zones, rift gates and portals
  - `LinkRealms`, which every build runs at the end: it connects the portals between areas by name, and records the street's sky, fog and light as `VC_Atmosphere_Hawkins` the first time
  - menu `Run Milestones 8, 9 and 10 (all three)`
  - Play Mode menu `Test Jump (Play Mode)` for Hawkins street, Creel foyer, memory room, Upside Down and Mindscape
- New runtime script `Scripts/Core/VCAtmosphereZone.cs`: skybox, flat ambient, linear fog, key light and ash settings for one area. `VCDoorPortal` gained an optional `atmosphere` field, applied while the view is black.
- Milestone 8, `VecnaCurseUpsideDownBuilder.cs` (menu `Run Milestone 8 Upside Down Build`), builds `VC_UpsideDown` at world (0, 0, -700):
  - a corrupted copy of the Hawkins street: houses, dead streetlights, dead trees and the Creel House, with darker red copies of their materials in `Materials/UpsideDown`
  - ash ground with a ravine at z 60, crossed by the broken plank bridge (invisible rails, edge walls, and a fall catcher back to the north end)
  - giant trees, root arches over the road, vines, pulsing cracks and 24 floating debris pieces
  - a generated red storm sky (`Textures/VC_Sky_UpsideDown.png`), red fog from 3 to 70 m, and heavier grey ash
  - the arrival point by the Creel House, a return gate beside it, the rift to the Mindscape at the far end of the street, and a vine cocoon marking the trapped victim (`VC_VictimSpot`)
- Milestone 9, `VecnaCurseMindscapeBuilder.cs` (menu `Run Milestone 9 Mindscape Build`), builds `VC_Mindscape` at world (-700, 0, 0):
  - the boss arena with three anchor pedestals (`VC_EnergyAnchor_1..3`) and `VC_BossSpawn`
  - the arrival island, joined to the arena by an 18 m root bridge
  - roots rising out of the void, upside-down hanging trees, distant islands, and floating Creel House fragments made from interior kit pieces
  - 10 suspended clocks and 26 floating rocks
  - a generated red-veined void sky (`Textures/VC_Sky_Mindscape.png`), dark red fog from 18 to 150 m, and red embers
  - the exit rift on the arena (open for testing; Phase 3 should keep it shut until Vecna falls), and a fall catcher at y -45 back to the island
- Milestone 10, `VecnaCurseCreelInteriorBuilder.cs` (new menu `Run Milestone 10 Creel Rooms Build`; the Milestone 7 menu runs the same build):
  - Rooms now have a floor height and a material theme. Basement walls and floors become stone and concrete; the memory room walls turn dark red.
  - Clock Room (off the hall): a large clock face on the back wall for the future puzzle, four wall clocks, a workbench and veins.
  - Bedroom (off the hall): bed, nightstands, wardrobe, lamp, mirror and vines.
  - Basement (floor at y -4): reached through a closed door in the hall with a fade (`VC_Portal_BasementDown` and `VC_Portal_BasementUp`). It has a furnace, shelves, crates and a workbench.
  - Secret Memory Room (off the basement): a pedestal for a memory fragment, glowing veins, and the rift gate `VC_Portal_MemoryGate` to the Upside Down.
  - Closed doors now get a kit door leaf automatically, except the locked door at the hall end.
- Checked outside Unity:
  - Both kits export, and both AxisMarkers come back at the expected place.
  - A Blender preview built from the builder's own room and furniture tables shows all four new rooms laid out correctly.
  - The XR rig has XRI's GravityProvider, so the fall catchers can work.

Area connections: Hawkins front door to the foyer; hall to the basement to the memory room; memory gate to the Upside Down (arrival by the Creel House); Upside Down return gate to the memory room; Upside Down rift to the Mindscape island; Mindscape exit rift back to the Upside Down rift.

To test:
1. Focus Unity and wait for the compile and the FBX imports; check the Console has no errors.
2. Run `Save The Hawkins > Vecna Curse > Run Milestones 8, 9 and 10 (all three)`. Check the Console for the three `build finished` lines, the stats lines, and no `has no triangles` or `is not connected yet` messages.
3. In Play Mode, use `Test Jump (Play Mode)` to visit each area, or walk the full route from the street.
4. Check:
   - Sky and fog change at each rift.
   - The ravine walls and bridge rails hold, and falling off the Mindscape edge returns you to the island.
   - Read the triangle and draw counts in the Stats window, in particular for the corrupted Creel House copy.

Known gaps:
- Red lightning and portal VFX belong to the VFX phase.
- All gates are open; the puzzle and boss gating belong to Phase 3.
- Mindscape memory anchors for Chapter 4 are not placed yet.
- The Upside Down vine masses on the houses are placed by estimate, without the house facade measured.
- The props' front sides are still unverified.

### Session 10 (2026-12-15): Game flow redesign plan (no code)

Result: the owner tested Milestones 8 to 10 in VR and asked about the two Upside Down gates. The explanation:
- `VC_Portal_MemoryGate` takes the player from the Creel House into the Upside Down.
- `VC_Portal_UD_Rift`, past the bridge, takes the player into the Mindscape.

The owner then approved a new game flow. Work on it starts in the next session, one step at a time, with approval after each step.

Owner decisions:
- Demo Hunt and MindFlyer Survival are removed from the player flow for now. Vecna's Curse is the only chapter.
- Start goes straight to the Vecna's Curse entry cutscene, then into the Vecna Curse scene.
- The story intro is made of text and images, not video and not 360. The owner provides the story text and images.

New flow:
1. **Game entry cutscene.** The story intro plays on first launch only (tracked with a saved flag) and can be skipped by holding a button. It is made of text and image panels.
2. **New Home scene: four switching environments with a floating menu** (owner decision, Session 18; replaces the bedroom plan). See "Milestone 12 plan" below.
3. **Vecna's Curse entry cutscene.** A "Welcome to Hawkins, 1986" sequence plays, then the player spawns on the street.
4. **Sunny Hawkins, then the curse.** Hawkins starts as a bright day with birds, a soft breeze and nothing creepy. The clocks start chiming inside the Creel House. When the player leaves the house or passes through the Memory gate, the sky turns to the red storm. This needs a day atmosphere zone with a day sky, built on `VCAtmosphereZone`.
5. **Objective guidance.** The current objective shows on a small panel on the left wrist, starting with "Enter the Creel House". Glowing checkpoint rings sit on the ground every 15 to 20 m along the street up to the Creel porch. Each ring fades when the player reaches it and lights the next one. After the porch, the current setup takes over.

Cutscene presentation (owner approved on 2026-12-15): a world-locked "memory slideshow".
- The player stands in a dark space with drifting ash and a faint red glow on the floor.
- The image panel floats about 2.5 m in front of the player, fixed in the world. It is not parented to the camera, because a head-locked panel is uncomfortable in VR.
- If the player turns more than about 40 degrees away, the panel slowly glides back in front of them (lazy-follow).
- Each image fades in with a slow zoom and pan, like a documentary.
- The caption text sits below the image: a title line, then the body text.
- An ambient sound bed plays, with a deep hit on each new image. Optional: a clock tick that speeds up near the end.
- After the last image comes a red flash, then a fade to black, then the Home bedroom scene.
- Holding a button for 2 seconds skips the cutscene.
- The cutscene plays automatically on first launch only (saved flag). Settings has a "Replay Intro" option.
- Fancier options for later: the images as old photos pinned to a corkboard, or as VHS frames on a CRT TV with tracking lines and static.

Storyline slides, in this order. The owner supplied the text and images; the text is kept exactly as written.

1. Image `Assets/sprites/IntroImg1.png` (702x670).
   - Title: "First Opening (1979): Henry Creel's Banishment"
   - Body: "While not the main gate, Eleven previously sent Henry Creel (Vecna) to the brink of the Upside Down (the "Abyss") in a 1979 flashback in the Rainbow Room."
2. Image `Assets/sprites/IntroImg2.png` (624x668).
   - Title: "Original Gate (1983): Eleven's Accidental Opening"
   - Body: "Eleven (Jane Ives/El) was the first to open the gate to the Upside Down at Hawkins Lab, doing so unintentionally on November 6, 1983. While using her powers in a sensory deprivation tank to make contact with a Demogorgon, she tore the fabric of reality, creating the "Mothergate". Dr. Brenner forced Eleven to make mental contact with the creature."
3. Image `Assets/sprites/IntroImg3.png` (626x666).
   - Title: "Will's Abduction (1983): The Demogorgon's First Strike"
   - Body: "After Eleven created the Mothergate in 1983, the Upside Down's influence grew rapidly, leading to the abduction of Will Byers by a Demogorgon. Eleven escaped, met Mike, Lucas, and Dustin, and helped them find Will, revealing the existence of the dark dimension."
4. Image `Assets/sprites/IntroImg5.png` (625x670). Slide 4 uses image 5; the owner confirmed this order.
   - Title: "Will's Possession & The Tunnels (1984): The Mind Flayer's Control"
   - Body: "Will, rescued but possessed by the Mind Flayer (under Vecna's control), heavily traumatized and mentally controlled by Vecna (Henry Creel), became a conduit for the Hive Mind, allowing Vecna to map out underground tunnels to expand his reach across Hawkins. Will's visions guided the creation of underground, vine-covered tunnels beneath Hawkins, spreading the Upside Down's influence."
5. Image `Assets/sprites/IntroImg4.png` (629x668). Slide 5 uses image 4; the owner confirmed this order.
   - Title: "Growing Breaches (1984-1985): More Doors to the Upside Down"
   - Body: "These tunnels allow Vecna/Mind Flayer to begin creating more "doors" to the Upside Down, allowing the creatures to infiltrate the town more easily, increasing the threat to Hawkins."

Implementation notes for Milestone 11:
- All five images are close to square (about 0.93 wide to 1 tall) and roughly 650 px. The starting point is a panel about 1.4 m wide and 1.5 m tall. The owner lets the panel size and distance be tuned during setup, for whatever reads best in the headset. Import the images as sprites, with a maximum size of 1024 and ASTC compression on Android.
- Each slide needs time to read the body text (60 to 75 words). The owner confirmed the timing:
  - Each slide auto-advances after 12 to 16 seconds, scaled by the length of its text.
  - The player can press the trigger to go to the next slide.
  - The player can also stay on the current slide: holding the trigger, or a pause toggle, stops the auto-advance.
  - Holding a button for 2 seconds still skips the whole intro.
- Original or licensed audio only. Do not use the soundtrack files listed under Legal risk.

### Session 11 (2026-12-16): Milestone 11, game entry intro slideshow

Result: built and checked in the Unity editor through Unity MCP (Play Mode, no headset). Not yet tested on Quest.

What was built:
- New scene `Assets/Save The Hawkins/Scenes/Intro.unity`, now scene 0 in Build Settings. Order: Intro, Home, Hawkin City, Vecna Curse. No script loads scenes by build index, so the shift is safe.
- Builder `Assets/VecnaCurse/Scripts/Editor/VecnaCurseIntroBuilder.cs`.
  - Menu `Save The Hawkins > Vecna Curse > Run Milestone 11 Intro Build` rebuilds the scene from scratch each run. The slide text and image paths live in this file.
  - Menu `Reset Intro Seen Flag` makes the intro play again on the next start.
- Runtime script `Assets/VecnaCurse/Scripts/UI/VCIntroSlideshow.cs`.
  - The panel is world-locked about 2.5 m in front of the player and is never parented to the camera.
  - Lazy-follow: when the head turns more than 40 degrees away, the panel glides back.
  - The 5 slides crossfade, each image with a slow zoom and pan.
  - The title fades in and the body types out.
  - Progress dots, a hint line, and a PAUSED or HOLDING status.
  - Clock ticks on the last slide speed up towards the end.
  - Red flash, fade to black, then `Home` loads asynchronously.
- `VCScreenFader` gained `SetColour(Color)` for the red flash.
- Scene contents:
  - The XR rig, with walking, teleport, climb and jump turned off; turning stays on.
  - A dark floor with a collider, and three smouldering red glow pools.
  - Drifting ash and embers, black fog, and the screen fader.
- Original synthesized audio, generated by `Tools/Audio/intro_audio.py` into `Assets/VecnaCurse/Audio/Intro/`:
  - `VC_Intro_Drone.wav`: a 24 s seamless loop.
  - `VC_Intro_Hit.wav`: the deep hit on each new slide.
  - `VC_Intro_Tick.wav`: the clock tick.
  - `VC_Intro_Flash.wav`: a swell into a hit, for the end.
- Intro images: mipmaps, trilinear filtering, maximum size 1024, ASTC 6x6 on Android.
- Materials are in `Assets/VecnaCurse/Materials/Intro/`.

Layout (panel space, metres):
- 1.1 m square image window on the left. Each image is cropped to fill it ("cover"); the images are 0.93 to 1.05 wide to 1 tall, so at most about 7% is cut.
- Text column on the right, 1.22 m wide. The title uses Benguiat Bold at size 0.7, red. The body uses LiberationSans at size 0.54, about a 5.5 cm line (about 1.3 degrees at 2.5 m). The body starts just below the title, whether the title wraps to one, two or three lines.
- The longest slide (slide 4) is a 2-line title and a 9-line body, which fits inside the image height.

Controls (either controller; keyboard in the editor):
- Trigger tap (Space or left mouse): next slide.
- Trigger hold (Space hold): stay on the current slide while held.
- A or X (P): pause or resume.
- B or Y held for 2 s (Escape): skip. A bar fills while held.

Timing: each slide lasts 3 s plus 0.17 s per word, clamped to 12 to 16 s. The slides run 12, 13, 12, 12.5 and 12 s, plus about 2 s of fade-in and 4 s of ending: about 68 s in all. A trigger hold or a pause gives slow readers more time.

Flags:
- `VC_IntroSeen` is saved when the intro ends or is skipped. Later launches go straight to Home.
- The old Home key `IntroSeen` is also set, so the old Home story and guide panels are not shown after the new intro. The Guide button still opens the guide.
- `VCIntroSlideshow.Replay()` plays the intro again. Settings in Milestone 12 will call it.

Checked in Play Mode (editor, XR Device Simulator, no headset):
- The fade-in from black works.
- Slides 1, 2 and 5 render with the cropped image, title, typed body and progress dots.
- Pause shows PAUSED. Next() moves on.
- The last slide runs to the end, the red flash and fade happen, and Home loads with no errors.
- With the seen flag set, starting Play Mode in Intro loads Home at once.
- Replay() from Home plays the intro again. Skip() fades out and loads Home.
- The console shows no errors or warnings from these scripts.
- The editor's seen flag was cleared afterwards, so the intro plays on the next Play.

Not checked yet:
- The real controller buttons and the 2 s skip hold; only the code paths were called.
- Lazy-follow while turning; the simulator camera was not turned.
- Audio levels by ear.
- Text readability and comfort in a Quest headset.
- Frame rate on the device.

Notes:
- `Assets/Fonts/Benguiat Bold.ttf` was already in the project. ITC Benguiat is a commercial typeface; check its license before store release, or swap the title font.

### Session 12 (2026-12-16): Milestone 11b, welcome card and intro effects

Owner decisions:
- A welcome card plays before the story slides (option A).
- All the proposed effects are in, including the two "later" ones (vines and hanging bulb).
- Rule from now on: finish each scene completely before moving to the next, so nothing is left half done.

Welcome card, typed on the empty panel with typing clicks:
1. "HAWKINS, INDIANA. 1986."
2. "A quiet town. Nothing ever happens here."
3. "Until the night the walls between worlds began to tear." A lightning strike lands on this line.
4. "Before you step into the dark... / learn how it began." Shown in red, with a deep hit.

The trigger tap skips to the next line. The image frame and progress dots stay hidden until the slides start.

Effects added to the Intro scene:
1. **White spores** (`VC_IntroSpores`): 320 maximum, soft white-grey, drifting in all directions with a little noise, some rising. The old ash is now red embers only (`VC_IntroEmbers`).
2. **Red lightning** (`VCLightningFlash`): every 8 to 15 s after the first 16 s. It flickers two or three times, then fades. It tints the fog, ambient light and camera background red, and lights one of five far glow quads 16 m away, so the direction changes. Thunder follows 1 to 2 s later. There are no light objects.
3. **Low mist** (`VC_IntroMist`): large, faint, flat patches drifting and turning slowly just above the floor.
4. **Glitch on slide change**: for 0.22 s, a static-noise overlay (`VC_Intro_Static.png`) shows over the image, the image jitters and shifts red or cyan, and a crackle plays.
5. **Typing clicks** on the welcome card and the slide text: at most one every 0.06 s, random pitch, skipping spaces.
6. **Controller rumble** (`VCHaptics`): light on each new slide, light on each heartbeat and bulb flicker, medium on the lightning line, full on the final red flash.
7. **Heartbeat** under the last slide, from 1.15 s apart down to 0.5 s, alongside the clock ticks.
8. **Creeping vines** (`VCVineGrowth`): 10 procedural vines grow from behind and beside the player along the floor to the panel's foot, then rise at the tips. They grow across the welcome card (first 6%) and the slides. Growth only changes the drawn index count, so it costs almost nothing per frame. About 6,700 triangles in all.
9. **Hanging bulb** (`VCFlickerBulb`): a bare bulb on a long cord above and in front of the player, swinging gently, with a warm halo and a floor glow. It flickers with a buzz each time "Vecna" appears in the text, as the word is typed. It also flickers on the final flash.

New sounds, made by `Tools/Audio/intro_audio.py`: `VC_Intro_Click`, `VC_Intro_Crackle`, `VC_Intro_Thunder`, `VC_Intro_Heartbeat`, `VC_Intro_Buzz`.

Other changes:
- Fog end distance raised from 22 to 30 m, so the far lightning glows show.
- The hint line is shortened to fit on one line.
- Fixed: the first lightning version changed the camera background's alpha, which showed grey bars in the view. It now keeps the alpha.

Checked in Play Mode (editor, no headset):
- The welcome card types all 4 lines, and the lightning strike lands.
- Spores, mist and embers render. A held lightning flash was checked in a screenshot.
- The bulb flickered when "Vecna" was typed on slide 1.
- The vines grow, and in a screenshot from above they converge on the panel.
- The glitch overlay shows on a slide change.
- The last slide ran to the end, and Home loaded. No errors or warnings.
- The seen flag was cleared afterwards.

Not checked yet:
- Rumble and all sound levels; they need the headset and an ear check.
- Comfort with the lightning flashes in a headset.
- Frame rate on Quest with all particle systems running.

### Session 13 (2026-12-16): Milestone 11c, project thunder and heartbeat audio in the intro

Owner decisions:
- Thunder_BGM is not used as background audio in the intro. Its claps would not line up with the lightning flashes, and Home and Hawkin City already play it, so the intro stays quieter and different.
- The project audio is used as cut one-shots instead.
- The owner says both files were imported at the start of the project. Their original source is not recorded; see Legal risk.

What changed:
- `Tools/Audio/intro_cut_samples.py` decodes the files with macOS `afconvert` and cuts:
  - Four thunder claps from `Assets/Audio/Thunder_BGM.mp3`, starting at 34.7, 46.0, 97.0 and 190.0 s. Each is 5.5 s long, with a 0.12 s fade-in and a 1.8 s fade-out. The onsets were found by detecting sharp rises in energy below 150 Hz.
  - One "lub-dub" beat from `Assets/Audio/Heart Beat.mp3`, starting at 6.02 s, 0.78 s long. The file beats once a second.
  - Output: `VC_Intro_ThunderClap1-4.wav` and `VC_Intro_HeartbeatBeat.wav` in `Assets/VecnaCurse/Audio/Intro/`.
- `VCLightningFlash` now takes a list of thunder clips. Each strike picks one at random, never the same one twice in a row, with a slight pitch change.
- The heartbeat still speeds up from 1.15 s to 0.5 s between beats, now using the real beat.
- The synthesized thunder and heartbeat are removed: both the files and their generator functions in `intro_audio.py`.

Checked in Play Mode:
- The builder assigns all 4 claps and the beat.
- A scripted strike played thunder from the claps.
- No errors or warnings.

Not checked: the loudness balance by ear. The claps carry some of the original track's background bed (likely rain) under each clap.

### Session 14 (2026-12-16): Milestone 11d, floating ceiling fragment for the bulb

Owner report: the bulb hung from open sky, which made no sense. Owner chose option A, a floating ceiling fragment.

What was built (`AddCeilingFragment` in `VecnaCurseIntroBuilder.cs`):
- `VC_IntroCeilingFragment`: a broken piece of the Creel House ceiling. Its underside floats at 3.5 m, above and slightly in front of the player at (0.7, 3.5, 0.9). It is made from interior kit parts:
  - Two `Ceiling_Tile` pieces; the second is cracked, smaller and sags 8 degrees.
  - A torn strip of `Wall_Plain`, 1.1 m, hanging from the left edge and facing the player.
  - An upside-down `VineMass` with five hanging vine tendrils.
  - A main beam, a cross beam, and a snapped beam end.
  - Seven loose plaster chunks.
- New `VCDrift.cs` (VFX): a slow bob, a small tilt sway and a slow yaw swing around the starting pose. It never drifts away or turns over.
- The bulb now hangs on a 0.7 m cord from a hook under the main beam, so it moves with the fragment and still swings. Its height is unchanged at 2.55 m.
- `VCFlickerBulb` gained a `ceilingGlow`: a warm glow on the fragment's underside that flickers with the bulb.

Fixed along the way:
- `VCScreenFader` now draws a private copy of its material in the Overlay queue (4000). Unity's material validation had reset `VC_ScreenFade.mat` to queue 3000, which would let particles or text draw over a full black fade.
- The copy is destroyed with the fader.
- Checked in Play Mode: the queue is 4000.

Checked in Play Mode:
- A positioned screenshot from the player's position, looking up, shows the fragment, the sagging tile, the torn wall, the vines, the plaster, and the bulb on its cord with the warm underside glow.
- No errors or warnings from these scripts.
- The editor console showed "PlayerLoop internal function has been called recursively" while the MCP tool was capturing screenshots. It is a Unity editor message, not from project code.

Not checked: how the fragment looks in a headset (it sits at about 55 degrees above eye level) and frame rate.

Repository notes:
- `ProjectSettings.asset` lost three XR entries from `preloadedAssets` (XR general settings, MockHMD, OpenXR package settings). XR Management removes them in the editor and adds them back at build time; no change is needed.
- `VC_Hawkins_LightPool.mat` `_SrcBlend` changed from 5 to 1 when `LightPoolMaterial()` re-applied its settings. The look is the same with this texture.

### Session 15 (2026-12-16): Milestone 11e, bulb-fall ending and neon welcome card

Owner ideas, both accepted with tweaks:
- The intro ends with the hanging bulb falling and breaking in front of the player, then darkness, then Home fades in.
- The welcome card gets better formatting and a neon look: red neon for the red line, white neon for the white lines. Neon is limited to the welcome card so the story text stays easy to read.

Ending (`VCIntroSlideshow.End`, `VCFlickerBulb.FallAndBreak`):
- **Natural end, about 6 s:**
  1. The panel fades and glitches away.
  2. The flash swell builds, then red lightning strikes with a short red screen flash.
  3. The bulb flickers wildly with a buzz for 0.9 s.
  4. The cord snaps (sound) and the cord left behind hangs shorter.
  5. The bulb falls under gravity, still glowing and tumbling. Its halo and floor glow follow it.
  6. It lands about 1.9 m in front of the player and 0.35 m to the right, so it is visible while looking at the panel. It never falls on the player, and sideways travel is capped at 1.5 m.
  7. It shatters: 45 glass and spark particles bouncing on the floor plane, the glass break sound, and a strong rumble.
  8. The light goes out, everything fades to black in 0.25 s, the ambience fades, and lightning stops.
  9. 1.5 s of darkness, then Home.
- **Skip, about 2.5 s:** the same sequence without the lightning: a 0.3 s panel fade, a 0.25 s flicker, then the fall and darkness for 0.8 s.
- Fixed in testing: a skip during the opening fade-in hid the fall behind black. The ending now clears the fade first; checked with a frame recorder.
- **Home fade-in:** Home has no fader of its own. `VCScreenFader.CarryIntoNextScene()` keeps the intro's fader alive through the load and fades Home in over 1.5 s on Home's camera, then removes itself. It releases the singleton first, so a scene with its own fader still works.
- New sounds from `intro_audio.py`: `VC_Intro_Snap.wav` (cord snap) and `VC_Intro_GlassBreak.wav` (impact thud, glass burst, tinkling bits).

Neon welcome card:
- Formatting uses TextMeshPro rich text:
  - "HAWKINS, INDIANA" in wide letter spacing at 120%, with "1986" spaced out on its own line below.
  - Natural line breaks on the other lines.
  - The red line's second half is 115%.
- Neon materials `VC_Intro_NeonWhite` and `VC_Intro_NeonRed`: the Benguiat SDF material with glow on.
  - White: white face with a cool white-blue glow.
  - Red: a pink-white core with a red glow, like a real neon tube.
  - The font's 4-pixel atlas padding keeps the glow tight. A soft additive halo quad behind each line gives the wide bloom.
- Neon behaviour:
  - The white lines type in, as before, with the glow and halo building as they appear.
  - The red line lights up all at once like a neon sign switching on: a 7-step flicker with a buzz and a hit.
  - All lines hum slightly while shown and now and then drop out for 70 ms.
- Typing clicks now use the parsed text, so the rich-text tags do not break them.

Also fixed:
- The controller pointer rays (`Near-Far Interactor`) are disabled in the Intro rig. There is nothing to point at, and in the editor the simulated rays showed as a white shape in front of the camera.

Checked in Play Mode (editor):
- The white neon lines and the formatting were checked in screenshots. The red neon line was checked by setting it up directly and pausing.
- The natural end reached Home with no errors.
- A frame recording of a skip shows:
  - The fall from 2.54 m to the floor in about 0.6 s, landing at z 1.9.
  - The 45-particle burst.
  - The fader at 0 during the fall, black after impact, then Home.
- The seen flag was cleared afterwards.

Not checked: the sound and rumble in the headset, how the fall reads in VR, and whether the neon is readable on the Quest display.

Follow-up after the owner's headset test (same day):
- **Bulb not seen when looking sideways:** the panel follows the head, but the ceiling fragment and bulb stayed fixed. If the player looked right, the bulb fell out of view.
  - Fix: the fragment and bulb now sit on a pivot at the player (`VC_IntroOverhead`) that turns with the panel.
  - When the ending starts, the panel and pivot turn quickly to the player's current view (up to 0.8 s) before the bulb falls, and the landing point uses that direction.
  - Checked in Play Mode: with the rig turned 90 degrees right and then skip, the bulb landed 1.93 m away, 6 degrees from the centre of view.
- **Neon too strong, text unreadable:** the neon is now subtle.
  - Glow outer 1 to 0.3, glow alpha about half, no face dilate.
  - The red face is now true red instead of pink-white.
  - The halo behind the text is about 4 times dimmer.
  - Checked in screenshots: white and red lines read clearly with a faint glow.

### Session 16 (2026-12-16): Milestone 11f, darkness opening and swapped neon

Owner request after the headset test: start the intro in total darkness and let the bulb bring the world in.

Sequence:
1. Total black. Only the white spores, the welcome text and the hint are visible.
   - A black quad in front of the eyes (queue 3050) hides the world.
   - Spores, card text, the card halo, the hint, the skip bar and the bulb's glow draw above it (queue 3100).
   - The bulb starts off and lightning is paused.
2. Welcome lines 1 and 2 type in the dark.
3. At line 3:
   - Distant thunder (`VC_Intro_ThunderClap2`, sound only) plays with a light rumble.
   - The bulb lights: one flicker, a pause, two flickers, then a steady glow (`VCFlickerBulb.Ignite`).
   - The world (floor, glows, ceiling fragment, embers, mist and panel plate) fades in over 3 s, and lightning starts after that.
4. Line 4 (red), the slides and the bulb-fall ending are unchanged.
   - A skip during the darkness clears it in 0.4 s so the fall is seen.

Text changes:
- Welcome text is about 30% bigger (font 0.95 to 1.25).
- Line 3 is set as three lines: "Until the night / the walls between worlds / began to tear."
- The neon is swapped: white text has a red glow and halo, and red text has a thin white glow.

Fixes:
- `VCLightningFlash` captures its base colours in Awake. Disabling it before Start had reset the camera background alpha to 0, which showed white in the view.
- The storm loop skips strikes while the component is disabled.
- The neon materials get runtime copies with queue 3100, because asset validation reset the queue to 3000.

Checked in Play Mode (editor):
- Screenshots of the dark start with spores and text, and of the revealed world.
- A recorded reveal: the bulb ignites, darkness goes from 1 to 0 over about 3 s, and line 4 follows.
- Skip from the dark: the darkness cleared, the bulb fell, Home loaded, and there were no errors.

Not checked: how the darkness and the reveal feel in the headset.

### Session 17 (2026-12-16): Milestone 12a, Home bedroom with the TV menu

The owner tested the intro in VR and asked to start the Home upgrade.

Built by "Save The Hawkins/Vecna Curse/Run Milestone 12 Home Build" (`VecnaCurseHomeBuilder.cs`):
- The old Home scene (outdoor houses, Mind Flayer, old `StartGame` menu) was moved to `Home_Legacy.unity`, and its lighting folder to `Scenes/Home_Legacy/`. Nothing was deleted. The legacy scene is out of the build.
- The new `Home.unity` is a 4 m x 4 m bedroom at night, built from the Creel interior kit:
  - Walls, a window and a door.
  - A bed, a wardrobe and a shelf, placed by their measured bounds.
  - A crate as the TV stand.
- The CRT TV prop is scaled 1.8x. The menu is a world-space canvas on its tube (`VCHomeMenu`):
  - Main: "SAVE THE HAWKINS", "Chapter One: Vecna's Curse", Start, Guide, Settings.
  - Guide: controls and the goal.
  - Settings: volume -/+, snap or smooth turning, Replay Intro.
- Start fades to black and loads Vecna Curse. Milestone 13 will put the entry cutscene in between.
- New `VCComfortSettings` saves the volume (`VC_Volume`) and the turn mode (`VC_SmoothTurn`) and applies them on Awake. It is on the Home rig only. The Vecna Curse rig needs one too (Milestone 14).
- Other details:
  - Christmas lights along two walls flicker in two groups.
  - Red lightning (the intro system) shows through the window.
  - Room tone is the intro drone at low volume, and the button click reuses `ButtonClick.wav`.
  - Moonlight ambient.
  - Pointer rays stay on for the menu.
- Build order: Intro, Home, then the rest.

Checked in Play Mode (editor):
- The menu shows on the TV.
- Each button was invoked in code: Settings, the volume buttons and the turn toggle (the snap and continuous turn providers switch), Guide and Back.
- Start loaded Vecna Curse.
- Settings were restored to defaults after the test.

Not checked: pointing at the buttons with real controllers, readability in the headset, and the room's look in VR.

Legal note: the old Home played `Assets/Audio/stranger_things.mp3`, which is probably the show's theme. The new Home does not use it. It should be removed from the project before release.

### Session 18 (2026-12-16): Milestone 12 plan changed, four Home environments

The owner tested the bedroom Home (Session 17) and decided against it: it did not look good enough. The Home scene becomes a set of four places inspired by the series. The game switches between them, and the menu floats in the middle of the world. Development starts in the next session.

#### Milestone 12 plan

**Shared by all four:**
- The menu is a world-space panel floating in front of the player. It follows lazily like the intro panel: it moves after the head turns more than about 40 degrees.
  - Buttons: Start, Guide, Settings (volume, snap or smooth turn, Replay Intro).
  - Players select with the controller ray.
- `VCHomeMenu` and `VCComfortSettings` from Session 17 are reused. The CRT TV placement is dropped.
- Each environment is built light for Quest:
  - Combined meshes and faked lighting (additive pools, unlit glow).
  - No real-time lights.
  - Intro effects reused where they fit: spores, vines, flicker, lightning pulse, rumble.
- Only one environment is active at a time.
- The Session 17 bedroom (`VecnaCurseHomeBuilder`, current `Home.unity`) is replaced by this plan. The old outdoor Home stays as `Home_Legacy.unity`.

**12a. Abandoned lab, the gate room:**
- A big concrete test hall at night, seen through observation glass.
- A red glowing gate tear pulses on the far wall, with vines spreading from it.
- Broken fluorescent tubes flicker overhead. Papers and an overturned chair lie on the floor. A warning siren light turns slowly.
- Start: the gate surges, the screen goes white-red, then the Vecna's Curse entry cutscene (Milestone 13).
- Story link: the intro ends with "learn how it began" and the gate.

**12b. Basement game table:**
- A wood-panelled basement with string lights and walkie-talkies.
- A fantasy tabletop role-playing game is set up on the table: a map, miniatures and dice.
- The game must be original: no "Dungeons & Dragons" name, logo or official artwork, which are trademarks of Wizards of the Coast, and no copies of the show's figures.

**12c. 1980s mall at night:**
- Neon shop signs, a fountain and escalators. About twice the work of the others.
- It must be an original mall: no "Starcourt" name, logos, real shop brands or the show's shops.

**12d. School gym:**
- A box hall with a basketball court: court lines, hoops, bleachers (stands) and flickering ceiling lights.
- No real school names or logos.

**12e. Switching:**
- A different environment on each visit to Home.
- The environment also switches by itself every 5 minutes while the player stays on the menu. The transition: the lights flicker out, a short darkness, then the new place fades in. The menu stays in place.
- Optional: a "Change Scene" button in Settings.

Each part is a milestone (12a to 12e). Each one is finished and tested in the headset before the next.

Performance note: switching only one environment in at a time keeps the runtime cost the same as a single environment. The cost is mainly build time: about one milestone each, and 12c is about two.

### Session 19 (2026-12-17): Milestone 12a, the lab gate room Home

Built with "Save The Hawkins/Vecna Curse/Run Milestone 12 Home Build" (`VecnaCurseHomeBuilder`, rewritten). It replaces the Session 17 bedroom in `Home.unity`.

What was built:
- **Observation booth** (6 m by 5 m), where the player stands:
  - A control desk with four CRT monitors. One flashes a red "CONTAINMENT BREACH" screen.
  - A flickering, buzzing ceiling tube, an overturned chair, scattered papers, and a back door with an EXIT light.
  - Crack lines on the window.
- **Concrete test hall** (20 m by 13.4 m), 3.5 m below the booth:
  - Panel seams, damp stains, floor lines and ceiling beams.
  - Nine hanging tube fixtures:
    - Three flicker.
    - Two are dead.
    - One hangs from one chain.
    - Each lit tube has a floor light pool.
  - Two turning red siren lights. Their beams and floor sweeps are additive quads.
  - Crates, a fallen cabinet, rubble near the gate, cables and papers.
  - A generic "TEST CHAMBER 4" stencil, with no real or show organisation names.
- **Gate tear** on the far wall:
  - A procedural jagged tear texture (`Textures/VC_Home_GateTear.png`), a halo, a floor glow and wall washes, all smouldering.
  - 31 procedural vines spread over the wall, along the floor and over the ceiling.
  - White spores drift in the hall (reused intro particles).
- **Floating menu:**
  - A world-space canvas (about 1.1 m by 0.84 m) with a see-through backing and a thin red frame.
  - New `VCLazyFollow` keeps it 1.8 m in front of the player. It follows after a 40 degree head turn.
  - It reuses `VCHomeMenu` (Start, Guide, Settings) and `VCComfortSettings`.
- **Start:**
  - New `VCGateSurge` swells and brightens the tear and glows, with a thunder clap and hit.
  - The menu fades out and the view washes to a white-red flash.
  - The fader then carries into the "Vecna Curse" scene and fades in over 1.5 s.
  - It goes there until the Milestone 13 entry cutscene exists.
- **Other new and changed code:**
  - New `VCSpin` turns the sirens.
  - `IB.AddSpores` is now internal.
- **Cost:** 136 renderers and about 10.6k triangles. The shell and the vines are merged per material. There are no real-time lights beyond the one directional light.

Fixes during the build:
- The hall's near wall covered the window. It now leaves an opening around the booth.
- A UI Outline effect tinted the whole menu backing red. It was replaced by four frame strips.
- A full-size glass quad washed the hall out grey, so it was removed. The crack lines alone suggest the glass.

Tested in editor Play Mode:
- Screenshots were taken from eye height.
- Guide opens and Back returns to the main panel.
- Start plays the surge and loads "Vecna Curse".
- No errors, apart from the known screenshot-only PlayerLoop messages.

Not tested:
- The headset: readability, the lazy-follow feel, comfort.
- Real controller ray clicks.
- Quest frame rate.

The old bedroom materials (`Materials/Intro/VC_Home_*`, `Materials/Realms/VC_Home_*`) are no longer used and can be deleted later.

Next: the owner headset-tests 12a, then 12b (basement game table).

#### Session 19 follow-up: gate machines and better lettering (owner feedback)

The owner liked the room and asked for two changes: giant machines around the gate, and nicer fonts and text textures.

**Machines.** The designs are original, merged per material and built from cubes and cylinders:
- **Truss frame:** two yellow truss columns with rungs and braces and a top beam frame the tear. Five emitter arms aim at the tear, with glowing nozzles and short red beams.
- **Containment towers:**
  - Two towers, 2.4 m wide, flank the gate.
  - Each has rusty bands, a cap with an insulator stack, a ladder and a blinking warning beacon.
  - Three glowing red coil strips face the booth.
- **Pipes:** heavy pipes run from each tower to the frame, with flanges. Floor pipes run back into the wall.
- **Control cabinets:** eight cabinets line the side walls. Each has an LED strip in green, amber and red; the amber and red strips blink.
- **Gantry crane:** a crane crosses the hall, with a trolley, a cable and a hook.
- **The surge:** the coils and nozzles join the gate surge, so they flare on Start.
- **Other changes:**
  - The crates moved out of the towers' space.
  - The window frames moved to x ±1.6 so they no longer hide the towers.

**Lettering:**
- **New fonts:** two SIL Open Font License fonts from the Google Fonts repository are in `Assets/VecnaCurse/Fonts`, each with its licence text:
  - VT323, a CRT terminal font.
  - Black Ops One, a stencil font.
  - Share Tech Mono is also downloaded but not used yet.
- **Font assets:** `MakeFont` builds static TMP SDF font assets with printable ASCII.
- **Monitors:**
  - Green VT323 terminal readouts with glow, such as "GATE FIELD", "SUBJECT LINK" and "CORE POWER", using generic jargon.
  - A scanline overlay texture on each screen.
  - The red "CONTAINMENT BREACH" screen blinks (new `VCBlink`).
- **Wall sign:** Black Ops One in worn yellow paint (a procedural grunge face texture) over a hazard stripe band.
- **Gate placard:** a "DANGER / HIGH ENERGY FIELD" placard sits beside the gate.
- **Floor:** a hazard line runs across the floor in front of the gate.

**Fixes during the build:**
- The built-in cylinder mesh is 2 m wide, not 1 m. The towers first came out twice the size and hid their coils. `Cyl` now halves the scale.
- The placard's black text was unreadable on the dark board. It is now yellow on a black board.

**Tested in editor Play Mode:**
- Screenshots were taken from the booth, the hall, the monitors and the sign.
- Start still surges and loads "Vecna Curse".
- No VecnaCurse errors or warnings.
- The scene now draws about 176 renderers and about 54k triangles, counting the XR rig.

**Not tested:** the headset and Quest frame rate.


#### Session 19 follow-up 2: frozen scientists (owner request)

The owner asked for two static scientists by the desk. Option chosen: "frozen scientists", built procedurally (option B).

Each figure is built from capsules, spheres and boxes, merged per material. The skin flickers slowly with a Smoulder pattern. Thin vines spiral up both shins from tendrils on the floor, and a small local spore cloud drifts around each figure.
- **Left scientist (`VC_Lab_ScientistWriter`):**
  - Stands turned toward the player with the head bowed.
  - Holds a clipboard with a page and writes with a pen.
  - Wears glasses and an ID badge.
- **Right scientist (`VC_Lab_ScientistOperator`):**
  - Leans over the desk between two monitors.
  - The left hand is flat on the desk and the right hand is on the console knobs.
  - Has a pen in the coat pocket.
- **Common look:**
  - Pale coat, grey trousers and a blue-grey shirt with a tie.
  - Ash-pale skin with dark eye hollows, which gives the frozen look.
- **Chairs:** both booth chairs moved so they no longer overlap the figures.

Tested in editor Play Mode:
- Screenshots were taken of both figures.
- No VecnaCurse errors.

Not tested in the headset. If the shapes look too basic, the fallback is a CC0 human model (option A).

#### Session 19 follow-up 3: scientists use the owner's hazmat-suit model

The owner imported a hazmat-suit model (`Assets/Resources/hazmat-suit/source/hazmat suit model unrigged.fbx`). It replaces the procedural figures; the poses and placements are the same.

**The model:**
- About 279k triangles, with no skeleton (unrigged), in an A-pose.
- No textures are used. It has five sub-mesh materials: suit, glove, boot, faceplate trim, faceplate.

**Cutting the cost:**
- Unity 6 Mesh LOD generation is now enabled on the importer (`generateMeshLods`), along with `isReadable`; animation import is off.
- LOD level 3 is used: about 39k triangles per figure.

**Posing.** The new `VecnaCurseHazmatPoser` (editor only) bakes the posed meshes:
- **Figure space:** it reads the LOD level into figure space, with the feet on the floor, centred, and the faceplate turned to +Z.
- **Joints:**
  - Hips are at 53% of the height and shoulders at 81%.
  - The torso width is measured at chest height.
  - The hand tips are the furthest vertices along x.
- **Arm bend:**
  - Vertices are rotated around the shoulder and then the elbow, with smooth blend weights.
  - Only vertices within 0.28 to 0.4 m of the arm's axis are bent. Without that limit the legs bent with the arms; a smaller radius left the baggy upper sleeves behind as flaps.
- **Lean:** an optional forward lean around the hips.
- **Output:** the posed meshes are saved as `Environments/Home/VC_Lab_Scientist*_Mesh.asset`.

**Left scientist (writer):**
- Leans 6 degrees, with both forearms forward.
- The clipboard, page and pen are placed at the baked hand positions.

**Right scientist (operator):**
- Leans 22 degrees.
- The left hand reaches down to the desk and the right hand reaches to the console.

**Kept from before:** the leg vines (radius widened for the suit) and the spores.

**Cost:** the scene is now about 102k triangles with 204 renderers.

**Tested in editor Play Mode:** screenshots of both figures; no VecnaCurse errors. Not tested in the headset.

**Open points:**
- Every file under a `Resources` folder ships in the build, so the 10 MB source FBX is packed even though the scene uses the baked meshes. Suggest moving it to `Assets/VecnaCurse/Models/` if the owner agrees.
- The model's licence or source needs confirming, for example whether attribution is required.

#### Session 19 follow-up 4: Home menu restyled as a lab terminal (owner approved)

- **Panel:**
  - Dark glass backing (90% opaque) with scanlines (`VC_Home_Scanlines`) and red corner brackets.
  - Green VT323 header "TERMINAL 04 // ACCESS GRANTED" with "SYS OK".
  - Rule lines under the header and over the footer.
  - The footer "> POINT AND PULL TRIGGER TO SELECT" has a blinking cursor.
- **Title:** "SAVE THE HAWKINS" in Benguiat with a red neon glow material and a rare neon stutter (new `VCTerminalFx`: Cursor, Neon and Blink modes). The chapter line is in glowing green VT323.
- **Buttons:**
  - Outlined, with a faint fill and VT323 "[ START ]" labels.
  - New `VCMenuButtonFx`:
    - On hover: the fill glows, the edges brighten, the button scales up 5%, a ">" marker shows, a soft click plays and the controllers buzz lightly through `VCHaptics`.
    - On press: the fill flashes, with a stronger buzz.
- **Panel switches:** `VCHomeMenu` now stutters the new panel in over about 0.25 s (CRT style), using a CanvasGroup on each panel.
- **Settings:**
  - The volume shows as a bar, for example `VOLUME [######----] 60%`.
  - The turn mode shows as a toggle, `TURN [SNAP] SMOOTH`, with the active option bright.
- **Guide:** in Share Tech Mono (new OFL font asset) with dotted control rows.
- **Placement:** the menu is now 1.45 m away at scale 0.001 (0.9 m by 0.7 m), with a minimum height of 1.3 m. At 1.8 m its lower edge sank into the desk.

Tested in editor Play Mode:
- Screenshots of the main and settings panels, including the hover state of Start.
- Start still surges and loads "Vecna Curse".
- No errors.

Not tested in the headset: real ray hover and click, haptics, readability.

Licensing note: Benguiat Bold (the title font) is a commercial ITC typeface. Before release, licence it or replace it with an OFL font.

#### Session 19 follow-up 5: clipboard grip fixed

The owner reported that the clipboard and pen floated in the air. The props had been placed at the fingertip points.
- **Hand positions:** `VecnaCurseHazmatPoser` now returns the centre of each posed glove (the "glove" sub-mesh).
- **Clipboard:** the gloves are open with the palms facing each other, so the clipboard is held by its sides. It is sized to span palm to palm (0.2 to 0.34 m) and tipped 58 degrees toward the face.
- **Pen:** it runs from the page into the right glove.

Checked in editor screenshots. Not tested in the headset.

Plan noted (owner idea, agreed): each Home environment gets its own menu skin, with the same `VCHomeMenu` logic and buttons:
- 12a: the lab terminal.
- 12b: a notebook and marker style.
- 12c: neon signs.
- 12d: a dot-matrix scoreboard.
- 12e: switching swaps the skin together with the environment.

### Session 20 (2026-12-17): Milestone 12b, the basement game table

**Scene structure** (prepares for 12e):
- `Home.unity` now holds every environment under its own root, `VC_HomeLab` and `VC_HomeBasement`. They share the rig, fader, event system and key light.
- New `VCHomeEnvironments` turns one environment on and applies its look: ambient light, fog, key light, camera background.
  - `forceIndex` is 1 (basement) for the 12b headset test.
  - -1 rotates to the next environment on each visit. That will be the 12e default.
- The lab build moved into `BuildLab()`. The lab menu is now a child of the lab root.

**Start effects:** new abstract `VCHomeStartEffect`. `VCGateSurge` now derives from it, and `VCHomeMenu.startEffect` replaces `surge` (`FormerlySerializedAs`). The basement uses the new `VCLightsOut`: static and a snap, the lights stutter and die one by one, the menu fades, then black.

**Basement** (new partial file `VecnaCurseHomeBasement.cs`, all original and procedural):
- **Room:** 7 m by 7 m with a 2.4 m ceiling.
  - Wood-panel walls (procedural plank texture), orange-brown carpet, ceiling boards with joists and copper pipes.
  - Two small high windows with a red sky and lightning.
  - Stairs along the back wall with a handrail, and warm light spilling from the door at the top.
- **Game table**, under a hanging green lamp that flickers rarely and throws warm pools on the table and floor:
  - A hand-inked dungeon map on parchment (procedural: rooms, corridors, a river, a red X).
  - Five painted miniatures and one large monster miniature.
  - Seven twenty-sided dice (icosahedron mesh) and four six-sided dice.
  - A three-panel game master screen and three rule books.
  - Lined character sheets with pencils, soda cans with no brands, and a bowl of chips.
  - No real game names, logos or art.
- **Around the room:**
  - Three wooden chairs, with the player's side open.
  - A plaid sofa and an oval rug.
  - Shelves with game boxes and books.
  - The CRT TV prop on a cabinet showing static, with a blue glow.
  - A water heater and cardboard boxes.
- **String lights** run along three walls in two flicker groups, with coloured washes on the walls.
- **Walkie-talkies:** three. The one on the table blinks a red LED and plays random static bursts (new `VCRandomAudio`).
- **Upside Down:** a glowing crack in the back-left corner with 12 vines spreading over both walls.
- **Dust** spores drift in the air.
- **Cost:** about 56k triangles and 196 renderers. Only one environment is active at a time.

**Notebook menu:**
- A lined, hole-punched notebook page, tilted 1.5 degrees, with a shadow and two tape strips.
- The title "SAVE THE HAWKINS" is in red Permanent Marker (Apache 2.0). Other text is in blue-ink Patrick Hand (OFL). Both are bundled with their licence files.
- Header "Campaign notes - session 1 / Nov. 1986", and a footer with a blinking cursor.
- **Buttons:**
  - Hand-drawn wobbly ink boxes; hovering lays a yellow highlighter fill and shows a red marker arrow.
  - `VCMenuButtonFx` gained `labelHover` and `edgeHover` colours.
- Panels switch with a soft fade (`VCHomeMenu.stutterSwitch` false). The settings dim colour is configurable (`dimColour`).

**Fixes during the build:**
- `Mathf.SmoothStep(a, b, t)` interpolates between a and b; it is not GLSL's smoothstep. Two textures used it wrongly:
  - The notebook frame alpha came out as 0, so the outlines were invisible.
  - The lab LED dots came out dim.
  - Both now use `SmoothStep(0, 1, InverseLerp(a, b, x))`.
  - The gate tear texture keeps its old (approved) look.
- Non-tiling UI and decal textures are now imported uncompressed with no resize. ASTC compression had wiped the thin ink lines.

**Tested in editor Play Mode:**
- Screenshots of the room, the table close-up and the menu, including hover.
- Start turns the lights out and loads "Vecna Curse".
- No errors.

**Not tested:** the headset, real ray hover, Quest frame rate.

**Follow-up 1 (owner feedback):**
- **TV static did not line up with the screen.** The CRT model's screen faces +Z, not -Z, so the TV was turned to face the wall. It now turns -90 degrees. The static quad is sized and placed from the model's own `screenReflect` mesh, 4 mm in front of the glass. Checked in a screenshot.
- **Map flickered when moving the head.** There were two causes:
  - Depth fighting with the additive light pool, which sat 4 mm above the map. The pool moved up to 3 cm above the table, and the map is 4 mm above the wood.
  - Shimmer in the thin ink lines. The map texture now uses trilinear and 8x anisotropic filtering with mipmaps.
  - Not yet confirmed in the headset.

### Session 21 (2026-12-17): Milestone 12c, the mall after hours

**New file:** `VecnaCurseHomeMall.cs` (partial `VecnaCurseHomeBuilder`).
- `Home.unity` now has three environments.
- `forceIndex` is 2, so the mall shows for the 12c headset test.

**Mall:** "Maplewood Mall". The mall and store names are original; it is not based on any show's mall.
- **Layout:** a two-level concourse, 12 m wide and 27 m long.
  - Checkered floor, balconies with glass balustrades and brass rails, and columns.
  - A skylight with a red sky and lightning.
  - Twin escalators up to a bridge at the far end.
- **Ten stores**, each with a neon name sign on the fascia (Monoton font, TMP glow), a coloured floor pool and a wall wash:
  - Moonlight Video, Cherry Bomb Records, Galaxy Arcade, Sunset Shoes, Book Nook.
  - Tony's Pizza, Frosty Cones, Volt Electronics, Totally Tubular, Mall Cinema.
- **Grates:** roll-down grates are closed to different heights, with a dim coloured interior behind each.
- **Failing signs:** two blink with a spatial buzz (`VCBlink`).
- **Neon:** pink and cyan tubes along the balcony edges, plus an under-glow.
- **Concourse furniture:** a still fountain, four palms in planters, benches, bins, a directory board and a phone booth.
- **Upside Down:** 18 vines and a smouldering red glow over the far-left storefront.
- **Atmosphere:** spores, a drone room tone, and a purple ambient light and fog look.
- **Cost:** about 7.5k triangles and 83 mesh renderers, not counting the text meshes.

**Neon menu skin:**
- A dark panel with a pink outer and a cyan inner neon tube (bright core with layered halo strips).
- The title is in Monoton with a pink glow and a rare neon stutter. Other text is in Audiowide with a cyan glow.
- **Buttons:** cyan tubes at rest; on hover they turn pink with a pink fill and a marker.
- Panels switch with a stutter. The footer blinks.
- **Fonts:** Monoton and Audiowide (both OFL) are bundled with their licence files.

**Start:** `VCLightsOut` with a neon buzz and a snap. The signs, tubes and pools die one by one, then the screen goes black and the game loads.

**Fixes during the build:**
- The store recesses showed the background through them, so floors, outer walls and end-wall fills were added.
- Columns, palms and the directory board blocked the opening view, so they were moved.
- Signs overflowed, so they now auto-size.

**Tested in editor Play Mode:**
- Screenshots of the concourse, the menu, the storefronts and the far end.
- Start loads "Vecna Curse".
- No errors.

**Not tested:** the headset, real ray hover, Quest frame rate.

### Session 22 (2026-12-17): Milestone 12d, the school gym

**New file:** `VecnaCurseHomeGym.cs` (partial `VecnaCurseHomeBuilder`).
- `Home.unity` now has four environments.
- `forceIndex` is 3, so the gym shows for the 12d headset test.

**Gym:** an original school, the "Hawkins Comets", at night after a spring dance.
- **Hall:**
  - 18 m by 24 m with a 7.5 m roof.
  - Maple plank floor with court lines, painted keys and a centre circle, all as thin raised strips with no z-fighting.
  - Cinder-block walls with a red stripe, a steel truss ceiling, and high windows with a red sky and lightning.
- **Bleachers:** six rows on each side with rails.
- **Hoops:** at both ends, with backboard, rim and net strands.
- **Scoreboard** in DotGothic16 dot-matrix (OFL):
  - "HAWKINS COMETS", HOME 00 / GUEST 00 and PERIOD 4.
  - The clock blinks 00:00.
- **High-bay lamps:** ten, with floor pools. One is dead and one is failing.
- **Dance leftovers:**
  - Four banners: SPRING FLING '86, GO COMETS!, CLASS OF '87, STATE CHAMPS 1982.
  - Crepe streamers swagged across the hall.
  - Balloons, some stuck to the trusses and some fallen.
  - A slowly spinning mirror ball.
- **Props:** a ball rack and loose balls, gym mats, stacked folding chairs, a ladder, and the exit sign.
- **Upside Down:** a glowing crack through the centre circle, with 14 vines crawling to and up the bleachers. Spores in the air.
- **Cost:** about 39k triangles and 224 renderers.

**Scoreboard menu skin:**
- A red-trimmed black face with a faint grid of unlit LED dots and corner bolts.
- The header shows HOME 00, a blinking clock and GUEST 00.
- All lettering is dot-matrix: a white title, amber text and red accents.
- **Buttons:** amber framed cells that turn red on hover. The hover sound is a tick.
- Panels switch with a stutter.

**Start:** `VCLightsOut` with a buzzer and a hit. The lamps, scoreboard and crack die out, then the screen goes black and the game loads.

**Tested in editor Play Mode:**
- Screenshots of the court and the menu, and a side view of the banners.
- Start loads "Vecna Curse".
- No errors.
- Fallen balloons were moved off the player's path.

**Not tested:** the headset and Quest frame rate.

**12e question:** the owner asked about switching environments every 10 s. Recommended 90 s instead, with no switch while the Guide or Settings page is open, plus a 10 s debug option. Awaiting the owner's choice.

### Session 23 (2026-12-17): Milestone 12e, environment switching

**Owner decision:** the room changes every 90 s while the Home scene is open (not 10 s).

**`VCHomeEnvironments`:**
- `forceIndex` is now -1, so each visit starts in the next environment: lab, basement, mall, gym, then round again. The visit count is stored in `PlayerPrefs` (`VC_HomeEnvironmentVisit`).
- New fields: `switchSeconds` (90), `quickTest` (uses 10 s for checks), `switchSource` and `switchClips` (crackle and buzz).
- **Transition:**
  1. The screen flickers through the fader, with a sound.
  2. It fades to black over 0.4 s.
  3. The next environment comes in with its look and its own menu skin, and the menu snaps in front of the head.
  4. After a 0.35 s hold, the screen fades back in over 0.9 s.
- **Waiting:** no switch while the menu is `Busy` (new `VCHomeMenu.Busy`: Guide or Settings open, or the game starting). It retries every 5 s.

**Tested in editor Play Mode with `quickTest`:**
- Switches went lab, basement, mall, gym, lab, basement.
- With the Guide open, no switch happened for 16 s (the timer held).
- No errors.

**Not tested:** how the transition feels in the headset, and frame time at the moment of the switch.

Milestone 12 (Home) is complete apart from the owner's headset checks.

### Session 23 follow-up (owner headset test)

**Basketballs:**
- The gym now uses the owner's model (`Assets/Resources/basketball`) for the rack and the loose balls, with random rotations.
- The source has 4,550 triangles per ball, about 59k for all 13. Unity's Mesh LOD generator reduces it, and LOD 2 is saved as `VC_Gym_BallLow.asset` with 1,152 triangles, about 15k for all 13.
- The colour and normal maps are imported at a 1024 px maximum.
- **Note:** the texture shows a real sports brand's logo. The owner should decide whether to keep it.

**Quit:**
- All four menu skins (terminal, notebook, neon, scoreboard) now have a QUIT button. The main buttons were re-spaced at 80 px to fit it.
- `VCHomeMenu.QuitGame` fades to black, then calls `Application.Quit()`. In the editor it leaves Play Mode instead.

**Tested in editor:**
- A screenshot of the ball rack and of the gym menu with QUIT.
- QUIT left Play Mode.
- No errors.

**Build dialog "Missing Project ID":** the project is not linked to a Unity Cloud project. It is harmless: choose Continue. To stop the dialog, link or unlink the project in Project Settings > Services.

### Session 24 (2026-12-17): rename, 30 s switching, Milestone 13 chapter intro

**Rename (owner decision):** the game title is now "Hawkins : Upside Down".
- Changed in all four Home menu titles, which now auto-size, and in the trailer card.
- `productName` is now `Hawkins : Upside Down`.
- Editor menu paths ("Save The Hawkins/...") and the folder name are unchanged.
- **Note:** "Hawkins", "Upside Down" and "Vecna" are associated with Netflix's Stranger Things. The owner was told about the store and IP risk and chose this name.

**Home switching:** every 30 s (owner decision); it was 90 s.

**Milestone 13: Chapter One entry cutscene**
- New scene `Chapter One Intro.unity`, built by "Run Milestone 13 Chapter Intro Build" (`VecnaCurseChapterIntro.cs`).
- Home Start now loads this scene (`VCHomeMenu.nextScene`). The scene then loads "Vecna Curse".
- **Sequence** (`VCChapterIntro`; the player stands still throughout):
  1. On black, a typewriter caption in VT323: "HAWKINS, INDIANA / NOVEMBER 6, 1986 / 7:42 AM". It is drawn over the fader (Overlay+1, no depth test).
  2. Fade in on a country road at sunrise:
     - An asphalt road with centre dashes and edge lines, gravel shoulders, and grass fields.
     - Telephone poles with sagging wires, a split-rail fence, and about 130 low-poly trees (icosahedron crowns).
     - A barn, a water tower, a gradient dawn sky with the sun, and light haze.
     - A green wooden "WELCOME TO HAWKINS" sign with an original slogan.
  3. The card fades in: "CHAPTER ONE" (Audiowide), then "VECNA'S CURSE" (Benguiat red glow) types out letter by letter with a hit.
  4. The omen: a clock tick speeds up, thunder rolls, the sky and sun shift to red with flickers, and the title flickers.
  5. A red flash, black, then "Vecna Curse" loads, fading in through the fader.
- **Skip:** hold B or Y (Escape in the editor) for 2 s; a progress bar fills under the "HOLD B / Y TO SKIP" hint.
- **Cost:** about 22k triangles and 37 renderers. The first version had 100k because of sphere tree crowns.

**Tested in editor Play Mode:**
- The caption showed over black, the road and card appeared, the full run loaded "Vecna Curse", and the Home lab menu showed the new title.
- No errors.

**Not tested:** the headset, the B/Y skip on a controller, and audio levels.

### Session 24 follow-up: Milestone 13 replaced by the owner's simpler version

- **Removed** (the owner did not like the separate cutscene): the `Chapter One Intro` scene, its builder and `VCChapterIntro`, plus their `VC_Ch1_` road materials, meshes and textures, and the build-settings entry. Home Start loads "Vecna Curse" directly again.
- **New:** "Run Milestone 13 Chapter Welcome Setup" (`VecnaCurseChapterWelcome.cs`) adds `VC_ChapterWelcome` and `VC_DayDome` to the Vecna Curse scene. It can be re-run.
- **On entering the scene** (`VCChapterWelcome`):
  1. On black, "CHAPTER 1" then "Vecna's Curse" type out in Benguiat with a red neon face, a white neon outline and a red glow, at 2.5 m in front of the first view. They are drawn over the fader. The neon stutters with a hit, holds, then fades.
  2. The black lifts on a clear day:
     - A transparent day-sky dome (child of the camera, inside the 200 m far clip) covers the night skybox.
     - The mist is pushed beyond the far clip.
     - The light is bright and warm.
  3. After a 1.5 s hold and a thunder roll, over 3.5 s the dome fades out to the scene's own night skybox, the mist rolls in to the saved fog distances (12 to 135), and the ambient and key light return to the saved night values. The night look is read from the scene at Awake, so it is restored exactly.
- **Tested in editor Play Mode:**
  - The text renders over black.
  - Forcing the day state shows a blue sky, bright light and no mist.
  - The end state is the scene's night with mist.
  - No errors.
- **Not tested:** the headset, and the full run from Home with the carried fader.

### Home music (owner request)

- `Assets/Audio/Home_Scene_Audio.mp3` (26 s, supplied by the owner) now loops as 2D music for all four Home environments.
  - It plays from a `Music` source on `VC_HomeEnvironments` at volume 0.5, so it continues through room switches.
  - It is imported as Streaming Vorbis (quality 0.6) to save Quest memory.
- Each environment's own room tone still plays under it.
- **Checked in the editor:** the clip is assigned, looping and set to play on awake.
- **Not tested:** the music level in the headset.

## Game design (owner approved, Session 25, 2026-12-17)

Discussion only this session. No code changed. Work starts in the next session.

### Goals
- Each chapter gives at least 2 hours of continuous play.
- Each chapter is split into checkpoints. Difficulty rises as the player nears the final checkpoint.
- The content is inspired by the Stranger Things series, mixed with original ideas.
- The 2 hours come from about 70 minutes of hand-built main path and about 50 minutes of reusable systems: searching, combat waves, puzzle variations and side collectibles. These get harder near the end: more enemies, fewer batteries, a faster curse meter and tighter timers.

### Owner decisions
1. **Combat:** nail bat, flashlight, slingshot, flares, and a gun.
   - The gun is a 1980s revolver, found mid Chapter 1 (Act 3).
     - It has 6 rounds and very scarce ammo, so it stays a last resort and keeps the horror tension.
     - VR reload: swing out the cylinder, load the rounds, flick it shut.
   - A pump shotgun arrives in Chapter 2 or later.
2. **Curse meter and Walkman:** yes.
   - The curse rises in dark or cursed places.
   - As it rises: headaches, red visions, clock chimes, and finally levitation in VR.
   - Playing a cassette on the Walkman lowers the curse but uses batteries.
3. **Death:** restart from the last checkpoint.
4. **Telekinesis:** reaching 60% of a chapter's checkpoints unlocks one telekinesis power. Each chapter adds a new one, and earlier powers carry forward.
   - The powers cost energy: a nosebleed meter that refills slowly, so they cannot be spammed.
   - Proposed order:
     - Ch1: Push, a force blast that knocks back demodogs and doors.
     - Ch2: Pull or grab, to bring distant objects or keys to the hand.
     - Ch3: Hold, to freeze an enemy in mid-air for a few seconds.
     - Ch4: Throw, to lift and hurl heavy objects.
     - Ch5: Shield, a burst that clears vines and shields the player.
5. **Chapters (all five kept):**
   1. Vecna's Curse: Hawkins, the Creel House, the Upside Down, the Mindscape.
   2. The Mall (Maplewood): a secret underground lab, people taken over by the Mind Flayer, a fireworks fight, an escape through the elevator shaft.
   3. The Lab: break into Hawkins Lab, a gate surge. Ties in with the 12a Home lab.
   4. School Night: a gym siege after the dance, a demodog swarm, the tunnels under Hawkins.
   5. The Upside Down War: every tool, the final gate, the last battle with Vecna.
   - The four Home environments work as teasers for chapters 2 to 4.
6. **Home chapter select:**
   - Start opens a chapter panel showing all five chapters with names and images.
   - Only Chapter 1 can be clicked at first. Locked chapters are greyed out with a lock and cannot be clicked.
   - Finishing a chapter unlocks the next. Progress is saved (`VC_ChapterUnlocked`, and later a save file).
   - The panel must exist in all four Home menu skins: terminal, notebook, neon and scoreboard.
   - The chapter images must be original: owner-supplied, or made for the project. No frames from the show.

### Core systems (built once, reused by every chapter)
- **Wrist panel:** objective, health, curse level, telekinesis energy and inventory.
- **Checkpoint rings:** saving, a respawn point, and a death fade.
- **Health and damage**, with hit feedback (red vignette and haptics).
- **Flashlight:** battery drain and pickups. The beam stuns and repels demodogs.
- **Nail bat:** physics melee using swing speed.
- **Slingshot:** pull with two hands. It distracts enemies and does weak damage.
- **Flares:** pull to light, throw. They light up an area, and Demogorgons fear fire.
- **Revolver:** 6 rounds, VR reload, scarce ammo.
- **Curse meter and visions**, the Walkman, and cassette pickups.
- **Telekinesis:** the energy meter and Push in Chapter 1.
- **Enemies:**
  - Demodog packs: fast, they flank, they fear light.
  - Demogorgon: hunts by sound. The player can hide or distract it.
  - Vines: grab and trap the player. Cut free with the bat.
- **Search and puzzles:** drawers, keys, codes, radio tuning, and Christmas-light messages.

### Chapter 1 flow: Vecna's Curse (about 2 hours, 14 checkpoints)
- **Act 1, sunny Hawkins (about 15 min, checkpoints 1 to 3):**
  - The welcome text, then a clear day (built).
  - Find the Walkman and flashlight at a friend's house.
  - Follow walkie static to the Creel House. The day turns into the red storm.
- **Act 2, Creel House (about 30 min, checkpoints 4 to 6):**
  - Grandfather clock puzzle (set the time to open the secret room).
  - Four memory photos tell the Creel story.
  - First demodog ambush in the basement teaches combat.
- **Act 3, the curse marks you (about 25 min, checkpoints 7 to 9):**
  - The curse meter switches on.
  - Find three cassette parts around town under visions.
  - Revolver found.
  - The Christmas-lights wall spells the gate location.
  - Outdoor demodog packs in the storm.
  - **60% reached:** the Push power unlocks.
- **Act 4, the Upside Down (about 30 min, checkpoints 10 to 12):**
  - Cross the gate.
  - Stealth from a Demogorgon that hunts by sound.
  - Collect three anchors while the packs grow and batteries run short.
- **Act 5, Mindscape (about 20 min, checkpoints 13 and 14):**
  - Vecna's floating lair.
  - Smash four clocks while vines attack.
  - Levitation scene: only the Walkman saves the player. Then escape.
  - Chapter 2 unlocks.

### Surprise and shock moments (to place through Chapter 1)
- The player looks back and the street has silently become the Upside Down.
- A fake checkpoint ring turns red: a trap.
- A phone rings in an empty house, and the caller has the player's own voice.
- A mirror reflection does not move with the player.
- A floor collapses into the Upside Down.
- A friend's walkie goes silent mid-sentence.
- A Demogorgon's flower head opens behind a window.
- The Christmas lights spell "RUN".
- Clock chimes follow the player from room to room.
- Real levitation in VR, with the view rising and the controllers shaking.

### Chapter length (owner decision, Session 25)
- **Rule:** each chapter takes 30 to 45 minutes of continuous play.
  - This replaces the earlier "minimum 2 hours" goal and the 60 to 90 minute proposal.
  - Length grows chapter by chapter, as the tools, powers and enemies pile up.

| Chapter | Target | Checkpoints | Telekinesis unlock (60%) |
|---|---|---|---|
| 1. Vecna's Curse | 35 min | 10 | after checkpoint 6: Push |
| 2. The Mall | 35 min | 10 | after checkpoint 6: Pull |
| 3. The Lab | 40 min | 11 | after checkpoint 7: Hold |
| 4. School Night | 40 min | 11 | after checkpoint 7: Throw |
| 5. The Upside Down War | 45 min | 12 | after checkpoint 8: Shield |

- **Total:** about 3 hours 15 minutes.
- **Collectibles:** optional side collectibles add about 5 to 10 minutes per chapter but are not needed to finish.
- **Chapter 1 act timing** (replaces the act times and checkpoints in "Chapter 1 flow" above):
  - **Act 1, sunny Hawkins:** 5 min, checkpoints 1 and 2.
  - **Act 2, Creel House:** 9 min, checkpoints 3 to 4.
  - **Act 3, the curse marks you:** 8 min, checkpoints 5 to 6. The revolver is found, and Push unlocks after checkpoint 6.
  - **Act 4, the Upside Down:** 8 min, checkpoints 7 to 8.
  - **Act 5, Mindscape:** 5 min, checkpoints 9 to 10.
- **Puzzle scope:** keep each puzzle short, at 1 to 3 minutes:
  - the clock puzzle;
  - 4 photos becomes 3;
  - 3 cassette parts becomes 2;
  - 3 anchors stays 3, but they are close together;
  - 4 clocks stays 4.

### Models requested from the owner (Chapter 1 and core systems; the owner provides them next session)
- **Quest budgets:**
  - Enemies: up to 15k triangles.
  - Weapons and hand-held items: up to 5k.
  - Small props: up to 2k.
  - Textures: up to 2048 px, 1024 preferred.
- **Format and licence:** FBX or GLB, with a licence that allows commercial use.
- Models above the budget can be reduced with Mesh LOD, as was done for the basketball.

**Must have** (rigged and animated; these cannot be made procedurally):
1. **Demodog:** rigged, with idle, walk, run, leap attack, bite, hit react and death.
2. **Demogorgon:** rigged, with idle, walk, run, attack swipe, roar (head opens like a flower), hit react and death.
3. **Vecna:** the existing model needs rigging and animations: idle, float, raise-hand (the curse grip) and hurt or death.

**Weapons and tools:**

4. Nail bat.
5. 1980s revolver. The cylinder must be a separate mesh for the VR reload, and loose rounds are needed.
6. Slingshot. The band can be procedural.
7. Road flare.
8. Walkman, foam headphones and a cassette tape.
9. Flashlight: the existing `VC_Prop_Flashlight` can be reused.

**Pickups and props:**

10. AA batteries.
11. Revolver ammo box.
12. First-aid kit.
13. Rotary wall phone (for the "phone rings" scare).
14. Old house key and skeleton key.
15. Standing mirror.
16. Walkie-talkie. Optional: a procedural one exists in the Home basement.
17. Optional: a BMX bike, as set dressing at the friend's house.

**Images, not models:**

18. Four memory photos (the Creel story).
19. Five chapter-select images.
20. Each must be original or properly licensed, with no frames from the show.

**Made procedurally in code (no models needed):** vines, the gate, Christmas lights, checkpoint rings, particles, the clocks to smash (the existing grandfather clock can be reused), the anchors and the wrist panel.

### Chapter 1 milestone plan (each about 5%; start next session)
1. **14:** Home chapter select panel in all four skins, with five chapter cards, lock states and saved progress. Images are placeholders until art is chosen.
2. **15:** Save and progress system, checkpoint rings, respawn and death fade.
3. **16:** Wrist panel: objective, health, curse, energy and inventory.
4. **17:** Health, damage and hit feedback.
5. **18:** Flashlight with batteries and pickups.
6. **19:** Nail bat physics melee.
7. **20:** Slingshot.
8. **21:** Flares.
9. **22:** Revolver with VR reload and ammo.
10. **23:** Curse meter and visions.
11. **24:** Walkman and cassettes.
12. **25:** Pickups, inventory, drawers and keys (the search system).
13. **26:** Demodog AI (pack, flanking, fear of light).
14. **27:** Demogorgon AI (hunts by sound, stealth, fear of fire).
15. **28:** Vine traps.
16. **29:** Telekinesis Push, the energy meter, and the 60% unlock.
17. **30 to 34:** Chapter 1 Acts 1 to 5 content (35 minutes in total): objectives, puzzles, encounters and scares, one act per milestone (split further if needed).
18. **35:** Chapter 1 difficulty tuning, a 35-minute playthrough check, and Quest performance.

The old plan items 13 to 15 (entry cutscene, sunny-to-storm, wrist panel and rings) are covered by the welcome built in Session 24 and by the new milestones 15 and 16.

### Milestone 14: Home chapter select panel (Session 26, 2026-12-17)

- **Start button:** Start now opens a chapter select panel instead of loading the chapter directly. This applies to all four Home skins: lab terminal, notebook, neon and scoreboard.
  - The old "Chapter One: Vecna's Curse" subtitle under the game title is removed from all four main menus.
- **Chapter cards:** five 16:9 picture cards, three on top and two below, built by `Editor/VecnaCurseHomeChapters.cs` (`ChapterCards`).
  - **Images:** the owner's images `Assets/sprites/Chapter1_dp.png` to `Chapter5_dp.png`, imported at a maximum of 1024 px with mipmaps.
  - **Labels:** "CHAPTER n" and the chapter name, in each skin's font and colours.
  - **Effects:** hover and press effects reuse `VCMenuButtonFx`.
  - **Back** button.
- **Locks:**
  - Closed chapters show a dark veil, a drawn padlock and "LOCKED".
  - Closed cards are not interactable, and `VCMenuButtonFx` ignores hover and press on them.
- **Progress:** `Core/VCChapterProgress.cs` reads `VC_ChapterUnlocked` (default 1). `Complete(n)` opens chapter n + 1 and will be called when a chapter's final checkpoint is cleared.
- **Scenes:** `VCHomeMenu.chapterScenes` maps cards to scenes (`"Vecna Curse"`, then empty). A chapter also stays locked while its scene is empty.
- **Busy flag:** `VCHomeMenu.Busy` includes the chapter panel, so environment switching waits while the player is choosing.
- **Checked in the editor (Play Mode):**
  - Panel screenshots in all four skins show the images, the labels and the locks on chapters 2 to 5.
  - The Chapter 1 card loads `Vecna Curse`.
  - The Chapter 2 card is not interactable and its lock shows.
  - No errors.
- **Not tested:**
  - Headset readability of the card labels.
  - Unlocking a later chapter (no chapter can be completed yet).

### Milestone 14 follow-up: chapter carousel (owner request)

The owner found the grid cards and text too small in the headset, so the grid is replaced by a carousel with a pop-out centre card.

- **Centre card:** 520×293, about 2.2× the old card.
  - It sits 45 units toward the player and has a pulsing glow behind it.
  - It tilts up to 9° toward the controller ray (`UI/VCChapterCardTilt.cs`).
  - The chapter name sits on a dark strip at the bottom of the image, in light text in every skin.
- **Side cards:** shown at 48% scale, dimmed and angled 22°. The cards beyond them fade out.
- **Moving between chapters:**
  - The `<` and `>` arrows slide the row with the hover sound.
  - Clicking a side card moves it to the centre.
  - Clicking the centre card plays the chapter if it is open.
  - A status line says "point and pull trigger to play" or "locked".
- **Code:** `UI/VCChapterCarousel.cs` (new). The card builder is rewritten, and `VCHomeMenu.WireChapters` now calls `carousel.Init(open, onPlay)`.
- **Checked in the editor:**
  - Lab and basement screenshots, including the basement text fix.
  - Next slides to the locked Chapter 2, which shows its padlock.
  - Clicking the centre Chapter 1 card loads `Vecna Curse`.
  - No errors.
- **Not checked:**
  - Mall and gym screenshots of the carousel (they use the same builder).
  - Tilt and the headset feel. Tilt needs real pointer events, so it cannot be checked in the editor.
- **Not added:** thumbstick left and right navigation.
- **Panel size (owner request):** all four Home menu canvases are now 1.25× larger: `MenuScale` 0.00125, so 1.125 m × 0.875 m at 1.65 m (was 0.9 m × 0.7 m). This is about 37° of view wide.
  - At this size the centre chapter card is 0.65 m wide.
  - **Checked in the editor:** mall and gym screenshots at eye height. No errors.
- **Owner follow-up:**
  - The hover colour wash over the card picture is removed.
  - Hovering now sends a neon streak round the card border, clockwise from the top-left corner, lap after lap (`UI/VCNeonBorderRunner.cs`: 18 fading pieces, 1100 units/s).
  - The streak colour contrasts with each panel: bright cyan (lab), hot pink (mall) and pale amber (gym) on the dark panels, and dark ink purple on the light notebook paper.
  - The panel size is reduced to `MenuScale` 0.001125, about 1.01 m × 0.79 m (between the old 0.9 m and the 1.125 m tried).
  - **Checked in the editor:** lab and basement screenshots with a simulated hover show the streak.
  - **Not checked:** real pointer hover in the headset.
- **Owner follow-up (2):**
  - The neon streak is slowed from 1100 to 420 units/s, about 4 s per lap.
  - The Guide ("How to play") text in all four skins now sits in a clipped vertical scroll view (`ScrollBody`) with a thin scrollbar in the skin colour. The player can drag with the trigger or use the scrollbar.
  - The scrollbar hides itself when the text fits:
    - Lab, mall and gym currently fit.
    - The basement text (487 units in a 330-unit view) scrolls.
  - This fixes the basement text overlapping Back.
  - **Checked in the editor:** basement screenshots at the top and the bottom of the scroll.
  - **Not checked:** drag-scrolling with the controller in the headset.

### Session 27 (2026-12-18): owner models, car swap, welcome spores

**Owner models**
- **Source location:** the owner's source models were moved out of `Assets/Resources` (everything in `Resources` ships in the build) to `SourceAssets/Chapter1/`, outside Assets. Nothing was deleted.
  - `SourceAssets/` is not in `.gitignore` yet. The owner should decide whether to commit it.
- **Reduction:** Blender (headless, `blender -b`) reduced each model and exported FBX to `Assets/VecnaCurse/Models/Chapter1/`. Subdivision modifiers were stripped, and glTF textures were saved as named PNGs at a maximum of 1024 px.
- **Import:**
  - `Editor/VecnaCurseChapter1Models.cs` (menu "Import Chapter 1 Models") handles import:
    - Generic rigs for the creatures and the revolver.
    - Clip names cleaned.
    - Locomotion clips looped.
    - Textures capped at 1024 px.
  - `Editor/VecnaCurseChapter1Prefabs.cs` (menu "Build Chapter 1 Prefabs") makes the prefabs in `Prefabs/Chapter1/`:
    - URP Lit materials matched to textures by name.
    - Each model scaled to real-world size, with its base on the ground.
- **Triangles in Unity (source, then now):**

| Model | Source | Now |
|---|---|---|
| Demogorgon | 14,096 | 14,096 |
| Demodog | 206,749 | 11,998 |
| Vecna | 142,485 | 14,999 |
| Nail bat | 3,058 | 3,058 |
| Revolver (Nagant) | 4,999 | 4,999 |
| Slingshot | 9,274 | 3,996 |
| Flare | 216 | 216 |
| Walkman with headphones | 9,020 | 3,987 |
| Cassette | 14,844 | 1,499 |
| Batteries | 1,792 | 1,792 |
| Ammo box | 82,602 | 1,891 |
| First aid kit | 12,566 | 2,991 |
| Wall phone | 10,698 | 2,493 |
| Mirror | 119,778 | 2,998 |
| Walkie-talkie | 1,238 | 1,238 |
| BMX | 118,300 | 5,981 |
| Hudson car | 14,345 | 14,345 |
| Rusty car | 40,000 | 11,999 |

- **Choices:**
  - **Demogorgon:** "demogorgon (1)" was chosen over "demogorgon-with-dbd-animations". It is within budget (14k against 36k) and has clean, usable clips: Idle, IdleHunt, Run, RunHunt, Swing, Hit, Stun, Pounce, PounceHit, Search, Mori, Portal*, Fall and Land.
  - **Revolver:** revolver 2 (Nagant, 5k, separate parts plus a Reload action) was chosen over revolver 1 (16.6k, 40 parts).
  - **Truck:** the abandoned truck (2.5M triangles) broke apart when reduced to 17k, so it is not used. Its source is kept.
- **Known issues:**
  - The **demodog has no animation**: its two actions are one frame each. It needs procedural bone animation (planned for the Demodog AI milestone) or an animated model from the owner.
  - The revolver and first-aid kit materials look wrong. Fix them at their milestones.
- **Licence warning:** the demogorgon (both versions) and Vecna appear to be extracted from *Dead by Daylight*. The evidence is the `QK_`/`K42_` names and Mori/pallet-stun clips.
  - This breaks the master brief's no-ripped-assets rule, so they are placeholders only and must be replaced before any public release.
  - The demodog file is labelled "RodeoFX", and its licence is unknown.

**Car swap:** the three procedural sedans on the Hawkins street are replaced by the owner's cars: rusty car at z 38 and z 96, Hudson at z 62.
- `VecnaCurseHawkinsDressingBuilder.PlaceCars` now uses the new prefabs.
- The scene was patched directly and saved.
- **Checked in the editor:** street screenshot.
- The Hudson is reserved for the Upside Down with vines when Milestone 8 is rebuilt.

**Welcome spores:**
- The chapter welcome now has the intro's white drifting spores (`IB.AddSpores`, in local space, 28 per second) around the "CHAPTER 1 / Vecna's Curse" text.
- They draw over the black fader: the queue is set to 4001 at runtime, because URP resets particle material queues on import.
- They are cleared once the text has faded.
- **Checked in Play Mode:** a screenshot shows the spores with the text. The count is 0 and the fader is at 0 once day appears. No errors.

### Session 27 follow-up: owner fixes

- **Street lamps:** the lamps follow the sky. `VCChapterWelcome` collects the lamp glow and light-pool renderers under `VC_StreetLights`.
  - They are off in daylight and switch on one by one, each at its own darkness point (30–75%), as the sky turns to night.
  - **Checked in Play Mode:** 0/5 lamps on in daylight, 5/5 at night, with a screenshot.
- **Cars:**
  - The models were textured in the editor (Hudson blue and rusty, rusty car cream), but the cream paint read as white, especially in daylight.
  - The two rusty cars now have their own tinted materials, faded red (z 38) and faded teal (z 96), through `HawkinsDressingBuilder.TintCar`.
  - Still to check: whether the cars show white on the Quest build. If so, it is a device issue and needs its own fix.
- **Welcome text:** it was world-locked at the spot in front of the player's first view (the owner was right). It now follows lazily: when the player looks more than 15° away, it glides back in front over about half a second. It stops following when the text fades.
  - **Checked:** after turning the rig 60°, the text returned to within 2° of view.

### Milestone 15: checkpoints, save, respawn and death fade (Session 27)

- **`Core/VCCheckpoints.cs`** (scene manager):
  - **Rings:** holds the chapter's rings in order and shows only the next one.
  - **Saving:** stores the last ring reached in `VC_Ch{n}_Checkpoint`.
  - **Resuming:** with saved progress, the chapter starts at that ring. `Resuming` makes the welcome skip straight to night.
  - **`Die()`:** red flash, then black, respawn at the last ring (or `ChapterStart`), then fade in.
  - **Chapter end:** the final ring calls `VCChapterProgress.Complete` and clears the save.
  - **Events and test menu:** `Reached` and `Respawned` events for later systems. Context-menu tests: "die now" and "clear saved checkpoint".
- **`Core/VCCheckpointRing.cs`:**
  - **Look:** a spinning, pulsing cyan ring on the ground, a light pool, and a light column that fades with height.
  - **Trigger:** fires when the head is within 1.4 m (horizontal).
  - **Reaching it:** a white flash, a chime (`VC_Intro_Flash`) and a haptic pulse, then it fades out.
- **`Editor/VecnaCurseCheckpointBuilder.cs`:**
  - Menu "Run Milestone 15 Checkpoint Setup".
  - Places the first 3 Chapter 1 rings: z 36 (by the red car), z 80, and z 126 (in front of the Creel porch).
  - The remaining rings, up to the 10 in the design, are placed with each act's content.
- **Checked in Play Mode:**
  - Walking into ring 1 saves 1, hides ring 1 and shows ring 2.
  - `Die()` from z 60 shows the red flash and black, respawns at ring 1 (0.6, 36) and fades back in.
  - Restarting Play Mode resumes at ring 1, with no welcome and the night scene.
  - No errors.
  - The saved test progress was cleared afterwards.
- **Not tested:** the headset. Nothing calls `Die()` yet (health arrives in Milestone 17).

### Milestone 16: wrist panel (Session 27)

- **`Core/VCPlayerState.cs`** (static): health, curse and psychic energy (all 0–100), plus whether the power is unlocked, the items and the objective.
  - Events `Changed` and `ObjectiveChanged`.
  - It is reset by `VCCheckpoints` when the chapter starts, and health refills on respawn.
- **`UI/VCWristPanel.cs`:** a 1980s digital-watch face ("HAWKINS-86", VT323 green LCD text, 16 × 11 cm) on top of the left wrist.
  - **When it shows:** it fades in only when the wrist is turned toward the eyes (within 45°, closer than 0.7 m), like checking a watch.
  - **Contents:**
    - The objective (autosized).
    - HP, CURSE and PSI bars. The PSI bar is hidden until the power unlocks.
    - Item counts: BATT, AMMO, FLARE, TAPE, KEY and MED.
  - **New objective:** a tick beep, a left-controller buzz, and a red LED that blinks for 6 s.
- **Objectives:** each checkpoint ring now has its own objective text, shown while that ring is next. The first 3 are "Walk down the street…", "Follow the walkie static…" and "Reach the porch of the Creel House."
- **Builder:** `Editor/VecnaCurseWristPanelBuilder.cs`, menu "Run Milestone 16 Wrist Panel Setup", builds it under the rig's Left Controller.
- **Checked in Play Mode** (the left controller was posed by hand, because it is inactive in the editor without a tracked device):
  - A screenshot shows the objective, the bars at 70/35/60 and the item counts.
  - The panel fades out when the wrist is turned away (alpha 0).
  - The console showed only the editor's "PlayerLoop called recursively" message, which also appeared in earlier sessions during MCP-driven play and was not raised by project code.
- **Not tested:** the real wrist angle and readability in the headset.

### Milestones 17a, 17b, 17c (Session 27, owner approved the recommendations)

**17a: controller hands**
- The controller models are replaced by the XR Hands sample hand models (`Assets/Samples/XR Hands/1.7.3/HandVisualizer/Models`, Unity-supplied, 2.7k triangles each). The controllers stay the input.
- `Player/VCControllerHand.cs` curls the fingers: grip curls the middle, ring and little fingers and the thumb, and trigger curls the index finger. It reads `<XRController>{Left|Right}Hand/grip` and `/trigger`.
  - `GripOverride` is there for held-item poses later.
- Skin material: `Materials/Player/VC_HandSkin.mat`.
- Builder: `Editor/VecnaCurseHandsBuilder.cs`, menu "Run Milestone 17a Controller Hands". It hides "Left/Right Controller Visual".
- **Milestone 16 re-test with hands:** the watch moved to the back of the left wrist (controller -X side, behind the hand), with its top edge to the thumb side.
  - It shows when raised toward the eyes and hides when turned away.
  - The bar tracks are now dark grey, because the tinted empty curse track read as a full bar.
  - The watch has an "X: CASE FILE" hint.
- **Checked in Play Mode:** with the controllers posed by hand, screenshots show the left hand open, the right hand fisted with the grip override, and the watch on the wrist.

**17b: chapter briefing**
- `UI/VCBriefing.cs` and `Editor/VecnaCurseBriefingBuilder.cs` (menu "Run Milestone 17b Chapter Briefing").
- **Case file:** "Hawkins Police Dept. case file 86-031" on generated aged paper (`Textures/VC_CaseFilePaper.png`), typewriter text (ShareTechMono) and a red CLASSIFIED stamp. It has a 3-line story and 3 goals: find the Creel House, discover what happened in 1959, break Vecna's curse.
  - It appears after the welcome's day-to-night turn, 1.3 m in front, and closes with either trigger (after 1.2 s).
  - It is not shown when resuming from a checkpoint.
  - It reopens with X while the watch is raised.
- **Lead notes:** a "NEW LEAD" note (5 s, auto-hide) shows when a ring with `leadOnReach` text is reached. The porch ring opens Act 2 with "The Creel House. The door is open. Something inside is still keeping time."
- `VCCheckpoints.plannedRings` (10) stops the chapter completing while only 3 rings exist.
- **Checked:**
  - A fresh start opens the case file after the welcome (`CaseFileOpen` true), with the first objective set.
  - Screenshots of the case file and the lead note. The stamp was moved so it no longer covers the goals.

**17c: health, damage, hit feedback**
- `Player/VCPlayerHealth.cs`:
  - **Damage:** `Damage(amount)` (static) has a 0.6 s grace period between hits. It flashes a red vignette (a quad in front of the camera, `Textures/VC_DamageVignette.png`), buzzes both controllers and plays `VC_Intro_Hit`.
  - **Low health:** below 30% the vignette pulses with a heartbeat that speeds up.
  - **Regeneration:** health recovers to 40% after 6 s without damage; medkits cover the rest via `Heal()`.
  - **Death:** at 0, `VCCheckpoints.Die()` runs, and health refills on respawn.
- Builder: `Editor/VecnaCurseHealthBuilder.cs`, menu "Run Milestone 17c Player Health".
- **Checked in Play Mode:**
  - A 25-damage hit landed and a second hit within the grace period was blocked (HP 75).
  - A 40-damage hit showed the red vignette in a screenshot (HP 35).
  - A fatal hit ran the death sequence, then respawned at ring 1 with HP 100, and hits work again.
  - No errors. The saved test checkpoint was cleared.
- **Not tested:** all of 17a–17c in the headset (real grip and trigger finger curl, watch angle, case file readability, vignette comfort).

### Build fix (Session 27)
- The Quest build failed with "Failed to process scene before export: Hawkin City.unity" and "Missing Prefab Asset: Demogorgon".
- **Cause:** `Assets/Prefab/Demogorgon.prefab`, used 23 times in Hawkin City, is a variant of `Assets/Save The Hawkins/Hawkins City Assets/demogorgon (1)/source/demogorgon-rig/source/Demogorgon.fbx` (guid b7683e9e…). That folder had been moved out of `Assets` (to Resources, then to `SourceAssets`) without its `.meta` files, so the base model was lost.
- **Fix:** the folder was restored from git (HEAD). The variant resolves again, and all four build scenes now have zero missing references.
- **Rule:** never move model folders that older scenes or prefabs use. Copy them instead.
- **Separate warning:** the stale `Assets/XR/Temp` (committed in e585af4) still makes XR Simulation log "Failed to move the asset". It does not fail the build. It can be deleted when convenient.

### Milestone 17d: hologram watch, watch tutorial, reminders (Session 27, owner's idea)
- **Design:** the owner's idea is a light beam with a floating panel. The watch is a "Hawkins Lab prototype", which keeps a 1986 hologram watch believable. Nothing is copied from Ben 10: no hourglass dial and no character silhouettes.
- **Watch:** `VC_Watch` sits on the hand's `L_Wrist` bone at local (0, 0.022, 0.01).
  - It has a placeholder body (case, face quad, strap) under its `Body` child. Swap it when the owner's watch model arrives.
  - Raising the watch face toward the eyes (within 45°, under 0.7 m) grows a cyan-green cone beam (`VC_WatchBeamMesh`, additive `VC_WatchBeam`). Then the 16 × 11 cm hologram flickers in about 19 cm above the watch, always turned to face the player, with a hum (`VC_Intro_Buzz`).
  - The panel is translucent with cyan edges, a "HAWKINS LAB // PROTOTYPE" brand line and a "TAP WATCH: CASE FILE" hint.
  - Watch face light: green blink for a new objective, red blink below 30 HP, dim green otherwise.
  - Tapping the watch with the right index fingertip (`R_IndexTip`, 3.5 cm, 0.8 s cooldown) raises `VCWristPanel.Tapped`, which toggles the case file. X still works.
- **Reminders:** a new objective shows a floating "NEW OBJECTIVE / CHECK WATCH" tag above the wrist until the player looks. If they haven't looked after 45 s, the watch beeps and buzzes again.
- **Tutorial (`UI/VCWatchTutorial.cs`, once, `VC_WatchTutorialDone`):**
  - After the case file first closes, a persistent "YOUR WATCH" note says to raise the left wrist. The tag reads "RAISE LEFT WRIST", and the controllers buzz every 3 s.
  - On the first raise, the note hides and a "WATCH" note explains the hologram and the tap.
  - `VCBriefing` gained the `CaseFileClosed` event, `ShowLead(text, tag, seconds)` (seconds ≤ 0 stays up) and `HideNote()`.
- **Home:** the four How to Play guides gained the watch line (raise left wrist; tap watch to reread the case file).
- **Checked in Play Mode:**
  - The tutorial note shows after the case file closes, and completes on the first raise (key set, second note shown).
  - Screenshots show the hologram facing the player, and the beam from the side.
  - Tapping with the right fingertip opened the case file.
  - The new-objective tag showed (alpha 1) with the wrist turned away.
  - The Home rebuild has the wrist line in all four guides.
  - Test keys cleared.
- **Not tested:** in the headset (raise angle, tap reliability, hologram distance and size).

### Watch model (Session 27)
- **Model:** the owner's model `Reloj_Baja.fbx` (a round smartwatch, 730 triangles, 1 material) is already within the Quest budget, so it was not reduced.
- **Location:** moved with Unity's own move from `Assets/Resources/smart-watch` to `Assets/VecnaCurse/Models/Watch/` (source and textures). The `.meta` files and GUIDs were kept, and it is out of `Resources`, so it no longer ships automatically. The empty `Assets/Resources/smart-watch` folder remains.
- **Placement:** the builder uses it as `VC_Watch/Body`.
  - Mesh axes: +Z is the face, Y the strap, and X runs through the loop. It is rotated so the face points out of the back of the hand and the loop wraps the `L_Wrist` bone (body local y -0.022). The beam starts at the face (y 0.013).
  - Material `VC_WatchModel` (URP Lit): base, normal and emissive maps, with textures capped at 1024.
  - The face glow (green for a new objective, red at low health) now drives `_EmissionColor` through `VCWristPanel.faceColorProperty`.
  - The placeholder body remains as the fallback if the model is missing.
- **Checked:** editor screenshots from above and from the side show the strap wrapping the wrist and the face on the back of the hand.
- **Not checked:** the headset.

### Watch alignment fix 2 (Session 27, after the owner's headset screenshot)
- **The owner's screenshot showed three problems:**
  - The text ran sideways, because its top edge pointed to the thumb.
  - The 8.4 cm size was too small.
  - The objective read "CHAPTER COMPLETE" after ring 3.
- **Watch fix:**
  - The text's top edge now points to the fingers, so it reads upright when the hand is raised palm down in front of the face.
  - The strap now runs across the wrist.
  - The size is back to 16 × 11 cm (scale 0.0004), the size the owner preferred.
  - It sits on the `L_Wrist` bone at local (0, 0.027, 0.03).
- **Objective fix:** `VCCheckpoints.pendingObjective` ("Go inside the Creel House.") now shows after the last placed ring. "Chapter complete" shows only once `plannedRings` is reached.
- **Checked:** an editor screenshot in the owner's pose shows the watch upright.
- **Not checked:** the headset.

### Watch alignment fix (Session 27, after the owner's headset test)
- **Problem:** the owner reported the watch was not aligned. It was 16 × 11 cm, floated about 4 cm above the hand and stuck out past the wrist, because the hand model has no forearm.
- **Fix:** the watch is now parented to the hand model's `L_Wrist` bone, so it follows the hand exactly.
  - Size: 8.4 × 5.9 cm (scale 0.00021).
  - Position: flat on the back of the wrist end of the hand (local (0, 0.027, 0.04)), facing out of the back of the hand, with the thumb side as the top edge.
  - If no hand model is present, the builder falls back to the controller.
- **Checked:** editor screenshots from the back and from the side. The watch sits on the skin with its strap wrapping the wrist.
- **Not checked:** whether the smaller text is readable in the headset.

### Milestone 18: flashlight, batteries, pickups (Session 27)
- **Flashlight (`Player/VCFlashlight.cs`):** the existing `VC_Prop_Flashlight` model turned so its head points along +Z, with a Rigidbody, a capsule collider, an `XRGrabInteractable` (instantaneous, attach point at the grip) and a URP spot light (intensity 150, range 25, 50°, no shadows).
  - **Grab and switch:** the first grab gives the flashlight (`VCPlayerState.HasFlashlight`) and switches it on. The trigger toggles it with a click.
  - **Battery:** drains in 240 s. Below 20% it flickers, with dropouts that get more frequent as it runs down. At 0% it only clicks.
  - **Reload:** while holding it, A or X swaps in a battery from the inventory (snap sound and buzz). With no battery it gives a soft click.
  - **Holster:** let go and after 1.2 s it returns to a hip holster (`VC_FlashlightHolster` under the XR Origin, kept at the right hip by the script). It can't be lost, and it stays lit if it was on, lighting the path ahead.
- **Pickups (`Player/VCPickup.cs`):** reusable for ammo, flares and medkits later. A pickup bobs and turns over a warm glow pool, and grabbing it adds the item. Each has an id. Collected ids are saved, so a pickup stays gone after resuming.
- **Builder:** `Editor/VecnaCurseFlashlightBuilder.cs`, menu "Run Milestone 18 Flashlight Setup".
  - The flashlight lies on a dented trash can at (1.7, 0, 3.2), beside the owner's BMX dropped on its side, near the start.
  - Four AA battery pickups (shown 2.2× real size) at z 16, 52, 88 and 116.
  - Ring 1's objective is now "Grab the flashlight by the bike, then walk down the street."
- **Saving:** `VCPlayerState.Save/Load` stores curse, power, flashlight, charge and items. `VCCheckpoints` saves it at each ring (`VC_Ch{n}_State`) and loads it when resuming.
- **Watch:** a LIGHT charge bar (amber) shows once the flashlight is found. The hologram is now 400 × 320.
- **Rendering change (project-wide):**
  - `Mobile_RPAsset` had additional lights disabled, so no spot or point light could render. It is now per-pixel, at most 2 per object, with no additional-light shadows.
  - `Mobile_Renderer` was switched from Forward+ to Forward. Forward+ drew stepped tile artifacts at the spot's edge, and Forward is the lighter path on Quest.
  - The other build scenes only have a directional light, so they look the same.
- **Checked in Play Mode:**
  - A grab gives and lights the flashlight.
  - A battery pickup adds 1 battery and removes itself.
  - At 10% charge, reload brought it back to 100% and used the battery.
  - On release it went to the holster, 0.22 m right and 0.65 m below the head.
  - Reaching a ring saved `flashlight=1;charge=97;…;got.ch1_battery4=1`. Replaying resumed with the flashlight in the holster at 97% and that battery gone.
  - A screenshot shows the beam on the road.
  - Test keys cleared, no errors.
- **Not tested:** the headset (grip feel, beam brightness on Quest, holster position, frame rate with the spot light).

### Normal-night fixes (Session 27, owner's list)
- **Night sky:** Hawkins before the gate is now an ordinary night.
  - `Editor/VecnaCurseNormalNightBuilder.cs` (menu "Run Normal Night Fixes") generates `Textures/VC_Sky_NormalNight.png`: a 2048 × 1024 lat-long image with a deep blue gradient, about 3,000 stars and a haloed moon over the Creel House end of the street.
  - Material `VC_Sky_NormalNight` uses Skybox/Panoramic. The first mapping guess was 180° off and was fixed after a screenshot.
  - The `VC_Atmosphere_Hawkins` zone now uses that sky, with blue moonlight (key 0.45, aimed from the moon), blue-black fog from 18 to 150 m and no ash. Its `Apply()` also writes the scene's starting RenderSettings, which the welcome treats as "night".
  - The Upside Down and Mindscape zones are unchanged.
- **Flags:** the porch flags are single planes in the house mesh, so the houses facing +X culled them. `VC_Hawkins_House` is now double-sided (`_Cull` 0). Checked: the flag shows on a left-side house.
- **Cars:** the abandoned Hudson moved to the Upside Down beside its road at (-6.5, 0, -668). The two old cars are now parked straight at the kerb (x ±3.1). This is in `PlaceCars`, so the Milestone 5 dressing build keeps it.
- **Removed from the road:** the CRT TV and cassette player (story props) and both bicycles. Their calls in the dressing builder are now commented out. The trash can and BMX from Milestone 18 are gone too.
- **Flashlight in the Creel House:**
  - It now lies where the interior prop flashlight was, at (402.6, 0.76, 7). The prop is hidden.
  - A `VCObjectiveZone` covering the interior sets "Find the flashlight. It is too dark to search the house without one." when the player enters without it.
  - Picking it up sets "Search the Creel House. Find out what happened in 1959." (`VCFlashlight.objectiveAfterPickup`).
  - Ring 1's objective is back to "Walk down the street. Something is wrong in Hawkins." The batteries stay on the street.
- **Case file text:** every label now wraps inside narrower boxes (680 of 800) and auto-shrinks to 55% if long, so nothing runs off the paper. The close hint moved left, clear of the stamp.
  - A scroll view was not used: the trigger closes the file and the sticks move and turn the player, so there is no free input to scroll with.
- **Checked in Play Mode:**
  - Screenshots of the starry sky with the moon over the street.
  - The left-house flag.
  - The case file inside its paper.
  - Entering the interior set the find-flashlight objective, and grabbing the flashlight switched it.
  - Bikes and story props are gone, and the Hudson is in the Upside Down.
  - Test keys cleared.

- **Rings wait for the case file:** on a new game no checkpoint ring shows until the player closes the opening case file with the trigger. The first ring then fades in over about 1 s. This matches the street lights waiting for night. On a resumed game the briefing is skipped, so the next ring shows at once (`VCCheckpoints.waitingForBriefing`, which listens to `VCBriefing.CaseFileClosed`). Checked in Play Mode: there were no rings at start, ring 1 showed after close, and on resume ring 2 showed at once.

- **Yellow collectable markers:** every collectable now has a small yellow version of the checkpoint marker: a spinning ring on the ground, a 3.2 m light column and a ground glow. The pulse matches the blue checkpoint rings.
  - Runtime: `Core/VCCollectableMarker.cs`. `Collect()` flashes white, spins fast and fades out in about 0.6 s, then destroys the marker. `HideNow()` is used when the item was collected in an earlier session.
  - Builder helper: `VecnaCurseCheckpointBuilder.AddCollectableMarker(parent, groundPoint, radius = 0.4)`. Every later pickup (ammo, flares, tapes, keys, medkits, memory photos) should call it and set the `marker` field on `VCPickup`.
  - The ring and column meshes are saved once per size per editor session. Saving them again replaced the asset and blanked earlier markers.
  - Used now on the 4 batteries (marker under each pickup) and the Creel House flashlight (radius 0.45, linked via `VCFlashlight.marker`). The old dim glow pools were replaced.
  - Checked in Play Mode at night: the yellow ring and column are visible down the street. Grabbing battery 1 removed its marker, and grabbing the flashlight removed its marker. The other markers stayed.

- **Collectables wait for the case file too:** on a new game the batteries and every yellow marker stay hidden until the opening case file is closed. Then the markers fade in with the first ring. This uses the static `VCCheckpoints.WaitingForBriefing`, which `VCCollectableMarker` (an `appear` fade) and `VCPickup` (which toggles its `Visual`) read. Resumed games show them at once. Checked in Play Mode: at start all 5 markers were at 0 and the 4 battery visuals were off; after close the markers were at 1 and the visuals were on.

### Act 2 milestone A: Creel House search (Session 27)
- **Street:** the two parked rusty cars were removed. Only the Upside Down Hudson remains (`PlaceCars`).
- **Owner furniture:** reduced and split in Blender. The script is at `/private/tmp/.../scratchpad/furn.py`; its steps are recorded here because the scratchpad is temporary. Output: `Models/Furniture/VC_*.fbx`. The sources moved out of `Resources` to `Models/Furniture/Source/`.

| Model | Before | After | Moving parts |
|---|---|---|---|
| Cupboard (glass hutch) | 49.6k tris | 10.0k | 4 glazed upper doors |
| Antique dresser | 17.6k (drawers and doors modelled open) | 3.9k (closed in Blender) | 5 drawers, 2 side doors |
| Grandfather clock | 8.6k (one mesh) | 8.6k | split into hour hand, minute hand (pivot at dial centre) and trunk door (hinge pivot); hood glass panes removed |
| Wardrobe | 1.8k (one mesh) | 1.8k | none; its doors are part of the body |

- **Placement:** done by `Editor/VecnaCurseAct2Builder.cs`, menu "Run Act 2 Creel House Setup" (renamed when milestone B was added), run after the Milestone 10 interior build and Milestone 18.
  - Clock: foyer (402.6, 0, 1.8), replacing the old prop.
  - Cupboard: dining-room back wall, replacing the sideboard.
  - Dresser: clock room against the hall wall, replacing the sideboard.
  - Wardrobe: bedroom, replacing the kit wardrobe.
  - The interior builder no longer places those four, and leaves the basement doorway (1, 9) without a kit leaf.
- **Open by hand:** `Player/VCOpenable.cs`. Grab (grip) and pull: a hinge follows the hand around its axis, a drawer slides along it, and it stays where released.
  - A locked one rattles with a sound and haptic.
  - It raises `FirstOpened` and `AnyFirstOpened` at 50% open, for scares and contents in milestone B.
  - The builder adds a hinge pivot on the outer edge and picks the outward swing direction.
- **Materials:** in `Materials/Furniture/`.
  - The cupboard's glazed-door material combines base colour with its opacity map (`Models/Furniture/Textures/VC_Cupboard_GlassDoor.png`), so the panes are see-through and the frames solid.
  - The pale wood is tinted walnut.
- **Hidden batteries:** two, in dresser drawers 3 and 4, made with `VecnaCurseFlashlightBuilder.MakeBattery`. They ride with the drawer and have a small yellow ring with no light column, so they don't give the search away.
- **Clock trunk door:** locked (rattles) until the milestone B clock puzzle.
- **Locked basement door:** `Core/VCLockedDoor.cs` on `VC_Act2/VC_LockedBasementDoor`.
  - A wood leaf in the house's wood material, with a brass knob and keyhole.
  - Red light leaks from all four gaps (glowing edges plus soft shafts into the hall), with a red floor glow and a red point light. It throbs in a heartbeat rhythm and gets stronger as the player approaches, with a low drone.
  - Grabbing it while locked rattles it, buzzes the controller, shows a "LOCKED" note ("Something is keeping time behind this door. Find the key.") and sets the objective "The basement door is locked. Search the house for the key."
  - `VC_Portal_BasementDown` is off until `Unlock()`, which swings the door open and switches the portal on.
- **Checked in Play Mode:**
  - Screenshots of the red-leaking door, the clock, the cupboard and the dresser.
  - A simulated hand pull opened drawer 3 by 0.30 m and swung dresser door L and cupboard door OL outward.
  - Trying the door set the objective, and `Unlock()` switched the portal on and swung the door open.
  - Test keys cleared.
- **Not yet:** the key, the clock puzzle (hands, photo clue), memory photos 1 and 2, decoy items and scares inside furniture (milestone B). Nothing has been tested in the headset.

### Act 2 milestone B: memories, clock puzzle, keys (Session 27)
- **Rebuild order after interior changes:** Milestone 10 rooms, then 15 checkpoints, then 17b briefing, then 18 flashlight, then "Run Act 2 Creel House Setup" (milestones A and B).
- **Memory photos:** `Player/VCMemoryPhoto.cs`, using the owner's three images from `Assets/sprites/`. Each is framed, about 24 × 17 cm.
  - Pick it up and hold it close to the eyes with the picture facing you (within 0.5 m, for 0.4 s). The view flashes red through `Core/VCMemoryFlash.cs`, which reuses the damage vignette quad, with a drone. A "MEMORY n / 3" note tells the story, and it can set the objective.
  - When let go, the photo returns to its place. Seen photos are saved as `memory.n`.
  - **Photo 1** (family): hanging on the hall's west wall.
  - **Photo 2** (son and clock): face up in the dresser's top-left drawer and rides with it. Its back reads "7:15 / he says the clock talks to him at quarter past seven / Mother". It sets "Set the grandfather clock to the time written on the back of the photo."
  - **Photo 3** (police): on the basement table. It sets "Something is ticking behind the basement walls. Find where it comes from.", which leads into Act 3.
- **Clock puzzle:** `Core/VCClockPuzzle.cs`.
  - Grab the hour or minute hand (enlarged grab boxes) and move the controller around the dial; the hand follows, with ticks and haptics. It starts at 3:40.
  - At 7:15 (hour within 16°, minute within 12°) the hands snap and lock. A generated three-strike bong plays (`Audio/VC_ClockChime.wav`) along with a light red flash. The trunk door unlocks and swings open after 1.2 s, and the objective becomes "Take the key from inside the clock."
  - **Hint:** 3 minutes after photo 2 with no answer, a soft chime plays and a HINT note appears.
  - **Saving:** stored as `clock.solved`; on resume the hands are set and the trunk is open.
  - The hand rotation direction was fixed after a screenshot showed the first version mirrored.
- **Keys:** procedural brass and iron keys (`VCPickup`, now with optional `note`, `noteTag`, `objective` and `animate`), each with a small yellow ring and no column.
  - **Real key** (`key.basement`): hangs inside the clock trunk. It sets "Unlock the basement door in the hall."
  - **Decoy** (`key.old`): behind the cupboard's outer-left glass door.
  - The watch's KEY count now adds up every `key.*` item.
- **Locked door with keys:**
  - With `key.basement`: "UNLOCKED – The key turns. The ticking stops." The key is used up, the door swings open, the portal switches on, and the objective becomes "Go down into the basement."
  - With only `key.old`: "WRONG KEY – The old iron key doesn't fit this lock."
  - **Saving:** stored as `door.basement`; resume reopens it.
- **Scares:** `Core/VCScare.cs`.
  - Opening photo 2's drawer makes the grandfather clock chime across the house, with a faint red flash.
  - Opening the cupboard's centre-right door plays a crackle and the note "Something moved behind the glass."
- **Checkpoint 4:** in the basement at (414.5, -4, 13), just past the stair arrival. Reaching it shows "The basement. The air is cold, and something behind these walls is keeping time." The next objective is "Search the basement."
- **Checked in Play Mode** (resumed at ring 3):
  - Photo 1's memory fired (`memory.1`, flash) and the photo returned to the wall.
  - The clock was not solved with only the minute hand set, and was solved with both. The trunk opened and the key showed inside (screenshot). The dial read 3:40 at start after the direction fix (screenshot).
  - The old key was taken and the door stayed locked. The real key was taken and the door unlocked, with the objective updated.
  - Walking into the doorway teleported the player to the basement and reached ring 4 (saved checkpoint 4).
  - Photo 2 is visible in the opened drawer, and photo 3 is on the basement table (screenshots).
  - No errors. Test keys cleared.
- **Not tested:** grabbing and turning the hands with real controllers, reading photo 2's back in the headset, how the chime sounds, the 3-minute hint (logic only), and Quest performance.

### Act 2 headset fixes (Session 27, owner test)
- **Cupboard doors came loose:** the four glass doors were hinged at the cupboard's own origin, not their outer edges, because the builder passed `hingeAtPivot = true`. Each now hinges on its outer edge. Checked: the pivots sit at the door edges, and the outer-left door opened 68% by a simulated hand pull with no gap (screenshot).
- **Hidden items' rings showed through closed furniture:** `VCCollectableMarker.revealWith` (a `VCOpenable`) keeps a marker hidden until its drawer, door or case is at least 25% open. It is used by the two drawer batteries, the clock key and the cupboard's old key.
  - The clock key's ring now lies on the trunk floor.
  - The old key's ring sits just under the key, not below the cupboard.
  - Checked: closed-container markers read 0 and the opened cupboard's key marker read 1.
- **Clock door "not opening":** it is meant to stay locked until the 7:15 puzzle. Trying it now shows "LOCKED – The clock's case is locked tight. Something about the clock itself must open it." (`VCOpenable.lockedNote`).
- **Dresser:** moved under the big round wall clock on the clock room's back wall, at (404, 0, 15.52), facing into the room.
  - It looked white because its only texture is a black-and-white mask (no colour map). It now uses the cupboard's wood map and normal, tinted walnut. Checked in a screenshot.

### Act 2 headset fixes, round 2, plus ambience (Session 27)
- **Memory panel** (`UI/VCMemoryPanel.cs`, built by the new menu "Run Act 2 Ambience Setup" in `Editor/VecnaCurseAmbienceBuilder.cs`).
  - Grabbing a memory photo now pops up a panel 0.8 m in front of the player: the photo shown large (unlit copy `VC_MemoryPanelPhotoN`), "MEMORY n / 3" and the story.
  - For photo 2 the panel also shows "Written on the back: 7:15 ...", so the clue reads without turning the photo.
  - The panel follows the view lazily and closes about 4 s after the photo is let go.
  - The memory now fires on grab; the earlier hold-it-close-to-your-eyes check was too strict in the headset.
  - TextMeshPro resets its position when added, so each text sits under a placed `_Holder`.
- **Photo 2 couldn't be picked up:** the drawer's grab box covered the whole drawer, so the drawer took the grab. Drawer grab boxes are now only the 6 cm front panel, which fixes all dresser drawers.
- **Clock door alignment:** the trunk door was hinged at the FBX origin. It now hinges on its outer vertical edge, like the cupboard doors. Checked in a screenshot.
- **Ambience** (`Core/VCAmbience.cs`, under `VC_Ambience`):
  - **Street:** a synthesised 20 s seamless loop of night crickets and soft wind (`Audio/VC_Amb_NightCrickets.wav`).
  - **Inside the Creel House** (world box centre (407.5, -0.5, 9), size (40, 10, 22)): the intro drone, plus creaks, knocks, whispers and snaps from random spots behind or beside the player every 14–32 s.
  - **After a memory photo's first grab:** 40 s of extra tension. The drone doubles, one-shots come three times as often, and the owner's `Assets/Audio/Heart Beat.mp3` loops.
  - **Upside Down and Mindscape:** the owner's `Assets/Audio/vecna_s_theme (1).mp3`.
  - Beds crossfade at 0.35 volume per second.
- **Shadow runner** (`Core/VCShadowRunner.cs`):
  - **What it is:** a dark silhouette card (generated `Textures/VC_ShadowFigure.png`) that dashes sideways 2.6 m behind the player with a synthesised whoosh.
  - **When:** every 60–120 s in the house, and 8 s after a memory photo's first grab (4 s for photo 3).
  - **Where it can run:** walls limit its path (raycasts). It stands at the rig's floor height and has no collider.
  - **Checked:** in a screenshot it reads as a dark figure against the windows.
- **Checked in Play Mode:**
  - The photo 2 grab set `memory.2` and opened the panel with its back text.
  - The photo 1 panel layout looked right (screenshot).
  - The clock door opened on its edge with the key visible.
  - The shadow runner triggered behind the player.
  - In the house the beds read night 0.05, house 0.6 (scared) and heartbeat 0.7.
  - No errors.
- **Not tested:** how everything sounds in the headset, the night bed outside, the Upside Down music, and grabbing photo 2 with a real hand.

### Real basement stairs and the owner's night sound (Session 28)
- **Basement stairs replace the black-screen teleport:**
  - The hall's basement doorway now opens onto a stairwell, not a portal (`BuildStairwell` in `VecnaCurseCreelInteriorBuilder`). It is 1.2 m wide, centred on local z 9.
  - Layout: a top landing from x 1 to 2, then 20 steps (0.3 m × 0.2 m) down to the basement level at x 8. The steps sit on a hidden 34° walk ramp, under the CharacterController's 45° limit.
  - Plaster and stone side walls, a sloped ceiling, a handrail and one dim bare bulb with a point light.
  - New room `StairBottom` (8..12, 8..14 at y -4, basement theme) joins the stairs to the basement through the old (12, 13) door.
  - `VC_Portal_BasementDown`, `VC_Portal_BasementUp` and their arrival markers are removed. `StairDoors` keeps both stair doorways open, with no closed-door box and no black void card.
  - The locked door now has a `Blocker` collider in the doorway, switched off by `VCLockedDoor.Unlock()`. Before, the wall's closed-door box did this job.
- **Night sound:** the street bed now plays the owner's `Assets/Audio/Night_Sound.wav`, streamed as Vorbis.
  - It fades in as the opening day sky turns to night: `VCChapterWelcome.Day` goes from 1 (day) to 0 (night) and is 0 in scenes without the welcome.
  - The synthesised cricket loop is no longer used.
- **Rebuild order:** Milestone 10 rooms, then 15 checkpoints, then 17b briefing, then 18 flashlight, then Act 2 Creel House, then Act 2 Ambience.
- **Unlock fix found in testing:** the door's grab box filled the doorway after unlocking. `Unlock()` now disables the door's own colliders.
- **Checked in Play Mode** (CharacterController moves, resumed at ring 3):
  - The locked door stopped the player at x 400.66.
  - After unlocking, the player walked from the hall down the stairs (y 0 to -4 by x 408.7), north across the landing and east into the basement, and reached checkpoint 4 (saved).
  - Screenshots looking down from the hall and up from the foot of the stairs.
  - New game: the night bed was at volume 0 at t 1 s in daylight and 0.45 by t 27 s once the sky had turned to night.
  - No errors.
- **Not tested:** walking it in the headset with the thumbstick, and how the stair light and night sound feel there.

- **Clock door see-through when open (Session 28):**
  - **Cause:** the owner's trunk door is a single-sided panel, so once it swung open its back was culled and it looked transparent.
  - **Fix:** `VecnaCurseAct2Builder.TwoSided` saves `Models/Furniture/VC_ClockDoorTwoSided.asset`, a copy of the door mesh with every face duplicated, reversed and its normals flipped, so the back renders as lit wood with the same texture.
  - A double-sided material was tried first and rejected: its back face lit pale grey.
  - **Checked:** a Play Mode screenshot after solving the clock shows the open door's back as solid wood.

### Stuck-player hints (Session 28)
- **`Core/VCHints.cs`:** each search or puzzle objective has up to three hints, from a nudge to nearly the answer.
  - **When:** every 5 minutes without progress, the next hint appears.
  - **Progress** means a new item, a drawer or door opened for the first time, or a new objective; it restarts the 5 minutes.
  - **A new step** (a different objective, or the item that ends the step) restarts from hint 1.
- **Showing a hint:**
  - It appears under the objective on the watch in amber ("HINT: …"). The objective text can now shrink to size 12 to make room.
  - The watch beeps and buzzes, and "HINT / CHECK WATCH" floats over the wrist.
  - The first time the watch is raised after a new hint, a readable "HINT n / 3" note also shows (`VCBriefing.ShowLead`).
  - The last hint also switches on a yellow floor beacon (a collectable-style marker with a column) at the thing to find.
- **When hints wait:** objectives with no entry (fights, chases) get no hints. `VCHints.Suppressed` pauses them, and so does the briefing.
- **The clock puzzle's own 3-minute hint is removed**, since `VCHints` now covers it.
- **Builder:** `Editor/VecnaCurseHintsBuilder.cs`, menu "Run Chapter 1 Hints Setup" (run after Act 2). It has 10 entries:
  - The street rings (walk, walkie, porch), and going inside.
  - The flashlight (beacon).
  - Photo 1, then photo 2, keyed on `memory.1` and `memory.2` (beacons at the hall photo and the dresser).
  - Setting the clock (beacon at the clock) and taking the key (beacon).
  - Unlocking the door (beacon), going down, and searching the basement (beacon at photo 3).
  - **Add an entry for every new search or puzzle objective.**
- **Checked in Play Mode:**
  - Three forced hints on "Search the Creel House" came in order, and the photo 1 beacon switched on with the third.
  - Getting `memory.1` cleared the hint, switched the beacon off and moved to the photo 2 hints.
  - In the house, the flashlight hint showed and raising the watch opened the "HINT 1 / 3" note (screenshot).
  - No errors.
- **Not tested:** the real 5-minute timing in the headset, and how readable the hint line is on the watch.

### Milestone 19: nail bat physics melee (Session 28)
- **`Core/VCDamageable.cs`:** the shared health component for anything weapons can hurt: `TakeHit(damage, point, direction)` and the `Damaged` and `Died` events. Demodogs and the Demogorgon will use it.
- **`Player/VCNailBat.cs`:**
  - **Grip:** the owner's bat (3k triangles) is grabbed by the handle (attach point 10 cm from the knob).
  - **Hits:** a trigger capsule on the barrel finds `VCDamageable` targets.
  - **Damage** depends on the barrel tip's speed: none below 1.8 m/s, then 8 to 40 between 1.8 and 7 m/s. Each target can be hit at most every 0.4 s.
  - Loose rigidbodies get pushed. Hitting walls plays a dull thud with a buzz but does no damage.
  - **Feedback:** hit sound pitch-varied, splinters, controller buzz scaled by swing speed, and a whoosh on fast swings.
  - **Back slot:** let go and after 0.6 s it hangs over the right shoulder (`VC_BatBackSlot` under the XR Origin, handle about 25 cm below the eyes, behind the shoulder). Reach over to draw it.
  - Its colliders ignore the player's CharacterController.
  - Saved as `weapon.bat`: after a resume it starts on the back.
  - The first grab shows a "NAIL BAT" how-to note.
- **`Core/VCBreakable.cs`:** wooden crates.
  - Each hit shakes the crate, cracks and splinters it.
  - Once its health runs out, the crate hides, 8 loose planks fly from the blow and shrink away after 5–7 s, and the hidden `Contents` appear. Saved as `broken.<id>`.
- **Builder:** `Editor/VecnaCurseBatBuilder.cs`, menu "Run Milestone 19 Nail Bat Setup" (run after Act 2).
  - The bat leans on the west wall of the stair-bottom landing at (408.3, -4, 12.4), with a yellow marker.
  - 3 slatted crates (45 health: two strong swings) stand in free basement corners. Crate 1 hides a battery.
  - Synthesised sounds: `VC_Bat_Hit`, `VC_Bat_Thud`, `VC_Wood_Crack` and `VC_Wood_Break`.
- **Checked in Play Mode:**
  - The grab added `weapon.bat`.
  - A 6 m/s hit took a crate from 45 to 11, a 1 m/s tap did nothing, and a 7.5 m/s hit broke it. The battery and its ring appeared and `broken.ch1_crate1` was saved.
  - On release the bat moved to the back slot.
  - Standing with the bat on the back caused no drift.
  - Screenshots of the bat, the crates and the broken crate.
  - No errors.
- **Not tested:** real swings in the headset (the feel, the damage thresholds and the hit trigger at speed), and reaching the back slot.
- **Next milestone:** 20, the slingshot.

### Milestone 20: slingshot (Session 28)
- **`Player/VCSlingshot.cs`:** two-handed slingshot.
  - Hold it by the handle in one hand. Grab the pouch between the fork tips with the other hand and pull back (up to 0.5 m).
  - A live band (LineRenderer) runs from each tip to the pouch. A pebble sits in the pouch while there is ammo. The pulling hand buzzes harder the further it pulls.
  - Let go of the pouch: a pebble flies forward at up to 30 m/s, scaled by the pull. Pulls under 12% do nothing. Each shot uses one `pebble` item.
  - The pouch can only be grabbed while the slingshot is held.
  - Let go of the slingshot and after 0.6 s it hangs on the left hip (`VC_SlingHipSlot` under the XR Origin).
  - Its colliders ignore the player's CharacterController.
  - Saved as `weapon.slingshot`. The first grab gives 10 pebbles and shows a "SLINGSHOT" how-to note.
  - The model's loose rubber and seat meshes are removed; the live band replaces them.
- **`Player/VCPebble.cs`:** on first impact does 5–12 damage to any `VCDamageable`, clacks, and calls `VCNoise.Make`. It is removed after 6 s.
- **`Core/VCNoise.cs`:** a static noise event (position, loudness in metres). The demodog and Demogorgon AI (milestones 26–27) will listen to it, so pebbles can lure enemies away.
- **Watch:** a `PEBL` count appears in the item rows once the slingshot is found (four items per row, tighter spacing so it fits).
- **Builder:** `Editor/VecnaCurseSlingshotBuilder.cs`, menu "Run Milestone 20 Slingshot Setup" (run after Act 2).
  - The slingshot lies on the son's bed (396.3, 0.65, 14.3), with a yellow ring on the floor at the foot of the bed.
  - Pebble pouches (+5 each): one on the bedroom nightstand, one on the basement shelf.
  - Three glass bottles on the basement table, which break in one hit (`VCBreakable`, saved).
  - Pebble prefab `Prefabs/Chapter1/VC_Pebble.prefab`. Synthesised sounds `VC_Sling_Snap` and `VC_Pebble_Clack`.
  - Items are placed on the visible mesh surface, because furniture collision boxes are taller than the furniture.
- **Checked in Play Mode:**
  - The grab added the slingshot and 10 pebbles.
  - Pulling the pouch 0.45 m gave pull 0.90, and the band stretched (screenshot).
  - On release the pebble flew at 27 m/s and pebbles went from 10 to 9.
  - The pebble broke bottle 1 and raised one noise event.
  - On release the slingshot moved to the hip slot.
  - The pouch pickup gave +5 pebbles, and the watch shows `PEBL 14` within the box width.
  - No errors.
- **Not tested:**
  - Aiming and pulling in the headset.
  - Hip reach.
  - The resume-to-hip path.
  - Pebble damage on enemies (there are no enemies yet).
- **Next milestone:** 21, flares.

### Milestone 21: road flares (Session 28)
- **Flare belt (`Player/VCFlareBelt.cs`):**
  - `VC_FlareBelt` sits under the XR Origin, on the left of the chest. It follows the head's facing.
  - While the player has a `flare`, a flare model shows strapped there.
  - Grabbing it uses one flare and puts a live flare in that hand. The hand's selection is swapped one frame later.
  - With no flares the strapped flare is hidden and the belt can't be grabbed.
- **Live flare (`Player/VCFlare.cs`, prefab `Prefabs/Chapter1/VC_FlareLive.prefab`):**
  - **Lighting:** pull the cap off with the other hand (the cap is its own `XRSimpleInteractable` and drops away), or squeeze the trigger.
  - **Burning:** a red point light (range 8 m) flickering on Perlin noise, sparks, smoke, an ignite sound and a looping hiss.
  - It burns for 30 s and fades over the last 5 s. A spent flare is removed after 20 s.
  - **Throwing:** let go to throw (`throwOnDetach`, scale 1.4).
  - **Unlit release:** letting go of an unlit flare puts it back on the belt (refunds the item).
  - **Noise:** lighting calls `VCNoise.Make` with loudness 12.
- **`Core/VCFireZone.cs`:**
  - A static list of burning zones with a 3 m radius. `VCFireZone.Near(point, out zone)` finds the zone covering a point.
  - Enabled only while the flare burns.
  - The monster AI (milestones 26–27) will keep out of it, and vines (milestone 28) will burn in it.
- **`Player/VCSingleHolder.cs`:** an `IXRSelectFilter` that stops the second hand from snatching a held item. Added to the flare and the slingshot, so the second hand can reach the cap or pouch.
- **Fix to milestone 20:**
  - The hands' near casters ignore trigger colliders (`QueryTriggerInteraction.Ignore`), so the slingshot pouch, which was a trigger, could not be grabbed in the headset.
  - The pouch and the flare cap now use solid colliders.
- **Builder:** `Editor/VecnaCurseFlareBuilder.cs`, menu "Run Milestone 21 Flares Setup" (run after the milestone 20 setup).
  - Two flare boxes (+2 each, with yellow rings): one on the dining room table (405.9, 0.8, 4.9), one on the basement shelf (412.45, -2.04, 16).
  - Synthesised `VC_Flare_Hiss` (a loop with cross-faded ends) and `VC_Flare_Ignite`.
  - Soft particle texture `Textures/VC_SoftDot.png`.
  - `VecnaCurseSlingshotBuilder.TopAt` (mesh-surface placement) is now shared.
- **Checked in Play Mode:**
  - The box pickup gave 2 flares.
  - Drawing from the belt put a flare in the right hand and the count dropped to 1.
  - The left hand could not steal the held flare.
  - Grabbing the cap lit it: light 3.7, hiss playing, 27 sparks, the cap dropped. The fire zone covered 2 m away but not 4 m (screenshot of the red-lit basement).
  - Released lit, it stayed lit on the floor, faded, then burned out: light off, no zones.
  - An unlit release refunded the flare (0 to 1) and removed the object.
  - The trigger lights it.
  - With no flares the belt is hidden and its collider disabled.
  - No errors.
- **Not tested:**
  - Real throws and reaching the belt in the headset.
  - Whether the belt causes accidental grabs near the chest.
  - Fire-zone reactions (no enemies yet).
- **Next milestone:** 22, the revolver.

### Milestone 22: Nagant revolver with gate loading (Session 28)
- **`Player/VCRevolver.cs`:** a seven-chamber 1895 Nagant.
  - **Firing (trigger):**
    - The hammer and trigger move and the cylinder turns one chamber.
    - Muzzle flash (two crossed quads plus a 50 ms point light), synthesised bang, a full-strength controller buzz, and a visual kick on the model.
    - Hitscan to 60 m (triggers ignored) does 50 damage to `VCDamageable` and pushes rigidbodies.
    - Impact dust, and a bullet-hole decal on static surfaces (removed after 30 s).
    - `VCNoise.Make` with loudness 30.
  - **Dry fire:** with an empty cylinder or the gate open, the trigger only clicks.
  - **Loading gate:** the secondary button on the holding hand (B or Y) opens and closes the side gate. Opening drops the spent cases (`VC_SpentCase` prefab).
  - **Loading:** while the gate is open, a held `VCRound` within 6 cm of the gate is loaded. That adds one to the loaded count, turns the cylinder and clicks.
  - Loaded rounds are saved as the item `revolver.loaded`.
  - **First grab:** adds `weapon.revolver` and 4 loaded rounds, and shows a "REVOLVER" how-to note.
  - **Holster:** let go and after 0.6 s it hangs on the right of the chest, barrel down (`VC_RevolverHolster`).
- **`Player/VCRound.cs`:** a grabbable round. Releasing it anywhere except the gate refunds it to `ammo`.
- **`Player/VCItemPouch.cs`:** a generic body pouch that hands out one item per grab.
  - Used as `VC_AmmoPouch` at the belt, left of the belly (offset -0.1, -0.6, 0.16).
  - It shows only once the revolver is found, and can only be grabbed while there is spare `ammo`.
- **Builder:** `Editor/VecnaCurseRevolverBuilder.cs`, menu "Run Milestone 22 Revolver Setup" (run after milestone 21).
  - The model is scaled 1.85× to real size.
  - Pivots for the moving parts: the cylinder at its centre, the hammer at its base, the trigger at its top, and the gate flap at its lower edge.
  - The muzzle point comes from the barrel-front vertices and the grip attach point from the lower body vertices.
  - The model's texture turned out to be a light grey detail mask, so the material is tinted dark blued steel (metallic 0.75). The 4096 px texture is capped at 1024 for Quest.
  - **Placement for now:** the gun lies on the basement table with a flat yellow ring, plus two ammo boxes (+7 each): one on the table, one on the basement shelf. **Move the gun to Act 3 when milestone 32 is built.**
  - Synthesised sounds: `VC_Revolver_Bang`, `_Dry`, `_Gate` and `_Load`.
- **Checked in Play Mode:**
  - The grab gave 4 loaded rounds and the ring was removed.
  - One shot from 0.75 m hit and broke bottle 3. Loaded went from 4 to 3 and the noise event had loudness 30. Muzzle-flash light seen in a screenshot.
  - The gate opened and dropped 1 spent case. With the gate open, the trigger dry-fired.
  - The pouch handed a round to the left hand (ammo 7 to 6). Moved to the gate, the round loaded (loaded 3 to 4) and was removed with no refund.
  - The gate closed. On release the gun went to the chest holster (0.16, -0.42, 0.10 from the head).
  - The watch showed AMMO 06.
  - No errors.
- **Not tested:**
  - The B and Y buttons on a real controller.
  - The grip angle in the hand: the attach rotation is identity and may need a pitch offset after headset testing.
  - Aiming feel, recoil and loudness in the headset.
- **Next milestone:** 23, the curse meter.

### Creel House recording (Session 28)
- `VCAmbience` has a new bed, `houseRecording`: the owner's `Assets/Audio/Creel_house_sound.mp3` plays inside the house at 0.5 volume (×1.4 during a scare), under the synthesised drone and the one-shot creaks, knocks and whispers. It fades out outside.
- The Ambience builder now streams both owner recordings (night and Creel House) as Vorbis q 0.6 through a shared `Stream()` helper.
- **Checked in Play Mode:**
  - Inside: HouseRecording at volume 0.50, Streaming, playing.
  - On the street: 0.00.

### Milestone 23: curse meter and visions (Session 28)
- **`Core/VCCurse.cs` (`VC_Curse`):** drives `VCPlayerState.Curse`.
  - **Switching on:** it switches on once the player holds `memory.3` (memory photo 3 in the basement: "the curse marks you"). That saves `curse.active`, shows a "CURSED" lead note and flashes "CURSE AWAKE" on the watch.
  - **Rates:**
    - Dark: +0.6/s, about 2.8 minutes from empty to full.
    - Cursed: +1.2/s, inside the Upside Down realm or a `VCCurseZone`.
    - Lit: −0.1/s. Lit means the flashlight is on, a burning flare (`VCFireZone`) is close, or the player is within half the range of a scene point or spot light. Lights on the rig, collectable markers and checkpoint rings don't count; the lamp list is rescanned every 3 s.
    - Paused while a briefing is pending.
  - Changes are written in half-point steps, so the watch doesn't redraw every frame.
  - **Stages:**
    - 25%, headache: a dark red vignette pulse, a synthesised double thump and a light buzz, every 15–25 s.
    - 50%, visions: a constant faint red edge, red flashes with a thump or whisper, and a 40% chance of the shadow runner, every 12–20 s.
    - 75%, Vecna's clock: a stronger red edge, a three-strike detuned bell chime, and a 50% chance of the shadow runner, every 10–16 s.
    - On reaching a new stage the watch tag flashes the percentage.
  - **100%, levitation:**
    - Locomotion providers, the body transformer and the CharacterController are paused.
    - The rig rises 0.6 m over 1.5 s, hangs for 3.5 s with the view nearly red and a roar, then drops.
    - Then: −35 health (the normal death and checkpoint restart if health runs out), curse set to 60, and everything restored.
  - **Respawn:** after a death, the curse is capped at 30.
- **`Core/VCCurseZone.cs`:** world-box cursed places. There are three: the memory room, the basement vines and the bedroom vines.
- **Watch:** the CURSE row is hidden until the curse is active.
- **Vignette:** `VC_CurseVignette`, a quad on the camera at 6.5 cm (just behind the damage vignette) using a copy of the damage vignette material in dark red (`Materials/VC_CurseVignette.mat`). Its alpha is set through a property block.
- **Builder:** `Editor/VecnaCurseCurseBuilder.cs`, menu "Run Milestone 23 Curse Meter Setup" (run after milestone 17c and the ambience setup). Synthesised sounds: `VC_Curse_Thump`, `VC_Curse_Chime` and `VC_Curse_Roar`.
- **Checked in Play Mode:**
  - At checkpoint 4 the curse was off and the watch row hidden.
  - Adding `memory.3` activated it. In the dark it rose 0 to 2 in 3 s.
  - Near a test lamp the reason was "lit"; in the memory room it was "cursed".
  - At 26% the stage was 1 and the pulse fired.
  - At 80% the red edges showed (screenshot).
  - At 100% the rig rose 0.63 m with the CharacterController off. After the drop: lift 0, controller back on, all providers restored, health 100 to 65, curse 60 (then rising again in the memory room).
  - No errors.
- **Not tested:**
  - Comfort of the levitation and vignette in the headset.
  - Whether the real lamps in each area count as "lit" as intended.
  - Rate tuning over a real play-through.
- **Next milestone:** 24, the Walkman and cassettes (they lower the curse).

### Milestone 24: Walkman and cassettes (Session 28)
- **`Player/VCWalkman.cs`:**
  - **Controls:** the trigger plays or stops. B or Y skips to the next owned tape (and keeps playing if music was on).
  - **Music:** 2D, as if on headphones. While playing it sets `VCAmbience.Ducked`, which drops every ambience bed to 35%. The LED pulses red.
  - **Belt:** let go and after 0.6 s it clips to the front right of the belt (`VC_WalkmanBelt`, 0.12, -0.62, 0.16 from the head) and keeps playing.
  - **Battery:** uses the shared `battery` item. One battery is 90 s, tracked as `walkman.charge` (0–100) and drained one point at a time. When the charge runs out it loads the next battery on its own; with none left it stops with a click and a "NO BATTERY" watch tag.
  - **First grab:** adds `walkman`, a full charge, tape 1 (`tape.1` + `cassette`) and a "WALKMAN" how-to note.
  - **Owned tapes:** tape N is owned with `tape.N` or the pickup's `got.tapeN`.
- **Curse link (`VCCurse`):** while the Walkman plays, the rate is −2.5/s (reason "music") wherever the player is, and the curse symptoms are suppressed.
- **Music:**
  - Two original songs, composed and rendered by the builder (no outside music):
    - `VC_Tape1_HawkinsNights`: 100 bpm, Am–F–C–G, 16 bars, 38.4 s.
    - `VC_Tape2_RunningUp`: 124 bpm, Dm–Bb–F–C, driving, 20 bars, 38.7 s.
  - Each has a detuned-saw pad, a square sixteenth-note arpeggio, an eighth-note bass, and synthesised kick and snare (plus hi-hat on tape 2).
  - They end on the bar line so they loop, and are imported streamed as Vorbis.
- **Builder:** `Editor/VecnaCurseWalkmanBuilder.cs`, menu "Run Milestone 24 Walkman Setup" (run after milestone 23).
  - The Walkman stands at the west end of the basement table (414.2, -3.15, 17.05), next to memory photo 3, with a yellow ring. It was first put on the shelf, but a shelf box hid it.
  - The model's headphones are hidden; the LED gets an unlit red material.
  - Tape 2 ("RUNNING UP") is a `VCPickup` (`cassette` +1, id `tape2`) on the bedroom's right nightstand. Tape 3 is for Act 3.
  - `VecnaCurseAmbienceBuilder.Stream` is now shared.
- **Checked in Play Mode:**
  - The grab gave tape 1, 1 cassette and charge 100. The trigger played tape 1 with the ambience ducked.
  - The curse went from 50 to 39.1 in about 4.4 s (reason "music") and the charge from 100 to 96.
  - On release it clipped to the belt and kept playing. Adding tape 2 and pressing "next" switched to `VC_Tape2_RunningUp`.
  - Ducked levels: house drone 0.30 to 0.11, Creel recording 0.50 to 0.18.
  - With charge at 1 and one battery, it loaded the battery (charge 99, batteries 0). At 0 with no battery it stopped, un-ducked, and the curse reason went back to "dark".
  - No errors.
- **Not tested:**
  - How the music sounds and feels in the headset (it is procedural synth; replace it with your own tracks if you prefer: assign clips to the Walkman's `tapes` list).
  - B and Y on real controllers.
  - Reaching the belt.
- **Next milestone:** 25, the search system.

### Owner music: Walkman tape 1 and intro theme (Session 28)
- **Licence note:** both files are the owner's own additions of copyrighted songs: Kate Bush's "Running Up That Hill" and the Stranger Things theme. They are fine for private testing, but a public or store release needs a licence or replacements. Each is a single field to swap.
- **Walkman:**
  - Tape 1 is now `Assets/Audio/running_up_that_hill.mp3` ("RUNNING UP THAT HILL"), at headphone volume 0.5.
  - The synth songs move to tape 2 ("HAWKINS NIGHTS", the bedroom nightstand pickup) and tape 3 ("RUNNING UP", kept for Act 3).
  - All are streamed as Vorbis.
- **Intro story music:**
  - `VCIntroSlideshow` has a new `music` source.
  - `Assets/Audio/stranger_things.mp3` (2D, looping, streamed) fades in to 0.6 over 1.5 s the moment the story panel appears, alongside the existing drone, and fades out over 2.5 s when the story ends.
  - `VecnaCurseIntroBuilder.SetupMusic` is used by the intro build, and a new menu, "Add Intro Story Music", patches the Intro scene without rebuilding it.
- **Checked in Play Mode:**
  - In the Intro scene, `stranger_things` was playing, 2D and streamed, at 0.60 after the fade (the seen flag was restored after the test).
  - The Walkman played `running_up_that_hill` at volume 0.5, 2D.

### Milestone 25: search system (Session 28)
- **Loot kit (`Editor/VecnaCurseLoot.cs`, for every act builder):**
  - `Place(kind, parent, id, spot)` builds a battery, ammo box, flare box, pebble pouch or medkit pickup by reusing each milestone's maker (now internal).
  - `Fill(parent, container, id, spot, table, scarcity, force, ringScale)` rolls loot from the container id (`Animator.StringToHash` seed, so it is the same every build), places it riding with the container, and sets the ring's `revealWith` to the container.
  - Scarcity 0–1 halves batteries, ammo and medkits and triples empty results at 1, for the later acts.
  - `HouseTable` weights: battery 3, pebbles 2, empty 2, flares 1, medkit 1, ammo 1.
  - `SearchBox(...)` builds a reusable cardboard box: collidable walls, and a lid on a `VCOpenable` hinge along the back top edge (pivot rotated so the lid lifts by hand), with loot inside and its ring scaled to 0.6.
- **Medkits:**
  - `Player/VCMedkit.cs`: squeeze the trigger to heal +40 over 2 s, with a green glow, a "+40 HP" watch tag, a memory-flash tint, haptics and a synthesised velcro-and-tone sound. Then it is gone. Releasing an unused kit refunds it.
  - `VC_MedPouch` (a `VCItemPouch` with the new `hideWhenEmpty`) sits behind the left hip (-0.17, -0.62, -0.12) and shows only while the player has `medkit`.
  - Medkit pickups use the owner's `VC_FirstAid` model scaled to 16 cm. The live kit is the prefab `VC_MedkitLive`.
- **Builder:** menu "Run Milestone 25 Search Setup" (run after milestone 24; **re-run it after any Act 2 rebuild**, because that rebuilds the dresser and cupboard).
  - Every unlocked, empty dresser or cupboard part gets loot: the inside is found along the furniture's depth axis. Drawers place loot on the drawer bottom and it rides with the drawer; doors place it on the shelf behind.
  - The kitchen cupboard's centre-left door is forced to hold a medkit.
  - Result this build: drawer 2 medkit, cupboard CL medkit, OL battery, CR pebbles, dresser left door ammo (the others rolled empty).
  - Basement boxes are placed where the spot is free, hinged against the nearest wall: box 2 (pebbles) and box 3 (empty). Box 1's spot was blocked.
- **Checked in Play Mode:**
  - The box 2 lid opened by `OpenFully` toward the player, with the ring revealed inside (screenshot; first try hinged the wrong side, fixed).
  - The med pouch was hidden with 0 medkits. With 1 medkit and health 40, a draw from the pouch put the kit in the hand (MED 1 to 0). The trigger healed to 80.1 over 2 s, then the kit was gone, nothing was refunded, and the pouch hid again.
  - No errors.
- **Not tested:**
  - Lifting lids and opening drawers with real hands.
  - Reaching behind the hip in the headset.
- **Next milestone:** 26, demodog AI.

### Creel House upper floor and memory photo 4 (Session 28)
- **Owner's photo:** `Assets/sprites/Girl_and_mother_looking_at_6fea0060.png` (generated in Google Flow from our prompt). It shows the daughter with her doll, the mother watching the door, and the son's silhouette in the doorway. It is imported at a maximum of 1024 px.
- **Interior build (`VecnaCurseCreelInteriorBuilder`, Milestone 10 menu):**
  - Six upper-floor spaces at `U` = 3.4 m: landing, daughter's room, master bedroom, corridor, bathroom and store room.
  - The upper floor sits 0.2 m above the ground ceiling, so the 0.1 m floor tiles and ceiling tiles never overlap.
  - Openings are now per floor (`UpperOpenings`), and `InAnyRoom` checks the floor height.
  - A stair hole (x -3..-1, z 0..6) removes the foyer ceiling tiles and the upper floor tiles there. Upper floors get collision per 2 m tile, skipping the hole.
  - The two vine masses and the `StairsBlocker` on the foyer stairs were removed; one vine mass moved to the foyer's front corner.
  - New `BuildUpperStairs`:
    - a 42 degree walkable ramp through the kit stairs;
    - two extra steps and a landing slab;
    - a stair handrail and a side collider;
    - a railing, collider and beam along the hole's open edge;
    - filler strips over the 0.2 m wall gap;
    - a bulb with a light.
  - Kit furniture, light pools and moonlight under the windows were added upstairs.
- **New menu "Run Upper Floor Setup" (`VecnaCurseUpperFloorBuilder`, root `VC_UpperFloor`; run it after the interior, Act 2 and milestone 25 builds):**
  - **Daughter's room:**
    - Memory photo 4 lies on the bed.
      - Memory: "Autumn, 1959..."
      - Back: "He was standing there again last night. He wasn't blinking. - M."
    - A primitive doll sits on the pillow.
    - A wooden toy chest (`VecnaCurseLoot.SearchBox` with new material, size, force and sound parameters) holds tape 3. Its ring stays hidden until the lid opens.
    - `VCMusicBox` stands on the nightstand: an original synthesised lullaby, a lid that lifts and a turning dancer. It starts when the player's head reaches the upper floor or when the basement door refuses to open. It winds down (pitch and volume, 4 s) when memory 4 is seen.
  - **Master bedroom:**
    - A second dresser (`VC_UpperDresser`) with seven openables and seeded loot (drawer 2 forced ammo).
    - A wardrobe.
  - **Bathroom:**
    - Primitive clawfoot tub, pedestal sink and high-tank toilet.
    - A medicine cabinet with a mirror door, holding a forced medkit.
    - `VCLightScare`: on first entry the bulb stutters and goes out, a shadow head and shoulders with red eyes shows in the mirror, and there is a whisper. After 1.1 s the light returns and keeps a faint flicker.
  - **Store room:** two search boxes (box 2 forced battery) and pebbles on the shelf.
  - **Landing:** a flare box on the side table.
  - `VCFloorCreak`: six loose boards with synthesised creaks and `VCNoise` 4.
- **Story gate:**
  - `VCLockedDoor` has new `requireItem`, `requireNote` and `requireObjective` fields and a static `Held` event. The basement door now needs `memory.4` as well as the key; the key is not used up while the door holds.
  - The door's note says a music box starts playing upstairs, which also triggers `VCMusicBox`.
  - `VCMemoryPhoto` has new `ifItem` and `objectiveWithItem` fields: photo 4 points back to the basement door only if the key is already held.
  - The hints builder has a photo 4 entry (three hints and a beacon). Re-run it after this setup.
  - The upstairs photo keeps number 4 although it comes before the basement photo (3). The curse still starts on memory 3.
- **Rebuild order:** interior (Milestone 10), Act 2, milestone 25, Upper Floor, hints.
  - The upper floor builder hides the kit flashlight prop again after an interior rebuild.
  - The Upside Down return portal is relinked by `FinishBuild`; this was checked.
  - The milestone 25 loot cleanup now touches only the Act 2 dresser and cupboard.
- **Checked in Play Mode** (the test drove the CharacterController from an editor update):
  - Climbing from the foot of the stairs reached y 3.40, the upper floor.
  - Walking at the hole stopped at x 399.17 against the rail.
  - The music box started upstairs.
  - With the key and no photo, the door stayed shut, the key was kept and the objective changed.
  - After photo 4, the objective was "Unlock the basement door..." and the door then unlocked.
  - The music box stopped after photo 4.
  - The bathroom blackout showed the mirror figure (screenshot).
  - No game errors. The only errors were Unity "PlayerLoop called recursively" messages caused by the test's editor-update movement.
- **Not tested:**
  - Climbing the stairs in the headset.
  - Opening the upstairs furniture by hand.
  - How the scares feel.
  - The Quest frame rate upstairs.

### Milestone 26: demodog AI (Session 28, first pass)
- **AI (`AI/VCDemodog.cs`):**
  - NavMesh states: Dormant, Prowl, Investigate (heard `VCNoise`), Chase, Circle, Lunge (leap and bite, 12 damage), Recover, Stunned and Dead.
  - Packs hold at most 2 attack tokens; the other dogs circle at spread-out slots.
  - The flashlight beam on a dog's head stuns it for 1.5 s, drives it back and costs 3 battery, then it is immune for 3.5 s.
  - Dogs stay out of burning flares and circle outside them.
  - `wakeItem` keeps a dog dormant and hidden until the player holds the item nearby.
  - A killed dog saves `killed.id`. When the player dies, living dogs reset to home.
- **Animation (`AI/VCDemodogBody.cs`):** procedural bones on the owner's rig. Diagonal trot, bob, spine and tail sway, head tracking, the petal jaw opening with Mouth, a leap stretch, a flinch and a death roll.
- **Builder:** menu "Run Milestone 26 Demodog Setup".
  - Builds the `VC_DemodogLive` prefab (60 health) and synthesised growl, screech, bite, yelp and death sounds.
  - Bakes `VC_NavMesh_Creel` from the collision. The default agent type is now radius 0.35 m and height 1.2 m. The basement door is left out of the bake.
  - Places the basement ambush by the vines; it wakes after photo 3 and sets an objective. The hints builder has a "Fight off the demodog" entry. Re-run both after any interior rebuild.
- **Checked in Play Mode:**
  - The NavMesh connects the basement, foyer and upper floor.
  - The ambush woke after memory 3; the dog chased and bit (100 to 88).
  - Pack: 2 token holders and 1 circling.
  - The noise lure switched a dog to Investigate.
  - The flashlight check is true when aimed at the head. The first test gave false and was not explained; it worked when repeated on another dog.
  - Stun drained 3 charge. A hit of 70 killed a dog and disabled its agent.
- **Second pass (checked in Play Mode):**
  - **Flare:** with a fire zone (radius 3) on the player, the woken dog circled at 3.28 m and did no damage.
  - **Respawn reset:** after a player death, the dog was back at home, dormant and hidden. It woke again once the player returned.
  - **Fixed:** after a re-wake, killing the dog did not restore the objective, because the saved "earlier" objective was its own fight objective. It now keeps the original, and the kill restored "Something is ticking...".
  - **Fixed:** the death roll sank the body into the floor. The model now lifts 0.24 m while rolling; the body bottom measured -3.95 on the -3.94 floor (screenshot).
- **Still open:**
  - Gait leg directions (screenshots look plausible).
  - The headset.
  - Outdoor NavMesh for Act 3.

## Session 29: headset bug fixes (Milestones 19 to 26)

Bugs reported from the first Quest test, and what changed:

- **Held items floated ahead of the hand** (revolver, bat, torch, flare, Walkman). Cause: both near-far interactors attached items at the controller origin, which is about 11 cm ahead of and 5 cm above the hand model's palm. New menu item "Apply VR Grip Fix" (`Editor/VecnaCurseVRFixes.cs`) adds a `VC_GripPoint` under each near-far interactor at the hand's palm bone and points the InteractionAttachController's "Transform To Follow" at it. Every grab now lands in the palm, so the per-item Attach transforms are unchanged. Re-run the menu item if the rig is rebuilt.
- **Yellow glow in front of the revolver muzzle**. `FlashSide`, a child of the muzzle-flash quad, was never hidden because only the parent Renderer was disabled. VCRevolver now toggles the flash GameObject. Owned weapons (revolver, bat, Walkman, slingshot) also hide their pickup marker on load.
- **Walkman buttons and LED floating beside it**. The model's Buttons, Slider and Window parts are modelled for a Walkman lying flat. They are now hidden, because the body texture already shows them. The LED is moved onto the front face, top right.
- **Upper stairs gap**. The kit "Stairs" module stopped at a 1.6 m half landing, leaving a void up to the 3.4 m landing. It is replaced by a full built flight of 17 steps of 0.2 m, with nosings and a closed stringer. The ramp collider is raised 0.1 m so it runs through the step middles.
- **Demodog after photo 3**. In the editor, grabbing the real VC_MemoryPhoto3 through the interaction manager woke the ambush after 2.5 s and started a chase. The headset failure could not be reproduced. A likely cause on device is the dog spawning off the NavMesh. The dog now snaps to the nearest NavMesh point within 3 m when it wakes. It also moves in a straight line, with gait speed measured from real movement, if no NavMesh is found. It logs `Demodog ... woke at ... (on NavMesh: ...)` so a device log (`adb logcat -s Unity`) shows the cause if it happens again.
- The memory panel header now reads "/ 4".

Reloading (asked in the test): the flashlight swaps in a battery from the inventory by itself when the charge runs out (`VCFlashlight`, `UseItem("battery")`). The revolver is reloaded by hand: press B or Y while holding it to swing the loading gate open, take a round from the ammo pouch on the belly (left), and push it into the gate.

Tested in editor Play Mode:
- Revolver, bat and flashlight held through the interaction manager sit in the palm (screenshots).
- Muzzle quads are hidden.
- The Walkman shows no floating parts.
- Raycasts down the new flight rise evenly from 0 to 3.40 m.
- The real photo 3 grab woke the dog.

Not tested:
- Flare and slingshot in the hand.
- Any of this on the headset.

## Session 29: Walkman mixtape

Tape 1 is now a mixtape of the owner's two songs: `Assets/Audio/15 - Limahl - Never Ending Story (1).mp3` and `Assets/Audio/Kate Bush - Running Up That Hill - Official Music Video.mp3`. Both are streamed. Press play and they alternate: Never Ending Story first, then Running Up That Hill, then back again. Each song starts 10 s in, because both files open with silence. VCWalkman has new `mixtape`, `mixtapeNames` and `mixtapeStart` fields. When the current song ends, Update starts the next one. Stop and play restarts the current song from 10 s. Volume stays at 0.5. Tapes 2 and 3 (the synth songs) are unchanged. The Walkman builder (Milestone 24 Walkman Setup) was re-run.

Tested in editor Play Mode:
- Play starts Never Ending Story at 10.0 s, volume 0.5.
- At the end of a song, the other song starts from 10 s, in both directions.
- One test gave a false failure. The first version also waited for `Application.isFocused`, which is false in a background editor. That check was removed.

Licensing: both songs are commercial recordings. They are fine for private testing, but need a licence before any public release.

## Session 29: watch inventory page

The owner chose: weapons stay on the body, and the watch gets an inventory page. It is display only.

- **Tap the watch** with the right index finger to swap the hologram between the status page and a 4 x 3 inventory grid. Tap again to go back. A tap now counts once per touch: the finger has to leave the watch before the next tap, because holding the finger on the watch used to repeat every 0.8 s.
- **Cells:**
  - **Bat:** owned or "--".
  - **Revolver:** loaded rounds out of 7.
  - **Slingshot:** owned or "--".
  - **Flashlight:** charge %.
  - **Ammo, battery, flare, medkit, pebble:** count, shown as xN.
  - **Tapes:** number owned.
  - **Keys:** every key.* item.
  - **Photos:** memory photos out of 4.
  - Cells the player has none of are dimmed to 30%.
- **Case file:** tapping no longer opens it. Press X with the watch raised (this already worked before). The status page hint now reads "TAP WATCH: ITEMS   X: CASE FILE", and the watch tutorial note says the same.
- **Icons** are rendered from each item's own model by the new menu item **Run Watch Inventory Setup** (`Editor/VecnaCurseWatchInventoryBuilder.cs`). They are 256 px sprites in `Assets/VecnaCurse/Textures/Icons/`. Run this menu item again after any "Run Milestone 16 Wrist Panel Setup", because that rebuild removes the page.
- **Changed code:** `UI/VCWristPanel.cs` (inventory page, refresh, tap), `UI/VCBriefing.cs` (no longer opens the case file on a tap), `UI/VCWatchTutorial.cs` (note text).
- **Medkit texture fix (pre-existing bug):** the first-aid model's "BaseColor" texture is a normal map, so the medkit always looked purple and blue. The material now uses it as a normal map on an olive-green base, capped at 1024 px (it was a 4096 px, 18 MB file).

Tested in editor Play Mode:
- With items added, the grid shows the correct counts and dims unowned cells (screenshot).
- A real finger-to-watch tap opens the page. Holding the finger there does not repeat the tap. A second touch returns to the status page, with the objective and brand line shown again.

Not tested: on the headset (the size and readability of the icons at wrist distance).

## Session 29: let-go items return to the body at once

Headset bug: the flashlight, once let go, stayed in the air for good. The owner also asked for every weapon and tool to go straight back to its body slot.

- New `Player/VCReturnToSlot.cs`. On release, the item flies to its slot in 0.15 s and then snaps in, with a light haptic pulse. It runs in Update on unscaled time. Grabbing the item during the flight cancels the return.
- Used by the flashlight (right hip), revolver (chest holster), nail bat (back), Walkman (belt) and slingshot (left hip). The old timed coroutines, a 1.2 s wait for the flashlight and 0.6 s for the others, are removed, along with the flashlight's and bat's `returnDelay` fields.
- Likely cause of the headset bug: the flashlight returned only while `VCPlayerState.HasFlashlight` was set. If the saved state was reloaded after the pickup (death or respawn), the flag was false and the return never ran. A released flashlight now always returns, and sets the flag if it is missing. This cause is inferred, not reproduced on the headset.
- Not changed: flares (thrown, so they must fall), medkits (used up), memory photos (return to their table) and inventory pickups.

Tested in editor Play Mode:
- The flashlight, released with the found-flag forced to false, was back in the hip holster 0.5 s later.
- The revolver, bat, Walkman and slingshot, released 0.7 m in front of the player, were all in their slots 0.5 s later.
- No errors.

Not tested on the headset.

## Session 29: Walkman controls, demodog feet, slot watchdog (second headset test)

- **Walkman.** One trigger press plays or stops. Two quick presses (within 0.35 s) skip to the next song, and to the next tape on tapes 2 and 3. Every new play after a stop starts the other mixtape song from last time. A single press now waits 0.35 s to rule out a double press. Code: `VCWalkman.TriggerPressed`, `NextSong`, `mixStarted`.
- **Demodog walking in the air.** `VCDemodogBody` now places the model on the real floor under the dog, found by a raycast that ignores the dog's own colliders, instead of on the NavMesh surface. It also lowers the body with the stride (up to 4.5 cm at a run), because swung legs do not reach as far down. In the leap the floor snap fades out.
- **Bat and torch still floating on the headset.** The cause was not found in the editor, where both return. `VCReturnToSlot` now has a watchdog. Each item registers its slot at startup (`SetHome`). Once the item has been held, if it is let go and has been out of its slot for 0.25 s, for any reason, it is sent back. The watchdog logs `[VecnaCurse] <item> was left out of its slot (parent ...)` so a device log (`adb logcat -s Unity`) shows what moved it. The flashlight now starts its return before it updates the player state, so an error in a state listener cannot block the return.

Tested in editor Play Mode:
- Walkman: a single press played Never Ending Story. A double press switched to Running Up That Hill from 10 s. A single press stopped it. The next single press played Never Ending Story, the other song.
- Watchdog: the bat was knocked out of its back slot by script and was back in the slot 1 s later. The unfound flashlight stayed on its table.
- Demodog feet sat at floor level while running in the basement (before the final small stride tweak). They were 0.14 m up during the lunge, which is a jump.

Not tested on the headset.

## Session 29: upper floor picture frames

Owner report: a picture frame on the upper floor overlapped a doorway. Two upper-floor frames sat over openings:
- The upper hall frame on the wall at z 8 was at x 0.6, over the door to the corridor at x 0. It moved to x 1.9.
- The daughter's room frame on the front wall was at x -6, over the window. It moved to x -4.1.

Both changes are in `VecnaCurseCreelInteriorBuilder.cs`. Rebuilt in order: Interior, Act 2, M25, Upper Floor, M26 Demodog, Hints. No errors. The grip points, Walkman mixtape and watch inventory page were checked afterwards and are still in place. A screenshot shows the hall frame clear of the corridor door.

## Session 29: doll model in the daughter's room

The primitive doll on the daughter's bed is replaced with the owner's model `Assets/Resources/squid-game-giant-doll/source/Enim Girl.fbx` and its texture `Mei_TEX3.png`.

How `VecnaCurseUpperFloorBuilder.ModelDoll` builds it:
- It drops the Mixamo T-pose arms to the sides.
- It bakes the two skinned meshes into static meshes in `Assets/VecnaCurse/Models/Chapter1/Doll/`, so the Quest does no skinning for this prop.
- It scales the doll to 0.32 m tall and stands it on the pillow, facing the room.
- If the model is missing, the old primitive doll is built instead.

Rebuilt: Upper Floor, then Hints. A screenshot shows the doll standing on the pillow.

Notes:
- The model sits under `Assets/Resources`, so it is always included in the build. Moving it out of Resources would make no difference here.
- The model is a well-known character from another Netflix series. It is fine for private testing. A public release needs the right to use it, the same IP point as the game's title.

## Session 29: still loot in storage, automatic reloading

- **Bobbing loot in furniture.** `VCPickup` no longer bobs or turns when it sits under a VCOpenable, when it is named `Loot_*`, or when a solid surface such as a lid or shelf is within 0.8 m above it. Loot in cupboards, dressers and boxes now lies still instead of moving into the shelf. Pickups in the open still bob.
- **Revolver.** When the last round is fired, or the trigger is pulled on an empty cylinder, it reloads itself from carried ammo, up to 7 rounds, with the load sound and a haptic pulse. With no ammo left, a dry fire shows "No Ammo Left". Manual loading through the gate still works.
- **Flashlight.** When the charge runs out while the light is on, or it is switched on while flat, it swaps in a carried battery by itself. With none left, it shows "No Batteries Left". The A/X manual swap still works.
- **Slingshot.** A full pull with no pebbles shows "No Pebbles Left". Pebbles were already used straight from the inventory.

Tested in editor Play Mode:
- The revolver started with 4 loaded and 5 carried. After 4 shots it auto-loaded 5. After 5 more it was empty, and a dry fire showed "No Ammo Left".
- The flashlight, flat with 1 battery, swapped in the battery and lit when switched on. Flat with no batteries, it stayed dark and showed "No Batteries Left".
- Tape 3 in the toy chest no longer bobs.
- The slingshot message was not tested.

## Session 29: six-round revolver, 36-round ammo boxes

The owner set the ammo rules:
- **Revolver:** `VCRevolver.Chambers` is now 6, so the revolver fires 6 rounds per load and auto-reloads up to 6.
- **Ammo boxes:** each box holds 36 rounds. `VecnaCurseRevolverBuilder.AmmoBox` was updated, and the five ammo pickups already in the scene (VC_AmmoBox1, VC_AmmoBox2 and three loot drawers/doors) were patched directly.
- **Watch:** the inventory cell reads loaded/6.
- **First-grab note:** now says six rounds per load and explains the automatic reload.

Tested in editor Play Mode: the revolver started with 4 loaded. Picking up an ammo box gave 36 rounds. After 4 shots the revolver held 6, with 30 rounds left.

The Nagant model still shows 7 chambers. Only its turn per shot uses 6.

## Session 30 (2026-12-30): Milestones 27 to 32

The owner asked for Milestones 27 to 32 in one go. Each is built by its own menu item, safe to run again, and was tested in editor Play Mode. None has been tested on the headset.

### Milestone 27: Demogorgon AI
- **Code:** `AI/VCDemogorgon.cs`. Builder: `Editor/VecnaCurseDemogorgonBuilder.cs`, menu "Run Milestone 27 Demogorgon Setup".
- **Senses:** it hunts by sound. It hears VCNoise events at up to loudness × 4 m: gunshot 30, flare 12, push 8, creak 4. It also hears the player's footsteps, which get louder with walking speed. Standing still, or crouching with the head under 1.15 m, makes no noise. Brushing past it within 2.5 m (1.2 m crouched) gives the player away.
- **States:** patrol, investigate, hunt, search (then back to patrol), attack (a swing for 34 damage), flee from fire, and stagger after a hit of 30 or more. It has 400 health and is saved as `killed.ud_street`. It resets on respawn.
- **Fire:** it flees a flare that is near it, or one that lies between it and its target.
- **Animation:** a controller built from the model's own clips (IdleHunt, Run, RunHunt, Search, Swing, Hit, Destroy).
- **NavMesh:** a new bake over the Upside Down street, `VC_NavMesh_UpsideDown`. `VecnaCurseDemodogBuilder.Bake()` is now reusable, and the bake skips Demogorgons.
- **Placement:** one Demogorgon patrols 5 points on the Upside Down street.
- **Tested:**
  - It patrolled.
  - A gunshot noise 40 m away started a hunt.
  - It reached the player and hit them (100 to 66).
  - A fire 1 m away made it flee to 13 m.
  - A 50 hit staggered it, and 400 killed it.
- `VCDamageable.Restore()` was added.

### Milestone 28: vine traps
- **Code:** `Core/VCVineTrap.cs`. Builder: `Editor/VecnaCurseVineTrapBuilder.cs`, menu "Run Milestone 28 Vine Trap Setup". Prefab: `VC_VineTrap`.
- **Look:** a flesh patch with 6 vines of 4 segments each that rise and writhe.
- **Grab:** stepping on it holds the player within 0.25 m (the rig is pulled back) and deals 4 damage a second.
- **Escape:** hit the vines for 45 damage (bat, revolver or pebbles), or burn them with a flare. The trap re-arms after 25 s and lets go on respawn. The first grab shows a how-to note.
- **Placement:** 5 traps on the Upside Down street and 1 in the Creel basement vine corner.
- **Tested:**
  - It grabbed the player.
  - Pushed 2 m away, the player was pulled back to 0.25 m. Health went from 100 to 96.
  - It held on after 30 damage and let go after 50.
  - A flare freed the player at once.

### Milestone 29: telekinesis Push
- **Code:** `Player/VCTelekinesis.cs` on the XR Origin. Builder: `Editor/VecnaCurseTelekinesisBuilder.cs`, menu "Run Milestone 29 Telekinesis Setup".
- **Unlock:** the chapter is now set to its designed 14 checkpoints. Push unlocks at 60%, which is ring 9 (the end of Act 3). An unlock note explains it.
- **Use:** with an empty hand, hold the trigger and thrust forward faster than 1.3 m/s. It costs 34 energy (PSI), which refills at 7 a second after 1.5 s of rest.
- **Effects:** in a 7 m, 38° cone it hits demodogs for 14 and shoves them about 2 m along the NavMesh. It staggers a Demogorgon (35), tears vine traps apart, opens unlocked VCOpenables and throws loose rigidbodies.
- **Feedback:** a red nosebleed flash, a blast sound, a shockwave quad and haptics.
- **Tested:**
  - It stayed locked at ring 8 and unlocked at ring 9.
  - One push hit an awake demodog (60 to 47) and moved it from 1.6 m to 3.7 m.
  - Energy went 100, 66, then 80 after 3 s.

### Milestone 30: Act 1 (menu "Run Milestone 30 Act 1 Setup", `Editor/VecnaCurseActsBuilder.cs`)
- **Walkie** (`Core/VCWalkie.cs`): the friend's walkie sits on a crate on the lawn at (8.6, 25). Picking it up clips it onto the player. Three crackly lines play, the last one cut off mid-sentence.
- **Static beacon:** the static then loops and gets louder near ring 3 (the Creel porch), and a little louder when facing it. It stops at ring 3.
- **Look-back scare** (`Core/VCLookBackScare.cs`): between z 70 and 118, the first time the player looks back down the street, the street lights go out, the fog turns blood red and a rumble plays for 2.2 s. It happens once.
- **Tested:** picking up the walkie hid it and gave the item. The look-back scare fired and turned the fog red. The static was playing.
- **Not changed:** the Walkman and flashlight stay in the Creel House. The design had them at the friend's house; moving them is left to the owner.

### Milestone 31: Act 2 (menu "Run Milestone 31 Act 2 Setup")
- **Phone** (`Core/VCPhoneCall.cs`): a wall phone in the ground-floor hall at (400.8, 1.35, 10.3) rings once photo 3 is taken. Reach a hand to it to answer. The player hears breathing, then three lines in their own voice, then a dead tone, and the curse rises by 15.
- **Fake ring** (`Core/VCFakeRing.cs`): a copy of the checkpoint ring in the upper hall. It turns red, screams, adds 25 curse, cuts the nearby lights and saves nothing.
- **Rings:** ring 5 is in the foyer ("Get out of the Creel House.") and ring 6 is at z 112 on the path ("Walk back down to the street."). `AddRing` copies ring 1 and re-sorts the ring list.
- **Tested:** the phone rang and was answered by hand, and the ringing stopped. The fake ring sprang (curse 0 to 25) and the save stayed at 3.

### Milestone 32: Act 3 (menu "Run Milestone 32 Act 3 Setup")
- **Tape pieces:** three pieces down the street (item `tapepart`) combine into `tape.4` through `Core/VCActDirector.cs`. Tape 4 is the Walkman's new synth song "THE GATE".
- **Revolver:** the revolver and VC_AmmoBox1 moved onto a crate by the lights wall, as planned for Act 3. Re-running the revolver builder puts them back in the basement, so run this builder after it.
- **Lights wall** (`Core/VCLightsWall.cs`): an A–Z board with a bulb over each letter at (-9.2, 100), facing the road. With tape 4 held and the player within 9 m, it spells "GATE UNDER CREEL", then "RUN", then flashes everything and gives `lights.spelled`.
- **Storm pack:** two demodogs (`storm_pack_a`, `storm_pack_b`) on a new street NavMesh, `VC_NavMesh_Hawkins`. They wake on `lights.spelled`. When both are dead, the objective points back to the porch.
- **Rings:** 7 is at z 44, 8 at the lights wall and 9 by the porch (ring 9 unlocks Push). After ring 9, the objective says to go down to the Creel basement's secret room (Act 4).
- **Tested:**
  - Three pieces gave tape 4 and the objective.
  - The wall spelled the message and both dogs woke into Chase.
  - Killing them changed the objective.
  - The wall reads A to Z from the road (screenshot, after fixing it to face the road).

### Build order note
Run after any Upside Down rebuild: M27 (NavMesh), then M28. Run after the revolver or Walkman builder: M32. Run after a full Creel rebuild: M31 (and M28 for the basement trap).

## Session 30: Milestones 33 to 35, Chapter 1 complete

Builder: `Editor/VecnaCurseFinaleBuilder.cs`. New runtime scripts: `Core/VCTarget.cs`, `Core/VCPortalGate.cs`, `Core/VCFinale.cs`, `Core/VCChapterEnd.cs`.

### Milestone 33: Act 4, Upside Down (menu "Run Milestone 33 Act 4 Setup")
- **Anchors:** three pulsing flesh-heart anchors on the street, at z -612, -650 and -686 (`VCTarget`, 60 health, heartbeat sound, red light). They break on bat, gun, pebble or Push damage and give `anchor` plus `destroyed.ud_anchorN`. The first hit shows a note.
- **Demodog pairs:** each destroyed anchor wakes a pair of demodogs further down the street (wakeItem `destroyed.ud_anchorN`, range 45 m).
- **Rift gate:** the rift to the Mindscape (portal, gate and glow) stays hidden until all 3 anchors are destroyed (`VCPortalGate`). It then opens with a sound, a note and an objective.
- **Supplies:** one battery, one flare and one medkit, so supplies stay scarce.
- **Rings:** 10 at the arrival, 11 mid-street, 12 by the rift.

### Milestone 34: Act 5, Mindscape and chapter end (menu "Run Milestone 34 Act 5 Setup")
- **Clocks:** four of Vecna's clocks on posts round the arena (`VCTarget`, 40 health, ticking, item `clock`), with three vine traps between them.
- **Finale** (`VCFinale`): after the 4th clock, Vecna (owner's model, 1.25× scale, red light) rises at the boss spawn. He lifts the player 1.4 m with walking and gravity off, and deals 2.5 damage a second. The curse is held at 85–95, so the normal levitation does not also start.
- **Escape:** playing the Walkman for 3 s breaks the hold. The player drops, Vecna is thrown back and fades, the item `vecna.broken` is given and the exit rift opens. A respawn resets the hold.
- **Rings:** 13 at the Mindscape arrival and 14 just past the exit (back in the Upside Down by the rift).
- **Ending** (`VCChapterEnd`): reaching ring 14 marks the chapter complete (Chapter 2 unlocked, save cleared, as before). A 9 s ending card and a sting play, then a fade, then the Home scene.

### Milestone 35: tuning, audit and playthrough check (menu "Run Milestone 35 Chapter 1 Audit")
- **Audit checks:**
  - All 14 rings exist, in order, with objectives and a floor under each.
  - The key objects and NavMeshes exist.
  - Every demodog wake item is one the game can give.
  - Loot and render cost per area. LOD levels below the first are now skipped.
- **Fixes from the audit:**
  - Vine-trap segments were Unity capsules, about 96k triangles across the traps. They are now cylinders. The Upside Down dropped from 475k (some LODs were double-counted) to 330k.
  - The Upside Down had no supplies; the Act 4 supplies above were added.
- **Final audit:** no problems.

| Area | Draw cost | Loot |
|---|---|---|
| Hawkins street | 232k tris, 2 lights | ammo 36, battery 4, tape parts 3 |
| Creel House | 206k tris, 5 lights | ammo 144, battery 6, flare 6, medkit 3, pebble 35, keys 2, tapes 2 |
| Upside Down | 330k tris, 3 lights | battery 1, flare 1, medkit 1 |
| Mindscape | 52k tris, 5 lights | none |

No area has shadow-casting point or spot lights.
- **Playthrough check (editor Play Mode, automated):**
  - Starting from saved ring 9, rings 10 to 14 triggered by moving onto them.
  - The rift was shut until the 3rd anchor, then opened with its objective.
  - The pairs woke near their anchors.
  - The finale lifted the player to 1.37 m with health dropping. The Walkman broke the hold, and the exit opened.
  - Ring 14 showed the end card, unlocked chapter 2, cleared the save and loaded Home.
  - No errors.
  - Acts 1 to 3 were checked earlier this session.
- **Tuning note for the owner:** the owner chose 36 rounds per ammo box. With 5 boxes, that is 180 rounds, so ammo is not scarce, against the design's "last resort". Removing boxes 2 to 4, or lowering the count per box, would restore the tension. Not changed without the owner's say.
- **Not done:** a real 35-minute play on the headset and Quest frame-rate profiling. Both need the device.

### Chapter 1 builder order (full rebuild)
Interior (M10), Act 2 search, M25, Upper Floor, M26 demodogs, hints, M27, M28, M29, M30, M31, M32, M33, M34, then the M35 audit.

## Session 30: ammo made scarce (owner approved the recommendation)

The chapter now has one ammo box: `VC_AmmoBox1`, with 36 rounds, on the crate beside the revolver in town (Act 3). With the 4 rounds already loaded, that is 40 rounds for the whole chapter. That is enough for every fight after the gun is found if the player aims (about 16 shots for the dogs, 8 hits for the Demogorgon), but not enough to shoot everything, so the bat, flares and Push still matter.

Changes:
- **Scene:** removed `VC_AmmoBox2` (basement shelf) and the three loot ammo boxes (Creel ground-floor cupboard door, two upper dresser drawers).
- **Builders:**
  - The revolver builder no longer places box 2.
  - Ammo has weight 0 in the random loot table.
  - The upper dresser's forced drawer now holds flares instead of rounds.

Checked:
- The audit is clean: only ammo 36, in Hawkins; the Creel House has none.
- Play Mode with every drawer and door opened: no errors.

## Audit findings

### Tooling

- Project editor version is 6000.3.19f1 (the brief says 6000.3.5f2).
- No Unity MCP server is configured globally or for this project, and no MCP package is in `Packages/manifest.json`.
- The Unity Editor was open during the audit, so batch-mode runs on this project will fail until it closes.
- Blender and `adb` are not on PATH, and neither Blender nor Meta Quest Developer Hub is in `/Applications`.

### Scenes and Home menu

- The target scene file is misspelled: `Assets/Save The Hawkins/Scenes/Vecan Curse.unity`.
- That scene is empty: Main Camera and Directional Light only. It has no XR rig.
- The scene is not in Build Settings. Build Settings lists Home and Hawkin City at their old `Assets/Scenes/` paths, with correct GUIDs.
- In `Home.unity`, the `Vecna's Curse` and `MindFlyer Survival` mode tiles have no Button component. Only `Demo Hunt` has one (`StartGame.OnDemoHuntClick`).

### Existing systems to reuse

- XR rig: XRI Starter Assets `XR Origin (XR Rig)` prefab, used in Hawkin City.
- Weapon: `VRGun.cs` has trigger fire, magazine, reload, muzzle flash, haptics, ammo HUD and hand swapping. It has no recoil.
- Support scripts: `PlayerHealth`, `GameFx`, `GameHUD`, `ScoreSystem`, `Atmosphere`, `SceneFadeIn`.
- Bullet prefab, Demogorgon prefab, RedGroundMist and bat prefabs.

### Code issues that affect Part 2

- `Bullet.cs` checks for concrete types (`DemogorgonHealth`, `BatFlyer`, `UpsideDownGate`, `Pickup`). New enemies need a shared damage interface.
- `VRGun.Shoot` calls `Instantiate` for each bullet, and `Bullet` calls `Destroy`. This needs a pool.
- `VRGun` comments and the `XRI LeftHand/Shoot` fallback indicate that the gun starts in the left hand. The brief wants the right hand. Confirm in the scene.
- `PlayerHealth.TakeDamage` needs `UIManager.Instance`, `lowHealth` and `heartBeat`, with no null checks. It fails in a scene without them.
- `UIManager.OnReplayBtnClick` hardcodes the scene `Hawkin City`.

### Project settings (Mobile_RPAsset, OpenXR Android)

- HDR is off, MSAA is 2x, render scale is 0.8, main light shadows are on at 1024.
- `m_AdditionalLightsRenderingMode: 0` disables additional lights, so point and spot lights will not light surfaces. Lamps need baked light, emissive materials, or a settings change.
- The Android OpenXR foveated rendering feature is not enabled, and symmetric projection is off. Both are candidates for a measured test.
- Android build: IL2CPP, min SDK 25, target SDK 34, OpenXR loader.

### Downloaded assets (`Assets/Save The Hawkins/Vecna's Curse/`)

Triangle counts come from parsing the FBX files.

| Asset | Triangles | Textures | Notes |
| --- | --- | --- | --- |
| Vecna rigged | 106,772 | 2048 | 2 meshes, 223 bones, blend shapes, no animation clips |
| Haunted Creel House | 215,335 | 32 at 4096, 2 at 3840x2160 (360 MB) | 91 meshes, 11 materials; interior not yet verified |
| Grandfather Clock | 40,722 | none | 1 mesh, no materials, contains stray camera and light |
| Radio and Cassette Player | 11,215 | up to 1500x1600 | "sony" in filename |
| CRT Television | 3,812 | up to 2000 | usable |
| Locked door | 1,580 | 1024 | usable |
| Wall clock | 798 | 2048 | usable |
| Flashlight | 688 | 1024 | usable |

- All FBX files use default import settings.
- No license file is present for any download.
- Duplicate source files sit in `Assets/`: zip archives, `hauntedhouse.blend`, `hauntedhouse.obj`, and duplicate texture sets.
- `.DS_Store` files are also in these folders.
- Hawkin City assets (American house, road, pine tree, police car, school bus, damaged wall) can be reused for the Hawkins area after a triangle check. Two source FBX files exceed 60 MB (`basilica2.fbx`, `pine5.fbx`), so the pine tree needs a check before reuse.

### Repository state

- 399 tracked files show as deleted and `Assets/Save The Hawkins/` is untracked. This is the folder move, not yet committed.
- `.gitattributes` sends fbx, obj, zip, png and jpg to Git LFS. It does not cover `.jpeg` or `.blend`.

### Legal risk to resolve before store submission

- The Vecna character, Hawkins, Creel House and the "Stranger Things" name belong to their rights holders.
- `Assets/Audio/stranger_things.mp3` and `Assets/Audio/vecna_s_theme (1).mp3` appear to conflict with the brief's rule against unauthorized soundtrack recordings. Their origin is not verified.
- The downloaded Vecna model appears to be based on a copyrighted character, with no license on file.
- `Assets/Audio/Thunder_BGM.mp3` and `Assets/Audio/Heart Beat.mp3` (now also cut into intro clips) were imported at the project's start; their source and license are not recorded.
- The intro images `Assets/sprites/IntroImg1-5.png` were generated by the owner with Gemini, so they are not stills taken from the show. They still depict the show's characters, so the character-rights item above covers them too.

## Open decisions (owner)

Items 1 and 2 used recommended defaults in Session 2: editor-script builders, scene renamed to `Vecna Curse.unity`.

1. Commit the folder move and Milestone 1 work.
2. Use of the Vecna model and the two audio files.
3. Removal of duplicate source files from `Assets/`.
4. Install Blender for mesh reduction.

## Proposed milestones (each about 5%)

1. Done: scene setup.
2. Done: small prop setup.
3. Done: Creel House exterior model.
4. Done: Hawkins terrain, sky, fog, street.
5. Done: Hawkins set dressing.
6. Done: Creel House grounds and walkable porch.
7. Code written: Creel House interior rooms, as a separate modular set (rerun needed after the index fix).
8. Code written: Upside Down environment and sky.
9. Code written: Mindscape arena and sky.
10. Tested in VR by the owner: Creel House clock room, bedroom, basement and secret memory room.
11. Built, checked in the editor: game entry intro slideshow (Session 11), plus the welcome card and all effects (Session 12). Headset test pending.
12. New Home scene: four switching environments (12a lab gate room, 12b basement game table, 12c 1980s mall, 12d school gym, 12e switching).
13. Vecna's Curse entry cutscene ("Welcome to Hawkins, 1986").
14. Sunny day Hawkins, and the switch to the red storm at the Creel House.
15. Objective guidance: the wrist panel and checkpoint rings up to the Creel porch.

Later phases follow the master brief: gameplay, enemies, VFX and audio, UI, optimization.

## Manual work still required

- Approve this audit and answer the open decisions.
- Check the license of each downloaded asset at its source.
- Install Blender if mesh reduction goes through Blender.
- Measure performance on a Quest 2. No device measurements exist for Part 2.

## Recommended next milestone

Milestone 19: nail bat physics melee. Milestones 15 to 18 are done in the editor (Session 27). The demodog animation and the licence warnings are still open.
