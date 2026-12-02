# exp: 03-mix-state-sample-feasibility

Question: can the two-backend sample issue #127 describes be built
with the shipped API alone - a state transition (`TransitionTo`)
running while a music crossfade plays, over the unified bus table,
driven the way a sample's update loop would drive it - without any
core change, or does the acceptance scenario hit a gap in the shipped
surface? (The sample's headless half; the listening half stays the
maintainer's.)

Criteria: all measurable headlessly on the experiment branch, because
the controller and the state manager are backend-agnostic:

1. The acceptance scenario runs end-to-end on the real
   `MusicManager` + `MixStateManager` + `BusMixer` wiring with a fake
   backend: apply "calm", start a playlist, switch tracks mid-play (a
   crossfade runs), call `TransitionTo("combat")` while the crossfade
   is still in flight, and tick `Update` through both ends - no
   exception, and the transition is alive during the crossfade.
2. The two systems compose rather than fight: the crossfade completes
   on schedule while the state factor eases toward its target
   (`IsTransitioning` true during, settled after), each pinned at
   named ticks.
3. The composed gain reflects both the fade and the state factor at
   the same tick (the unified chain: bus x state factor x fade), so
   the sample's on-screen readback would show one honest number.
4. No core change is needed to express the scenario - the prototype
   uses only shipped public surface; any missing member shows up as a
   recorded gap, the experiment's actual output.
5. The existing suites stay green with the prototype added (fully
   additive test-only branch).

Time box: one afternoon, headless core wiring only - no sample
projects, no backends beyond the fake, no listening; the two-backend
sample itself is built fresh under plan/ if the verdict is Adopted.

Result: <filled after the CI vehicle run>
