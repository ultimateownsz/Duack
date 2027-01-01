# Duack.Sample.Crossfade — Crossfade Demo

Minimal **Crossfade demo** using the KNI (web) adapter. Built to isolate and A/B crossfade behavior.

## Controls (identical behavior on the desktop head)

Every control of the two section columns, per input:

| Action | Mouse & keyboard | Gamepad |
|---|---|---|
| Play track 1 / 2 / 3 | Click the track row, or `1` / `2` / `3` | Move the highlight to the track row, then `A` |
| Previous track | The `< Previous` button | `LT` or the button |
| Play / pause / resume (pause preserves position) | `P` or the transport button | `Y` or the button |
| Stop (full teardown) | `S` or the Stop button | `B` or the button |
| Next track | `Space` | `RT` or the button |
| Crossfade toggle (equal-power ramp vs hard cut; audible on the next switch) | `X` or left-click the "Crossfade enabled" checkbox | `X` or the checkbox |
| Crossfade duration 4s / 8s / 12s / 16s | Click the preset buttons | `LB` (shorter) / `RB` (longer) |
| Master volume | Drag the vertical slider | `R-Stick` (up/down, from anywhere) |
| Move the focus highlight | — | `L-Stick` / D-Pad |
| Activate the highlighted control | — | `A` |

**Gamepad (#160):** any button starts the game from the boot screen. Shortcuts work
without moving the highlight; the master volume rides the RIGHT stick from anywhere,
so the left stick only moves the highlight. Chromium does not count a pad press as a
user-activation gesture, so a run started from the pad needs one click or keypress
before audio is audible (Firefox resumes from the pad alone) — the on-screen amber
hint says so until then.

**Input routing (#363):** this head carries no input-factory registration: the framework
self-discovers the platform's input factory at boot. The framework is dual-path, and which
path wins at boot is environment-dependent - the discovery's failure (input unrouted) was
observed on this very pin in the #160 spike - so the input verdict here (keyboard and pad,
unregistered) stays a human browser run, the standing #160 verdict.

**Pause/resume (Duack #67):** `P` or the Pause button pauses the active track preserving its
exact position and resumes from it — distinct from the Play button's full `Stop`/`Play` teardown,
so both contracts are testable side by side. On web the pause is the element's own pause and the
position readback is the element's real clock; on desktop the clip clock freezes with the
instance. Pausing mid-crossfade pauses the active track in place; the fade continues on resume.

The legend overlay explains the controls. Use longer durations (12s/16s) to clearly hear tracks overlapping on the web backend. For a full scripted example with SFX and ducking, see [the story demo](../../story/Duack.Sample.Story.Web) (**Game demo**).

**Unattended playback:** with no interaction, the current track keeps playing forever — every
restart runs the same fade in / fade out, until you press Stop. Each restart shows a brief
`↻ looped` badge on the meter (a Von Restorff cue: the one moment that differs from the steady
state is the one you notice).

**Now-playing toast:** every track change names itself — a crossfade into another track,
prev/next, or the first start pops a toast in the bottom-left corner naming what is now
playing, holds it for three seconds, and fades it out. The crossfade announces the change
audibly; the toast names it (the same sound-announces-text pairing as the story demo's HUD).
It appears on the change and is gone after — no persistent element; the status line owns the
steady state. The toast draws on the game canvas (the committed BMFont atlas, the same draw
block in all three heads), so where the card covers that corner the card's status line
carries the same information.

**Duration readout:** the status line shows `elapsed - total` where the backend knows the track's
duration. This sample is a web head, and KNI does not surface the element's duration yet (the
browser knows it after the media loads; KNI's managed API never reports it), so the status shows
elapsed only. Desktop heads read the real duration through `IAudioClip.DurationSeconds`.

## Mobile

Mobile browsers are not supported yet. The page layout stacks vertically on small screens, but
playback there is untested and may not work: mobile audio needs a user gesture, and the KNI web
player has not been exercised on touch devices. Desktop browsers are the supported way to run
this sample.