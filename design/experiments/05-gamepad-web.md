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

Result: Parked: the KNI web head's gamepad path is validated end to end
- the maintainer's runs (evidence on #160) show the browser's
gamepadconnected event reaching the page, navigator.getGamepads()
reporting the pad, KNI's GamePad.GetState connecting with a packet
number that tracks the browser timestamp exactly, and every state
(buttons, triggers, axes) mirroring the browser's own report one to
one, including zeros. The one thing never observed is a pressed
button bit: the test environment's pad is a virtual XInput device
(id `xinput localhost:5000:...`, injected by the controller-mapping
software at driver level - it persisted with the browser extension
disabled) whose button array stays all-zero while mashed. So the
question stays open on the hardware side, not the code side: it
reopens when any controller-plus-browser combo reports pressed bits
in the browser's own API (gamepad-tester.com is the quick check), and
then one spike run is expected to turn the check green. The
input-factory registration the first run required is a keeper either
way: without it no gamepad state reaches the game at all.
