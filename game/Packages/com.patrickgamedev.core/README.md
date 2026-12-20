# com.patrickgamedev.core

Patrick Gamedev Core, version 0.2.0. What changed in each version is in [CHANGELOG.md](CHANGELOG.md).

Code meant for every later game in this workspace: time control, game feel, sound made in code,
combat timing, sprite atlas animation, a clip player for 3D characters, humanoid ragdolls, an occluder fade, 2D spatial queries, procedural meshes and particles, debug
capture and telemetry, plus editor code for headless Windows builds and setup scripts. Code that only one game needs never
goes in here; it stays in that game's own assemblies. New code follows the Unity rules in the
workspace's `CLAUDE.md` and comes with EditMode tests.

## Add it to a project

The package lives at `game/Packages/com.patrickgamedev.core` in the patrick-gamedev repository.
Its `package.json` names Unity 6000.0 as the lowest version and depends on four built-in modules:
`com.unity.modules.audio`, `com.unity.modules.imageconversion`, `com.unity.modules.particlesystem`
and `com.unity.modules.screencapture`. The tests also need `com.unity.test-framework` in the
project, which the package does not declare. The Rendering module's shader also needs the Universal
Render Pipeline 17.5 or later (see Rendering below); the rest of the package works without it.

### Copy the folder into Packages

From the repository root, copy the whole folder, `.meta` files included:

```powershell
Copy-Item -Recurse game\Packages\com.patrickgamedev.core <project>\Packages\
```

Any package inside a project's `Packages` folder is embedded. It needs no entry in
`manifest.json`, the Test Runner loads its tests without a `testables` entry, and it goes into the
project's source control with everything else.

### Reference it from manifest.json

To share one copy between projects, merge a `file:` dependency into
`<project>/Packages/manifest.json`. A package outside the project's `Packages` folder also needs a
`testables` entry before the Test Runner loads its tests:

```json
{
  "dependencies": {
    "com.patrickgamedev.core": "file:../../patrick-gamedev/game/Packages/com.patrickgamedev.core"
  },
  "testables": ["com.patrickgamedev.core"]
}
```

The path after `file:` uses forward slashes. It is either absolute, with the drive letter right
after the prefix (`file:C:/path/to/repo/game/Packages/com.patrickgamedev.core`),
or relative to the project's `Packages` folder, where `..` is the project root. The example assumes
the project folder sits beside `patrick-gamedev`. Source: the Unity Manual pages Embedded
dependencies, Local folder or tarball paths, and Add tests to your package.

## Assemblies

