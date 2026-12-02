# exp: 01-playlist-repeat-shapes

Question: can the README's "intro once, then loop the last track forever"
pattern be expressed on the real `MusicPlaylistController` with either
candidate shape from issue #53 — a per-track repeat flag
(`PlaylistTrack.Repeat`, shape A) or a playlist-level repeat-from-index
mode (`PlaylistRepeatMode` value + `RepeatFromIndex`, shape B) — and
which shape expresses it with less surface and wire-format cost?

Criteria: per shape, all measurable on the experiment branch —

1. The canonical case, pinned headlessly: playlist `[intro, loop]`,
   completing tracks through `NotifyTrackCompleted`, plays intro once
   then loops the loop track indefinitely.
2. `Next()` breaks the loop and moves on sensibly (a skip is an explicit
   request to move, matching the `Repeat.Track` precedent).
3. Wire-format cost: a `PlaylistConfig` carrying the shape's new
   members round-trips through the source-generated `PlaylistJson`
   context with no hand-rolled converter and no reflection; the count of
   new persisted properties is recorded per shape.
4. Core surface added: the count of new public members per shape.
5. Shuffle interplay: the shape's rule under `Bag` shuffle is stated and
   does not corrupt the bag cycle (no early refill, no lost track).
6. The README example becomes expressible as written (authoring check
   against `PlaylistConfigBuilder`).

Time box: one afternoon, core only — controller, config, JSON round-trip.
No backends, no samples, no listening; the controller is backend-agnostic
so headless completion covers sequencing truth.

Result: Adopted (shape A): both shapes pass all six criteria on the
experiment branch (CI green at `a820bba`: compile + the full existing
CodeOnly/JsonRoundTrip suites with both shapes added additively, plus
the ten experiment pins), but they are not equal. Wire cost: shape A adds
one persisted property (track-level `repeat` bool); shape B adds an enum
value plus a persisted `repeat_from_index` int — B is not the
zero-format-change shape the issue assumed, since standalone playlist
files must persist the index. Controller cost: A is three lines with no
special cases; B needed five including a manual-skip special case the
first CI run exposed — as designed, B's wrap applied to manual advances
too, so `Next()` could never escape the loop region, and the fix (wrap to
the top on manual, authored index on natural completion) is an extra rule
B must carry forever. Shuffle: A's rule is clean (the flag is ignored while
a bag draws order); B's index is meaningless under bag (the cycle refills
like `Playlist`), a semantic wrinkle. `Next()` semantics: A's skip breaks
the loop and, from the playlist end, stops (consistent with `Off`); B's
skip re-enters at the intro. Authoring: both express the canonical case
and multi-segment variants, but A's `Repeat = true` on the loop track is
the authored intent stated directly. Shape A wins on every measured
axis; shipping code goes through plan/ and is written fresh, never from
this branch. Full run record: PR #134 (CI vehicle, never merged).
