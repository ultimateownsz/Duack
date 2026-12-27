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

Result: (open - the verdict lands with the spike's evidence on #297)

Spike (branch `exp/monogame-web-head`, never merged as-is): a new head,
`samples/Crossfade/Duack.Sample.Crossfade.MgWeb` (the crossfade sample,
whose .Desktop/.Web split is what the master-branch question is about).
The dogfood report (#297 comment) banked the adapter path; this spike
executes it against MonoGame 3.8.7-preview.1's actual packages.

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
- The compile-link story held exactly as the dogfood reported:
  `IMediaPlayerHost`, `MediaEndState`, `MediaPlayerMusicBackend` and
  `LocalStorageKeyValueStorage` compile into the head unmodified (plain
  `Compile Include` from `src/Duack.KNI`). `WebAudioSfxBackend`/
  `IWebAudioNative` are NOT linked - the crossfade sample is music-only;
  the sfx bridge's portability was already proven live by the dogfood.
- The missing music bridge exists now: `wwwroot/duack-music.js` defines
  `window.DuackAudio.music` (one `<audio>` element; play/pause/stop/
  position/duration/seek; `wantPlaying` retry-on-gesture so a pre-gesture
  start goes audible mid-position), and the head's
  `AudioElementMediaPlayerHost` ([JSImport] only) implements
  `IMediaPlayerHost` over it. This is the duack-music.js candidate from
  the dogfood report, as JS on the head and a C# host beside it.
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
  cut. `DuackAudio.music.state()` is the console bisect probe.
- Two preview findings for the record: (1) this preview's
  `browser-audio.js` already implements Song-path activation (muted
  start, resume on canvas gesture) - the "no resume API" gap the
  dogfood hit is Song-path-only and does not bind the adapter, which
  avoids FAudio entirely; the SDL2/FAudio silent failure the dogfood hit
  is exactly why. (2) MonoGame.Web publish trims: the sample core's
  `CrossfadeSample.SavePlayerSettings` raises a real trim-analysis
  warning (`SerializeToElement` at CrossfadeSample.cs:230,
  reflection-based) - pre-existing core work for whichever head ships.

Audio probe (pending): needs the maintainer's Chromium run of
`dotnet publish` output + static server on `exp/monogame-web-head` -
keys 1-9/Space/X/P/S drive the same crossfade demo through
duack-music.js; `DuackAudio.music.state()` answers a silent failure
without a debugger.
