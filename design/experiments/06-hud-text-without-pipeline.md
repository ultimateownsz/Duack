# exp: 06-hud-text-without-pipeline

Question: can the samples render readable HUD text (menus, dialogue,
settings labels, voice counters) on both heads without a content
pipeline `SpriteFont` - via a bitmap-font atlas generated at build time
by KernSmith (MIT, BMFont `.fnt` + `.png` output, committed as static
files like the sprite and audio assets), by extending the concurrency
sample's pixel-glyph approach to a full glyph set, or by accepting one
pipeline-built font as the single pipeline exception?

Criteria: a settings-style menu of labels plus a short dialogue line
renders legibly at the samples' target resolutions on desktop and in
the browser, with the decision criterion being the smallest code and
content cost that survives the AOT web head (no reflection-based font
loading); the chosen route and its cost recorded as evidence on #161. If the
pixel-glyph route wins, the salvage of the concurrency sample's HUD
(C7) covers the drawing primitive it needs.

Time box: one afternoon - one spike per route at most, judged against
the same menu mock. The KernSmith route is the leading candidate: the
atlas is generated on the dev machine (its CLI or a one-off script,
never in the game), committed as `.fnt` + `.png`, and read by a small
trim-safe parser - the same no-runtime-dependency shape the sprite
loading takes, with the maintainer's endorsement.
