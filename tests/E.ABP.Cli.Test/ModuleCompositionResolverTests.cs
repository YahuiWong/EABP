using E.ABP.Cli.Cli;
using E.ABP.Cli.Composition;
using Shouldly;

namespace E.ABP.Cli.Test;

public class ModuleCompositionResolverTests
{
    [Fact]
    public void Resolve_Should_Use_Core_Default_Modules()
    {
        var resolver = new ModuleCompositionResolver();
        var options = new NewCommandOptions
        {
            ProjectName = "DemoApp",
            Profile = "core"
        };

        var result = resolver.Resolve(options);

        result.Modules.ShouldBe(new[] { "rbac", "tenant", "setting", "feature", "audit" });
        result.Dependencies["setting"].ShouldContain("tenant");
    }

    [Fact]
    public void Resolve_Should_Include_Enterprise_Modules()
    {
        var resolver = new ModuleCompositionResolver();
        var options = new NewCommandOptions
        {
            ProjectName = "DemoApp",
            Profile = "enterprise"
        };

        var result = resolver.Resolve(options);

        result.Modules.ShouldContain("file");
        result.Modules.ShouldContain("language");
        result.Modules.ShouldContain("notification");
        result.Modules.ShouldContain("email");
        result.Dependencies["email"].ShouldContain("setting");
    }

    [Fact]
    public void Resolve_Should_Throw_For_Unknown_Module()
    {
        var resolver = new ModuleCompositionResolver();
        var options = new NewCommandOptions
        {
            ProjectName = "DemoApp",
            Profile = "core",
            Modules = new[] { "unknown-module" }
        };

        Should.Throw<InvalidOperationException>(() => resolver.Resolve(options));
    }
}
