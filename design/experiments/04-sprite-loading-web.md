# exp: 04-sprite-loading-web

Question: can a KNI web head decode a raw sprite-sheet PNG served from
`wwwroot` at runtime via `Texture2D.FromStream`, so the planned samples
ship no content pipeline on either head?

Criteria: a minimal web head on an `exp/sprite-loading-web` branch loads
a sprite-sheet PNG over HTTP and draws a frame from it; the run evidence
(a CI run or a maintainer browser run - the sandbox has no .NET SDK)
lands as a comment on #157. The companion question - the AnimationEditor
`.achj` wire format the loader must parse - is pinned from the editor's
own source (`src/AnimationChain.Common` in FlatRedBall2, MIT): chains
carry Name/Frames/Loop, frames carry TextureName, FrameLength (in the
file's TimeMeasurementUnit, seconds by default) and normalized 0-1
texture coordinates, and the AOT-safe loader candidate is the published
`FlatRedBall.AnimationChain.Common` package rather than a hand-rolled
parser (evidence on #158); its browser-run confirmation rides this
experiment's web head (#158).

Time box: one spike per backend (a KNI web head and a MonoGame desktop
control), one afternoon total; the desktop control is only needed to
prove the shared recipe, since desktop `Texture2D.FromStream` is
already the known-good path. The maintainer authors the sample `.achj`
from the Debts pack's PNGs in the AnimationEditor, so the spike loads
real assets, not mocks.

Result: Adopted: the maintainer's browser run (commit f414ed2,
2026-12-06, evidence on #157) logged `[spike] PNG Pass decoded 64x64
RGBA` - the web head decodes a raw sprite PNG served from wwwroot via
`Texture2D.FromStream` over HTTP and draws it, with the first probe
404ing at `sprites/` and the `Content/sprites/` fallback resolving.
The desktop control rides the sample phases (desktop FromStream is
the known-good path). The companion .achj half also passed in the same
run (chains, frames, normalized coordinates parsed by the MIT
`FlatRedBall.AnimationChain.Common` package, evidence on #158); its
box keeps the real-asset remainder - one run with the maintainer's
editor-authored .achj from a Debts sheet.
