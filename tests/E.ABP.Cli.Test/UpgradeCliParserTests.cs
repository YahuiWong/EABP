using E.ABP.Cli.Cli;
using Shouldly;

namespace E.ABP.Cli.Test;

public class UpgradeCliParserTests
{
    [Fact]
    public void TryParse_Should_Parse_Valid_Upgrade_Command()
    {
        var args = new[]
        {
            "upgrade",
            "./DemoApp",
            "--template-version",
            "v2",
            "--dry-run"
        };

        var parsed = UpgradeCliParser.TryParse(args, out var options, out var errorMessage);

        parsed.ShouldBeTrue(errorMessage);
        options.ProjectPath.ShouldBe("./DemoApp");
        options.TargetTemplateVersion.ShouldBe("v2");
        options.DryRun.ShouldBeTrue();
    }

    [Fact]
    public void TryParse_Should_Reject_Unknown_Option()
    {
        var args = new[]
        {
            "upgrade",
            "./DemoApp",
            "--unknown",
            "value"
        };

        var parsed = UpgradeCliParser.TryParse(args, out _, out var errorMessage);

        parsed.ShouldBeFalse();
        errorMessage.ShouldContain("Unknown option");
    }
}
