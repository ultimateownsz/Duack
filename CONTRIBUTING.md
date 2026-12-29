# Contributing to Duack

Duack is a small audio library for MonoGame, KNI, and FlatRedBall2
games, desktop and web: crossfades, playlists, ducking, volume
management. MIT-licensed, free for commercial games.

It is in preview. What it is today is what it is; what it will be is
still being decided by what real games turn out to need. A real issue
says more here than any roadmap.

## Versioning

Duack stays on 0.x while in preview: there is no planned 1.0.0 and no
date for one. A 0.x number is the honest state of a library whose API
is still being decided by what real games need. While in preview:

- A release that only fixes or adds bumps the patch and starts at
  `preview.1`: `0.1.1-preview.1`, then `0.1.2-preview.1`, and so on.
- A breaking API change bumps the minor: `0.2.0-preview.1`. Under 0.x,
  a minor bump is the ecosystem's understood "this stream may break
  you" signal, so the number itself carries what the changelog entry
  already has to say.
- The preview counter exists only to re-publish the same version:
  `0.1.1-preview.2` outranks `preview.1` in NuGet precedence, so it
  is the escape hatch when a shipped preview turns out broken; new
  work never increments it.
- A release that ships none of those (docs, samples, tooling only) still
  bumps the patch: every release moves the base version.
- `1.0.0` happens only when real usage exists, the API has held
  unchanged across a couple of releases, and backward compatibility is
  a commitment worth making. That decision is made then, not promised
  here.

The version lives in `Directory.Build.props` and must match the release
tag; the release workflow enforces the match and promotes
`## [Unreleased]` into the versioned section. CLI tags (`cli-v*`)
release in lockstep with library previews.

## Three routes, pick one

- A bug: open an issue with a minimal repro. For audio, the repro is
  partly what you heard: engine and version, desktop or web, file
  format, what you expected, what you heard, and the smallest
  AudioConfigBuilder chain or Play sequence that triggers it. Send it
  in whatever shape you have; narrowing it down is our half of the
  work.
- A feature idea: open an issue describing the problem you are hitting,
  not the API you imagine. One use case per request.
- Docs, samples, small fixes: open a PR directly.

It is all the GitHub flow you already use; nothing here is a new
process to learn.

## What happens next

- Every feature request is recorded in `design/deferred.md` with the
  concrete condition under which it reopens: a real issue, a repro, a
  second report. The issue then closes with a pointer to that entry,
  so the last thing you see is the door back in, not a wall.
- Reproduced bugs become fixes under `plan/` and ship with a
  regression test.
- The planning workspace under `plan/` and `design/` is public. Read it
  to see what is in flight; you never have to write to it. Its
  irreducible complexity stays on our side of the desk.

Small PRs land faster: one change per PR, and effort accelerates as
the finish line gets close.

## Pull requests

1. An agreed issue first, except typos and tiny doc fixes.
2. One change per PR.
3. A test that fails before your bug fix and passes after it.
4. Run it on at least one target (desktop or web) and say which.
5. Touches the public API? Say so in the description. Preview churn
   is expected and gets announced in release notes.

## Test-driven development

We work test-first: a bug fix ships with a test that failed before it,
and a new behavior ships with a test that pins it. A change with no
test needs a written reason in the changelog entry. The working
procedure (red, green, refactor) and which suites to run live in
`AGENTS.md` — the same file your AI assistant should read.

## AI-assisted work

Use whatever tools help you. You own all of it: understand the code,
test it, and be able to explain it in review. Say in the PR
description if a substantial part was AI-generated. PRs nobody is
responsible for close without review.

If you use an AI assistant, hand it the working briefs before it
writes anything: `AGENTS.md` is the contract every reviewer measures
diffs against, and `.opencode/agents/` holds the reviewer briefs our
own reviewers use. OpenCode and Claude Code users can also copy
`duack-skills/` into their skills folder for Duack domain context
(see `duack-skills/README.md`). Giving your tool the same contract
upfront is how a PR passes review the first time.

## Commits

Conventional Commits (`feat:`, `fix:`, `refactor:`, `docs:`, `test:`,
`chore:`); breaking changes use the `!` suffix or a `BREAKING CHANGE:`
footer. If your tooling does not set them, the maintainer sets the
type in the squash-merge title. The changelog is generated from
commits. The commit and issue-title conventions in full (including the
`Refs:` footer for planned work) live in `AGENTS.md`.

## Scope, provisionally

The decline test is simple: is this a real audio problem a real game is
hitting? In preview, even that boundary is provisional. The value
proposition of Duack shifts as consumers use the library, so what
matters is evidence, not a fixed promise: refused ideas still get
their reopening condition in `design/deferred.md`, and ideas that turn
out to be needed become the roadmap.

## Build and test

```
dotnet build Duack.slnx
dotnet test Duack.slnx
```

To prove the core stays BCL-only, restore into an empty package cache:

```
$env:NUGET_PACKAGES = "$env:TEMP\duack-empty-cache"
dotnet test tests/Duack.Tests
```

## Scope boundaries

- **Do not fold an audio mixer UI into Duack.** Editor-adjacent tooling stays in the host
  game; only `tools/duackcli` (as `duackcli convert`/`scan`/`normalize`) lives here.
- **Do not delegate playlist state to `MediaQueue` or `MediaPlayer`.** Duack's own
  `MusicPlaylistController` is the single sequencing path for both backends.
- **Mobile is out of scope** until further notice. Desktop (MonoGame DesktopGL) and web
  (KNI/WASM) are first-class.
- The core (`src/Duack`) is pure BCL; the architectural rules in `AGENTS.md` say
  what that forbids. Package naming and namespaces are listed in the README.

## License

MIT. By contributing you license your work under the same terms.
