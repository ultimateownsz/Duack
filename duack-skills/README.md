# Duack Skills

Agent skills for the [Duack](https://github.com/ultimateownsz/Duack) audio library —
teach your AI coding assistant sidechain ducking, bus mixing, mix states, crossfades,
playlists, SFX variation, spatial audio, player settings, the two-directory audio
convention, and the `duackcli` tool, so it works with Duack's real API instead of
guessing.

The skills follow the open [Agent Skills](https://agentskills.io) specification, so
they work with any agent that supports skills — Claude Code, Claude, Codex, Cursor,
Antigravity, GitHub Copilot, OpenCode, and more. This directory is the **single source
of truth** for the skill content; the plugin manifests and marketplace files around it
only point here.

## Skills

| Skill | Description |
|---|---|
| [audio-core](skills/audio-core/SKILL.md) | Core types, namespaces, and quick reference for the whole library |
| [config](skills/config/SKILL.md) | Authoring audio config in C# with `AudioConfigBuilder`, sanitize clamping, hot reload |
| [adapters](skills/adapters/SKILL.md) | Picking and wiring the desktop (`Duack.MonoGame`) and web (`Duack.KNI`) backends |
| [audio-library](skills/audio-library/SKILL.md) | The `SFX/` + `Tracks/` two-directory convention, scanning, and web manifests |
| [buses](skills/buses/SKILL.md) | The flat bus table, the built-in master/music/sfx buses, per-cue routing, runtime volume |
| [ducking](skills/ducking/SKILL.md) | Sidechain ducking with named sources, attack/hold/release, pulse ducking |
| [mix-states](skills/mix-states/SKILL.md) | Named per-bus mix states, instant apply, eased transitions |
| [crossfade](skills/crossfade/SKILL.md) | Sequential crossfades, hard cut vs equal-power ramps, ducking during transitions |
| [playlists](skills/playlists/SKILL.md) | Playlist authoring, repeat/shuffle modes, bag-style shuffle, auto-build from the library |
| [sfx-variation](skills/sfx-variation/SKILL.md) | `MarbleBag` draw-without-replacement randomization, pitch/volume jitter per cue |
| [spatial](skills/spatial/SKILL.md) | 2D positional SFX: listener positioning, saturating pan, distance models |
| [concurrency](skills/concurrency/SKILL.md) | Global and per-cue voice caps, stealing policies, refusal reasons |
| [player-settings](skills/player-settings/SKILL.md) | Player-facing volume settings, perceptual curves, persistence stores |
| [track-duration](skills/track-duration/SKILL.md) | Reporting position/duration to Duack for now-playing UI |
| [cli](skills/cli/SKILL.md) | The `duackcli` tool: WAV→OGG convert, manifest scan, loudness normalize |

Each skill is one self-contained Markdown file: frontmatter with the Duack package
version its samples were verified against, a per-skill install section naming exactly
the packages the feature needs, and where it works (desktop / browser-WASM / both).

## Installation

### Claude Code

The repository ships a plugin marketplace manifest, so Claude Code installs the
skills as a plugin:

```
claude plugin marketplace add ultimateownsz/Duack
claude plugin install duack@duack-skills
```

From within a Claude Code session:

```
/plugin marketplace add ultimateownsz/Duack
/plugin install duack@duack-skills
```

To pick up new skills later, run `claude plugin update duack@duack-skills`.

### Codex

Add the plugin from this repository:

```
codex plugin marketplace add ultimateownsz/Duack
```

Then install Duack from the plugin directory in Codex.

### Cursor

The repository ships a Cursor marketplace manifest pointing at the same skills
folder. Add the marketplace by URL `https://github.com/ultimateownsz/Duack`, then
install the `duack` plugin.

### Antigravity

```
agy plugin install https://github.com/ultimateownsz/Duack
```

### Any other agent (skills.sh)

The universal installer, which asks which agents to install into:

```
npx skills add ultimateownsz/Duack
```

The repository's `skills.sh.json` points the installer at `duack-skills/skills/`;
you pick the skills and the agent, and the CLI copies them into the folder your
agent reads (`.claude/skills/`, `.opencode/skills/`, and so on).

### By hand

Run from your project's root folder (e.g. `YourGame/`), copying the skills — not
this README or the changelog files:

macOS / Linux:
```
mkdir -p .claude/skills && cp -r duack-skills/skills/. .claude/skills/
```

Windows (PowerShell or cmd):
```
xcopy /E /I duack-skills\skills .claude\skills
```

Other AI tools — point the tool at `duack-skills/skills/`, or paste the relevant
`duack-skills/skills/<topic>/SKILL.md` into your context window before starting a
task.

## Staying current

The copy ships `CHANGELOG.md` (one line per skill per change) and
[`MIGRATION.md`](MIGRATION.md) (old to new pairs for every breaking change since the
last shipped preview) alongside the skills, on purpose: if your copy is older than
the package you installed, the changelog tells you what changed and `MIGRATION.md`
tells you what to rewrite. Each skill's frontmatter names the Duack package version
its samples were verified against.

Licensing: the skills are MIT, like the library (each `SKILL.md` declares
`license: MIT` in its frontmatter). Copy them freely.

## Source of truth

You can keep `duack-skills/` as the source of truth and gitignore
`.claude/skills/`, or drop `duack-skills/` and commit `.claude/skills/` directly —
either works.

Browser gotcha: if you copy these into a browser/WASM project, keep the audio flow
in Duack's C# API and adapter layer instead of re-implementing it with vanilla
HTML/JS or raw browser audio code. Desktop builds already use C# and do not involve
HTML/JS.
