# exp: 16-shared-content-pool

Question: can a samples-level content pool - one committed directory of
CLI-tagged master audio that no sample head owns - feed every head,
with the web heads' build copy driven by the audio manifest
(`duackcli scan`'s entries) instead of a whole-tree glob, so the web
output holds exactly what the manifest references and a desktop user
trying a sample with their own audio finds the location obvious
(#268)?

Prior proof the shape works: the pool pattern already exists in
weaker form - the story desktop sample's Content/ is the de facto
single source of truth (the crossfade desktop links it wholesale; the
web heads copy from it at build time, so no web head authors audio),
and the CLI-authored DUCK role tags + `duackcli scan` manifest are the
established authoring path. The experiment asks whether the pool can
move up a level (owned by no sample), whether the manifest can drive
the web copy, and whether the result is easier to follow, not just
more shared.

The hard constraint the experiment must respect: a Blazor WASM host
serves static files only from wwwroot, so the web heads can never
reference the pool at runtime - the build-time copy IS the reference
mechanism. "Web holds no authored audio" is the achievable claim;
"web output holds no audio" is impossible.

Criteria: an `exp/shared-content-pool` spike moves the shared audio
masters into a samples-level pool (or an Assets-style project), points
the crossfade and story desktop heads at it (a user-facing README
line says where audio lives for a desktop build with their own
files), and drives one web head's copy from the manifest's entries
instead of the tree glob - measured: the web output's audio file set
equals the manifest's entries exactly (no orphans, nothing missing),
both desktop heads still scan and play, the existing manifest pins
stay green, and the tree shows no head-authored audio copies.
Evidence lands as comments on the issue.

Time box: one afternoon - one spike branch, one run per head.

Result: (open - the verdict lands with the spike's evidence)
