# exp: 17-monogame-web-head

Question: can MonoGame 3.8.7-preview.1's new Web platform
(browser-wasm + WebGL2 over the native runtime - the first-party
path that removes the reason KNI holds the web role) run one
existing Duack sample end to end through a new adapter, with zero
changes to the sample's own code and both existing heads?

Prior proof the shape works: the two existing heads already split
the adapter-from-sample-core way (#157's per-head PNG decode, exp
09's shared resolution), and exp 13's open spike asks the same
"adapter, not rework" question of a non-MonoGame head with the same
diff criterion. This spike is the MonoGame-family sibling: same
criterion, different runtime - no Blazor bootstrap, .NET 10 + the
wasm-tools workload, MonoGame.Framework.Native +
MonoGame.Runtime.Browser.WebGL2.

Criteria: an `exp/monogame-web-head` spike adds one head project plus
adapter glue to one existing sample; `git diff --stat` over the spike
shows changes only in the new head's project and its adapter file -
the sample's own code, the desktop head and the KNI web head
untouched. The head boots and renders in a Chromium-based browser
via `dotnet publish` plus a static server (the preview template's
VSCode launch commands are known broken upstream; the boot probe
spends no box on them). Then the audio probe: either music and SFX
audibly play through a new `IMusicBackend`/`ISfxBackend` pair (the
KNI head's WebAudio seams the reference), or the exact missing
surface is documented with the failing evidence - a documented no
is a valid result and parks the idea in design/deferred.md with its
reopening condition. The vehicle is an existing sample; the dungeon
game is out of the box on purpose (gameplay-first,
07-sample-portfolio phase 02 - it inherits whatever this concludes
when its audio layer starts, and blocks neither direction).
Evidence (maintainer browser run, per the exp 04 precedent) lands
as comments on #297.

Time box: one afternoon for the boot-and-render probe; a second
afternoon for the audio probe, only if the first resolves yes.

Result: **Adopted** (2026-12-28). The maintainer's browser runs on real
hardware (Firefox on an RTX 3070 + Chromium, localhost) exercised the
graduation PR #328 end to end: audio loads and plays through the
`duack-music.js` bridge, the player-settings persistence cycle holds
(drag → save → reload → restored), and the real-Firefox drag race that
the instrumented trace exposed is fixed by the tick-pulled command
slot. The maintainer accepted with the merge instruction — that word is
the audible-crossfade verdict the box waited on. The adapter graduated
as `src/Duack.MonoGame.Web` (never merged from the exp branch as-is;
the graduation PR carried the renames, the skills changeover and the
CI updates); the web-adapter presentation ruling (both heads per
sample) landed with the crossfade sample, and the Story/Concurrency
samples give way to the Dungeon sample's own audio work (#274-#287), so
no separate graduation initiative opens for them.

Spike (branch `exp/monogame-web-head`, never merged as-is): a new head
(first pushed as `samples/Crossfade/Duack.Sample.Crossfade.MgWeb`; the
naming ruling below renamed it `Duack.Sample.Crossfade.Web`) for the
crossfade sample, whose .Desktop/.Web split is what the master-branch
question was about.
The dogfood report (#297 comment) banked the adapter path; this spike
executes it against MonoGame 3.8.7-preview.1's actual packages.

Maintainer presentation ruling (2026-12-27, the master-branch question
answered): the graduation ships BOTH web heads per sample — each sample
gains a MonoGame.Web `.Web` head while the KNI head stays as `.KNI`, so
a KNI user keeps the battle-tested stack and a MonoGame user gets the
first-party preview; the adapters skill's package table and the samples'
READMEs present the two engines side by side. This makes the graduation
an initiative-sized landing (per-sample .Web heads, the Story head's
rename, skills, CI's wasm-tools), not a single PR.

Maintainer naming ruling (2026-12-27): samples that use MonoGame.Web
carry the `.Web` suffix; the KNI web heads (today's `.Web`) become
`.KNI`. Applied on this branch to the crossfade sample:
`Duack.Sample.Crossfade.Web` (KNI/Blazor) is now
`Duack.Sample.Crossfade.KNI`, and the MonoGame.Web head
(`Duack.Sample.Crossfade.MgWeb`) is now `Duack.Sample.Crossfade.Web`.
The Story head (`Duack.Sample.Story.Web`, KNI) carries the same ruling
at graduation — its rename rides the graduation PR, not this spike (its
namespace, not just its folder, would change). The diff criterion
amendment: the KNI head's CODE stays untouched; the folder rename is
the maintainer's explicit naming ruling. The CI/pages workflow paths
followed the rename; the duack-skills path mentions ship with the
graduation PR.

Maintainer direction (2026-12-27, after the first boot-probe push): the
web seams are NOT to ride compile-includes out of `src/Duack.KNI` in the
head — the adapter exists as a real package. The spike now carries
`src/Duack.MonoGame.Web/`: the framework-free seams copied per-adapter (the
dogfood's per-adapter-package ruling; `Duack.KNI` keeps its own), the
`AudioElementMediaPlayerHost` music bridge moved in from the head, and
the JS assets shipped the packaged way — `wwwroot/duack-music.js` and
`wwwroot/duack-webaudio.js` (the sfx bridge under the contract's
`window.DuackAudio.sfx` namespace, migrated from KNI's flat
`DuackWebAudio`; `IWebAudioNative`'s [JSImport] paths updated to match).
The head references `src/Duack.MonoGame.Web` like any other adapter; the JS
serves from the app root in a project-reference publish (the files flow
through the static web assets pipeline; `_content/<Package>/` is the
RCL/nuget-packaged shape). The head keeps nothing but its page glue
(`index.html`, a page-visible status helper, Game1 wiring) — and its
manifest load no longer fails silently: the tried paths and the error
land on the page status line and console, and the loaded counts
(tracks/sfx) print on every boot, so the next "loads nothing" run says
exactly which link broke.

Boot-and-render probe evidence (agent run, 2026-12-27; the browser run
itself is the maintainer's, per the exp 04 precedent):

- The head is a `Microsoft.NET.Sdk.WebAssembly` project, net10.0 +
  `browser-wasm`, `WasmBuildNative` - exactly the shipped template's
  shape (`MonoGame.Application.Web.CSharp` in MonoGame.Templates.CSharp
  3.8.7-preview.1), with `MonoGame.Framework.Native` +
  `MonoGame.Runtime.Browser.WebGL2` 3.8.7-preview.1 and a
  `BrowserGame.RunAsync(new Game1())` Main. No Blazor bootstrap, as the
  doc predicted.
- Diff criterion met: `git diff --stat` over the spike touches only the
  new head's folder, one `Duack.slnx` line and one `.gitignore` line
  (the head's manifest-copied audio, the same ignore shape the KNI web
  head already has). The sample core, the desktop head and the KNI web
  head are untouched.
- The compile-link story held exactly as the dogfood reported —
  `IMediaPlayerHost`, `MediaEndState`, `MediaPlayerMusicBackend` and
  `LocalStorageKeyValueStorage` compiled into the head unmodified on the
  first push — and the maintainer then ruled the seams belong in a real
  per-adapter package, which is what `src/Duack.MonoGame.Web` now is (see above).
  `WebAudioSfxBackend`/`IWebAudioNative` ship in the adapter but are not
  exercised by this music-only sample; the sfx bridge's portability was
  already proven live by the dogfood.
- The missing music bridge exists as adapter-owned code now: the adapter
  ships `wwwroot/duack-music.js` (`window.DuackAudio.music`: one
  `<audio>` element; play/pause/stop/position/duration/seek;
  `wantPlaying` retry-on-gesture so a pre-gesture start goes audible
  mid-position) and the `AudioElementMediaPlayerHost` ([JSImport] only)
  implements `IMediaPlayerHost` over it. This is the duack-music.js
  candidate from the dogfood report, as adapter-shipped JS + a C# host.
- `dotnet publish -c Release` succeeds end to end: Emscripten link
  (libSDL2/libFAudio/mgruntime into dotnet.native.wasm, 2.9 MB), the
  `_monogame/` host scripts + `content-manifest.txt`, and the
  manifest-driven audio copy all land in `publish/wwwroot`. A loopback
  static server serves every URI the boot and audio paths need (index,
  host scripts, dotnet.js, the manifest, the tracks).
- The head boots behind its own Start button: `start()` from
  `_monogame/monogame-web-host.js` runs only on the click, so both
  bridges create their audio surfaces after the gesture - the KNI head's
  unlock model instead of relying on the runtime's canvas-gesture
  activation. Host `onStatus`/`onFirstFrame`/`onError` paint a
  page-visible status line - the dogfood's diagnosability ask, first
  cut. `DuackAudio.music.state()` is the console bisect probe, and the
  Start button pre-checks the bridge before boot: a missing
  `duack-music.js` (stale or partially-served folder - the maintainer's
  2026-12-27 run hit exactly this) is reported on the status line
  instead of dying inside the JSImport resolver as a cryptic
  `AggregateException: DuackAudio not found`.
- Two preview findings for the record: (1) this preview's
  `browser-audio.js` already implements Song-path activation (muted
  start, resume on canvas gesture) - the "no resume API" gap the
  dogfood hit is Song-path-only and does not bind the adapter, which
  avoids FAudio entirely; the SDL2/FAudio silent failure the dogfood hit
  is exactly why. (2) MonoGame.Web publish trims: the sample core's
  `CrossfadeSample.SavePlayerSettings` raises a real trim-analysis
  warning (`SerializeToElement` at CrossfadeSample.cs:230,
  reflection-based) - pre-existing core work for whichever head ships.

The boot screen also starts from any gamepad button press (page-side
polling + the connect event, the KNI head's boot behavior, #160's
playability contract carried over); per the unlock contract a pad press
is not a user-activation gesture in Chromium, so audio stays locked
until the first click/keypress and the music bridge's wantPlaying retry
goes audible mid-position then.

Maintenance-run evidence (maintainer browser runs + agent headless
probes, 2026-12-27/28, graduation PR #328):

- Player-settings persistence works end to end on the `.Web` head:
  headless Chromium (playwright, loopback static serve of a fresh
  publish) drags the slider, stores `master_volume`, and restores it
  after reload; the maintainer's real Firefox runs (RTX 3070, localhost)
  repeat the cycle — drag to 0.85, reload, restored 0.85; drag to 0.47,
  reload, restored 0.47.
- KNI-parity re-check after the command-path fix: the `.KNI` head,
  booted and really-dragged in the same headless Chromium (Blazor WASM
  boots under SwiftShader), shows the identical contract — drag to 0.26
  holds, `%` follows, `master_volume` stores 0.26, reload restores 0.26.
  The card's command mechanism legitimately differs per host (Blazor's
  own `@oninput` dispatch there, the tick-pulled pending slot on `.Web`);
  the adapters-skill gotcha (no `[JSExport]` calls from DOM events) does
  not bind Blazor's pipeline, and neither head regresses.
- Bridge unification (maintainer ruling: the samples ride the shared JS
  audio layer; Story/Concurrency give way to Dungeon later): `Duack.KNI`
  ships `AudioElementMediaPlayerHost` + `duack-music.js` beside
  `KniMediaPlayerHost`, `webaudio-sfx.js`/`window.DuackWebAudio` are
  retired for `duack-webaudio.js`/`window.DuackAudio.sfx`, and the
  crossfade `.KNI` head's music moved onto the element host. Re-verified
  the same way: boot, real drag (0.26 holds, `%`, stored, restored after
  reload), and the bridge reports the track's duration on play. Headless
  media playback itself suspends under SwiftShader (the `.Web` head —
  user-verified audible on real hardware — freezes identically), so the
  audible crossfade stays the maintainer's verdict item.
- The real-Firefox drag exposed a command-path race the synthetic probes
  could not: an instrumented trace showed the drag's synchronous
  `[JSExport]` commands sent (0.57..0.75) but a delayed input event
  replaying the drag's pre-drag value (0.53) six seconds after pointerup,
  regressing the slider intermittently. Fix: the page queues the volume
  into a pending slot the game pulls on its own tick (`HeadUi.Push`),
  stale `input` events (>300 ms after pointer/key activity) are dropped,
  and the thumb is never written while the pointer holds it (Firefox
  aborts drags on page writes; Chromium keeps the interacted value).
  The reusable form is the adapters skill's page-to-game gotcha.

Audio probe (pending): needs the maintainer's browser run of
`dotnet publish` output + static server on `exp/monogame-web-head` -
keys 1-9/Space/X/P/S drive the same crossfade demo through
duack-music.js; `DuackAudio.music.state()` answers a silent failure
without a debugger.
