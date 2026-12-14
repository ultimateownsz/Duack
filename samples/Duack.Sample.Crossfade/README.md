# Duack.Sample.Crossfade — Crossfade Demo

Minimal **Crossfade demo** using the KNI (web) adapter. Built to isolate and A/B crossfade behavior.

**Controls:**
- Click track rows or press `1` / `2` / `3` to switch tracks (triggers a crossfade)
- `Space` — next track
- `P` or the transport button — one state-driven button: ▶ Play → ⏸ Pause → ▶ Resume (pausing preserves the exact position)
- `S` or the Stop button — ends the current track (full `Stop` teardown)
- Click preset buttons at the bottom: `4s` / `8s` / `12s` / `16s`
- Click the bottom-left toggle or press `X` — toggle crossfade on/off (green = equal-power ramp, red = hard cut)
- Drag the vertical volume slider (bottom of the card) — master bus volume, applied live

**Gamepad (#160):** any button starts the game from the boot screen. The left stick or D-Pad
moves a visible highlight across the page's controls — up/down or left/right — and `A`
activates the highlighted one, answering like a mouse click on it: the current track
(playing or paused) play/pauses, any other row crossfades into it; on the volume slider
the stick adjusts the level. Shortcuts work without moving the highlight: `B` stop,
`X` toggle crossfade, `Y` play/pause, `LB`/`RB` previous/next crossfade duration,
`LT`/`RT` previous/next track. Chromium does not count a pad press as a user-activation
gesture, so a run started from the pad needs one click or keypress before audio is audible
(Firefox resumes from the pad alone) — the on-screen amber hint says so until then.

**Pause/resume (Duack #67):** `P` or the Pause button pauses the active track preserving its
exact position and resumes from it — distinct from the Play button's full `Stop`/`Play` teardown,
so both contracts are testable side by side. On web the pause is the element's own pause and the
position readback is the element's real clock; on desktop the clip clock freezes with the
instance. Pausing mid-crossfade pauses the active track in place; the fade continues on resume.

The legend overlay explains the controls. Use longer durations (12s/16s) to clearly hear tracks overlapping on the web backend. For a full scripted example with SFX and ducking, see [Duack.Sample.Web](../Duack.Sample.Web) (**Game demo**).

**Unattended playback:** with no interaction, the current track keeps playing forever — every
restart runs the same fade in / fade out, until you press Stop. Each restart shows a brief
`↻ looped` badge on the meter (a Von Restorff cue: the one moment that differs from the steady
state is the one you notice).

**Duration readout:** the status line shows `elapsed - total` where the backend knows the track's
duration. This sample is a web head, and KNI does not surface the element's duration yet (the
browser knows it after the media loads; KNI's managed API never reports it), so the status shows
elapsed only. Desktop heads read the real duration through `IAudioClip.DurationSeconds`.

## Mobile

Mobile browsers are not supported yet. The page layout stacks vertically on small screens, but
playback there is untested and may not work: mobile audio needs a user gesture, and the KNI web
player has not been exercised on touch devices. Desktop browsers are the supported way to run
this sample.