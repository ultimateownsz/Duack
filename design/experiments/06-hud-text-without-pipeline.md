# exp: 06-hud-text-without-pipeline

Question: can the samples render readable HUD text (menus, dialogue,
settings labels, voice counters) on both heads without a content
pipeline `SpriteFont` - either by extending the concurrency sample's
pixel-glyph approach to a full glyph set, or by accepting one
pipeline-built font as the single pipeline exception?

Criteria: a settings-style menu of labels plus a short dialogue line
renders legibly at the samples' target resolutions on desktop and in
the browser, with the decision criterion being the smallest code and
content cost that survives the AOT web head (no reflection-based font
loading); the chosen route and its cost recorded as evidence on #161. If the
pixel-glyph route wins, the salvage of the concurrency sample's HUD
(C7) covers the drawing primitive it needs.

Time box: one afternoon - one spike per route at most, judged against
the same menu mock.
