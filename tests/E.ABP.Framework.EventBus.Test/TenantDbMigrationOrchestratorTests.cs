using E.ABP.Framework.DbMigrator.Etos;
using E.ABP.Framework.DbMigrator.Options;
using E.ABP.Framework.DbMigrator.Services;
using E.ABP.Framework.EventBus;
using E.ABP.Framework.SqlSugarCore;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace E.ABP.Framework.EventBus.Test;

public class TenantDbMigrationOrchestratorTests
{
    [Fact]
    public async Task ExecuteAsync_Should_Invalidate_Runtime_Config_Before_Loading_Snapshot()
    {
        var provider = Substitute.For<ITenantRuntimeConfigProvider>();
        var tenantId = Guid.NewGuid();
        provider.GetAsync(tenantId, "tenant-a", Arg.Any<CancellationToken>())
            .Returns<Task<TenantRuntimeConfigSnapshot>>(_ => throw new InvalidOperationException("stop after reload"));

        var sut = new TenantDbMigrationOrchestrator(
            provider,
            Substitute.For<IEabpEventPublisher>(),
            Substitute.For<IServiceProvider>(),
            Substitute.For<ICurrentTenant>(),
            Substitute.For<IDbSeedContributorExecutor>(),
            Microsoft.Extensions.Options.Options.Create(new DbMigratorOptions { ServiceName = "cms" }),
            NullLogger<TenantDbMigrationOrchestrator>.Instance);

        var act = () => sut.ExecuteAsync(new TenantDbMigrationRequestedEto
        {
            RequestId = Guid.NewGuid(),
            TenantId = tenantId,
            TenantName = "tenant-a",
            ServiceName = "cms",
            Mode = "All"
        });

        await Should.ThrowAsync<InvalidOperationException>(act);
        Received.InOrder(() =>
        {
            provider.InvalidateAsync(tenantId, "tenant-a", Arg.Any<CancellationToken>());
            provider.GetAsync(tenantId, "tenant-a", Arg.Any<CancellationToken>());
        });
    }
}
