# Phase 01: voice concurrency

- Problem: a game burst-firing SFX had no cap - every play allocated a
  backend voice, so overlapping cues could exhaust the device and the
  mix turned to mush; the target user hand-rolled max-concurrency in
  his own game.
- Shape: authored caps and stealing policies in `AudioConfigBuilder`
  (`WithVoiceLimit`, `WithCueVoiceLimit`), a slot ledger in
  `SfxManager` aged by `Update(unscaledDt)`, and an additive
  `ISfxVoiceControlBackend` seam so a stolen voice is actually silenced.
- Caveats: C2, C3, C5.
- Done: caps, stealing policies, audible stealing via the seam, the
  desktop stress example, the wired web head, and the zero-gain
  outcome decision all on `master`, changelogged, and pinned by tests.

## Context

- Do not load: other phases' plan files, superseded history, or the
  retired `docs/plans/vnext/` tree - this doc plus `../overview.md`
  is the contract.
- Check: the full suite green (`dotnet test Duack.slnx`), the
  concurrency example runnable on desktop, and human listening on
  `samples/Duack.Sample.Concurrency` (burst steal audibility) and the
  wired web head, judged by the worst moment. Verdicts land as evidence
  comments on #40/#38; status lives here.

## Pinned metric

Before: no voice accounting existed. Landed: 450 tests green at
closure (348 CodeOnly + 38 adapters + 21 sample + 43 tools), including
the boundary, victim-selection, policy-override, refusal-result, and
lifetime-release suites for the ledger.

## Work

The checkbox list is the phase's truth. It is non-exhaustive.

- [x] Core caps, slot ledger, stealing policies, readback
  (`PlayDetailed`, `LastPlayResult`, `ActiveVoiceCount`) (#40)
- [x] Cross-platform follow-up: audible stealing via the additive
  `ISfxVoiceControlBackend` seam (desktop instance handles, web JS
  source ids; slot-only fallback) and web-head wiring with
  per-frame `SfxManager.Update(unscaledDt)` voice aging (#38)
- [x] Dedicated desktop stress example, `Duack.Sample.Concurrency`
  (#38)
- [x] Finish acceptance: human listening on the desktop stress example
  (audible voice stealing, worst-moment standard), a browser check of the
  wired web head, and the `PlayDetailed` zero-gain outcome decision
  (maintainer confirmed; zero-gain outcome shipped in #139) (#72)

Optional, later, not a box: report real source end (`onended`) through
the bridge to release slots at the true lifetime; stays
`[Experimental]` until asked for.

## Decisions and gotchas

Stable IDs from the D10-D19/G10-G19 block; original slice-record IDs
noted in parentheses.

- D10 (D-A1) - Authored voice lifetime: the backend exposes no
  voice-end event, so a voice's duration is authored
  (`DefaultVoiceSeconds`, per-cue `DurationSeconds`) and aged by
  `SfxManager.Update(unscaledDt)`; the caller passes unscaled dt, the
  same rule as fades and ducks.
- D11 (D-A2) - Additive result API: `Play` still returns `bool`;
  `PlayDetailed`, `LastPlayResult`, and `ActiveVoiceCount` report
  refusals and readback without breaking callers.
- D12 (D-A3) - Backend refusal releases the slot: a failed
  `ISfxBackend.Play` (missing clip, unloaded web buffer) cannot
  saturate the cap; covers the web async-preload path.
- D13 (D-A4) - Slot-only stealing first, then audible via the
  voice-control seam: `SfxManager` stops the victim before the new
  voice starts; backends without the seam fall back to slot-only
  stealing with an identical config/result API (C2, ADR-8 pattern).
- D14 (D-A5) - The stress demo is a dedicated desktop sample; the web
  head verifies with the existing `Duack.Sample.Web`, no new web
  project.
