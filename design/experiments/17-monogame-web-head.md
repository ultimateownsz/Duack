# exp: 17-monogame-web-head

Question: can MonoGame 3.8.7-preview.1's new Web platform
(browser-wasm + WebGL2 over the native runtime - the first-party
path that removes the reason KNI holds the web role) run one
existing Duack sample end to end through a new adapter, with zero
changes to the sample's own code and both existing heads?

Prior proof the shape works: the two existing heads already split
the adapter-from-sample-core way (#157's per-head PNG decode, exp
09's shared resolution), and exp 13's open spike asks the same
"adapter, not rework" question of a non-MonoGame head with the same
diff criterion. This spike is the MonoGame-family sibling: same
criterion, different runtime - no Blazor bootstrap, .NET 10 + the
wasm-tools workload, MonoGame.Framework.Native +
MonoGame.Runtime.Browser.WebGL2.

Criteria: an `exp/monogame-web-head` spike adds one head project plus
adapter glue to one existing sample; `git diff --stat` over the spike
shows changes only in the new head's project and its adapter file -
the sample's own code, the desktop head and the KNI web head
untouched. The head boots and renders in a Chromium-based browser
via `dotnet publish` plus a static server (the preview template's
VSCode launch commands are known broken upstream; the boot probe
spends no box on them). Then the audio probe: either music and SFX
audibly play through a new `IMusicBackend`/`ISfxBackend` pair (the
KNI head's WebAudio seams the reference), or the exact missing
surface is documented with the failing evidence - a documented no
is a valid result and parks the idea in design/deferred.md with its
reopening condition. The vehicle is an existing sample; the dungeon
game is out of the box on purpose (gameplay-first,
07-sample-portfolio phase 02 - it inherits whatever this concludes
when its audio layer starts, and blocks neither direction).
Evidence (maintainer browser run, per the exp 04 precedent) lands
as comments on #297.

Time box: one afternoon for the boot-and-render probe; a second
afternoon for the audio probe, only if the first resolves yes.

Result: (open - the verdict lands with the spike's evidence on #297)