| Assembly | Folder | Platforms | References |
|-|-|-|-|
| `PatrickGamedev.Core` | `Runtime/` | all | none |
| `PatrickGamedev.Core.Editor` | `Editor/` | Editor | `PatrickGamedev.Core` |
| `PatrickGamedev.Core.Tests` | `Tests/Editor/` | Editor | `PatrickGamedev.Core`, `PatrickGamedev.Core.Editor`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll` |

A game's runtime asmdef lists `PatrickGamedev.Core` in its references; an editor asmdef that uses
the build or setup code also lists `PatrickGamedev.Core.Editor`. Both are auto-referenced, so
scripts outside any asmdef can use them without a reference. The test assembly is not
auto-referenced and compiles only when `UNITY_INCLUDE_TESTS` is defined. Runtime types are in the
`PatrickGamedev.Core` namespace and editor types in `PatrickGamedev.Core.Editor`; the module
folders below are not namespaces, except Animation and Rendering, whose types are in
`PatrickGamedev.Core.Animation` and `PatrickGamedev.Core.Rendering`.

## Animation

| Type | What it does | Main entry point |
|-|-|-|
| `AtlasClip` | One clip of a sprite atlas, read from the atlas JSON: frame count, grid, playback rate, loop or one-shot, the source window and peak time, and the card rect. It works out every frame's texture scale and offset once, or inset by a number of texels of a given atlas size. | `TryParse(json, out clip, out error)`, `Cell(index)`, `Cell(index, width, height, insetTexels)` |
| `AtlasClipMode` | `Loop` or `OneShot`. | `AtlasClip.Mode` |
| `AtlasFrames` | Pure frame math: a cell's scale and offset in the atlas, inset by half a texel or more so bilinear taps stay in the cell, a card rect fitted into it, the frame of a looping clip at a clock time, the peak frame, the frame of a one-shot whose peak lands on an impact time, its recovery time, and a walk rate matched to ground speed. | `CellScaleOffset`, `FitCell`, `LoopFrame`, `StrikeFrame`, `StrikeRecover`, `StrideRate` |

An atlas is a grid of equal cells filled left to right and top to bottom. Its JSON is one object.
`AtlasClip` reads the keys below and skips any other key with a valid JSON value, so the extra
fields an export tool writes (source file, pivot, match error and the like) do no harm.

| Key | Required | Meaning |
|-|-|-|
| `frames` | yes | frames in the clip, a whole number from 1 up to `cols` times `rows` and at most `AtlasClip.MaxFrames` (4096) |
| `cols`, `rows` | yes | the grid, whole numbers of 1 or more |
| `fps` | yes | playback rate, finite and above 0 |
| `mode` | no, `"loop"` | `"loop"` or `"oneshot"` |
| `startSeconds`, `endSeconds` | no, 0 and `startSeconds` | the window of the source clip the frames came from; start is 0 or more and end is not before start |
| `peakSeconds` | no, none | the moment of the strike, inside that window; `null` means none |
| `cardRect` | no, `[0, 0, 1, 1]` | `[x, y, width, height]` of the card inside each cell, as shares of the cell in texture space (y up from the cell's bottom edge) |

Numbers follow the JSON grammar and are read with the invariant culture, so a machine set to a
comma decimal reads them the same. `TryParse` returns false, a null clip and a message when the
text is not a single JSON object, a key it reads appears twice, a required key is missing, a count
is not a whole number, `frames` is more than the grid holds or past 4096, the rate is not above 0, the mode is
unknown, the window is negative or reversed, the peak falls outside the window, or the card rect
leaves the cell. The constructor runs the same checks and throws `ArgumentException`.

`Cell(index)` and `CellScaleOffset` return scale x, scale y, offset x and offset y, the layout of a
texture's `_ST` vector, with frame 0 in the top-left cell; an index outside the clip clamps to the
nearest end. `PeakFrame` is the frame nearest the peak's share of the window, or the middle frame
when there is no peak or the window is empty.

An atlas without gutters bleeds: a bilinear tap on a cell's edge reads half the texel of the next
cell. The overloads `CellScaleOffset(index, cols, rows, atlasWidth, atlasHeight, insetTexels)` and
`Cell(index, atlasWidth, atlasHeight, insetTexels)` move every edge of the cell that many texels in
before the card rect is fitted; with `AtlasFrames.HalfTexel` each edge lands on the center of its
own outermost texel, so a full-resolution sample never reads the next cell. An inset wider than
half the cell collapses it to its center, and a size or inset that is not finite and above 0
leaves the cell as it is. Mipmaps average neighbouring cells together and their texels are wider
than the inset, so an atlas sampled this way should import without mipmaps.

`LoopFrame` wraps any clock, negative ones included, and returns frame 0 for a NaN or infinite
clock. `StrikeFrame` plays the frames before the peak over the seconds up to the impact, shows the
peak frame at the impact, plays the rest over the recovery and then holds the last frame.
`StrikeRecover` gives the recovery that keeps the windup's seconds per frame, held between a
minimum and a maximum. `StrideRate` is speed times the clip's cycle seconds over the meters one
cycle covers, held between a minimum and a maximum; without a cycle it returns the maximum.

```csharp
if (!AtlasClip.TryParse(atlasJson.text, out var clip, out var error))
{
    Debug.LogError(error);
    return;
}
var recover = AtlasFrames.StrikeRecover(clip.Frames, clip.PeakFrame, impactSeconds, 0.16f, 0.4f);
var frame = clip.IsLoop
    ? AtlasFrames.LoopFrame(clock, clip.Fps, clip.Frames)
    : AtlasFrames.StrikeFrame(attackSeconds, clip.Frames, clip.PeakFrame, impactSeconds, recover);
