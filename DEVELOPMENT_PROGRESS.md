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

Milestone 15: save and progress, checkpoint rings, respawn and death fade (Chapter 1 gameplay begins). Owner models list is under "Game design".
