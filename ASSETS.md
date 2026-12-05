# Asset sources

Original art and sound made for Milo’s Play Barn are dedicated to the public domain under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). The bundled fonts retain their respective SIL Open Font License notices.

| Asset | Source URL or repository source | Licence |
| --- | --- | --- |
| Arcade, office, and show-stage geometry, signs, VHS prop, lockers, curtains, tables, crates, shutters, drawer, breaker, arcade machines, and evidence items | [ArcadeFloor.cs](Assets/Scripts/World/ArcadeFloor.cs), [Building.cs](Assets/Scripts/World/Building.cs), [BarnProps.cs](Assets/Scripts/World/BarnProps.cs), [VhsDeck.cs](Assets/Scripts/World/VhsDeck.cs) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| Barnaby, Pip, Hollow, and Milo models, joints, face poses, gait, and scare motion | [MascotRig.cs](Assets/Scripts/AI/MascotRig.cs) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| `Plaster.png`, `Terrazzo.png`, `Carpet.png`, `Fabric.png`, `Steel.png`, `Wood.png`, `Paper.png`, `Rubber.png`, `Noise.png` | [Original texture recipe](Tools/make_assets.py) and [Art](Assets/Resources/Art) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| `BarnabyPoster.png`, `ChildDrawing.png`, `ArchiveFrame01.png` | [Original illustrations](Tools/make_assets.py) and [Art](Assets/Resources/Art) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| Two footsteps per surface in `foot_Tile{0,1}.ogg`, `foot_Carpet{0,1}.ogg`, `foot_Steel{0,1}.ogg`, `foot_Wood{0,1}.ogg`, and `foot_Glass{0,1}.ogg` | [Original sound recipes](Tools/make_assets.py) and [Audio](Assets/Resources/Audio) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| `drawer.ogg`, `door.ogg`, `bar.ogg`, `can.ogg`, `plate.ogg`, `pickup.ogg`, `switch.ogg`, `fabric.ogg`, `stinger.ogg`, `static.ogg` | [Original sound recipes](Tools/make_assets.py) and [Audio](Assets/Resources/Audio) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| `tell_Barnaby.ogg`, `tell_Pip.ogg`, `tell_Hollow.ogg`, `tell_Milo.ogg`, `roomtone.ogg`, `showloop.ogg` | [Original sound and music recipes](Tools/make_assets.py) and [Audio](Assets/Resources/Audio) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| `BarlowCondensed-Bold.ttf`, by Jeremy Tribby | [Google Fonts source](https://github.com/google/fonts/tree/main/ofl/barlowcondensed) | [SIL OFL 1.1](Assets/Resources/Fonts/BarlowCondensed-OFL.txt) |
| `IBMPlexMono-Regular.ttf`, by IBM and Bold Monday | [Google Fonts source](https://github.com/google/fonts/tree/main/ofl/ibmplexmono) | [SIL OFL 1.1](Assets/Resources/Fonts/IBMPlexMono-OFL.txt) |
| Renderer data, URP post-processing resources, Unity primitive meshes | [Unity Graphics source](https://github.com/Unity-Technologies/Graphics/tree/6000.0/staging/Packages/com.unity.render-pipelines.universal) and [Unity Editor runtime](https://unity.com/releases/editor/whats-new/6000.0.85f2) | [Unity Companion License for URP](https://github.com/Unity-Technologies/Graphics/blob/6000.0/staging/Packages/com.unity.render-pipelines.universal/LICENSE.md) and [Unity Software Terms for the editor](https://unity.com/legal/editor-terms-of-service/software) |

`Tools/make_assets.py` regenerates the original PNG and Ogg assets with Python, Pillow, NumPy, and FFmpeg. The Unity project uses the checked-in files.
