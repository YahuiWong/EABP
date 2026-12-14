using E.ABP.Modules.GdprManagement.SqlSugarCore.Workers;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Shouldly;
using Volo.Abp.BackgroundWorkers;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class AdminBackgroundWorkerDevelopmentOverrideTests : AdminHostWithBackgroundWorkersEnabledBase
{
    [Fact]
    public void Admin_Host_Should_Allow_Development_Background_Workers_When_Explicitly_Enabled()
    {
        GetRequiredService<IOptions<AbpBackgroundWorkerOptions>>()
            .Value
            .IsEnabled
            .ShouldBeTrue();

        GetRequiredService<IEnumerable<IHostedService>>()
            .Any(service => service is GdprBackgroundWorker)
            .ShouldBeTrue();
    }
}

public class AdminHostWithBackgroundWorkersEnabledBase : AdminWebHostSmokeTestBase
{
    protected override IReadOnlyDictionary<string, string?> GetConfigurationOverrides()
    {
        var overrides = base.GetConfigurationOverrides().ToDictionary(item => item.Key, item => item.Value);
        overrides["BackgroundWorkers:DisableInDevelopment"] = "false";
        return overrides;
    }
}
