# exp: 17-multitrack-stems

Question: can one playlist track be played as several sample-aligned
stem layers whose volumes fade independently at runtime - on desktop
over the existing SoundEffectInstance clip seams, and on the KNI web
head over a WebAudio layer path extending the existing
`webaudio-sfx.js` bridge (looped `AudioBufferSourceNode`s sharing one
start timestamp) - so a listener hears one aligned track whose layers
come and go, rather than a crossfade between whole pre-mixed tracks?

Scope: this answers whether layered playback even works here, not
whether the API should ship - the feature request is #303, registered
in `design/deferred.md`. The web spike also measures the loop gap the
deferred gapless-looping entry wants measured, since layered playback
needs looped WebAudio scheduling anyway.

Criteria: measured first, listened last - no agent listens to audio,
so the perceptual verdicts are the maintainer's:

- Desktop: four stem layers of one loop start from one play call.
  Measured: no layer starts more than one frame after the first; a
  per-layer fade in and out is clean to the ear (no click, no zipper).
- Web: the same four layers loop via WebAudio with one shared
  `start(when)` timestamp. Measured: every layer's scheduled start is
  identical, the computed position readback stays within 50 ms of an
  independent timer, and the loop seam has no audible gap.
- Memory: the decoded stem set for one track is measured (four
  3-minute stereo layers are about 120 MB of raw PCM by arithmetic;
  record the actual) and released on track switch.
- Autoplay: the layers unlock through the bridge's existing gesture
  handling in both Chromium and Firefox.
- Listening: the stems sound like one track (no flam or phase smear
  between layers), per-layer fades sound intentional, and ducking
  still ducks every layer.

Time box: two afternoons - one desktop spike, one web spike.
Throwaway code on `exp/multitrack-stems`, never merged as-is.
