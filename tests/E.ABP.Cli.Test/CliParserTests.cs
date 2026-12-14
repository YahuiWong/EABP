using E.ABP.Cli.Cli;
using Shouldly;

namespace E.ABP.Cli.Test;

public class CliParserTests
{
    [Fact]
    public void TryParse_Should_Parse_Valid_New_Command()
    {
        var args = new[]
        {
            "new",
            "DemoApp",
            "--profile",
            "enterprise",
            "--modules",
            "file,language",
            "--db",
            "pgsql",
            "--ui",
            "vue",
            "--cache",
            "redis",
            "--jobs",
            "hangfire",
            "--output",
            "./out",
            "--skip-verify"
        };

        var parsed = CliParser.TryParse(args, out var options, out var errorMessage);

        parsed.ShouldBeTrue(errorMessage);
        options.ProjectName.ShouldBe("DemoApp");
        options.Profile.ShouldBe("enterprise");
        options.DbProvider.ShouldBe("pgsql");
        options.UiProvider.ShouldBe("vue");
        options.CacheProvider.ShouldBe("redis");
        options.JobsProvider.ShouldBe("hangfire");
        options.Modules.ShouldContain("file");
        options.Modules.ShouldContain("language");
        options.SkipVerify.ShouldBeTrue();
    }

    [Fact]
    public void TryParse_Should_Reject_Invalid_Profile()
    {
        var args = new[] { "new", "DemoApp", "--profile", "invalid" };

        var parsed = CliParser.TryParse(args, out _, out var errorMessage);

        parsed.ShouldBeFalse();
        errorMessage.ShouldContain("Invalid profile");
    }
}
