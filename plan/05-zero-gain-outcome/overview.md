# 05-zero-gain-outcome: report a zero-effective-gain play honestly in the detailed play API

- Problem: a play whose composed gain resolves to zero - a muted bus, a silence
  duck, or a positional source at/past the mute floor - reports
  `SfxPlayResult.Played` from `PlayDetailed`, so the detailed API says "played"
  for a cue that never reached a backend, while the `ZeroEffectiveGain` event
  tells the truth (#72's open question 3).
- Tracking: #72
- Pinned metric: detailed-outcome pins distinguishing a zero-gain play from a
  refusal or a real play - 1 before (the mute-floor pin asserts `Played`, the
  dishonesty itself), 5 after, enforced by the CodeOnly suite on CI.

The shape was decided by the experiment
`design/experiments/02-play-detailed-zero-gain.md` (CI vehicle
PR #137, never merged): shape A, the distinct
`SfxPlayResult.MutedZeroGain` member with the bool `Play` contract preserved,
adopted over shape B (bool goes false - a documented contract change for every
caller relying on true) and over the conscious keep (free, but the dishonesty
stays). The experiment's headline cost is known: exactly one pinned caller
(the mute-floor pin) depends on the `Played` reading and is retargeted by this
initiative. Shipping code is written fresh; nothing is merged from the
experiment branch.

## ID ranges

Decisions are `D<n>`, gotchas `G<n>`, stable across the initiative.
Blocks of ten are reserved per phase; assign in first-come order within
the block. Phases cite other phases' IDs; nothing is renumbered or
reused.

- phase-01: D10 to D19, G10 to G19

## Cross-cutting caveats

Stated once here, numbered C1, C2, and so on, and cited by every phase
they affect. Three phase docs restating the same caveat guarantee three
drift-apart copies.

- C1: the sandbox has no .NET SDK, so red/green evidence comes from CI -
  the suite run on the phase's PR is the record, never a local assumption.
- C2: `SfxPlayResult` appears in no serialization context; the member must
  stay off the wire and reflection-free (the web head builds
  `IsAotCompatible`) - any serialization change is a design regression.

## Gaps (filled when the initiative lands)

Anything this initiative deliberately does not do, with the stated
reason. A stated reason ends the question; an unexplained gap invites
the question forever.

| Gap | Reason |
|---|---|
| No shape-B bool change | D10: shape A preserves the documented bool `Play` contract; B costs every caller relying on true. |
| No mute-floor behavior change | The one retargeted pin changes only the reported member; the play itself (event, no backend call, no slot) is unchanged. |
| No wire or serialization surface | C2: `SfxPlayResult` appears in no serialization context; the member stays off the wire. |
