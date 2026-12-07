# Milo’s Play Barn

Night 1 is a first-person stealth horror shift in a derelict family entertainment centre. Search the arcade, ball pit, party rooms, and maintenance wing for five pieces of evidence. Each mascot rewards a different way of moving through the building.

## Play on Windows

Extract the Windows x64 ZIP and open `MilosPlayBarn.exe`. Keep the executable, data directory, and libraries together. The player runs without a Unity installation.

| Input | Action |
| --- | --- |
| WASD and mouse | Move and look |
| Left Shift | Sprint while moving forward |
| C or Left Ctrl | Hold to crouch |
| Hold Q | Lean left |
| Hold E or X | Lean right |
| Tap E | Use the object under the reticle or leave a hiding place |
| F | Toggle the battery-powered torch |
| G | Brace a door or pin a paused VHS anomaly |
| R | Throw a can or plate |
| V | Toggle the camcorder |
| L | Stand still and listen |
| Tab | Show or hide the clipboard |
| Escape | Pause or go back |

The shift starts in the watch office. Follow the clipboard to collect the five items. The tape is in the watch desk drawer. Load it in the office deck, then use **A/D** to seek and **E** to play or pause. Pause and press **G** to pin the anomalies at **03:12**, **11:40**, and **27:40**. The monitor holds its position while you leave the office.

The desk phone rings at the start of the shift. Face it and tap **E** to answer or replay the call. Each line stays on screen for four seconds while the shift continues.

The three pins light the Arcade Floor breaker in the repair corner. Use it to raise the lobby shutter, then take the passage behind the office into Barn Arcade. Record the three sites on the arcade clipboard and leave through the rear exit. The passage stays open for trips back to the watch office. The office exit can end an incomplete attempt. Retry restores the item set, current arcade footage count, patrol routes, battery, tools, and power. The Speaker Log, watched tapes, and settings persist in `watchman.json`.

## Build from source

1. Install and activate Unity **6.0 LTS 6000.0.85f2** with **Windows Build Support (Mono)**. The project pins URP **17.0.4** and uses Linear color space.
2. Open the folder containing `Assets`, `Packages`, and `ProjectSettings` in Unity Hub.
3. Open `Assets/Scenes/PlayBarn.unity`, enter Play Mode, and select **Begin Night 01**. The scene assembles the map, lighting, navigation, audio, and UI at runtime.
4. Use **Play Barn → Build Windows x64**. The player goes to `Builds/Windows/MilosPlayBarn.exe`.

The same build runs from an activated editor in batch mode.

```text
Unity -batchmode -nographics -quit -projectPath <project-directory> -buildTarget Win64 -executeMethod PlayBarn.BarnBuild.Windows -logFile <build-log>
```

## Night 1 decisions

- The map has eight usable doors, fourteen hiding places, twenty-two practical fixtures, and one breaker per wing. The two original arcade swing doors became open frames to fit the eight-door budget. The kitchen connects to the maintenance arm to complete the building loop. A low crawl connects the north arcade to maintenance and the rim ledge lets the player step into and out of the ball pit.
- Each attempt has three throwables and three braces. A brace normally lasts 16 seconds. Hollow can open the door after 6 seconds. The torch has about five minutes of charge while powered. Carpet is quieter than tile, metal, or glass. Fidgeting in hiding makes noise.
- URP renders the scene at 426×240 in a 1600×900 window and uses its nearest-neighbor upscale. The Render Graph pass applies a 4×4 Bayer pattern at one eighth of a color step before reducing display color to five bits per channel. FXAA is disabled, and IMGUI stays at full resolution.
- The original layout uses deterministic colored albedo, normal, and roughness maps for its patterned surfaces. Barn Arcade uses its supplied albedo and normal maps with added roughness. The shared URP shader uses roughness-driven highlights and a smoothness range of 0.20–0.40. Wood has a softer highlight than steel.
- The scare lasts 3.10 seconds. The set sits above both maps within the baked atlas in XZ. Separate amber key, cool fill, and rim lights shape the face. The fill ramps in over 0.45–0.70 s with the rim, the overlay thins during the reveal, and the final fade starts from 0.85 at 2.60 s. The layered stinger starts after the lunge begins. Milo holds at 1.60 m in his own portrait. Retry returns the player to a 71° field of view.
- The maps use fog density 0.018, NavMesh tile size 128, and 5.5 m merge cells. Each map loads a shipped 280×768 irradiance atlas with four height slices. **Play Barn → Bake Static Lighting** regenerates these assets from the fixed practical fixtures and scene colliders. The unshadowed player torch and scare lights remain realtime.
- Barnaby’s warning uses a 1.5 s projected zone crossing. Geometry determines when he first becomes visible. Milo advances or retreats only to clear, connected NavMesh points.
- Player-facing copy lives in `Assets/Resources/English.json`. [ASSETS.md](ASSETS.md) records sources and licences. [STORY.md](STORY.md) records the Night 1 clues and campaign outline.

