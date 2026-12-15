# Duack — LDtk Orthogonal Maps Spike (experiment 09)

Feasibility spike for `design/experiments/09-ldtk-orthogonal-maps.md`:
can MonoGame.Extended's `LDtkJsonParser` load an LDtk-authored orthogonal
dungeon level on both heads, without the content pipeline, and render it
with `TilemapSpriteBatchRenderer`?

This branch is the evidence. It is never merged as-is.

## What is here

- `LdtkSpikeGame.cs` — one shared game, linked into both heads. It prints a
  `[spike] NAME PASS|FAIL` console line per experiment criterion:
  `PARSE`, `ORTHO`, `LAYERS`, `PROP`, `RENDER`, `DOOR`. On the web head the
  LDtk parser runs with a `TitleContainer`-backed resolver that logs every
  external resource it requests (`[spike] resolver requested: ...`) — that
  log is the evidence of what LDtk pulls (level files, tileset textures).
- `Desktop/` — MonoGame DesktopGL head (`Program.cs` → file-system resolver).
- `Web/` — KNI Blazor WASM head (`Program.cs` → `TitleContainer` resolver),
  same canvas/host shape as the prerequisite-spikes web head.

## What the maintainer authors (criterion: authored in LDtk itself)

Create the level in the LDtk editor (https://ldtk.io), not by hand-writing
JSON, and commit the outputs:

- Desktop: `Desktop/Content/maps/dungeon.ldtk` (plus its external level
  files and the tileset PNG, same folder).
- Web: `Web/wwwroot/Content/maps/dungeon.ldtk` (same files, same layout).

Level contents the spike expects (small dungeon):

Tileset art: **Debts in the Depths** by Reaktori
(https://reaktori.itch.io/debts-in-the-depths-asset-pack, CC0, Comfy52
palette) — the pack the portfolio overview's C2 already names for
committed art. Use its wall tiles (stone/brick/brimstone, 3 variants
each) for the map; the animated water/lava tiles are a good fit for a
later dungeon sample phase, not this spike. Credit the pack per C2 (CC0
does not require it, the project does) wherever the level's art lands:

    Tileset: "Debts in the Depths" by Reaktori — CC0
    (https://reaktori.itch.io/debts-in-the-depths-asset-pack)

1. A tile layer or two of rooms/walls/floor built from the pack's wall
   tiles (the PNG spritesheet exported from the pack is the LDtk
   tileset).
2. A tile layer named **`Doors`** — the spike toggles its visibility when
   Space is pressed (`DOOR PASS`).
3. An **entity** named or classed **`Trigger`** carrying **at least one
   custom field** — the spike prints each field key/value it can read
   through the Extended properties API (`PROP PASS`). Give it, say, a
   `String` field `message = "You feel a draft..."` so the value is
   recognizable in the console.
4. Keep the project a single level, orthogonal, one tileset (external or
   embedded — the resolver log will show which files matter).

## Run

Desktop:

    dotnet run --project spikes/Duack.Spike.Ldtk/Desktop

Web (then open the served URL, click Start, read devtools console):

    dotnet run --project spikes/Duack.Spike.Ldtk/Web

Controls: arrows/WASD move the camera, Space toggles the Doors layer,
Escape quits (desktop).

## Restore facts (authored without an SDK in the sandbox)

- The spike is written blind against the MonoGame.Extended sources at the
  6.1.1 tag (parser/renderer/properties/camera APIs verified against
  `source/MonoGame.Extended/Tilemaps/**` in the upstream repo) — it has
  **not** been compiled or run from this environment. First restore may
  need small signature fixes; record them as comments/commits here.
- `MonoGame.Extended` **6.1.1** NuGet declares **no framework
  dependencies**, while the upstream repo builds three flavors (MonoGame,
  FNA, KNI via `DefineConstants`) — which flavor the shipped binaries
  target is part of what this run decides. If the desktop head (MonoGame
  DesktopGL 3.8.5.1) or the web head (nkast 4.3.9001) fails with a
  type-identity/assembly-load error (`FileNotFoundException` for
  `MonoGame.Framework.*` or `nkast.Xna.Framework.*`), that is evidence,
  not a spike bug: record it, and retry with Extended built from source
  against the matching framework (`KNI.Extended.sln` /
  `DefineConstants=KNI` for the web head).
- Web head mirrors the prerequisite-spikes host: KNI 4.3.9001, Blazor
  WASM 10.0.11, shim script version `10.0.3`, `net10.0`; desktop head is
  `net8.0` (matching `Duack.Sample.Desktop`).

## Verdict

The run evidence (console lines from both heads) is posted to the
experiment doc and the umbrella issue #156; the verdict line
(`Adopted|Parked|Rejected`) lands in `design/experiments/09-ldtk-orthogonal-maps.md`
via a docs PR on master, never by editing this branch's README.
