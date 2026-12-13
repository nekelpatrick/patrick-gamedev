# Changelog

Notable changes to `com.patrickgamedev.core`, newest first, in the
[Keep a Changelog](https://keepachangelog.com/) format. Version numbers are the `version` field of
`package.json`.

## [Unreleased]

### Added

- Rendering, a new module with its own namespace, `PatrickGamedev.Core.Rendering`: an occluder
  fade that dithers away what stands between the camera and a target. `OccluderFade` feeds the
  cone to the shader through the globals `_OccluderFadeFocus` and `_OccluderFadeShape`;
  `OccluderFadeCone` holds its settings and mirrors the shader's math, so EditMode tests reach it;
  `OccluderFadeSwap` makes one fade copy per opaque or cutout material at load and swaps renderers
  onto the copies; and the shader `PatrickGamedev/OccluderFade` keeps URP's Lit look, alpha clip
  included, and declares URP 17.5 as a package requirement. `OccluderFade.IsReady` refuses a
  shader that lost that SubShader and runs URP's error fallback, which still reports `isSupported`;
  it scans every SubShader, so it also answers true before the pipeline's first frame sets
  `Shader.globalRenderPipeline`.
  Taken from the tech demo's prop fade. The shader and its include moved with their `.meta` files,
  so their GUIDs stay. A zero margin, an inner share of 1 and a point at
  the camera no longer divide by zero in `smoothstep`; the edge becomes a step. The demo's shader had
  no alpha clip, so a faded cutout material drew its holes solid.
- Animation, a new module and the first with its own namespace, `PatrickGamedev.Core.Animation`:
  `AtlasClip` reads a sprite atlas JSON (frames, grid, fps, loop or one-shot, source window, peak
  and card rect) with the invariant culture and rejects broken data with a message;
  `AtlasClipMode`; and `AtlasFrames`, pure frame math for atlas cells, card rects, looping clips,
  one-shot strikes whose peak lands on an impact time, their recovery, and walk rates matched to
  ground speed. Taken from the tech demo's `CardClip` and `CardFrameMath`, without the card flip,
  strike pose and mesh code that only that game uses.
- Animation: an inset for atlases without gutters. `AtlasFrames.CellScaleOffset` and
  `AtlasClip.Cell` take an atlas size and an inset in texels; with `AtlasFrames.HalfTexel` every
  cell edge sits on the center of its own outermost texel, so bilinear sampling at full resolution
  no longer reads the next cell. Mipmaps still mix cells, so such atlases import without them.
- Audio: `BatchSilence`, which zeroes `AudioListener.volume` in a batch-mode editor so test and
  setup runs make no sound. Players keep their audio.
- Editor: `CellGutter`, in the new `Editor/Textures` folder, clears the texels along the cell edges
  of an atlas's mips; `ClearMips` runs over every level below the top from `OnPostprocessTexture`.
  Taken from the tech demo's importer, whose copy and its `.meta` are gone.
- Procedural: `MeshBuilder.Vertex` and `MeshBuilder.Face` build shapes the builder has no method
  for, under the same transform and UV scale; `Face` throws on an index outside the vertices.
- Audio: `SampleRecorder.Pad(frames)` appends silent frames.

### Changed

- Combat: `AttackStep` holds only `Duration` and `HitAt`. Damage, arc, reach, knockback, lift,
  lunge, hitstop and trauma were this game's values; a game keeps its own and reads them by the
  step index each callback gets.
- Editor: `SerializedFieldWriter` is `IDisposable` and disposes its `SerializedObject`; setters and
  `Apply` throw `ObjectDisposedException` after `Dispose`, and disposing with changes not applied
  warns.
- Editor: setup runs nest. `SetupRun` is `IDisposable`, each run keeps its own prefix and counts,
  and a closed run hands its counts to the run around it. `SetupLog.Current` is the innermost open
  run and `SetupLog.Reset` resets only that run. `Guard` closes runs a step left open, and
  `ChangesOnSecondRun` inside a run no longer zeroes that run's earlier changes.
- Rendering: the fade shader's lit and depth-normals passes are tagged `UniversalForwardOnly` and
  `DepthNormalsOnly`, and `OccluderFade.ForwardLightMode` is `UniversalForwardOnly`, so URP's
  Deferred path draws swapped props; with `UniversalForward` they drew nothing there.
  `OccluderFade.IsReady` accepts a pass with either tag.
- Debug: without `-autoshotKeep`, `AutoShot` quits once every shot file exists and its size held
  for a 0.25 s poll, at least 1 s and at most 10 s after the last shot, instead of 1 s after it.

### Fixed

- Procedural: `MeshBuilder.Lathe` and `Link` cap their segments at `MaxSegments` (1024), so a huge
  count no longer loops for minutes or overflows; `Lathe` ignores a null profile.
- Spatial: `SpatialHash2D.Nearest` finds a point exactly at the radius, as `Query` does, a radius 0
  lookup included.
- Spatial: `CircleObstacles2D.Steer` turns to one side when blocking circles push equally from both
  sides; the pushes cancelled and the body headed straight into them.
- Combat: `ChargeMeter` rejects an infinite refill time and a NaN or infinite clock, which froze or
  corrupted its charges.
- Fx: `ParticleBuilder.Spin(system, 0)` turns rotation off on a system that had spin, instead of
  leaving the old range on.
- Debug: `AudioCapture` pads the recording with silence for the time the scene had no listener, so
  a WAV that spans a scene change keeps real time.
- Editor: `CellGutter` no longer empties a mip whose cells are too small to keep an inside texel,
  so a card no longer vanishes in its smallest mips.
- Editor: `SetupRun.Guard` fails a step that logs an error, an assert or an exception without
  throwing; such a step used to count as ok, and a batch run could exit 0 after a partial setup.
- Editor: `SerializedFieldWriter` reads its target again before the first change of each batch,
  so a value changed through another `SerializedObject` is no longer skipped as already right.
- Editor: `BuildTools.ReservedFolder` reads folder names with trailing spaces or dots, and device
  paths (`\\?\`, `\\.\`), the way Windows resolves them, so such an output inside `Assets` and the
  other Unity folders is refused. Junctions are still not followed.

- Editor: `SerializedFieldWriter.ObjectReference` throws when a saved asset would point at an
  object that is not an asset, since the asset cannot keep that reference after a reload.
- Editor: `AssetWriter.EnsureFolder` throws when a file already has the folder's name, and checks
  the path Unity gives the new folder, so it no longer leaves a numbered folder such as `Name 1`
  behind.
- Animation: `AtlasClip` rejects more than `MaxFrames` (4096) frames, so a tiny JSON can no longer
  make it allocate millions of cells.
- Debug: `AutoShot` and `FrameProbe` count their delay and warmup from the second frame the player
  runs instead of from the start of unscaled time, so a slow first frame cannot eat the warmup and
  fire the overdue shots on consecutive frames.
- Editor: `BuildTools.ArgValue` is public and returns null when the token after the flag is another
  flag, and `BuildWindows` exits 2 when `-buildOutput` or `-productName` has no value, instead of
  building into a folder named after the next flag.
- Procedural: `MeshBuilder` squares its frame for near-vertical axes, so `Beam` and `Spike` built
  along them keep their width and their rings sit square to the axis.
- Spatial: `SpatialHash2D.Query` and `Nearest` scan the points instead of the cells when the query
  square spans more cells than the table has buckets, so a huge radius no longer stalls the frame,
  and a NaN or negative radius finds nothing.
- Combat: `AttackChain.Tick` gives a step only the time it had left and carries the rest of a long
  tick into the next step, so a hitch no longer stretches a step, its lunge or the grace window,
  which now counts from the step's end.
- Debug: `AudioCapture` holds its buffer and the WAV it writes under `MemoryBudgetBytes` (384 MiB);
  600 s of 7.1 at 48 kHz needed about 1.38 GB.
- Debug: `FrameProbe` marks the stats written only after the append succeeds, logs a failed write
  as an error, and quits under `-perfQuit` either way; a failed write used to leave the player
  running.
- Procedural: `MeshBuilder.Lathe` with `smooth` adds one triangle per segment where the profile
  touches the axis, as the flat path does, instead of a quad whose other half has no area.
- Telemetry: `RunLog` writes NaN and infinite numbers as `null` and escapes every control
  character, so each line stays valid JSON.
- Time: `PhaseClock` rejects a negative, NaN or infinite duration with
  `ArgumentOutOfRangeException`; NaN froze the clock and a negative duration added time to the
  next phase.
- Random: `LatticeNoise.Field` offsets each lookup by a hash of the whole seed, so seeds 997 apart
  no longer return the same field. Its values change for every seed.
- Tests: the `BatchSilence` `Apply` tests start from an audible volume and restore it, so
  `EditorLoad_BatchMode_ListenerIsSilent` checks the editor hook instead of a volume another test
  left at zero.
- Spatial: when its passes still leave the body inside a circle, as in the crotch where two circles
  barely overlap, `CircleObstacles2D.PushOut` moves it to the nearest clear point on the circles'
  rims or their crossings and drops the velocity that points into them.
  `IsClear` answers whether a body of a given radius touches no circle.
- Spatial: `SpatialHash2D.Query` has an overload with `out bool truncated`, set when a match did
  not fit the buffer.
- Spatial: `Arc2D` treats a NaN or negative reach, inner radius or arc as zero, so a bad value
  hits nothing instead of everything.
- Audio: `DuckEnvelope` releases only for the time after the hold ends, so a hitch that crosses
  the end of the hold no longer releases for the whole step.
- Audio: `SfxDsp.SampleCount` and `SfxSynth` throw `ArgumentOutOfRangeException` past `MaxSamples`
  (2^24 samples, about 6 minutes at 44.1 kHz) or for a sample rate of zero or below, before they
  allocate; `SfxSynth.Overlay` checks its offset the same way.
- Debug: `AudioCapture` lets go of its recorder and destroys its host after it saves, so the
  recording buffer no longer stays alive for the rest of the run.
- Editor: `AssetWriter` rejects names Windows rewrites or refuses (a trailing dot or space,
  reserved characters, device names such as `CON` or `COM1`) and names Unity ignores (a leading
  dot, a trailing `~`, `cvs`, `.tmp`) before it writes, and throws when Unity did not import what
  it wrote.
- Editor: `BuildTools.BuildWindows` resolves the output against the project root instead of the
  current directory, defaults to `<project>/Builds`, and exits 2 when the output sits inside
  `Assets`, `Library`, `Packages`, `ProjectSettings`, `Temp` or `UserSettings`.
- Editor: `SetupRun` lets `ExitGUIException` through instead of reporting it as a failed step.
- Editor: `SerializedFieldWriter.Apply` returns true only when something changed since the last
  `Apply`; `Changed` still counts every change.
- Debug: `CommandLine.Value` returns null when the token after the flag is another flag, so
  `-perf -perfQuit` no longer reads `-perfQuit` as a path; a negative number stays a value.
  `IsFlag` tells the two apart.
- Debug: `FrameProbe` stamps a slow frame with the second it began instead of the start of the next
  frame, so it lines up with events logged during it, and writes `sampled_s` and `complete` (0 when
  the player quit before the window ended).
- Telemetry: `FrameTimeStats.Add` rejects NaN, infinite and negative samples and returns false, so
  one bad sample can no longer poison the totals.
- Random: `LatticeNoise.Fbm` caps its octaves at `MaxOctaves` (16) and stops tiling an octave whose
  period would overflow (`DoublePeriod`).
- Spatial: `SpatialHash2D.Clear` resets only the buckets that were used since the last clear, so a
  table of 2^20 buckets no longer writes a million entries per rebuild. `TouchedBuckets` counts them.
- Procedural: `MeshBuilder.Link` adds nothing for a zero, negative, NaN or infinite thickness or
  radius.
- Rendering: the occluder fade remaps the fragment depth on platforms without reversed Z (OpenGL),
  so the cone lands where it does on Direct3D. Not run on OpenGL.

## [0.2.0]

### Added

- Audio: `SfxDsp` (filters, envelopes, saturation, mixing, crossfaded loops, and whoosh, bell,
  voice and crackle generators), `VoiceAllocator` (a voice limit per sound key), `ScreenPan`
  (stereo pan and gain from a screen position), `DuckEnvelope`, `MusicPlayer` (a looping bed with
  fades and stingers that duck it), `SampleRecorder` and `WavWriter`.
- Combat: `AttackChain`, `AttackStep`, `AttackStepData` and `IAttackChainHandler`, attack chains
  with a press buffer, a grace window and a hit frame per step.
- Debug: `CameraCapture`; `AudioCapture` and `AudioCaptureTap`, which record what the active
  listener hears to a WAV under `-autoaudio <file>` and `-autoaudioSeconds <s>`; and
  `AutoShot.ShotTime`.
- Feel: `CriticalSpring`.
- Fx, a new module: `ParticleBuilder` and `ParticleGradients`.
- Procedural, a new module: `MeshBuilder`.
- Random: `LatticeNoise`.
- Spatial: `CircleObstacles2D`; in `Steering2D`, a `Separation` overload weighted by radius and
  mass with an `ISpatialFilter`, and `ArriveSpeed`, `Turn` and `Confine`.
- Text, a new module: `IntStrings`.
- Time: `SlowMotionStack` and `KeyedCooldown`.
- Editor: the Setup helpers `SetupRun`, `SetupLog`, `AssetWriter` and `SerializedFieldWriter`,
  which write folders, files, materials and serialized fields only where they differ and log each
  change.
- EditMode tests for the new code: 475 test cases in all, up from 93.

### Changed

- `AutoShot` takes shot n at `-autoshotDelay` plus n times `-autoshotInterval` seconds of unscaled
  time since startup. In 0.1.0 it waited the delay from its own start, then the interval after
  each shot.
- `PatrickGamedev.Core.Tests` references `PatrickGamedev.Core.Editor`, so the editor code has
  tests.
- `package.json` depends on the built-in modules `com.unity.modules.audio`,
  `com.unity.modules.imageconversion`, `com.unity.modules.particlesystem` and
  `com.unity.modules.screencapture`, and its description lists all eleven runtime modules.

## [0.1.0] - 2026-12-12

The version `game/` carries. `package.json` has read 0.1.0 since M1.2 added the package, and each
increment below added to it without changing the version.

### Added

- M1.2: the embedded package with the assemblies `PatrickGamedev.Core`,
  `PatrickGamedev.Core.Editor` and `PatrickGamedev.Core.Tests`; `TimeScaleArbiter` and
  `TimeControl` (hitstop and pause owners), `TraumaShake`, `SpatialHash2D`, `SeededRandom`,
  `PhaseClock`, `RunLog`, `AutoShot` (`-autoshot`) and `BuildTools.BuildWindows`.
- M1.3: `FrameProbe` (`-perf`), `FrameTimeStats`, `CommandLine` and `Steering2D.Separation`, for
  the horde test.
- M1.4: `SfxSynth`, `PitchLadder` and `SfxPlayer`, and the hitch log in `FrameProbe`:
  `over_budget`, `gc_collections` and lines for slow frames.
- M1.6: `SfxSynth.Partials` and `SfxSynth.Overlay`, for bells from additive partials.
- M1.9: `FrameProbe` counts every sampled frame past its 65,536-frame window, logs `refresh_hz`
  and `vsync_held`, and takes `-perfVsync`.
- M1.11: `ISpatialFilter` and the filtered `SpatialHash2D.Nearest`, without allocation.
- M1.12: `ChargeMeter` and `ComboCounter`.
- M1.13: `Arc2D`.
- M1.15: `ChargeMeter.SecondsToNext`.
- M1.16: `ScreenEdge.TryPin`.
- M1.17: `ComboCounter.Break` and `SectionTimer`, which brought the EditMode tests to 93.
