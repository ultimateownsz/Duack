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

Result: <filled after the CI vehicle run>
