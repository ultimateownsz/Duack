# Phase 02: 2D positional SFX

- Problem: a game could not make a cue sound like it comes from a
  screen position - no left/right pan by screen position, no distance
  attenuation, no out-of-viewport falloff; the target user hand-rolled
  it in his own game.
- Shape: pan and per-instance gain computed in pure BCL core from 2D
  positions (ADR-7), applied by backends through the additive
  `ISfxPositionalBackend` seam; positional gain composes after bus
  resolution as its own multiplier.
- Caveats: C2, C3, C5.
- Done: spatial math, seam, adapters on `master`, changelogged and
  pinned by tests; the acceptance issue was closed by the maintainer.
  New positional samples are planned after the preview.6 NuGet release,
  outside this phase.

## Context

- Do not load: other phases' plan files, superseded history, or the
  retired `docs/plans/vnext/` tree - this doc plus `../overview.md`
  is the contract.
- Check: `dotnet test Duack.slnx` green; the maintainer closed the
  positional acceptance issue after the core landed. New positional
  samples and their listening checks are post-preview.6 work, outside
  this phase; status lives here.

## Pinned metric

Before: no positional surface. Landed: core math pinned by the
spatial suites (pan/gain composition, clamp-to-reference behavior,
non-finite coordinate centering); the first `feat/spatial-sfx`
implementation was set aside on a blocking QA verdict and restarted
clean off post-bus-unification master - the regression that forced
the restart (a merge resolution that dropped `SfxManager` wiring) is
recorded here as part of the metric's credibility.

## Work

- [x] Spatial math, `ISfxPositionalBackend` seam, adapters, and the
  zero-gain slot-release path, landed on master (#41, spec #34)
- [x] Finish acceptance: maintainer closed the acceptance issue after
  the core landed; the positional sample on both heads and human
  listening are re-planned as new post-preview.6 samples, outside this
  phase (#44)

## Decisions and gotchas

Stable IDs from the D20-D29/G20-G29 block; original slice-record IDs
noted where they had one.

- D20 - Positional gain composes AFTER bus resolution
  (`master x bus x duck`) as its own documented multiplier; a play
  whose total gain composes to zero takes the existing
  `ZeroEffectiveGain` path and releases the voice slot (replaces the
  first implementation's ordering, which fought D60's unified chain).
- D21 - Re-mix keys by voice handle, never cue name: two overlapping
  instances of the same cue are independent voices; the seam is
  `PlayTrackedAt(cue, pan, pitch, volume)` plus per-handle
  `SetVoiceMix(volume, pan)` (C2).
- D22 - A backend without the seam plays positional cues
  mono-centered (composed volume, pan dropped, documented) - the
  additive-fallback behavior (C2, ADR-8 pattern).
- D23 - Pan surface cut to two knobs (`PanSaturation`, `PanDistance`);
  the tanh shape carries the saturation sharpness. Distance models:
  linear and inverse only, both clamping to 1 at reference and 0 at
  max distance; the third (exponential) model was cut on the slip
  rule (C5).
- D24 - Non-finite coordinates (listener, source) are centered at zero
  in core and pinned by tests, never propagated into the pan curve.
- D25 - Web pans through the same equal-power law as
  `StereoPannerNode`; desktop `SoundEffectInstance.Pan` agrees by
  construction when core hands both the same value (known acoustic
  difference documented per ADR-8, revisitable per C5).
