# exp: 09-ldtk-orthogonal-maps

Question: can MonoGame.Extended's format-agnostic Tilemaps system load
an LDtk-authored orthogonal level on both heads (desktop and the KNI
web head) via the runtime `LDtkJsonParser` - no content pipeline - with
its external level files and textures resolved through the
`TitleContainer`-backed resolver, and render it with the
frustum-culling `TilemapSpriteBatchRenderer` at the samples' target
resolutions?

Format decision recorded up front: LDtk over Tiled, because every
planned portfolio sample is top-down orthogonal - the hoarde survivor,
the MGS-style stealth sample, and the Tetris-like shooter - and LDtk is
the lighter editor for that shape (one `.ldtk` project, grid-based
rooms, enums/entities for doors and triggers). Isometric is out of
scope: Extended's LDtk support is orthogonal-only, so an isometric
sample would re-open the Tiled question; parked in
`design/deferred.md`.

Criteria: one small dungeon level (a few rooms, walls, a door, a
trigger entity) authored in LDtk itself, loaded on the web head with
the AOT constraints honored (no reflection; the parser and its
resolvers must trim safely) and on the desktop head from the same
committed `.ldtk` + `.png` files, rendering with `BlendState.
NonPremultiplied` (runtime parser loads non-premultiplied PNGs).
Measured: the level loads and draws tile-identical on both heads, the
parse path allocates no pipeline content, and one tile-layer property
(enum or custom field) survives the round trip into game logic (the
door opens on the trigger). Evidence recorded here.

Time box: one afternoon - one level, one loader spike, one run per
head.
