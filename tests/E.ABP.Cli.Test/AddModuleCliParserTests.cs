using E.ABP.Cli.Cli;
using Shouldly;

namespace E.ABP.Cli.Test;

public class AddModuleCliParserTests
{
    [Fact]
    public void TryParse_Should_Parse_Valid_AddModule_Command()
    {
        var args = new[]
        {
            "add-module",
            "Blog",
            "--template",
            "cms",
            "--namespace",
            "Acme.Modules",
            "--output",
            "./out",
            "--module-folder",
            "blog-site",
            "--display-name",
            "Blog Module",
            "--route-prefix",
            "api/blog",
            "--service-name",
            "blog",
            "--web-port",
            "19100",
            "--dbmigrator-port",
            "19101",
            "--with-web",
            "true",
            "--with-dbmigrator",
            "false",
            "--add-to-solution",
            "false",
            "--solution",
            "./E.ABP.slnx",
            "--skip-verify"
        };

        var parsed = AddModuleCliParser.TryParse(args, out var options, out var errorMessage);

        parsed.ShouldBeTrue(errorMessage);
        options.ModuleName.ShouldBe("Blog");
        options.Template.ShouldBe("cms");
        options.NamespaceRoot.ShouldBe("Acme.Modules");
        options.ModuleFolder.ShouldBe("blog-site");
        options.RoutePrefix.ShouldBe("api/blog");
        options.ServiceName.ShouldBe("blog");
        options.WebPort.ShouldBe(19100);
        options.DbMigratorPort.ShouldBe(19101);
        options.WithWeb.ShouldBeTrue();
        options.WithDbMigrator.ShouldBeFalse();
        options.AddToSolution.ShouldBeFalse();
        options.SolutionPath.ShouldBe("./E.ABP.slnx");
        options.SkipVerify.ShouldBeTrue();
    }

    [Fact]
    public void TryParse_Should_Reject_Invalid_Template()
    {
        var args = new[]
        {
            "add-module",
            "Blog",
            "--template",
            "unknown"
        };

        var parsed = AddModuleCliParser.TryParse(args, out _, out var errorMessage);

        parsed.ShouldBeFalse();
        errorMessage.ShouldContain("Invalid template");
    }
}