var st = clip.Cell(frame, atlas.width, atlas.height, AtlasFrames.HalfTexel);
material.mainTextureScale = new Vector2(st.x, st.y);
material.mainTextureOffset = new Vector2(st.z, st.w);
```

### Clip player

| Type | What it does | Main entry point |
|-|-|-|
| `ClipCrossfade` | Pure crossfade weights over a fixed number of slots. A fade starts from the blend the last one reached, eases with a smoothstep and ends with the target at 1 and every other slot at 0; the weights always sum to 1. | `FadeTo(slot, seconds)`, `Step(deltaTime)`, `Weight(slot)`, `Snap(slot)` |
| `ClipPlayer` | Plays named `AnimationClip`s on an `Animator` through a `PlayableGraph`, with no `AnimatorController` asset. A base layer crossfades between the clips; an optional overlay layer plays one overlay clip on top at a weight the caller drives, for a hit or a flinch. | `Play(slot, fadeSeconds, restart)`, `Tick(deltaTime)`, `SetSpeed`, `Seek`, `PlayOverlay`, `OverlayWeight`, `Dispose()` |

The graph runs on game time, so the `Animator` evaluates it every frame on its own. `Tick` steps the
crossfade and writes the mixer weights; call it once a frame. A null entry in the clip array is an
empty slot that `Play` refuses, so one slot layout can serve characters that lack some clips.
`IndexOf(name)` finds a slot by clip name. `Play` with `restart` rewinds the clip, which a one-shot
such as a strike needs; `Seek` jumps it to a time, for a strike that must land on a set moment.
`Evaluate(deltaTime)` steps the graph by hand, for tests and for a pose that must be current before
the next animation pass. `Pause` and `Resume` stop and restart the graph. `Dispose` destroys the
graph; call it from `OnDestroy`.

```csharp
var player = new ClipPlayer(animator, new[] { idle, walk, run, strike }, new[] { flinch }, name);
player.Play(1, 0.15f);
player.SetSpeed(1, AtlasFrames.StrideRate(speed, walk.length, stride, 0.6f, 1.8f));
player.Tick(Time.deltaTime);
```

## Audio

| Type | What it does | Main entry point |
|-|-|-|
| `SfxSynth` | Makes mono sample arrays in code (tone sweeps, smoothed noise, additive partials), overlays and mixes them, and turns them into an `AudioClip`. | `Tone`, `Partials`, `ToClip` |
| `SfxDsp` | Filters and shapes sample arrays (low and high pass, envelopes, saturation, mixing, crossfaded loops) and generates whooshes, bells, voices and crackle. | `Whoosh`, `Bell`, `LowPass`, `Loop` |
| `PitchLadder` | Returns a pitch one semitone higher for each call inside a time window, up to a cap, and starts over after a longer gap. | `Next(now)` |
| `SfxPlayer` | A component with a fixed set of 2D `AudioSource` voices, used in turn. | `Create(parent, voices)`, `Play(clip, volume, pitch, pan)` |
| `VoiceAllocator` | Picks the voice for a sound key: that key's oldest voice once the key is at its limit, otherwise a free voice, otherwise the one that ends soonest. | `Claim(key, now, seconds)` |
| `ScreenPan` | Stereo pan and gain from a position on screen: pan follows x, gain drops outside the frame and toward its top, and a fixed gain applies behind the camera. | `Evaluate(camera, world, out pan, out gain)` |
| `DuckEnvelope` | A gain that falls to a set depth while a hold lasts and then comes back, at set attack and release times. | `Duck(now, holdSeconds)`, `Step(now, deltaTime)` |
| `MusicPlayer` | A looping music bed with fades, and a stinger that ducks the bed for the stinger's length. | `Create`, `PlayBed`, `PlayStinger`, `FadeBed` |
| `SampleRecorder` | A fixed buffer of interleaved samples that `AudioCaptureTap` fills from `OnAudioFilterRead`; it stops when full and encodes to WAV. | `Start()`, `Write(data, channels)`, `ToWav(sampleRate)` |
| `WavWriter` | Encodes float samples as 16-bit PCM WAV and writes the file through a temporary `.part` file. | `Encode16`, `Write` |
| `BatchSilence` | Sets `AudioListener.volume` to 0 whenever the editor runs in batch mode, on editor load and again on entering Play mode, so test and setup runs make no sound. Players keep their audio. | `Apply(silent)` |

Sound made in code, with the pitch climbing on chained pickups:

```csharp
var sfx = SfxPlayer.Create(transform, 8);
var pickup = SfxSynth.ToClip("pickup", SfxSynth.Tone(660f, 990f, 0.08f, 25f));
var ladder = new PitchLadder();
sfx.Play(pickup, 0.6f, ladder.Next(Time.unscaledTime));
```

Music with ducking. With these numbers the bed falls to 0.35 of its volume over 0.08 s while the
stinger plays, then comes back over 0.6 s. Fades and ducking run on unscaled time, and both audio
sources ignore `AudioListener.pause`.

```csharp
var music = MusicPlayer.Create(transform, 0.35f, 0.08f, 0.6f);
music.PlayBed(bedClip, 0.8f, 2f);
music.PlayStinger(stingerClip, 1f);
music.FadeBed(0f, 3f);
```

## Combat

| Type | What it does | Main entry point |
|-|-|-|
| `ChargeMeter` | Charges that refill one at a time, each a set number of seconds after the last. | `TryUse(now)`, `Available(now)`, `SecondsToNext(now)` |
| `ComboCounter` | Counts hits that land within a window of each other and keeps the best count. | `Hit(now)`, `Count(now)`, `Break()` |
| `AttackChain` | Runs a chain of attack steps with a press buffer and a grace window, and calls a handler when a step starts, on each tick, at the hit frame and when the chain ends. | `Press()`, `Tick(now, deltaTime)` |
| `AttackStep` | Serialized timing for one step: its duration and the time of its hit frame. | `Duration`, `HitAt` |
| `AttackStepData` | ScriptableObject with the steps, the share of a step after which a press queues the next one, and the grace seconds. | `Create(bufferOpens, graceSeconds, steps)`, or the asset menu Patrick Gamedev > Combat > Attack Step Data |
| `IAttackChainHandler` | The callbacks a game implements for `AttackChain`. | `OnHitFrame(step)` |

`AttackChain` applies nothing itself: each callback gets the step index, and the game keeps its
own values for each step (damage, reach, hitstop and the like) and looks them up by that index. A
press before the buffer share of a step is dropped. A tick that runs past the end of a step gives
that step only the time it had left and carries the rest into the next step, and the grace window
counts from the step's end.

## Debug

| Type | What it does | Main entry point |
|-|-|-|
| `CommandLine` | Reads player arguments, case-insensitive: whether a flag is there, the value after it (null when the next token is another flag; a negative number stays a value), or that value as a float or int with a fallback. | `Has`, `Value`, `Float`, `Int`, `IsFlag` |
| `FrameProbe` | Samples frame times after a warmup and appends the stats to a file as JSON lines. | `-perf` and the flags below |
| `AutoShot` | Saves screenshots at set times after startup, then quits. | `-autoshot` and the flags below |
| `AudioCapture` | Records what the active `AudioListener` hears and writes it as a 16-bit WAV. | `-autoaudio` and the flags below |
| `AudioCaptureTap` | The component `AudioCapture` puts on the listener; it hands `OnAudioFilterRead` data to a `SampleRecorder`. | `Recorder` |
| `CameraCapture` | Renders a camera at a given size into a `Texture2D`, PNG bytes or a PNG file. | `SavePng(camera, width, height, path)` |

`FrameProbe`, `AutoShot` and `AudioCapture` start themselves after the first scene loads when their
flag is on the player's command line, so a game adds no code for them. `FrameProbe` and `AutoShot`
count their seconds from the second frame the player runs, so a slow first frame that builds the
world does not use up the warmup.

| Flag | Default | Effect |
|-|-|-|
| `-perf <file>` | off | start `FrameProbe`, with vsync off and `Application.targetFrameRate` at -1 |
| `-perfVsync` | off | with `-perf`, keep vsync on (vsync count 1) |
| `-perfLabel <name>` | `perf` | the `run` value of each line |
| `-perfWarmup <s>`, `-perfSeconds <s>` | 5, 20 | seconds skipped, then seconds sampled |
| `-perfHitchMs <ms>` | 16.7 | frame time that counts as a hitch |
| `-perfQuit` | off | quit after writing the stats, or after logging why they could not be written |
| `-autoshot <dir>` | off | start `AutoShot`; files are `shot-00.png`, `shot-01.png` and so on |
| `-autoshotDelay <s>`, `-autoshotInterval <s>`, `-autoshotCount <n>` | 5, 10, 3 | shot n is taken delay plus n times interval seconds of unscaled time after the second frame |
| `-autoshotKeep` | off | keep running; without it the player quits 1 s after the last shot |
| `-autoaudio <file>` | off | start `AudioCapture` |
| `-autoaudioSeconds <s>` | 90 | seconds recorded, held between 1 and 600, and fewer when the buffer and its WAV would pass 384 MiB (about 174 s of 7.1 at 48 kHz) |

```powershell
.\MyGame.exe -perf runs\perf.jsonl -perfLabel smoke -perfSeconds 30 -perfQuit
```

`FrameProbe` writes when the sampled seconds end or the player quits, one line per value in
`RunLog`'s format: `frames`, `avg_ms`, `p99_ms`, `p99_frames`, `max_ms`, `over_budget`, `vsync`,
`refresh_hz`, `vsync_held`, `gc_collections`, the CPU and render averages, `sampled_s` and
`complete` (1 when the sampled seconds ended, 0 when the player quit first), then a line for each
of the first 24 frames over the hitch budget, stamped with the second that frame began,
`hitch_gc_ms` when a garbage collection ran in that frame or the one before and `hitch_ms`
otherwise. In this workspace `tools\play-build.ps1` passes the `-perf` and `-autoshot`
flags for you (see `docs/DEV.md`).

## Feel

| Type | What it does | Main entry point |
|-|-|-|
| `TraumaShake` | Camera shake from a trauma value between 0 and 1 that decays each tick; the offset and angle it returns grow with trauma squared, and the game applies them to its camera. | `Add(amount)`, `Tick(deltaTime)`, `Offset(time)`, `Angle(time)` |
| `CriticalSpring` | One critically damped spring step for a `float`, `Vector2` or `Vector3`, and the velocity kick that makes a spring at rest peak at a given offset. | `Step(ref value, ref velocity, target, frequency, deltaTime)`, `ImpulseForPeak(peak, frequency)` |

## Fx

| Type | What it does | Main entry point |
|-|-|-|
| `ParticleBuilder` | Builds `ParticleSystem` objects from code: a bare world-space layer, setters for the main, emission, shape, color, size, noise, velocity, drag, collision, sub-emitter and renderer settings, and three looping presets that return null without a material. | `Layer`, `Burst`, `Flames`, `Embers`, `Smoke` |
| `ParticleGradients` | Gradients for color over lifetime. | `Fade`, `Cool`, `Fire`, `Blink`, `Flare`, `Puff` |

## Physics

| Type | What it does | Main entry point |
|-|-|-|
| `HumanoidBoneMap` | The bones of a humanoid, by `HumanBodyBones`, read from a human `Animator` or set by hand. | `FromAnimator(animator)`, `Set(bone, transform)`, `Complete` |
| `HumanoidRagdoll` | Builds a ragdoll on those bones: a `Rigidbody` on the hips, the torso (the chest, or the spine without one), the head, both upper and lower legs and both upper and lower arms, a box for the pelvis and torso, a sphere for the head, a capsule per limb, and a `CharacterJoint` from each part to its parent. It switches the body between animated and simulated. | `Build(root, bones, settings)`, `SetAnimated()`, `Simulate(velocity)`, `AddVelocity`, `Freeze()`, `Resting(speed)` |
| `RagdollSettings` | Total mass, physics material and layer, interpolation, damping and the depenetration speed cap. | `RagdollSettings.Default`, `WithMass`, `WithMaterial` |
| `RagdollLimit`, `RagdollAxis` | One joint's twist and swing limits, its axes in the body's frame, and the limb radius as a share of its length. | `HumanoidRagdoll.Limit(bone)` |
| `RagdollBudget` | Caps how many ragdolls simulate at once. Admitting one past the cap freezes the oldest and hands it back. | `Admit(ragdoll)`, `Release(ragdoll)`, `ReleaseStill()` |
| `IRagdoll`, `RagdollState` | What the budget needs from a ragdoll, and its three states. | `Simulating`, `Freeze()` |

`Build` returns null and adds nothing when a required bone is missing (`HumanoidRagdoll.CanBuild`).
Building twice reuses the components it added the first time. The masses follow a fixed share
per part, scaled so they sum to the settings' total; the joint limits follow Unity's ragdoll
wizard. The body's frame comes from the root's up axis and the line between the upper arms, so a
model in a T or A pose works, and each joint axis snaps to the bone's nearest local axis.

A built ragdoll starts animated: kinematic bodies with collisions off, so the clip player drives
the bones and nothing collides. `Simulate` turns on the colliders, makes the bodies dynamic, ignores
collisions between its own parts and gives every part the velocity passed in; `AddVelocity` adds a
blow to one part. `Freeze` makes the bodies kinematic where they lie and keeps their colliders, so
a body others fall on stays solid; `Freeze(false)` drops the colliders too. `Resting(speed)` is true
once no part moves faster than that.

```csharp
var bones = HumanoidBoneMap.FromAnimator(animator);
var ragdoll = HumanoidRagdoll.Build(animator.transform, bones, RagdollSettings.Default.WithMass(80f));
animator.enabled = false;
ragdoll.Simulate(hitDirection * 4f);
budget.Admit(ragdoll);
```

Types in this module live in the `PatrickGamedev.Core` namespace, like the other modules, so they
do not hide `UnityEngine.Physics`.

## Procedural

| Type | What it does | Main entry point |
|-|-|-|
| `MeshBuilder` | Builds a `Mesh` from quads, triangles, boxes, slopes, beams, spikes, shafts, lathed profiles, rocks and chain links, with vertex colors, scaled UVs and submeshes. | `Begin(submeshCount)`, the shape methods, then `ToMesh(name)` or `WriteTo(mesh)` |

`Place`, `Paint`, `Tile` and `Submesh` set the transform, vertex color, UV scale (one tile per
`meters`) and submesh for the shapes that follow. `WriteTo` switches to 32-bit indices past 65,000
vertices.

## Random

| Type | What it does | Main entry point |
|-|-|-|
| `SeededRandom` | Deterministic generator from an int seed: floats in [0, 1), ranges, and points on or inside the unit circle. | `Value()`, `Range(min, max)`, `InsideUnitCircle()` |
| `LatticeNoise` | Integer hashes in [0, 1), smooth value noise in 1D and in 2D (which tiles when given a period), a sum of 2D octaves, and a smooth 3D field. | `Value`, `Fbm`, `Hash`, `Field` |

## Rendering

| Type | What it does | Main entry point |
|-|-|-|
| `OccluderFade` | Feeds the camera-to-target cone to the fade shader through two global vectors, turns the fade off, and tells whether a shader kept its own forward pass. | `Feed(target, cone)`, `Clear()`, `IsOn`, `IsReady(shader)` |
| `OccluderFadeCone` | The cone's settings and its math, the same as the shader's: how much a point between the camera and the target fades, and the share of its pixels the dither drops. | `new OccluderFadeCone(radius, keep, inner, margin)`, `Amount`, `Discard` |
| `OccluderFadeSwap` | Makes a fade copy of each material once, at load, and swaps renderers onto the copies. Source materials and assets stay untouched. | `FadeOf(material)`, `Swap(renderer)`, `Release()` |

The shader `PatrickGamedev/OccluderFade` (`Runtime/Rendering/Shaders/OccluderFade.shader`) is the
Universal Render Pipeline's opaque Lit, metallic workflow with the normal map and alpha clip paths
always on, plus a dither that drops the pixels of anything between the camera and the target. The forward, depth
and depth-normals passes dither, so ambient occlusion and the depth prepass see the same holes;
the shadow pass does not, so a faded prop still casts its shadow. It takes over URP's LOD
cross-fade hook, so a material on it loses LOD cross-fading. Its SubShader declares
`com.unity.render-pipelines.universal` 17.5 as a package requirement. Without URP, or with an older
one, Unity strips that SubShader and the shader runs URP's error fallback, which still reports
`isSupported`. `OccluderFade.IsReady` looks for a `UniversalForward` pass instead, in every
SubShader the shader holds rather than only the active one: until the pipeline renders its first
frame, `Shader.globalRenderPipeline` is empty and the active SubShader is the fallback, so a scene
built in its first frame would otherwise fade nothing. `OccluderFadeSwap` fades nothing unless
that pass is there. A fade copy of a material
without `_ALPHATEST_ON` gets `_Cutoff` 0, so it clips nothing; a cutout material keeps its cutoff,
and its shadow keeps the holes. Emission, parallax, detail maps and the specular workflow are not
compiled in. `OccluderFadeSwap` leaves transparent materials alone (render queue above
`GeometryLast`, 2500), and the source shader name it is given (`Universal Render Pipeline/Lit`
in practice) keeps other shaders out.

The cone runs from the camera to the target. Its radius grows from 0 at the camera to `radius` at
the target; inside `inner` times that radius a point fades fully, and the edge softens out to the
radius. The fade stops `margin` before the target, with a soft band of another `margin` in front
of it, so the target's own ring and the ground at its feet stay solid. `keep` is the share of
pixels a fully faded point keeps, so the prop dithers instead of vanishing. The fade is off while
the target is closer to the camera than `OccluderFadeCone.MinFocusDistance` (0.5 m), and `Feed`
turns it off for a target that is not finite. `Amount` and `Discard` mirror the shader, so a game
can test its settings in an EditMode test.

The shader must be in the build: reference it from a material the build already loads (in
`Resources/`, or on a serialized field) or add it to Always Included Shaders. A game keeps its own
choice of what fades:

```csharp
public sealed class HeroFade : MonoBehaviour
{
    [SerializeField] private Material _fadeTemplate;
    [SerializeField] private Renderer[] _props;
    [SerializeField] private Transform _hero;
    [SerializeField] private float _radius = 2.6f;

