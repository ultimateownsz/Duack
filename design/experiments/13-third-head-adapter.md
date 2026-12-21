# exp: 13-third-head-adapter

Question: can a non-MonoGame head - FNA on desktop first, a FlatRedBall
variant second - load the samples' raw assets through one new adapter
with zero changes to `Duack.Sample.Core`'s raw-asset contract, proving
the initiative's claim that a new head is an adapter, not a rework
(#238)?

Prior proof the shape works: the two existing heads already split
exactly this way - #157 proved the KNI web head decodes sprite PNGs via
`Texture2D.FromStream` over HTTP while the desktop head does the same
from disk, and exp 09 proved a runtime LDtk parser plus
`TitleContainer`-backed resolvers load the same committed files on
both heads - so decode differing per head while resolution stays shared
is demonstrated, not hoped for. The experiment asks whether that split
survives a head outside the MonoGame family.

Criteria: an `exp/third-head-adapter` spike adds one FNA desktop head to
one existing sample; `git diff --stat` over the spike shows changes only
in the new head's project and its adapter file - the sample core and
both existing heads untouched; the sample loads and renders its sprite,
font, and animation assets through the contract; and no sample code
names an engine type outside an adapter. Measured: the diff touches
exactly one adapter plus project files, and the sample runs with every
asset loaded through the contract. Evidence lands as comments on #238.

Time box: one afternoon per head - FNA first; the FlatRedBall variant
only if FNA resolves yes.

Result: (open - the verdict lands with the spike's evidence on #238)

Spike (branch exp/third-head-adapter, never merged as-is): a new FNA
desktop head (samples/story/Duack.Sample.Story.Fna) builds the story
sample. The audio adapter problem is the spike's live question: FNA
implements the same XNA4 API as MonoGame.Framework but is a different
assembly, so Duuck.MonoGame cannot be referenced - the head compiles
the adapter package's SOURCES into itself (Compile Include of
src/Duack.MonoGame/*.cs) against the FNA.Core package, with zero
changes to those sources; if that compiles, the adapter layer is
source-portable across the XNA4 family, not just binary-bound to
MonoGame. The head loads font, and the hero animation (the Gulfin
chain + texture, carried over from exp 14) through a new FNA
RawAssetAdapters - the adapter is a near-copy of the MonoGame one,
TitleContainer and FromStream included; the achx parser is
spike-scoped duplication of the web head's, with extraction into the
sample core left as a shipping decision. The sample core and both
existing heads are untouched except Duack.slnx listing the new
project.

Compile phase (CI green, PR #263 never merged, 2026-12-21): the head
builds with the Duack.MonoGame sources unchanged - the audio adapter
layer is source-portable across the XNA4 family. Findings so far, all
in the new head's files only:
- FNA ships no NuGet package by policy (any NuGet FNA is unauthorized),
  so the head bootstraps the official release zip (pinned 26.11) into
  externals/ and project-references FNA.Core.csproj - the SDK-style
  net8.0 project; FNA.csproj in the zip is the legacy non-SDK VS
  project (defaults to net40 on a modern SDK and fails without the
  targeting pack).
- FNA is XNA4-accurate, not MonoGame-compatible: MonoGame's
  convenience SpriteBatch.Begin(samplerState:) overload does not exist
  there - the head uses XNA4's full Begin signature. Convenience-API
  drift is the one adaptation a MonoGame sample needs; the shared core
  and adapter sources needed none.
- Restore ordering, the hard one: a ProjectReference to the
  bootstrapped FNA cannot survive a restore that runs before the zip
  exists - the solution-level restore never runs the bootstrap target
  and an IDE restore hard-fails NU1105 on the not-yet-downloaded
  project (found by the maintainer in Rider; CI's single dotnet build
  had masked it). The working shape: the bootstrap DOWNLOADS, UNZIPS
  AND BUILDS FNA (MSBuild Restore;Build of FNA.Core.csproj) before
  reference resolution, and the head references the produced
  FNA.dll by HintPath - a plain Reference takes no part in restore,
  and hint-path resolution happens after the bootstrap has run, so
  the fresh-clone restore and the first build both work.
Runtime phase pending: the maintainer's local run (hero animating +
audio playing) lands as comments on #238.
