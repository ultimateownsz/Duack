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