    private OccluderFadeSwap _swap;
    private OccluderFadeCone _cone;

    private void Awake()
    {
        _swap = new OccluderFadeSwap(_fadeTemplate.shader, "Universal Render Pipeline/Lit");
        _swap.Swap(_props);
        _cone = new OccluderFadeCone(_radius, 0.2f, 0.55f, 0.7f);
    }

    private void LateUpdate()
    {
        OccluderFade.Feed(_hero.position + Vector3.up, _cone);
    }

    private void OnDestroy()
    {
        OccluderFade.Clear();
        _swap.Release();
    }
}
```

`FadeOf` returns the same copy for the same material, returns a material it cannot fade unchanged,
and returns a copy it made as it is, so `Swap` on a renderer twice swaps nothing the second time.
Swap before static batching combines the renderers. `Release` destroys the copies; renderers that
still use them render with a missing material.
## Spatial

| Type | What it does | Main entry point |
|-|-|-|
| `SpatialHash2D` | Buckets 2D points into grid cells for radius queries and nearest lookups. Points cannot move, so refill it with `Clear` and `Insert` when they do. | `Insert`, `Query`, `Nearest` |
| `ISpatialFilter` | A struct filter that decides which points `Nearest` and the weighted `Separation` accept. | `Accept(index, position)` |
| `Steering2D` | Crowd separation over a `SpatialHash2D` (by spacing, or weighted by radius and mass), arrival speed, turning toward a direction, and box bounds. | `Separation`, `ArriveSpeed`, `Turn`, `Confine` |
| `CircleObstacles2D` | Static circles that push a body out, with optional bounce, and bend a heading around the circles ahead. When its passes leave the body inside, as in the crotch between two overlapping circles, `PushOut` moves it to the nearest clear point on their rims or crossings. | `Add`, `AddLine`, `PushOut`, `IsClear`, `Steer` |
| `Arc2D` | Whether a point is within reach and inside an arc in front of an origin; points within the inner radius always count. | `Contains(point)` |
| `ScreenEdge` | Pins an off-screen target to the edge of a rectangle and gives the angle toward it in degrees. | `TryPin(center, halfExtents, target, out position, out degrees)` |

```csharp
var hash = new SpatialHash2D(1f);
var found = new int[64];
hash.Clear();
var index = hash.Insert(position);
var count = hash.Query(center, 2f, found);
var nearest = hash.Nearest(center, 8f);
```

After `Clear`, `Insert` returns indices from 0 in insertion order and grows its arrays when full.
`Query` fills the caller's buffer and stops when it is full; its overload with `out bool truncated`
says whether a match did not fit. `Nearest` returns -1 when nothing is in range. Neither allocates.

## Telemetry

| Type | What it does | Main entry point |
|-|-|-|
| `RunLog` | Collects named, timed events with a value and writes them as JSON lines with the keys `run`, `t`, `e` and `v`. | `Begin(runId)`, `Mark(eventName, time, value)`, `AppendTo(path)` |
| `FrameTimeStats` | Keeps the last `capacity` frame times for average, max, percentile and over-budget counts, and a count, average and max over every sample added. | `Add(seconds)`, `PercentileMs(percentile)`, `TotalAverageMs()` |
| `SectionTimer` | Times one section of a frame with `Stopwatch` and keeps the last and the worst time, without allocating. | `Begin()`, `End()`, `MaxMs` |

## Text

| Type | What it does | Main entry point |
|-|-|-|
| `IntStrings` | A table of strings for 0 up to count minus 1, built once from a format string, with fixed texts for values below and above that range. | `Of(value)`, `Clamped(format, count)` |

## Time

| Type | What it does | Main entry point |
|-|-|-|
| `TimeScaleArbiter` | Decides the time scale: 0 while any owner holds a pause, `HitstopScale` during hitstop, `BaseScale` otherwise. | `SetPaused(owner, paused)`, `RequestHitstop(now, seconds)`, `Evaluate(now)` |
| `TimeControl` | Holds the shared arbiter and writes `Time.timeScale` from it every frame, on unscaled time. | `Ensure()`, `Hitstop(seconds)`, `Arbiter` |
| `SlowMotionStack` | Overlapping slow-motion requests, each easing back to 1 over its ramp-out; the lowest active scale wins. It returns a scale and does not set `Time.timeScale`. | `Request(scale, seconds, rampOutSeconds, now)`, `Evaluate(now)` |
| `KeyedCooldown` | One cooldown per integer key, on a `double` clock. | `TryUse(key, now)`, `Remaining(key, now)` |
| `PhaseClock` | Steps through a list of phase durations and returns how many phases each tick crossed. | `Tick(deltaTime)`, `Index`, `PhaseProgress` |

```csharp
TimeControl.Ensure();
TimeControl.Hitstop(0.06f);
TimeControl.Arbiter.SetPaused(this, true);
TimeControl.Arbiter.SetPaused(this, false);
```

`Ensure` creates the single `TimeControl` object, kept across scene loads, which writes
`Time.timeScale` from `Arbiter.Evaluate` every frame; nothing else in the package writes it.
Hitstop requests do not stack: the latest end time wins, and `HitstopScale` is 0 until set. Each
pause owner is released on its own, so `SetPaused` throws on a null owner.

## Editor

| Type | What it does | Main entry point |
|-|-|-|
| `BuildTools` | Builds the scenes enabled in Build Settings into a 64-bit Windows player and writes `build-info.txt` beside it. | `BuildWindows()` through `-executeMethod` |
| `SetupRun` | Runs named setup steps, logs each one, collects the steps that throw, and throws at the end if any did. | `Begin(prefix)`, `Guard(label, step)`, `End()` |
| `SetupLog` | A log with a prefix that counts changes and warnings. | `Change(message)`, `Warn(message)`, `Ensure(alreadyRight, label, fix)` |
| `AssetWriter` | Creates folders, writes files and configures materials under `Assets/` or `Packages/`, changing nothing that already matches and logging each change. | `EnsureFolder`, `WriteBytesIfChanged`, `EnsureMaterial` |
| `SerializedFieldWriter` | Sets serialized fields by property path, logs each value it changes, and warns about a field that is missing or of another type. | `Float`, `ObjectReference` and the other setters, then `Apply()` |

A setup step in an editor script:

```csharp
var run = SetupRun.Begin("MyGame setup: ");
run.Guard("ground material", () => AssetWriter.EnsureMaterial("Assets/Materials/Ground.mat", shader, m => m.color = Color.gray));
run.End();
```

`SetupRun.ChangesOnSecondRun(step)` runs a step twice and returns the changes the second run made,
so an EditMode test can check that a step changes nothing when it runs again.

The Windows build, from the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File tools\build.ps1 -ProjectPath <project> -OutputDir <dir>
```

