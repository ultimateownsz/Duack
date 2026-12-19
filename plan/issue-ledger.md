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
