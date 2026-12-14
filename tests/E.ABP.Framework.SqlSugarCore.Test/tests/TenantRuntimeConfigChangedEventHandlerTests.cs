using E.ABP.Framework.SqlSugarCore.Abstractions;
using NSubstitute;

namespace E.ABP.Framework.SqlSugarCore.Test.Tests;

public class TenantRuntimeConfigChangedEventHandlerTests
{
    [Fact]
    public async Task HandleEventAsync_Should_Invalidate_Runtime_Config_Cache()
    {
        var provider = Substitute.For<ITenantRuntimeConfigProvider>();
        var handler = new TenantRuntimeConfigChangedEventHandler(provider);
        var tenantId = Guid.NewGuid();

        await handler.HandleEventAsync(new TenantRuntimeConfigChangedEto
        {
            TenantId = tenantId,
            TenantName = "tenant-a",
            Reason = "unit-test"
        });

        await provider.Received(1).InvalidateAsync(tenantId, "tenant-a", Arg.Any<CancellationToken>());
    }
}
