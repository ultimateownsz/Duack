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
