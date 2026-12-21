# exp: 14-web-async-fetch

Question: can the KNI web head resolve raw-asset contract loads whose
decode needs an async HTTP fetch without widening the contract's
engine-free, synchronous resolution shape - for example an adapter-side
prefetch during the sample's existing loading phase - so the first draw
never blocks on the network and the contract stays callable from code
that has never heard of `async` (#239)?

Prior proof the shape works: #157's spike already fetched a sprite PNG
over HTTP and decoded it with `Texture2D.FromStream` on the web head,
including the fallback probe - a 404 at `sprites/` resolving through
the `Content/sprites/` candidate - so the fetch-decode-fallback chain
is proven; the experiment asks whether that chain can sit behind one
adapter without the async-ness leaking into the shared contract.

Criteria: an `exp/web-async-fetch` spike runs one existing sample's
loading phase on the web head with every sprite and font asset fetched
and decoded before the first draw frame; the contract's public shape
as shipped in phase 01 is unchanged (measured: no new async member on
the contract); a deliberately missing candidate exercises the named-miss
report, and a fallback candidate resolves per the kind's candidate
order. Measured: the loading phase completes with the network log
showing every fetch finished before the first draw, and the miss report
names the missing candidate. Evidence lands as comments on #239.

Time box: one afternoon - one spike branch, one web-head run.

Result: Adopted - the web head can serve the sync, engine-free contract
from an async prefetch without widening it. Evidence: Firefox and
Chromium runs (maintainer, 2026-12-21), both showing the full
sequence - hud.fnt + hud.png + hero.achx + the animation's own texture
(Gulfin.png, resolved relative to the achx) fetched while the boot
screen shows, "prefetch complete: 4 fetched, all before the first draw
frame" landing before StartGame, the named miss and the achj-to-achx
fallback reported from LoadContent, and the animated hero sprite
visible on screen in both scenes in both browsers. The contract gained
no async member; the async-ness lives entirely in the adapter's
prefetch, awaited before Run. Two gotchas recorded: misses must be
negative-cached (otherwise the sync LoadContent probes re-fetch known
misses through KNI's synchronous XHR - the deprecation warning in the
first Firefox run), and an animation's texture resolves relative to
the .achx like the font's atlas page (authored data the loader
follows). Maintainer addendum: the AnimationEditor + aecli pair
accelerates authoring these assets headlessly (the Gulfin chain was
authored in the AE and pushed mid-experiment), so the samples
pipeline can build sprite/animation content from user instructions
without the editor open. Spike branch exp/web-async-fetch (PR #261,
never merged); shipping code lands with the sample-quality
initiative, whose phase-01 links back here.
