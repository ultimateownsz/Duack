# exp: 05-gamepad-web

Question: does a KNI web head read game controller input in the browser
(the Gamepad API behind `GamePad.GetState`), so every portfolio game
can honor keyboard-or-controller playability on the web head (C8), or
does the web head need an input fallback the plan must state?

Criteria: a minimal web head on an `exp/gamepad-web` branch reads
`GamePad.GetState(0)` in the browser with a controller connected and a
button press reaches the game loop, with the run evidence (maintainer
browser run or CI where a browser is available - the sandbox has no
.NET SDK) recorded as a comment on #160; a desktop
control on the same branch proves the shared input path, since
MonoGame desktop gamepad support is the known-good case.

Time box: one spike per head, one afternoon total.

Result: Parked: the web head's gamepad path splits by browser, and
neither half has produced a pressed button in the game loop yet
(evidence on #160). Firefox: KNI's GamePad.GetState connects, its
packet number tracks the browser timestamp exactly, and every state
mirrors the browser's report one to one - but the only pad Firefox
sees is a virtual XInput device (controller-mapping software, driver
level; it survived the extension toggle) whose button array the
browser itself reports as all-zero while mashed. Chromium: the REAL
pad appears (Xbox 360 Controller, standard mapping) and its pressed
bits and axes move in navigator.getGamepads() while mashed - but KNI
never sees it at all: no connected state, no packet, on any player
index, for a whole mash session. So the browser layer is proven with
real hardware, KNI's layer is proven faithful under Firefox, and the
remaining gap is KNI's Blazor gamepad strategy not connecting in
Chromium - a browser-dependent code gap, not a hardware one. It
reopens when that gap is understood or fixed (an upstream KNI report
with this paired log is the natural next step); the explicit
input-factory registration the first run required is a keeper either
way: without it no gamepad state reaches the game at all.
