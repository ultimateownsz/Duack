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

Mid-spike restructure (maintainer's reshape, recorded here): the
"pool owned by no sample" design lost to per-sample ownership. Each
sample owns its audio under the shared core's Content tree -
`samples/Duack.Sample.Core/Content/<sample>/Audio/` - with no
cross-sample overlap: story keeps all 9 files (SFX + Tracks +
manifest), crossfade gets its own copies of the 3 track OGGs plus a
tracks-only manifest, concurrency gets its own copies of the 6 SFX
WAVs. A sample's manifest holds exactly that sample's audio, and a
new sample follows the same pattern (`Content/<sample>/Audio/` for
audio, sprites/animations later per kind). The gitignored
`_masters/` WAV masters ride under the story tree.

Spike (branch exp/shared-content-pool, never merged as-is): the
audio files were renamed into the per-sample layout (git shows
renames, no binary churn). The tree holds each audio file once per
owning sample, the two web heads' committed wwwroot audio copies
are gone (gitignored build outputs now), and the story desktop's
Content keeps only its fonts. Every consumer references its
sample's tree: the story desktop, the crossfade desktop (audio-only
link, the old wholesale-Content coupling removed), and the
concurrency sample's SFX.

The web split follows the constraint: the story web keeps its
whole-tree copy (re-rooted at the story sample's tree, manifest
included), while the CROSSFADE web is manifest-driven: a
RoslynCodeTaskFactory inline task reads the sample's own
audio-manifest.json entries, the build copies exactly those files
plus the manifest, and a stale-clean pass deletes anything in
wwwroot/Content/Audio the manifest does not name. The web output's
audio set equals the manifest's entries - the CLI's scan output is
the single list authoring and serving share.

The user-perspective criterion lands in the desktop READMEs: the
content-layout sections name the sample's tree as the drop-in point
for a user's own audio (SFX/ for one-shots, Tracks/ for loops, scan
to regenerate the manifest), and the crossfade desktop README keeps
its "Where the audio lives" section. The story desktop csproj
carries the same line as a build comment.

Settled layout (third reshape - the shared sample core is gone
entirely): each sample owns EVERYTHING it runs, capital-letter
directory included - `samples/Story/Duack.Sample.Story/` (all the
engine-free behavior plus its shared-with-no-one plumbing: the
BmFont HUD stack and the raw-asset contract moved here when the
shared `Duack.Sample.Core` dissolved, the story sample being their
only consumer), `samples/Crossfade/Duack.Sample.Crossfade/`,
`samples/Concurrency/Duack.Sample.Concurrency/` - each beside its
Content and its heads (`Duack.Sample.<Sample>.Desktop/.Web`). A
second sample needing the same plumbing copies it: per-sample
ownership over shared abstractions, mirroring how `Duack` names
the library core and `Duack.MonoGame`/`.KNI` name the adapters.
Namespaces follow (`Duack.Sample.Story`,
`Duack.Sample.Crossfade`); the sample directories are capitalized
(`samples/Story`, `samples/Crossfade`, `samples/Concurrency`).

Open finding:
- The crossfade tracks-only manifest was hand-derived from the
  story manifest (schema 2, empty sfx). Regenerate it with
  `duackcli scan samples/Crossfade/Duack.Sample.Crossfade/Content/Audio`
  to confirm the CLI reproduces it byte-for-byte when convenient.

Pending: CI (the inline task compiles in the named web-head step)
and the maintainer's one-run-per-head - desktop heads scan and play
from their sample's tree, the crossfade web serves exactly the
manifest's entries.
