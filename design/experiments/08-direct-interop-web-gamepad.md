# exp: 08-direct-interop-web-gamepad

Question: can a sample-side gamepad reader poll the browser's Gamepad
API through direct JS interop (no Wasm.Dom Gamepad shim) and drive the
game loop in a Chromium-based browser, where KNI's shim never connects
(#160), so the samples have pad input today and the KNI maintainer has
a working reference for their fix?

Criteria: a JS-side poller snapshots navigator.getGamepads() into a
global, a C# reader pulls the snapshot at frame rate with edge
detection over the standard button layout, and a real controller button
press both turns the gamepad check green and fires the burst in
Chromium - the run evidence (maintainer browser run) lands as a comment
on #165. The reader is removable sample code: it is deleted, not
adapted, once KNI's shim connects in Chromium (#160's reopening
condition), and the paired evidence (working direct interop vs the
non-connecting shim, same binary, same browser) is the upstream KNI
report's input.

Time box: one afternoon - one poller, one reader, one run.
