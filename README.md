# patrick-gamedev

A Unity game in pre-production, working title Vigiai. By day you command what is left of a holy
order against a blight that came up out of the order's own mines. By night you are a wolf, and you
go down into the mouths it opens in the ground. The design documents stay outside this repository.

## What runs today

`game/` is a Unity 6000.5.2f1 project on URP. Its first scene, `Assets/TechDemo/TechDemo.unity`, is
the 2.5D tech demo. The commander leads the order through three regions, the Campos, the Aldeia and
the Abadia, and closes the blight mouth in each while waves of the taken climb out of it. Cyst walls
seal the Aldeia and the Abadia and break only while they pulse, and black roots make the ground
hard to cross. Each level adds a recruit of your choice: a templar, a crossbowman or a chaplain.
When the commander falls, the nearest man dies covering him; the third fall, or a fall with no one
near, ends the run. The night, the wolf, the held villager and the heralds are in the code but out
of play behind switches.

The scene builds its world from code when it plays, and its tunables are serialized fields on its
components. The in-game text is in Brazilian Portuguese.

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move | WASD or arrows | left stick |
| Attack | Space or left click | A |
| Dash | Left Shift or right click | B |
| Pick a recruit | 1, 2 or 3, or a click | X, Y or B |
| Zoom | mouse wheel | bumpers |
| Restart | R | Start |

| Scene | What it is |
|---|---|
| `Assets/Scenes/SampleScene.unity` | the 2D horde prototype (code in `Assets/Scripts/Prototype/`) that proved 1,000 enemies and an army under 16.7 ms a frame with pooled objects |

A 3D vertical slice built on CC0 and CC BY art followed the tech demo. It is set aside on the
`slice-3d` branch.

The code the scenes share lives in `game/Packages/com.patrickgamedev.core/`, an embedded package
meant for this game and the next: audio, particles, combat timing, feel, spatial queries, ragdolls,
telemetry, debug capture and headless build tools, each with EditMode tests. Its README documents
every module.

## Run it

You need Windows, Unity 6000.5.2f1 and Git LFS. Install Git LFS before cloning, or the art and
models arrive as pointer files. Open `game/` in Unity Hub and play `Assets/TechDemo/TechDemo.unity`,
or use the scripts below from the repository root.

```powershell
powershell -ExecutionPolicy Bypass -File tools\setup-git.ps1
powershell -ExecutionPolicy Bypass -File tools\doctor.ps1
powershell -ExecutionPolicy Bypass -File tools\run-tests.ps1 -Platform EditMode
powershell -ExecutionPolicy Bypass -File tools\build.ps1
```

`setup-git.ps1` installs Git LFS hooks, enables long paths and registers the UnityYAMLMerge driver.
`doctor.ps1` only reads and reports. Test results land in `Artifacts/` as `results.xml`, and the
build lands in `Artifacts\builds\Windows\`. `play-build.ps1` runs a build off screen and muted, and
records frame times, screenshots and log errors. Each PowerShell script in `tools/` declares its
parameters in a `param` block at the top. The Python scripts in `tools/` need Python 3, and
`glb-to-fbx.py` and `build-props.py` run inside Blender.

## Art and sound

| What | Source |
|---|---|
| Characters, models, textures and decals | generated with Higgsfield as placeholders, see `art-source/techdemo/README.md` |
| Spear, shield, crossbow, pitchfork, ladle, maul, bucket, firewood | built in Blender from code by `tools/build-props.py` |
| Sound effects | synthesized in code |

None of the generated art is meant to ship. No license is granted for the code and the original
sounds in this repository.