## Windows verification

The clean Windows build succeeded with Unity **6000.0.85f2** (revision `b028303d8e7d`) and an assigned Unity Personal license. The Windows player smoke test exited **0** and logged `PLAY_BARN_SMOKE_OK`.

A graphical keyboard run lasted 143 seconds with live patrols. A separate repeatable route used the player collider and interaction rays to collect all five items and watch the tape for 16.02 seconds. That route paused the other mascots to isolate the objectives. The fifth pickup completes the shift automatically, so the office exit was exercised in a separate attempt. A real Hollow encounter then reached the death screen and keyboard Retry confirmed the starting inventory, camera, tools, and power were reset. The map pass exercised all fourteen hiding places and the entire vent crawl.

The timings below come from the Windows player at 1600×900 on Wine 10.0 with software-rendered D3D11. The game caps at 60 fps. Performance on a native Windows GPU remains unmeasured.

| Shift construction | Total | Geometry | NavMesh | Light bake | Mesh merge |
| --- | ---: | ---: | ---: | ---: | ---: |
| Cold | 249 ms | 104 ms | 23 ms | 76 ms | 18 ms |
| Warm | 70 ms | 12 ms | 24 ms | 0 ms (cached) | 29 ms |

| Room | Torch off median / p95 | Torch on median / p95 |
| --- | ---: | ---: |
| Arcade | 39.43 / 52.41 ms | 42.58 / 53.37 ms |
| Party wing | 36.75 / 48.34 ms | 31.53 / 42.50 ms |
| Boiler room | 34.02 / 42.37 ms | 29.82 / 39.55 ms |

- Walkable NavMesh area is **2,599.92 m²** from **183 sources**. The gross floor envelope is **3,488 m²** before walls, obstacles, and agent clearance.
- Phase 3 reported **4,712,974 bytes (4.49 MiB)** in `Texture.currentTextureMemory`.
- Phase 1 baseline in the same software graphics environment was **58 ms** for the first shift and **146.61 ms median / 181.43 ms p95** in the arcade with the torch on. There were **1,044 active MeshRenderers** (828 enabled, 1,050 including inactive objects).

The Phase 5 baseline used an eight-metre separation, the torch off, and sprint input on tile. The vision update below supersedes those sight results.

| Mascot | Standing | Sprinting | Counterplay |
| --- | --- | --- | --- |
| Barnaby | Patrol | Investigate | Move quietly, use a table or curtain, or throw a distraction. He checks lockers. |
| Pip | Chase | Chase | Break sight with a corner or closed door and turn the torch off. |
| Hollow | Patrol | Patrol | Stay beyond 6 m, break sight, and hide out of view. A brace buys 6 seconds. |
| Milo | Patrol | Patrol | Keep him in view. Hold the torch on him for 3 seconds to send him back 8 m for 6 seconds. |

### Repeat the checks

