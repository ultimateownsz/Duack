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
