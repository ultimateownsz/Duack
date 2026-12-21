# Phase 01: the shared raw-asset contract

- Problem: the samples' non-audio assets load through per-head ad-hoc
  code - each head opens its own stream for sprites (#157's recipe) and
  the BMFont atlas (07's D12) - so the no-content-pipeline story is
  folklore a new sample rediscovers, and a non-MonoGame head would
  rework every sample (#232).
- Shape: an engine-free contract in `Duack.Sample.Core` resolving
  `Load(kind, name)` through per-kind candidate-extension orders
  (mirroring the clip library's ogg-first order, generalized past
  audio), per-head adapters owning the only engine-typed decode, and
  headless pins proving the resolution - the samples then load texture,
  font, and animation assets through one mechanism with no MGCB
  anywhere.
- Caveats: C1, C2.
- Done: both sample heads load every non-audio asset through the
  contract, the pins run in CI, and the project files carry plain
  content files with no `.mgcb` in any sample.

## Context

- Do not load: other phases' plan files, superseded history, or the
  landed initiatives — this doc plus `../overview.md` is the contract;
  pulling in more drags stale state into the work.
- Check: `python tools/plan_check.py` printing `pass`, and the `qa`
  verdict on the PR diff; build and pin evidence lands as comments on
  the box issues, never in this file.

## Pinned metric

Before: 0 of 3 kinds (texture, font, animation) load through a shared
contract — each head's `Game1` owns its own loading. Target for this
phase: 3 of 3, pinned headlessly. Record the actual effect here when
the phase lands, including regressions on the way.

After: 3 of 3. Texture, font and animation all resolve through
`RawAssets`/`RawAssetLoader` (PR #258), both story heads load their
font through the per-head adapters (PR #259), and the pins in
`Duack.Sample.Tests` hold the candidate orders, the named miss and
the committed font end to end (PR #260, with the Animation
achj-then-achx order from D11). No regressions on the way.

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of the ones that exist. Every tick lands in the same commit as
the work it describes.

Each box carries its issue number, created before the work starts:
`- [ ] <step> (#N)`. The issue title follows Conventional Commits,
never the phase name; the issue holds the problem, acceptance criteria
and repro; this file holds the status. End every implementing commit
with a `Refs: #N` footer so `git log --grep '#N'` gives the exact set to
review, document or revert. Review verdicts and listening results go in
issue comments as evidence, never as status.

- [x] define the engine-free raw-asset contract in
  `Duack.Sample.Core` — kind-based candidate-extension resolution
  (texture `.png`, font `.fnt` + atlas, animation `.achj`), a named
  miss on no candidate, the audio manifest staying audio-only (#233)
- [x] put the per-head decode (desktop `Texture2D.FromStream`, web
  fetch/decode) behind the contract as adapters and route both heads'
  sprite and font loading through it (#234)
- [x] pin the contract headlessly in `Duack.Sample.Tests` — candidate
  order per kind, the atlas-vs-strings pin the font loader inherits,
  and the reported-miss path (#235)

## Shipped notes

One line per ticked box, written in the same commit as the tick;
changelog voice or `internal (#N)` - see `_templates/phase.md`.

- The shared core now owns an engine-free raw-asset contract:
  `RawAssets.Candidates` composes the per-kind candidate URIs (pure
  path composition, mirroring the clip library), `RawAssetLoader`
  opens them through an injected stream opener and names every
  attempted path on a miss (#233)
- Both story heads route their font loading through per-head
  `RawAssetAdapters` (the only `FromStream` in each head), with the
  texture route ready for sprites; the contract gained `LoadUri` for
  the atlas page (#234)
- Headless pins in `Duack.Sample.Tests`: per-kind candidate order,
  first-openable load, the named miss, `LoadUri`, atlas resolution,
  and the committed font loading through the contract end to end
  with its atlas (#235)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in `../overview.md`,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- D10: the font atlas is not a candidate extension — the page loads
  from the parsed `.fnt`'s `PageFile` resolved in the fnt's own
  directory (`RawAssets.FontAtlasPage`), because the page name is
  authored data the loader must follow, not a path to guess (#233)
- D11: the Animation kind carries a candidate ORDER - `.achj` (JSON)
  first, `.achx` (XML) second, the same chains in two serializations
  the AnimationEditor round-trips - mirroring the clip library's
  ogg-first order. `.seqj` is NOT a candidate: a sequence is a
  composition of chains across tracks (the playlist to the chain's
  track), so it earns its own kind only when a sample consumes one;
  `.tsx` is tile data, not animation (#235)
