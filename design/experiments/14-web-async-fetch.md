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

Result: (open - the verdict lands with the spike's evidence on #239)

Spike (branch exp/web-async-fetch, never merged as-is): the web story
head's RawAssetAdapters gained an async PrefetchAsync(HttpClient) that
fetches every candidate of the sample's assets (hud font + its atlas
page resolved by the parsed fnt, a deliberately missing texture, and an
animation that exists only as .achx) while the boot screen shows, and
the sync TryOpen serves the warm cache first (TitleContainer stays the
fallback). Index.razor kicks the prefetch after first render and the
now-async JSInvokable StartGame awaits it before Run, so every fetch
finishes before the first draw frame; the contract itself (phase-01's
shipped shape) is untouched - no async member. Evidence expected: the
console lines ([exp14] fetched/miss/named miss/fallback resolved/prefetch
complete) on a browser run, landing as comments on #239.

Firefox run (maintainer, 2026-12-21, first evidence): the full expected
sequence held - hud.fnt and hud.png fetched, the missing texture named
as a miss, the achj probe missed and hero.achx fetched, "prefetch
complete: 3 fetched" landing ~5.7 s before StartGame - and both report
lines (named miss, fallback via candidate order) printed from
LoadContent. Gotcha recorded: misses were not negative-cached, so the
LoadContent probes re-fetched the known-missed candidates through
KNI's synchronous XHR (the "Synchronous XMLHttpRequest on the main
thread is deprecated" console warning); the adapter now caches known
misses so a deliberate miss costs exactly one fetch. Visible half
added after the maintainer replaced the placeholder with a real
4-frame AnimationEditor chain: the adapter parses the achx's frames
(texture relative to the achx, seconds, pixel coords), prefetches the
named texture, and the story's player rectangle is replaced by the
animated sprite in both the overworld walk and the battle screen - a
running animation is the on-screen loading proof.