Run `Builds\Windows\MilosPlayBarn.exe -barnSmokeTest` from a command line. Check the exit code and look for `PLAY_BARN_SMOKE_OK` in `%USERPROFILE%\AppData\LocalLow\County Road Studio\Milo's Play Barn\Player.log`. The smoke test covers map connectivity, five evidence targets, four agents, interaction reach, hiding, bracing, breakers, throws, noise, battery, pause, scare, retry, exit, and save reload.

`Tools/verify.sh /path/to/Unity` runs the corresponding editor smoke test. `python Tools/check_content.py` checks localisation, audio resources, and asset and scene GUIDs without Unity.

## Barn Arcade expansion

The supplied Barn Arcade floor plan, upper loft, and sliding doors form a connected wing in Night 1. Once the office reel is filed, the title’s **Barn Arcade** shortcut starts at the arcade lobby with the passage open. Claw waits on the left at the lobby entrance. Looking straight at it holds it in place. Once the player looks away, it can guard an exit, stair, or hiding place along their route. Switch walks toward the arcade electrical panel on entry and toggles it in response to audible disturbances. Both can inspect nearby hiding places.

The four supplied GLBs now render the patrol actors in both levels. The editor importer keeps the joint hierarchy and vertex colors. The supplied `MascotParts` animates the models as the existing NavMesh actors move. The title and all four scares use the same imported GLBs with portrait framing for each character. Milo also walks his patrol in Barn Arcade when far from the player and out of view, between unseen advances.

The Windows player smoke test checks the connected shift from the first pickup to the arcade exit, including the return to the original office. Add `-barnReelSmoke` to verify that route, Claw’s blocking behavior, and Switch’s breaker toggles.

## Final office shift

Filing all three Barn Arcade sites unlocks **Final Office Shift** in the end report and on the title screen. Stay seated and use **1–5** or **Left/Right** to select a feed. Click the on-screen door button or press **E** to operate the office door. Use **F** to light the arcade aisle camera for Pip, and **V** to point the camcorder at the monitor. The door, torch, and camcorder use the existing Use, Torch, and Camcorder bindings.

The second desk call starts automatically. The on-screen guide stays visible after it finishes. Press **Tab** to replay the call from the chair using the existing Clipboard binding. Each feed has its own night-vision light and shows its location name on the CRT.

Each in-game hour takes one real minute of unpaused play. Power drops by one percentage point every 12 seconds with the door open, one every 2.5 seconds with the door closed, and 0.25 points for each changed feed. A passive shift uses 30 points over its 360 seconds. Losing power releases the door and cuts the feeds. In the final ninety seconds, the fifth figure appears on one random camera. Keep the camcorder on that feed for three uninterrupted seconds to file the recording. The ending is determined at 06:00.

Type **2004** to toggle the session-only **TEST MODE**. Mascots patrol and appear on camera while approaches to the player and captures are disabled. The clock, power, and recording continue to run. The setting starts off each time the executable launches.

Use `-barnSmokeTest -barnOfficeSmoke` for the office checks and `-barnSmokeTest -barnOfficeSoak` for a six-minute wall-clock run.


## Lighting and counterplay update

The player torch uses intensity 1.5, a 73° cone, and a 25 m range. Flat ambient fill remains low. Post-processing uses contrast +15, saturation −5, neutral tonemapping, bloom threshold 0.70 and intensity 0.065, vignette 0.25, and film grain 0.065.

The death report shows a separate counterplay panel for the mascot that caught the player. Its localized copy follows the implemented sensing and pursuit rules for Barnaby, Pip, Hollow, and Milo.

## Shared visual pursuit

Every mascot casts an occlusion ray from its head within 15 metres and a forward cone 90° wide. A sighting enters the existing Chase state, changes the eyes to red emission, and runs toward the player. Each chase can start one scream, subject to an eight-second cooldown per mascot.

During an interruption in sight, the actor follows the last visible position. After four seconds out of sight it restores the eyes and resumes its patrol route. Noise, hiding checks, torch lures, and Milo’s special behavior continue outside visual pursuit. The death report reflects the shared sight rules.

The Windows smoke test checks the cone, range, solid-wall occlusion, running speed, eye material, continuous sight, and sound cooldown for all four mascots.
