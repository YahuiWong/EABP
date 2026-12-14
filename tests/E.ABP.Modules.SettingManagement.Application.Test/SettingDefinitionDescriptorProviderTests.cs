using E.ABP.Framework.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace E.ABP.Modules.SettingManagement.Application.Test;

public class SettingDefinitionDescriptorProviderTests
{
    [Fact]
    public void GetGroups_Should_Load_DefinitionProviders()
    {
        var provider = BuildProvider(typeof(TestSettingProvider));

        var groups = provider.GetGroups();

        groups.Count.ShouldBeGreaterThanOrEqualTo(1);
        var demo = groups.FirstOrDefault(x => x.GroupKey == "demo");

        demo.ShouldNotBeNull();
        demo.Settings.Count.ShouldBe(2);
    }

    [Fact]
    public void GetGroups_Should_Throw_When_Duplicate_SettingKey_Defined()
    {
        var provider = BuildProvider(typeof(DuplicateSettingProviderA), typeof(DuplicateSettingProviderB));

        Should.Throw<UserFriendlyException>(() => provider.GetGroups());
    }

    private static ISettingDefinitionDescriptorProvider BuildProvider(params Type[] providerTypes)
    {
        var services = new ServiceCollection();
        services.AddOptions();
        services.Configure<SettingDefinitionContributorDiscoveryOptions>(options =>
        {
            options.Assemblies.Clear();
            options.Contributors.Clear();
            options.DefinitionProviders.Clear();
            foreach (var providerType in providerTypes)
            {
                options.DefinitionProviders.Add(providerType);
            }
        });
        services.AddTransient<ISettingDefinitionDescriptorProvider, ReflectionSettingDefinitionDescriptorProvider>();

        var provider = services.BuildServiceProvider();
        return new ReflectionSettingDefinitionDescriptorProvider(
            provider,
            provider.GetRequiredService<IOptions<SettingDefinitionContributorDiscoveryOptions>>());
    }

    public class TestSettingProvider : SettingDefinitionProvider
    {
        public override void Define(ISettingDefinitionContext context)
        {
            context.Add(
                new SettingDefinition("demo.key1", defaultValue: "a")
                    .WithGroup("demo", "演示组", sort: 1)
                    .WithAllowedScopes("Global")
                    .WithOrder(10),
                new SettingDefinition("demo.key2", defaultValue: "b")
                    .WithGroup("demo", "演示组", sort: 1)
                    .WithAllowedScopes("Tenant")
                    .WithOrder(20)
            );
        }
    }

    public class DuplicateSettingProviderA : SettingDefinitionProvider
    {
        public override void Define(ISettingDefinitionContext context)
        {
            context.Add(
                new SettingDefinition("dup.key")
                    .WithGroup("dup-a", "A"));
        }
    }

    public class DuplicateSettingProviderB : SettingDefinitionProvider
    {
        public override void Define(ISettingDefinitionContext context)
        {
            context.Add(
                new SettingDefinition("dup.key")
                    .WithGroup("dup-b", "B"));
        }
    }
}
