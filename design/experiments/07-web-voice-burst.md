# exp: 07-web-voice-burst

Question: does the web SFX backend hold a burst of overlapping one-shots
under the voice limit - a hoarde-style 50-cue burst against a cap of 8
with oldest-voice stealing - without audible dropouts or artifacts on
the browser head, and does the numeric active-voice readback stay at or
below the cap while it happens?

Criteria: a minimal web head on an `exp/web-voice-burst` branch fires
the burst; the numeric check (active-voice count at or below the cap,
recorded as a comment) is agent-verifiable, the audible check (no
clicks, no frozen mix) is human listening per C4; the desktop control
reuses the known-good `SoundEffectSfxBackend` path. The concurrency
sample's slot-bar visualization is the reference for what the burst
should look like; evidence lands on #162.

Time box: one afternoon - one web spike, the desktop control rides the
existing sample wiring.
