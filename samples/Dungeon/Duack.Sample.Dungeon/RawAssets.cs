namespace Duack.Sample.Dungeon;

using System;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// The kinds of raw asset the samples load without a content pipeline. The audio manifest stays
/// audio-only: non-audio assets resolve by kind and name here, never through the manifest.
/// </summary>
public enum RawAssetKind
{
    /// <summary>A texture, e.g. a sprite or the font atlas page (<c>.png</c>).</summary>
    Texture,

    /// <summary>A BMFont text-format font (<c>.fnt</c>) plus its atlas page (the <c>.png</c> the
    /// parsed font's <see cref="BmFont.PageFile"/> names, resolved next to the <c>.fnt</c>).</summary>
    Font,

    /// <summary>An animation chain clip in the AnimationEditor formats — <c>.achj</c> (JSON)
    /// first, <c>.achx</c> (XML) second; the two are the same chains in two serializations.</summary>
    Animation,
}

/// <summary>
/// Engine-free raw-asset resolution: pure path composition per kind, mirroring
/// <c>SoundEffectClipLibrary.CandidateUris</c>. No IO happens here — a head passes its own
/// stream opener to <see cref="RawAssetLoader"/>. Kinds map to subdirectories under the root
/// (default <c>Content</c>): <c>Textures/</c>, <c>Fonts/</c>, <c>Animations/</c>, matching the
/// committed <c>Content/Fonts/hud.fnt</c> layout the story heads already ship.
/// </summary>
public static class RawAssets
{
    /// <summary>The ordered candidate URIs for a raw asset: per-kind extension order under
    /// <c>{root}/{kindDir}/{name}.{ext}</c>. The first candidate a head can open wins.</summary>
    public static IReadOnlyList<string> Candidates(RawAssetKind kind, string name, string root = "Content") =>
        kind switch
        {
            RawAssetKind.Texture => new[] { $"{root}/Textures/{name}.png" },
            RawAssetKind.Font => new[] { $"{root}/Fonts/{name}.fnt" },
            RawAssetKind.Animation => new[] { $"{root}/Animations/{name}.achj", $"{root}/Animations/{name}.achx" },
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown raw asset kind."),
        };

    /// <summary>The atlas page URI for a parsed font: the page file the <c>.fnt</c> names,
    /// resolved in the same directory as the <c>.fnt</c> itself.</summary>
    public static string FontAtlasPage(string fontUri, BmFont font)
    {
        // URI composition, not filesystem math: Path.GetDirectoryName normalizes to
        // backslashes on Windows, which leaked a mixed-separator URI (#314). The URI space
        // here is forward-slash by contract — Candidates builds it that way, and
        // case-sensitive web hosts 404 on a mismatch — so separators are normalized and the
        // directory is split by hand.
        var normalized = fontUri.Replace('\\', '/');
        var lastSlash = normalized.LastIndexOf('/');
        return lastSlash < 0
            ? font.PageFile
            : $"{normalized[..(lastSlash + 1)]}{font.PageFile}";
    }
}

/// <summary>
/// Loads raw assets through an injected stream opener: tries the candidates for the kind in
/// order and hands back the first stream that opens, together with the URI that satisfied it.
/// When no candidate opens, the miss is NAMED — every attempted path is reported — instead of a
/// silent null.
/// </summary>
public sealed class RawAssetLoader
{
    private readonly Func<string, Stream?> _tryOpen;

    /// <param name="tryOpen">Opens a URI, or returns null when it does not exist. A head wires
    /// this to its platform's storage, e.g. <c>uri => TitleContainer.OpenStream(uri)</c>.</param>
    public RawAssetLoader(Func<string, Stream?> tryOpen)
    {
        _tryOpen = tryOpen ?? throw new ArgumentNullException(nameof(tryOpen));
    }

    /// <summary>Loads the first openable candidate for the asset. Returns the stream (open, left
    /// for the caller to dispose) and the URI it loaded from.</summary>
    /// <exception cref="RawAssetNotFoundException">No candidate could be opened; the exception
    /// lists every path that was attempted.</exception>
    public (Stream Stream, string Uri) Load(RawAssetKind kind, string name, string root = "Content")
    {
        if (TryLoad(kind, name, out var stream, out var uri, out var attempted, root))
            return (stream!, uri!);

        throw new RawAssetNotFoundException(kind, name, attempted);
    }

    /// <summary>Non-throwing variant: on miss, <paramref name="attempted"/> reports every
    /// candidate path that was tried.</summary>
    public bool TryLoad(RawAssetKind kind, string name,
        out Stream? stream, out string? uri, out IReadOnlyList<string> attempted, string root = "Content")
    {
        if (string.IsNullOrEmpty(name))
            throw new ArgumentException("Asset name is required.", nameof(name));

        attempted = RawAssets.Candidates(kind, name, root);
        foreach (var candidate in attempted)
        {
            var opened = _tryOpen(candidate);
            if (opened is null)
                continue;

            stream = opened;
            uri = candidate;
            return true;
        }

        stream = null;
        uri = null;
        return false;
    }

    /// <summary>Loads one specific URI (e.g. a font's atlas page, resolved by
    /// <see cref="RawAssets.FontAtlasPage"/>). The miss names the URI.</summary>
    public Stream LoadUri(string uri)
    {
        if (string.IsNullOrEmpty(uri))
            throw new ArgumentException("Asset URI is required.", nameof(uri));

        return _tryOpen(uri) ?? throw new RawAssetNotFoundException(uri);
    }
}

/// <summary>A raw asset no candidate could load. The message names every attempted path — the
/// miss is reported, not swallowed.</summary>
public sealed class RawAssetNotFoundException : Exception
{
    public RawAssetKind? Kind { get; }
    public string Name { get; }
    public IReadOnlyList<string> Attempted { get; }

    public RawAssetNotFoundException(RawAssetKind kind, string name, IReadOnlyList<string> attempted)
        : base($"No {kind.ToString().ToLowerInvariant()} asset named '{name}' was found. " +
               $"Attempted: {string.Join(", ", attempted)}")
    {
        Kind = kind;
        Name = name;
        Attempted = attempted;
    }

    public RawAssetNotFoundException(string uri)
        : base($"No raw asset was found at '{uri}'.")
    {
        Kind = null;
        Name = uri;
        Attempted = new[] { uri };
    }
}
