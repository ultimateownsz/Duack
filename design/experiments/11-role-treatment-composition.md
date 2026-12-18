# exp: 11-role-treatment-composition
Question: Does a cue's resolved role compose safely with the manager that
plays it - does a track-role cue played through the SFX path (or an
sfx-role cue through the music path) either apply the correct per-role
treatment or refuse loudly, rather than silently misbehave?
Criteria: A fixture audio root (one cue name resolved to each role, plus
an untagged control) played through both managers on the desktop head:
bus writes (Music vs Sfx) affect exactly the cues the resolved role
promises; the crossfade applies to track-role cues on the music path and
never half-applies across the wrong path; duck sources targeting each
bus scale only the cues their role put on that bus; a play through the
wrong manager for its role either works with correct treatment or
reports (PlayDetailed/ZeroEffectiveGain pattern), never a silent
no-op or a limiter slot burn. All asserts headless, riding the existing
test fakes (no real audio output needed).
Time box: one afternoon, one head (desktop), one exp/ branch never
merged as-is.
