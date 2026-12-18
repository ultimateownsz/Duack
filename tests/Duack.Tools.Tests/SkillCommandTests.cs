using System.Reflection;

namespace DuackCli.Tests;

/// <summary>
/// The <c>duackcli skill</c> command (#204): the runtime-discoverability bridge. An agent that
/// finds an installed binary gets the matching agent-facing skill text without the repo, README,
/// or skills.sh; the printed frontmatter's <c>duack</c> version must equal the tool's own
/// version, which is what the lockstep cli-v tags keep honest.
/// </summary>
public class SkillCommandTests
{
    private (int code, string outText, string errText) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var code = Cli.Run(args, output, error);
        return (code, output.ToString(), error.ToString());
    }

    [Fact]
    public void Skill_command_prints_the_cli_skill_text()
    {
        var (code, outText, errText) = Run("skill");

        Assert.Equal(0, code);
        Assert.Equal(string.Empty, errText);
        Assert.StartsWith("---", outText); // the verbatim SKILL.md, frontmatter included
        Assert.Contains("name: cli", outText);
        Assert.Contains("## Commands", outText);
    }

    [Fact]
    public void Skill_text_version_matches_the_running_tool()
    {
        var (code, outText, _) = Run("skill");

        Assert.Equal(0, code);
        var informational = typeof(Cli).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        var toolVersion = informational.Split('+')[0];
        var line = outText.Split('\n').FirstOrDefault(l => l.TrimStart().StartsWith("duack:"));
        Assert.NotNull(line);
        Assert.Equal(toolVersion, line.Split(':', 2)[1].Trim());
    }

    [Fact]
    public void Usage_lists_the_skill_command()
    {
        var (_, outText, _) = Run("help");

        Assert.Contains("skill", outText);
    }
}
