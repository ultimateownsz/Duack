# exp: 12-settings-non-audio-values

Question: can the core player-settings store (`src/Duack`) carry
caller-defined values beyond the master/music/sfx pair - a small,
non-breaking, optional extension - round-tripping on both heads (the
desktop file store and the web head's localStorage) under the same
AOT/source-generated JSON constraints the settings file already meets
(#237)?

Prior proof the shape works: the store persists runtime JSON today
with no content pipeline anywhere in its path, and `PlaylistJson`
proves a source-generated, converter-free context is the repo's
established AOT-safe serialization shape - the experiment asks whether
that pattern stretches to one more payload, not whether it works at
all.

Criteria: an `exp/settings-non-audio-values` spike adds one
caller-defined non-audio value (say a gameplay toggle) to the persisted
store without touching the audio pair's API surface; both heads compile
and round-trip the value; the web head round-trips through localStorage
with no reflection and no custom converter; the existing settings pins
stay green; and a settings file persisted by the previous preview loads
clean (the old shape is a valid subset). Measured: the round trip
read-back equals the written value on both heads, and the public API
diff shows no removal or signature change. Evidence lands as comments
on #237.

Time box: one afternoon - one spike branch, one run per head.

Result: (open - the verdict lands with the spike's evidence on #237)

Spike (branch exp/settings-non-audio-values, never merged as-is): the
store carries caller-defined values as a nullable
`CallerValues: Dictionary<string, JsonElement>` on PlayerAudioSettings -
JsonElement keeps every JSON shape the caller wrote (strings, longs,
doubles, bools, nulls, nested objects, arrays, empties) with no
custom converter, so the source-generated AOT context covers it
unchanged. The audio pair stays authoritative: CallerValues is a
separate table, a caller key literally named `master_volume` never
shadows the audio property, and Sanitize never touches caller data.
Old files (no CallerValues) load with null - the previous shape is a
valid subset, no migration.

Verification is FsCheck property-based (per the maintainer's spec):
generators build arbitrary stores (audio pair from the persisted
ranges, caller values as generated mixed-shape JSON objects) and
assert P1 core round-trip through the source-generated context, P2
per-head round-trip (desktop file store in a temp root; web store
over a localStorage-shaped in-memory IKeyValueStorage), P3 clean
failure on hostile input (truncated real serializations, appended
garbage, random strings - never throws, failure-or-clean-store),
P4 forward compatibility (previous-schema shape loads clean, unknown
top-level keys ignored), and P5 shape boundaries (unicode keys,
empty-string key, boundary longs, nulls, nested, empties - pinned
plus generated). FsCheck is test-only (Duack.Tests), prints its
replay seed on failure, and the properties graduate to the permanent
store contract if the verdict is yes. P6 (mixer clamp invariants) is
deferred: the spike does not touch the clamp path, per the spec's
own gate.
