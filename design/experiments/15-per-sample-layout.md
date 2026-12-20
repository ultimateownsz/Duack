# exp: 15-per-sample-layout

Question: does a directory-per-sample layout - each sample owning its
own engine-free core (`.Core` or `.Common`, whichever name reads better
once judged in place) plus one project per platform head - extend to a
new platform or a new engine with less friction than the current flat
layout, where all samples share one `Duack.Sample.Core` and two shared
heads (`Duack.Sample.Desktop`, `Duack.Sample.Web`) (#240)?

Prior proof the shape works: both existing heads already build from one
engine-free core - the mix-state controller, BMFont parser/layout, and
story controller live in `Duack.Sample.Core` and are pinned headlessly
by `Duack.Sample.Tests` - so the engine-free-core-plus-thin-heads
split is demonstrated; the experiment asks whether that split scales
better when the unit of growth is the sample, not the platform.

Criteria: an `exp/per-sample-layout` spike moves one existing sample
(the crossfade vignette is the smallest candidate) into
`samples/<name>/` with its own core project and per-head projects, with
the shared raw-asset contract and any truly shared plumbing (HUD, input
recipes) factored where the spike finds them genuinely common - and
then adds a mock third head (an empty project standing in for Android
or iOS) to both the restructured sample and one un-restructured sample.
Measured: the mock head on the restructured sample touches only the
new head project and the sample's own directory, while the same
addition on the flat layout reaches into shared projects; both real
heads still build and their pins stay green; and the sample's
functional behavior - what it expects of its core - is spelled out as
the per-sample core's contract, so a future engine adapter inherits
the behavior rather than rewriting it. Evidence lands as comments on
#240.

Time box: one afternoon - one sample restructured, one mock head added,
one build run per real head.

Result: (open - the verdict lands with the spike's evidence on #240)
