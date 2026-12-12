# Changelog

Notable changes to `com.patrickgamedev.core`, newest first, in the
[Keep a Changelog](https://keepachangelog.com/) format. Version numbers are the `version` field of
`package.json`.

## [Unreleased]

### Added

- Audio: `BatchSilence`, which zeroes `AudioListener.volume` in a batch-mode editor so test and
  setup runs make no sound. Players keep their audio.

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
