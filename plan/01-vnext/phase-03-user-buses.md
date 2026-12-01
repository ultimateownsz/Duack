# Phase 03: user-defined buses

- Problem: the only buses were the two hardwired music/SFX volumes; a
  game could not route ambience, UI, or dialogue to its own volume -
  the first of the target user's four hand-rolled needs.
- Shape: config-seeded flat user buses in the builder
  (`WithBus`/`WithCueBus`), one `BusMixer` table with live gain
  resolution, per-bus mute/pause, metering readback, and unknown-bus
  fallback; routing per the resolved Gate 2 default.
- Caveats: C2, C3, C4.
- Done: flat user buses, routing, mute/fallback, readback on `master`,
  changelogged and pinned by tests.

## Context

- Do not load: other phases' plan files, superseded history, or the
  retired `docs/plans/vnext/` tree - this doc plus `../overview.md`
  is the contract.
- Check: `dotnet test Duack.slnx` green; the ambience bus wired into
  the shared storyline of both sample heads, human listening on the
  M-key bus mute, judged by the worst moment. Verdicts land as
  evidence comments on #31; status lives here.

## Pinned metric

Before: exactly two hardwired buses, no user surface. Landed: the
buses suites green (routing, mute, same-value event suppression,
unknown-bus fallback, metering, zero-gain slot release); the
per-bus `Changed` event hot-update churn fix is recorded under
`### Fixed` in `CHANGELOG.md` (#32).

## Work

- [x] Flat user buses: `BusMixer` table, per-cue routing with optional
  directory convention, per-bus mute/pause, ref-counted duck holds,
  unknown-bus fallback (`BusFellBack`), per-bus metering readback (#31)

## Decisions and gotchas

Stable IDs from the D30-D39/G30-G39 block; original slice-record IDs
in parentheses.

- D30 (D1) - Flat buses only: no parent-chain gain tree, no per-bus
  effects, no solo.
- D31 (D2) - Bus naming stays lowercase, Ordinal-compared,
  config-seeded; `sfx` is the fixed SFX path.
- D32 (D3) - The mutation surface is methods plus `Changed`, never
  public mutable fields; same-value writes do not re-notify (pinned,
  #32).
- D33 (D4) - Ducking stays in the existing duck system; bus gain
  never embeds duck state - the ratio is read live at snapshot time.
- D34 (D5) - Gain resolves live on every play, never
  resolve-once-at-play.
- D35 - Gate 2 default adopted (per-cue argument, optional directory
  convention, contexts stay music-only) as a revisitable default
  (Nov 22, 2026); if the Gate 0 debrief shows different routing, the
  surface is revised under preview rules (C4).
- G30 - `BusMixer.SetBus` on an unknown name intentionally creates the
  bus - it is the authoring surface; the read path falls back and
  reports via `BusFellBack`. The asymmetry is documented and pinned.
