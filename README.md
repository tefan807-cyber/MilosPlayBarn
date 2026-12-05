# Milo’s Play Barn

A first-person stealth horror game set during the overnight shift at a family entertainment centre. This repository contains **Night 1**, the arcade-floor vertical slice. The project targets Windows x64 and pins **Unity 6.0 LTS 6000.0.85f2**, URP **17.0.4**, and the Mono scripting backend.

## Play in the editor

1. In Unity Hub, install and activate **6000.0.85f2**. For a Windows release, include Windows Build Support (Mono) if Hub lists it as an optional module on your host.
2. Use **Add project from disk** and select the folder containing `Assets`, `Packages`, and `ProjectSettings`.
3. Open `Assets/Scenes/PlayBarn.unity`, enter Play Mode, and select **Begin Night 01**. The scene assembles the arcade, collision, navigation, lights, and UI at startup. Its geometry and placements are defined in `Assets/Scripts/World`.

Use **Play Barn → Build Windows x64** in the Unity editor. The build folder is `Builds/Windows`. Keep the generated data directory and libraries next to `MilosPlayBarn.exe`.

For an activated Unity editor, the batch build uses:

```text
Unity -batchmode -nographics -quit -projectPath <project-directory> -buildTarget Win64 -executeMethod PlayBarn.BarnBuild.Windows -logFile <build-log>
```

## Controls

| Input | Action |
| --- | --- |
| WASD and mouse | Move and look |
| Left Shift | Sprint while moving forward |
| C or Left Ctrl | Hold to crouch |
| Q and X | Lean left and right |
| E | Use the object under the reticle or leave a hiding place |
| F | Toggle the battery-powered torch |
| G | Close and brace the targeted door |
| R | Throw a can or plate |
| Tab | Show or hide the clipboard |
| Escape | Pause or go back |

The shift starts in the watch office. The clipboard gives five item locations. Open the watch desk drawer for the tape. The VHS player logs the tape after you spend 16 seconds facing its monitor at close range. The deck makes audible motor noise while it is running.

Collecting the fifth item files a completed shift immediately. The office exit ends a shift early and files the inventory as incomplete. Retry recreates the same item set, sound routes, battery, tools, and power state. Progress, watched tapes, and settings are stored in `watchman.json` under Unity’s per-user persistent data directory.

## Implementation decisions

- Patrols listen for noise first. An alerted mascot can confirm a target inside its own torch cone with an unobstructed ray. Every mascot has a separate route, pursuit pace, hearing range, search duration, and spatial audio cue. Barnaby alone inspects hiding places close to the last noise or sighting.
- Walking over carpet is quieter than moving over tile, metal, and broken glass. Crouching suppresses footsteps. Fidgeting in cover makes a fabric rustle, including when the player is inside a locker. Closed walls shorten effective hearing distance.
- Each attempt has three throwables, one 16-second door brace, and one irreversible arcade blackout. The breaker switches off CRTs, fixtures, and the show speakers. The torch has about five minutes of charge while it is on.
- The arcade and office are the accessible areas in Night 1. The other wing doors and enclosure have physical shutters. One scripted scare occurs when the watchman is caught, followed by Retry and Quit to Title.
- Static geometry uses an occlusion-sampled irradiance texture per layout. The renderer batches nearby static props with shared materials and uses distance-based cabinet LODs. Mascot torches and the player torch are unshadowed realtime spots. The game caps at 60 fps and targets midrange Windows hardware. Hardware performance still needs measurement on a built player.
- All displayed game copy lives in `Assets/Resources/English.json`. [ASSETS.md](ASSETS.md) records sources and licences. [STORY.md](STORY.md) records the deployed clues and the campaign narrative brief.

## Verification and phase gate

`python Tools/check_content.py` checks localisation references, resource containers, and scene and asset GUIDs without Unity. The C# source was checked with Unity 6 reference assemblies and URP API signatures. Both custom shader passes were compiled separately against the pinned URP shader includes. Inventory, hearing attenuation, and progression bit flags passed managed-code checks.

The first Unity smoke launch stopped at **“No valid Unity Editor license found”** before Play Mode. Unity rendering, physical input, NavMesh behaviour, and the Windows player build still require verification in an activated editor. This is the Phase 1 source milestone. Nights 2–6, voiced testimonies, and the ending require the Phase 1 playability gate.

Run the in-engine smoke check from a shell with **an activated Unity 6000.0 editor**:

```sh
Tools/verify.sh /path/to/Unity
```

On Windows PowerShell, the equivalent is:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.0.85f2\Editor\Unity.exe" -batchmode -nographics -projectPath "$PWD" -logFile "shift-smoke.log" -barnSmokeTest -executeMethod PlayBarn.BarnBuild.HeadlessSmoke
```

The smoke check validates the office connection, approach paths to all five items, four agents on the NavMesh, raycast reach, drawer, hiding, door brace, breaker, throwable impact, noise alert, battery, pause, scare, retry, early exit, and save reload. It reports `PLAY_BARN_SMOKE_OK` on success. A manual Play Mode pass should also cover mouse capture, raycast prompt placement, tape playback, the handoffs between AI states, and audio and lighting on the gameplay camera.
