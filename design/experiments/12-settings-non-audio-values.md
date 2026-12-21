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

Result: Adopted - the maintainer verified both heads: settings persist
(visible-persistence UX: a tooltip per save and a restored notice at
boot on both heads), exact values round-trip including the 12/16 s
presets, and the devtools payload is truthful after the clamp
widening. The properties graduate with the shipping PR.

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

CI evidence (PR #266's run, 2026-12-21): the full suite passes with
the properties in it (Duack.Tests: 545 passed, 0 failed - the eight
properties at 200 cases each, the file-head pair at 100) and the
existing settings pins stay green; no counterexample surfaced on the
first run, so there is no pinned regression to add (deliverable 3 is
empty by success, not by omission).

Supported value shapes (the caller's prediction table, deliverable 2):

| Shape | Supported | Notes / failure mode |
| --- | --- | --- |
| strings (unicode keys + values, empty-string keys) | yes | P1/P5 green across 200 generated cases each |
| longs incl. MinValue/MaxValue | yes | boundary values pinned in P5 |
| doubles incl. MinValue/MaxValue/Epsilon/-0.0 | yes | JSON shortest-round-trip keeps exact bits |
| bools, nulls | yes | P5 pinned |
| nested objects/arrays, empty object/array | yes | generator depth 2 plus pinned shapes |
| caller key named like an audio property | yes, separate table | P5b: the audio property stays authoritative |
| NaN / Infinity in a value | no | not representable in JSON at all - a format limit, not a store limit; the audio pair sanitizes before save (existing pins) |
| lone surrogates in a string | no | not valid JSON; excluded from generators, documented |
| duplicate keys in raw JSON | N/A via the API | dictionary keys are unique by construction; raw-file duplicates are last-wins System.Text.Json behavior, not store surface |
| hostile serialized input | clean failure | P3: truncations, appended garbage, random strings - failure-or-clean-store, never throws, on both heads |

The remaining runtime evidence is the maintainer's browser pass on
the web head (localStorage round-trip of a save through the deployed
sample), which the headless web-store properties mirror over
IKeyValueStorage; the desktop half is fully headless (real files, the
source-generated context).

Runtime half (added after the maintainer's ask): the crossfade
sample now CONSUMES the store on both heads. The engine-free core
gains LoadPlayerSettings/SavePlayerSettings over IPlayerSettingsStore
- master volume and the selected duration preset ride the audio pair,
and the crossfade-enabled toggle rides CallerValues under
`crossfade_enabled`: the caller-defined gameplay value the experiment
was after. The desktop head persists through FilePlayerSettingsStore
(per-user file), the web head through WebPlayerSettingsStore over
KNI's LocalStorageKeyValueStorage (localStorage, synchronous JS
imports). Saving is change-driven: each head snapshots the persisted
trio (volume, toggle, preset) and saves on any change - mouse,
keyboard and pad all land there, no per-control wiring.

The visible-persistence UX (the maintainer's question - how does a
player know without opening devtools or the settings file): the
crossfade card shows a transient "Saved" marker on every save, and on
boot with a stored payload the page shows a persistent "Your saved
settings were restored" line (web) / a "Your settings were restored"
flash (desktop, 4 s). Persistence is asserted on screen, not assumed.
The maintainer's one-run-per-head remains the runtime evidence.

The restored notice then moved into the audio-hint tooltip pattern
(the maintainer's stress test, and it held): the web sample now shows
"Your saved settings were restored" as the same fixed pill the
shared audio hint uses - green instead of amber - with the timing
difference the two hints demand: the audio hint shows from page load
(the policy it warns about is decided then), the settings pill fires
once from the page's first game tick, after the boot screen, because
its claim is only true once the game's Initialize restored a payload.
Auto-hides after 6 s, click dismisses, and the card itself stays
clean (only the transient Saved marker remains in it). The pattern
extends beyond audio: a per-sample host JS function plus a one-shot
razor-side trigger, no shared-file changes needed.

Final resolution of the clamp finding, after the maintainer flagged
the same boundary three times: the caller-table workaround (preset
index + exact seconds under CallerValues) was correct round-trip-wise
but a lie at the field level - devtools shows crossfade_seconds first,
and a clamped 10 with the truth buried in a collapsed caller_values
object failed the maintainer's inspection standard. The clamp itself
was the arbitrary part: real transition windows run past 10 s (the
sample ships 12 s and 16 s presets), so the audio pair's bound widens
to [0.1, 30] in both sanitize paths. The persisted field carries the
caller's truth; the CallerValues preset keys remain as
backward-compatible redundancy.

One more finding from the runtime wiring, worth a row in the shapes
table: the sample's 12 s and 16 s duration presets EXCEED the audio
pair's original CrossfadeSeconds clamp of [0.1, 10] - persisted
through the audio pair they would silently round-trip as 8 s. The durable form of
a sample-specific selection like this is the caller table: the preset
INDEX rides CallerValues (validated against the live preset list on
load, nearest-seconds fallback for payloads that predate the key),
while the clamped seconds stay in the audio pair for the library's
own consumers. The general rule the experiment hands the shipping
pass: put semantics the library owns in the audio pair, put the
caller's exact selections in CallerValues, and never assume an audio
pair clamp fits caller data.
