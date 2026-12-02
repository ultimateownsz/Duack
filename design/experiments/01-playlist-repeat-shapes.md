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

Result: <filled in when the box closes>
