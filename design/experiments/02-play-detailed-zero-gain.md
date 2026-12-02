# exp: 02-play-detailed-zero-gain

Question: can the detailed play API report a zero-effective-gain play
honestly - a distinct `SfxPlayResult` member instead of today's
`Played` (src/Duack/SfxManager.cs, `StartVoice`'s zero-gain branch) -
without breaking the bool `Play` contract, existing callers, or the
wire surface, and is the member worth its cost over the conscious keep
(the `ZeroEffectiveGain` event is already the report)? Open question 3
of issue #72.

Criteria: all measurable on the experiment branch.

1. The existing suites stay green additively with the new member in
   place - proving no pinned caller depends on zero-gain reading as
   `Played` (a dependency would show up as a red pin to retarget,
   itself part of the cost).
2. The zero-gain contract stays whole while the result changes: no
   backend call, no limiter slot, no music duck, the
   `ZeroEffectiveGain` event still fires - each pinned headlessly.
3. `Play`'s bool contract is preservable: shape A keeps `Play` true
   for zero-gain (one expression, `is Played or MutedZeroGain`);
   shape B lets the current expression stand and the bool goes false,
   which is more honest but changes documented behavior for callers
   already relying on true. Both shapes' cost is recorded.
4. `PlayAt` interplay is mapped: it must keep returning null (no
   voice started) under any shape.
5. Wire cost: `SfxPlayResult` appears in no serialization context, so
   the member costs zero on the wire (verified by grep, AOT
   constraint untouched).

Time box: one afternoon, core only - `SfxManager`, the enum, headless
pins. No backends, no samples, no listening; the composed-gain chain
is already pinned elsewhere.

Result: Adopted (shape A - the distinct member with the bool Play
contract preserved): compile + the full existing suites ran on the CI
vehicle (PR #137) with one red pin, and it is the experiment's own
headline finding - `SfxPositionalTests.The_mute_floor_reports_the_play_and_consumes_no_voice_slot`
asserts `SfxPlayResult.Played` for a zero-gain play, with the comment
"reported, not a refusal". So exactly one pinned caller depends on
today's dishonest `Played` reading, and the pin's stated intent
(reported, not refused) is preserved by `MutedZeroGain` - the shipping
cost is retargeting that one assertion, not a behavior change. All
other criteria pass: the five experiment pins hold the contract whole
(event fires, backend untouched, no limiter slot, `PlayAt` still null,
normal plays still `Played`), the bool stays true under shape A so no
documented contract changes, and `SfxPlayResult` appears in no
serialization context, so the wire and AOT surfaces are untouched.
Shape B (let the bool go false) costs a documented `Play` contract
change for every caller relying on true and gains only honesty in a
bool that already delegates detail to the event; the conscious keep
(event only) costs nothing but leaves the detailed API saying "played"
for a cue that never reached a backend. Shipping work, if the
maintainer accepts, goes through plan/ and is written fresh, never
from this branch. Full run record: PR #137 (CI vehicle, never merged).
