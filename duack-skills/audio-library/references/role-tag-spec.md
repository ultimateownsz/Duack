# The DUCK role tag

Duack classifies audio files by role - what a file is *for* - using an
embedded tag that travels inside the file itself. This document is the
normative specification: any tool, in any language, can read or write
the tag without running Duack's code.

## Rule 1: precedence

A cue's role resolves through a fixed chain. **The first match wins:**

1. **The DUCK role tag** embedded in the file (below). A tagged file has
   its role wherever it physically sits.
2. **Playlist membership** - a file named in a playlist is a track for
   tooling that has a playlist (the Duack CLI's converter).
3. **The directory convention** - `SFX/` is sfx, `Tracks/` is track.
   This is the default for every untagged file, and Duack's behavior for
   untagged files is identical to before this tag existed.

The tag never *moves* a file and never changes classification for
untagged files. A consumer is never required to tag anything.

## The tag

The tag's field name is `DUCK` (four characters). Its value is one of:

| Value   | Meaning                                        |
|---------|------------------------------------------------|
| `track` | A music track (the music path: playlists, crossfade, looping) |
| `sfx`   | A one-shot sound effect (per-cue plays)        |
| `spatial` | **Reserved.** Recognized, honored by nothing until a future Duack reads it |

An unknown value is ignored (the file classifies by the next precedence
step) and ideally reported as a warning. A reader must never fail on a
missing, unknown, or malformed tag.

### Carriers

The tag rides a container's standard metadata, so ordinary tag editors
can read and write it:

- **WAV (RIFF)**: a `LIST/INFO` sub-chunk with the id `DUCK` and the
  role value as its data (ASCII, optionally NUL-terminated). RIFF INFO
  ids are four-character codes - that is why the field is `DUCK`, not
  the library's five-letter name.
- **OGG Vorbis / OGG Opus**: a Vorbis comment field `DUCK` with the role
  as its value (`DUCK=track` on the wire, in the comment header packet).
- **Reserved for the future, not read today**: MP3 (`TXXX` with the
  description `DUCK`) and M4A (`ilst` free-form data with the name
  `DUCK`).

All comparisons are case-sensitive. A misspelled or lower-cased field
is simply absent, never an error.

## Provenance

When a Duack scanner runs - the `duackcli scan` command for content
tooling and web-build manifests, or `AudioLibrary.ScanDirectory` called
directly by a desktop game - it records per cue *what resolved the role* - the tag
(`tag`), a playlist (`playlist`), or the directory (`directory`) - plus
the file's physical path, in the audio manifest's `entries` map. The
provenance exists so classification surprises are inspectable: it names
which rule to go edit, and it is what makes tag/directory conflicts
visible instead of silent.

## Normative rules for tools

1. The tag wins when present and readable; the directory convention is
   the fallback, never the other way around.
2. A missing, unknown, or malformed tag must never fail a read.
3. A tool that changes one representation of a file's role must keep the
   others consistent: an encoder that carries a tagged WAV into OGG
   writes the equivalent Vorbis comment (Duack's own converter does).

## Reference constants

Duack publishes the constants as `Duack.AudioRoleTag` (`FieldName`,
`ValueOf`, `Parse`, `SpatialValue`) so code against the library never
hand-types a magic string from this page - but a third-party tool is
free to implement this document alone.
