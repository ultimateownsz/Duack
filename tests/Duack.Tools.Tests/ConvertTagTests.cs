namespace DuackCli.Tests;

/// <summary>
/// Convert honoring the DUCK role tag (#205): a track-tagged WAV is a song even without a
/// playlist entry naming it, and a converted OGG carries the source's role tag in its Vorbis
/// comment so the file stays the classification truth (C6 - the consistency rule).
/// </summary>
public class ConvertTagTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "duack-convert-tag-" + Guid.NewGuid().ToString("N"));

    public ConvertTagTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    private (int code, string outText, string errText) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var code = Cli.Run(args, output, error);
        return (code, output.ToString(), error.ToString());
    }

    private string PathOf(string name) => Path.Combine(_dir, name);

    private string WriteWav(string name, double seconds = 0.1)
    {
        var path = PathOf(name);
        TestWav.WriteSine(path, seconds);
        return path;
    }

    private string WritePlaylist(params string[] songNames)
    {
        var tracks = string.Join(", ", songNames.Select(n => $$"""{ "name": "{{n}}", "context": "Overworld" }"""));
        var path = PathOf("playlists.json");
        File.WriteAllText(path, $$"""{ "playlists": { "overworld": { "tracks": [ {{tracks}} ] } } }""");
        return path;
    }

    private void Tag(string file, string role)
    {
        var (code, _, err) = Run("tag", PathOf(file), role);
        Assert.True(code == 0, err);
    }

    [Fact]
    public void A_tagged_track_converts_without_a_playlist_entry()
    {
        WriteWav("battle.wav");
        Tag("battle.wav", "track");
        var playlist = WritePlaylist("theme_a"); // names a song that does not even exist

        var (code, outText, err) = Run("convert", _dir, PathOf("out"), "--playlists", playlist);

        Assert.Equal(0, code);
        Assert.True(File.Exists(PathOf(Path.Combine("out", "battle.ogg"))), outText + err);
    }

    [Fact]
    public void An_untagged_wav_stays_not_song()
    {
        WriteWav("laser.wav");
        var playlist = WritePlaylist("theme_a");

        var (code, outText, _) = Run("convert", _dir, PathOf("out"), "--playlists", playlist);

        Assert.Equal(0, code);
        Assert.False(File.Exists(PathOf(Path.Combine("out", "laser.ogg"))));
        Assert.Contains("not-song=1", outText);
    }

    [Fact]
    public void An_sfx_tagged_wav_is_not_a_song()
    {
        WriteWav("laser.wav");
        Tag("laser.wav", "sfx");
        var playlist = WritePlaylist("theme_a");

        var (code, outText, _) = Run("convert", _dir, PathOf("out"), "--playlists", playlist);

        Assert.Equal(0, code);
        Assert.False(File.Exists(PathOf(Path.Combine("out", "laser.ogg"))));
        Assert.Contains("not-song=1", outText);
    }

    [Fact]
    public void A_converted_ogg_carries_the_role_tag()
    {
        WriteWav("battle.wav");
        Tag("battle.wav", "track");
        var playlist = WritePlaylist("theme_a");

        Run("convert", _dir, PathOf("out"), "--playlists", playlist);

        var ogg = PathOf(Path.Combine("out", "battle.ogg"));
        Assert.Equal("track", AudioRoleTagReader.TryReadValue(ogg)); // the file stays the truth (C6)
    }

    [Fact]
    public void An_untagged_song_converts_to_an_untagged_ogg()
    {
        WriteWav("theme_a.wav");
        var playlist = WritePlaylist("theme_a");

        Run("convert", _dir, PathOf("out"), "--playlists", playlist);

        var ogg = PathOf(Path.Combine("out", "theme_a.ogg"));
        Assert.Null(AudioRoleTagReader.TryReadValue(ogg)); // no source tag: nothing invented
    }

    [Fact]
    public void All_mode_carries_an_sfx_tag_into_the_ogg()
    {
        WriteWav("laser.wav");
        Tag("laser.wav", "sfx");

        var (code, _, _) = Run("convert", _dir, PathOf("out"), "--all");

        Assert.Equal(0, code);
        var ogg = PathOf(Path.Combine("out", "laser.ogg"));
        Assert.Equal("sfx", AudioRoleTagReader.TryReadValue(ogg));
    }
}