`tools\build.ps1` runs `PatrickGamedev.Core.Editor.BuildTools.BuildWindows` through
`-executeMethod` and passes `-OutputDir` on as `-buildOutput`. The method also reads
`-productName <name>` and `-developmentBuild`. A relative `-buildOutput` is resolved against the project
root, and without it the build goes into `Builds` under the project root. The player lands in
`<dir>\Windows\<productName>.exe`. Unity exits 2 when no scene is enabled, when a flag has no value or
when the output sits inside `Assets`, `Library`, `Packages`, `ProjectSettings`, `Temp` or
`UserSettings`, and 1 when the build fails.

## Run the EditMode tests

The tests are in `Tests/Editor`. From the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File tools\run-tests.ps1 -ProjectPath <project> -Platform EditMode
```

| Parameter | Default | Meaning |
|-|-|-|
| `-ProjectPath` | `<repo>\game` | the Unity project that holds the package |
| `-Platform` | `EditMode` | `EditMode` or `PlayMode` |
| `-UnityPath` | auto | `Unity.exe` to use; otherwise `UNITY_EDITOR_PATH`, then the Hub install of the version in `ProjectVersion.txt` |
| `-TimeoutMinutes` | 30 | stop Unity and exit 4 after this many minutes |
| `-Filter` | none | passed to Unity as `-testFilter` |

Results land in `Artifacts\tests\EditMode\`: `results.xml`, which is the ground truth, and
`test.log`. The script exits 0 when every test passed, 2 when one failed, 3 on a run error (no
project or editor, no valid `results.xml`, or zero tests), 4 on timeout and 1 on a bad parameter or
a script error. Close the editor on that project first, since a batch run cannot open a project
the editor holds.
