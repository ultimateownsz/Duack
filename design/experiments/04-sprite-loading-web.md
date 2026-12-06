# exp: 04-sprite-loading-web

Question: can a KNI web head decode a raw sprite-sheet PNG served from
`wwwroot` at runtime via `Texture2D.FromStream`, so the planned samples
ship no content pipeline on either head?

Criteria: a minimal web head on an `exp/sprite-loading-web` branch loads
a sprite-sheet PNG over HTTP and draws a frame from it; the run evidence
(a CI run or a maintainer browser run - the sandbox has no .NET SDK)
lands as a comment on #157. The companion question - the AnimationEditor
`.achj` wire format the loader must parse - is pinned in the same
verdict, from a file authored by the maintainer (#158).

Time box: one spike per backend (a KNI web head and a MonoGame desktop
control), one afternoon total; the desktop control is only needed to
prove the shared recipe, since desktop `Texture2D.FromStream` is
already the known-good path.

Result: (open - the spike branches have not been run yet; the verdict
lands here with the evidence when the time box is spent.)
