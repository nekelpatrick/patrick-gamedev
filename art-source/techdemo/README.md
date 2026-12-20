# Tech demo art

Source art for the 2.5D tech demo in `game/Assets/TechDemo/`. Everything here except `props/` was
generated with Higgsfield as placeholder art, and none of it is meant to ship.

| Folder | What it holds | How it was made |
|---|---|---|
| `characters/` | painted character cards on a flat background | generated stills |
| `anim/` | one green-keyed clip per action: idle, walk, attack, bound or release | generated video; `tools/anim-sheet.py` cuts them into the sprite atlases the demo loads |
| `models/` | rigged character models and the clip models in `models/anim/` | generated 3D; `tools/glb-to-fbx.py` turns each into the FBX and texture maps under `game/Assets/TechDemo/Resources/TechDemo/Models/` |
| `textures/`, `decals/` | ground and material textures, a banner, corpse and bone decals | generated stills |
| `props/props.blend` | spear, kite shield, crossbow, pitchfork, ladle, maul, bucket and firewood | built in Blender from code by `tools/build-props.py` |

Most rigs and every clip model use Mixamo-style bone names (`mixamorig:Hips` and so on), which is
the naming the generator's auto-rig writes. The clips themselves were generated, not taken from
Mixamo, and no file carries a Mixamo take.
