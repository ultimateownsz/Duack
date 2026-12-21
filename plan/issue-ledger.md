# Issue ledger

One line per issue the run owns: status, who works it, branch/worktree, PR, parked reason.
A restarted run recovers from this file alone; plan status lives in the phase docs.

| Issue | Title (short) | Status | Worker | Branch / PR | Notes |
|---|---|---|---|---|---|
| #156 | audio-led dungeon sample portfolio | open — umbrella | unassigned | — | closes when its five spike boxes + sample phases land |
| #157 | KNI web decodes sprite PNGs | done (evidence) | orchestrator | #163 merged | box ticked by #163; issue closes with the phase |
| #158 | pin AnimationEditor .achj wire format | open | unassigned | — | parse half proven in the #157 run; real-asset remainder open |
| #160 | verify KNI web game controller input | closed (verified) | maintainer | #179 merged | reopen condition met via the #179 workaround; upstream fix tracked in deferred register |
| #161 | HUD text without a content pipeline font | open | unassigned | — | BMFont atlas path proven in the #157 run; real-asset remainder open |
| #161 | HUD text without a content pipeline font | implemented (PR #228 merged, qa good) | orchestrator (no subagent tool this session) | #228 merged | real-asset gate relaxed by the maintainer 2026-12-18; KernSmith asset + legibility moved to #156; phase box ticks on the maintainer's both-heads run; web-compile CI gap filed as #229 |
| #165 | direct-interop web gamepad reader | closed (superseded) | maintainer | #179 merged | superseded by #179's shim workaround; maintainer verified Firefox+Chromium on master; experiment 08 Rejected |
| #171 | hoarde arena gameplay-driven mix states | open | unassigned | — | plan scope recorded via #172; implementation phase next |
| #173 | audio-tweaks upgrade menu in hoarde arena | open | unassigned | — | builds on #171's mix states |
| #230 | samples content pipeline (LDtk maps first) | in progress on exp/ldtk-orthogonal-maps | orchestrator (no subagent tool this session) | exp/ldtk-orthogonal-maps | first slice = LDtk orthogonal maps (exp 09's decision); FRB2-shaped Common-into-heads distribution landed; maintainer authors the LDtk level + both-heads run next |
| #179 | crossfade sample gamepad playability | merged | maintainer | #179 merged | maintainer run on master: real pad green on Firefox and Chromium |
| #202 | warn on minute-long audio in SFX | done (merged via PR #209, qa good) | orchestrator (no subagent tool this session) | branch left per tooling | phase 01 landed; issue closed by the PR |
| #203 | embedded track classification | done (merged via PR #211, qa good) | orchestrator (no subagent tool this session) | branch left per tooling | phase 02 landed; issue closed by the PR |
| #204 | tag command for the embedded mark | done (merged via PR #212, qa good) | orchestrator (no subagent tool this session) | branch left per tooling | phase 03; tag/untag + skill commands landed; issue closed by the PR |
| #205 | convert marked WAVs | done (merged via PR #217, qa good) | orchestrator (no subagent tool this session) | branch left per tooling | phase 03 landed; issue closed by the PR |
| #206 | publish the embedded mark spec | done (merged via PR #211, qa good) | orchestrator (no subagent tool this session) | branch left per tooling | skill references/role-tag-spec.md landed |
| #207 | scan report and CI contract | done (merged via PR #219, qa good) | orchestrator (no subagent tool this session) | branch left per tooling | phase 03 docs box + phase 04 landed; issue closed by the PR |
| #229 | CI builds the web sample explicitly | done — PR #256 squash-merged (qa good, maintainer go); scoped per the issue's ruling: the named step compiles the crossfade web head only | orchestrator (no subagent tool this session) | PR #256 merged | phase-02's final box ticked; deferred register's #231-revert entry is a pointer to the phase; phase-02 Landed, phase-01 unblocked |
| #232 | raw asset loading without a content pipeline | open — umbrella | unassigned | — | plan opened by PR #236; closes when the initiative's phases land, like #156 |
| #233 | engine-free raw-asset loading contract | done (merged via PR #258, qa good) | orchestrator (no subagent tool this session) | PR #258 merged | contract in the shared core: Candidates + opener-injected RawAssetLoader, named miss, D10 atlas rule; issue closed by the PR |
| #234 | route head asset loading through adapters | done (merged via PR #259, qa good, maintainer playable pass) | orchestrator (no subagent tool this session) | PR #259 merged | adapters in both story heads own the only FromStream; contract gained LoadUri for the atlas; issue closed by the PR |
| #235 | headless pins for the raw-asset contract | done (merged via PR #260, qa good) | orchestrator (no subagent tool this session) | PR #260 merged | RawAssetsTests pin candidate orders (incl. D11's achj/achx), the named miss, LoadUri, and the committed font end to end; issue closed by the PR |
| #237 | settings non-audio values experiment | open (exp doc 12) | unassigned | — | spike on exp/settings-non-audio-values; settings phase written only on a yes |
| #238 | third-head adapter experiment | open (exp doc 13) | unassigned | — | runs against the #233 contract |
| #239 | web async fetch experiment | done (Adopted; maintainer verified Firefox + Chromium with the visible sprite) | orchestrator (no subagent tool this session) | exp/web-async-fetch / PR #261 (never merge) | verdict + gotchas in design/experiments/14; shipping code lands with the sample-quality initiative |
| #240 | per-sample layout experiment | done (Adopted; maintainer confirmed 2026-12-20) | orchestrator (no subagent tool this session) | exp/per-sample-layout / PR #246 (never merge) | CI green, duackcli smoke green, maintainer verified locally; verdict in design/experiments/15-per-sample-layout.md; layout ships as 09 phase 02 |
| #241 | normalize drops the DUCK role tag | done (merged via PR #242, qa good) | orchestrator (no subagent tool this session) | PR #242 merged | re-stamp + regression tests; CI green on rebased head e4d9afd; issue closed by the PR |
| #247 | regenerate checked-in audio manifests to schema 2 | done — both checked-in manifests were already schema 2 by the time the phase-02 box landed (verified by inspection); the stale schema-1 TODO retired with PR #256 | maintainer + orchestrator | PR #256 merged | upgrade guide ships in the cli + audio-library skills; the CI drift gate stays in design/TODOS.md |
| #248 | ship the crossfade restructure as a landing change | done (merged via PR #251, qa good) | orchestrator (no subagent tool this session) | PR #251 merged | CI green both runs; box ticked in 720e6b0 with its shipped note; issue closed by the PR |
| #249 | restructure story demos + concurrency into per-sample cores | done — PR #255 squash-merged (qa good, maintainer playable pass) | orchestrator (no subagent tool this session) | PR #255 merged | story demo at samples/story/ with its own core (D20: mix-state controller, HUD text, demo mix ride with it; shared core keeps the BmFont stack), concurrency at samples/concurrency/; behavior unchanged, pure renames |
| #250 | desktop head for the crossfade sample | done — PR #254 squash-merged (qa good, maintainer playable pass); #252 was the earlier BmFont-head merge | orchestrator (no subagent tool this session) | PR #254 merged | CI green; phase-02 box ticked with shipped note in the PR; crossfade core owns its focus model + meter math; the documented equal-power overlap restored (authored fade at the full window), Stop is an explicit-zero teardown |
