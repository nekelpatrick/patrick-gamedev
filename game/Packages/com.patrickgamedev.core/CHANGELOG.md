# Changelog

Notable changes to `com.patrickgamedev.core`, newest first, in the
[Keep a Changelog](https://keepachangelog.com/) format. Version numbers are the `version` field of
`package.json`.

## [Unreleased]

### Added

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

### Changed

- Combat: `AttackStep` holds only `Duration` and `HitAt`. Damage, arc, reach, knockback, lift,
  lunge, hitstop and trauma were this game's values; a game keeps its own and reads them by the
  step index each callback gets.

### Fixed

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
