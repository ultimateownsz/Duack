# Duack.Spike.Web — prerequisite spikes (exp branch)

One KNI/Blazor WASM head answering the five would-this-work questions behind the
sample portfolio. This branch is experiment evidence, never merged as-is; shipping
code is written fresh under the plan. Not part of `Duack.slnx` — build it explicitly.

```sh
dotnet run --project spikes/Duack.Spike.Web
```

Open the served page, click Start (the browser needs a gesture for audio), open
devtools: every check logs a `[spike] NAME PASS|FAIL ...` line. On screen each
check is a status square: grey pending, green pass, red fail, orange needs a human.

| Check | Issue | Evidence |
|---|---|---|
| PNG | #157 | `Texture2D.FromStream` decodes `wwwroot/Content/sprites/sheet.png` (a committed placeholder) and draws it |
| ACHJ | #158 | `AnimationChainListSave.FromJsonStream` (from the `FlatRedBall.AnimationChain.Common` NuGet, MIT, AOT-safe manual JSON) parses a hand-authored `spike.achj` in the editor's pinned camelCase wire format and animates its `walk` chain via the normalized frame coordinates |
| GAMEPAD | #160 | `GamePad.GetState(PlayerIndex.One)` in the browser; PASS is human evidence — connect a controller and press a button (A/B/Start/D-Up) |
| FONT | #161 | a hand-generated BMFont text `.fnt` + `font.png` atlas parses and renders digits — the placeholder stands in for the KernSmith-generated atlas; the route question (generated atlas vs pixel glyphs vs pipeline font) is settled on the maintainer's machine |
| BURST | #162 | press **B**: 50 cues through `WebAudioSfxBackend` against a global cap of 8 with oldest-voice stealing; the numeric half (max active <= 8) is on screen, the audible half is human listening |

Keyboard: **B** fire burst, **R** re-run load checks. Gamepad: A/B/Start/D-Up.

## Two facts to verify on first restore (the sandbox has no .NET SDK)

- The `FlatRedBall.AnimationChain.Common` package is pinned to `0.7.0-preview.1`
  (the only published line, resolved from the NU1103 restore report). If the
  restore still disagrees, the source is `src/AnimationChain.Common` in
  vchelaru/FlatRedBall2.
- The `AnimationChainListSave` namespace is assumed `FlatRedBall2.AnimationEditorCommon`
  (that is where its `SeqjObject` helper lives); adjust the using if restore says otherwise.

## What is deliberately placeholder

The sprite sheet, font atlas, and `.achj` are generated placeholders — the experiments
test the loading paths, not the art. The maintainer replaces them with the Debts-pack
sheet and an editor-authored `.achj` for the final confirmation run; the audio cues are
the existing sample `hit-1..3` wavs. See the experiment docs
(`design/experiments/04..07-*.md`) for each question's criteria and time box.

## KNI constructor-enumeration probe (exp/gamepad-ctor-workaround)

Upstream `Platforms/Input/.Blazor/ConcreteGamePad.cs` guards its startup
enumeration with `if (_gamepads[deviceIndex] != null)` — the internal array,
all null at construction — so a pad already visible at boot is never added;
only the `gamepadconnected` event path works (`Window_OnGamepadConnected ->
AddDevice`, wired by nkast.Wasm's `Window.10.0.3.js` listener). The spike's
`index.html` now dispatches a synthetic `gamepadconnected` for every connected
pad within ~500 ms of load: if `[spike-js] ctor-enumeration fixup ...` in the
devtools console is followed by the `GAMEPAD` check's KNI-side
`GamePad 1: connected=True` line without a physical reconnect, the upstream bug
is confirmed, the dispatch is a working sample-side workaround, and the console
log is the repro evidence for the upstream issue. The probe also warns when a
pad's `mapping` is not `standard` — KNI's `AddDevice` silently drops those.
