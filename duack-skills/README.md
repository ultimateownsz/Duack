# Duack Skills

Plain-Markdown guides covering common Duack tasks (ducking, buses, mix states, playlists, SFX
variation, spatial, player settings, audio library, config, adapters, CLI, crossfades, concurrency,
track duration, and the audio-core quick reference). This directory is the **single source
of truth** for the skill content.

Duack ships these as plain Markdown you copy into your project so your AI coding assistant
has Duack context without you pasting anything manually. Each file is self-contained.

Browser gotcha: if you copy these into a browser/WASM project, keep the audio flow in Duack's
C# API and adapter layer instead of re-implementing it with vanilla HTML/JS or raw browser
audio code. Desktop builds already use C# and do not involve HTML/JS.

## Add the skill files to your project

The one-liner, if your tool supports the open agent skills ecosystem
(skills.sh):

```
npx skills add ultimateownsz/Duack
```

The repository's `skills.sh.json` points the installer at
`duack-skills/`; you pick the skills and the agent, and the CLI copies
them into the folder your agent reads (`.claude/skills/`,
`.opencode/skills/`, and so on).

Or copy by hand. Run from your project's root folder (e.g. `YourGame/`):

Claude Code / OpenCode — copy into `.claude/skills/` so they are picked up automatically:

macOS / Linux:
```
mkdir -p .claude/skills && cp -r duack-skills/. .claude/skills/
```

Windows (PowerShell or cmd):
```
xcopy /E /I duack-skills .claude\skills
```

The copy ships `CHANGELOG.md` (one line per skill per change) and
`MIGRATION.md` (old to new pairs for every breaking change since the
last shipped preview) alongside the skills, on purpose: if your copy
is older than the package you installed, the changelog tells you what
changed and [`MIGRATION.md`](MIGRATION.md) tells you what to rewrite.

Licensing: the skills are MIT, like the library (each `SKILL.md`
declares `license: MIT` in its frontmatter). Copy them freely.

Other AI tools — point the tool at `duack-skills/`, or paste the relevant
`duack-skills/<topic>/SKILL.md` into your context window before starting a task.

## Source of truth

You can keep `duack-skills/` as the source of truth and gitignore `.claude/skills/`,
or drop `duack-skills/` and commit `.claude/skills/` directly — either works.
