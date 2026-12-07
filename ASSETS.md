# Asset sources

Original art and sound made for Milo’s Play Barn are dedicated to the public domain under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). The bundled fonts retain their respective SIL Open Font License notices.

| Asset | Source URL or repository source | Licence |
| --- | --- | --- |
| Building geometry, including the arcade, office, show stage, ball pit, party rooms, maintenance, and their props | [ArcadeFloor.cs](Assets/Scripts/World/ArcadeFloor.cs), [BarnWings.cs](Assets/Scripts/World/BarnWings.cs), [Building.cs](Assets/Scripts/World/Building.cs), [BarnProps.cs](Assets/Scripts/World/BarnProps.cs), [VhsDeck.cs](Assets/Scripts/World/VhsDeck.cs) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| Scare staging, light choreography, and cues | [ScareSequence.cs](Assets/Scripts/AI/ScareSequence.cs) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| Linked arcade passage, shutters, and two procedural statue models and animations | [ArcadeAnnex.cs](Assets/Scripts/BarnArcade/ArcadeAnnex.cs), [ArcadeStatueModel.cs](Assets/Scripts/BarnArcade/ArcadeStatueModel.cs), [ArcadeStatueScare.cs](Assets/Scripts/BarnArcade/ArcadeStatueScare.cs) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| Office telephone built from Unity primitives and existing game materials | [OfficePhone.cs](Assets/Scripts/World/OfficePhone.cs) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| Plaster, terrazzo, carpet, wood, steel, fabric, rubber, paper, and CRT static textures | [Runtime texture recipes](Assets/Scripts/World/BarnTextures.cs) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| `BarnabyPoster.png`, `ChildDrawing.png`, `ArchiveFrame01.png` | [Original illustrations](Tools/make_assets.py) and [Art](Assets/Resources/Art) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| Two footsteps per surface in `foot_Tile{0,1}.ogg`, `foot_Carpet{0,1}.ogg`, `foot_Steel{0,1}.ogg`, `foot_Wood{0,1}.ogg`, and `foot_Glass{0,1}.ogg` | [Original sound recipes](Tools/make_assets.py) and [Audio](Assets/Resources/Audio) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| `drawer.ogg`, `door.ogg`, `bar.ogg`, `can.ogg`, `plate.ogg`, `pickup.ogg`, `switch.ogg`, `fabric.ogg`, `stinger.ogg`, `static.ogg` | [Original sound recipes](Tools/make_assets.py) and [Audio](Assets/Resources/Audio) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| `tell_Barnaby.ogg`, `tell_Pip.ogg`, `tell_Hollow.ogg`, `tell_Milo.ogg`, `roomtone.ogg`, `showloop.ogg` | [Original sound and music recipes](Tools/make_assets.py) and [Audio](Assets/Resources/Audio) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| Supplemental footstep variations for wood, metal, glass, tile, carpet, and dirt | [Runtime audio recipes](Assets/Scripts/Core/BarnCues.cs) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| Barnaby’s knocks, Hollow’s drag, and Milo’s music box | [Runtime audio recipes](Assets/Scripts/Core/BarnCues.cs) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| `BarlowCondensed-Bold.ttf`, by Jeremy Tribby | [Google Fonts source](https://github.com/google/fonts/tree/main/ofl/barlowcondensed) | [SIL OFL 1.1](Assets/Resources/Fonts/BarlowCondensed-OFL.txt) |
| `IBMPlexMono-Regular.ttf`, by IBM and Bold Monday | [Google Fonts source](https://github.com/google/fonts/tree/main/ofl/ibmplexmono) | [SIL OFL 1.1](Assets/Resources/Fonts/IBMPlexMono-OFL.txt) |
| `MetalMania-Regular.ttf` and its TextMeshPro SDF atlas, by the Metal Mania Project Authors | [Google Fonts source](https://github.com/google/fonts/tree/main/ofl/metalmania) | [SIL OFL 1.1](Assets/Resources/Fonts/MetalMania-OFL.txt) |
| TextMeshPro mobile SDF shader and settings resources | Unity UI 2.0.0, TextMeshPro Essential Resources | [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) |
| Renderer data, URP post-processing resources, Unity primitive meshes | [Unity Graphics source](https://github.com/Unity-Technologies/Graphics/tree/6000.0/staging/Packages/com.unity.render-pipelines.universal) and [Unity Editor runtime](https://unity.com/releases/editor/whats-new/6000.0.85f2) | [Unity Companion License for URP](https://github.com/Unity-Technologies/Graphics/blob/6000.0/staging/Packages/com.unity.render-pipelines.universal/LICENSE.md) and [Unity Software Terms for the editor](https://unity.com/legal/editor-terms-of-service/software) |

`Tools/make_assets.py` generates the illustrated PNGs and Ogg assets with Python, Pillow, NumPy, and FFmpeg.

## Supplied expansion assets

| Asset | Source | License recorded in delivery |
| --- | --- | --- |
| Barnaby, Pip, Hollow, and Milo articulated GLBs and `MascotParts.cs` | User attachment `Barn_Arcade_Articulated_Mascots (1).zip` | Unspecified |
| Barn Arcade layout, palette, base-color and normal textures, sliding-door audio, and `BarnManualDoor.cs` | User attachment `Barn_Arcade_Unity_Environment.zip` | Unspecified |
| Eight spoken and scream recordings in [Assets/BarnArcade/Audio](Assets/BarnArcade/Audio) | User attachment `mascot_voices.zip`, transcoded from Opus to Vorbis for Unity import | Unspecified |
| Pip V3 GLB and its doll scream and breaking metal cues | User attachment `Pip_V3.zip` | Unspecified |

### Linked arcade atmosphere

| Use | Source | License |
| --- | --- | --- |
| Concrete wall and ceiling color, normal, and roughness | [AmbientCG Concrete030](https://ambientcg.com/view?id=Concrete030) | CC0 1.0 |
| Rusted hardware and claw assembly color, normal, and roughness | [AmbientCG Metal064](https://ambientcg.com/view?id=Metal064) | CC0 1.0 |
| Checker tile color, normal, and roughness, with increased color contrast | [AmbientCG Tiles139](https://ambientcg.com/view?id=Tiles139) | CC0 1.0 |

The torn Milo poster, cable runs, CRT stacks, warning stripes, neon fixtures, salvaged claw,
and electrician's tools are original to this project. Claw and Switch reuse the existing
Milo and Barnaby rigs. Their positional footsteps are generated in `BarnCues.cs`.
