using E.ABP.Framework.SqlSugarCore.Abstractions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SqlSugar;
using Volo.Abp.Data;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Framework.SqlSugarCore.Test.Tests;

public class TenantRuntimeConfigProviderTests
{
    [Fact]
    public async Task GetAsync_Should_Load_And_Cache_Runtime_Config()
    {
        var tenantId = Guid.NewGuid();
        var contributor = new CountingContributor();
        var store = Substitute.For<ITenantStore>();
        store.FindAsync(tenantId).Returns(CreateTenantConfiguration(tenantId));

        var provider = CreateProvider(store, contributor);

        var first = await provider.GetAsync(tenantId);
        var second = await provider.GetAsync(tenantId);

        contributor.CallCount.ShouldBe(1);
        first.TenantId.ShouldBe(tenantId);
        first.Connections.ContainsKey(ConnectionStrings.DefaultConnectionStringName).ShouldBeTrue();
        first.Connections.ContainsKey("Audit").ShouldBeTrue();
        second.Version.ShouldBe(first.Version);
    }

    [Fact]
    public async Task InvalidateAsync_Should_Force_Rebuild_On_Next_Get()
    {
        var tenantId = Guid.NewGuid();
        var contributor = new CountingContributor();
        var store = Substitute.For<ITenantStore>();
        store.FindAsync(tenantId).Returns(CreateTenantConfiguration(tenantId));

        var provider = CreateProvider(store, contributor);
        await provider.GetAsync(tenantId);
        await provider.InvalidateAsync(tenantId);
        await provider.GetAsync(tenantId);

        contributor.CallCount.ShouldBe(2);
    }

    [Fact]
    public async Task GetAsync_Should_Parse_DbType_From_ConnectionName_Suffix()
    {
        var tenantId = Guid.NewGuid();
        var store = Substitute.For<ITenantStore>();
        store.FindAsync(tenantId).Returns(CreateTenantConfiguration(tenantId, withSuffixConnection: true));

        var provider = CreateProvider(store, new CountingContributor());
        var snapshot = await provider.GetAsync(tenantId);

        snapshot.Connections.ContainsKey("Reporting").ShouldBeTrue();
        snapshot.Connections["Reporting"].DbType.ShouldBe(DbType.PostgreSQL);
    }

    [Fact]
    public async Task GetAsync_Should_Use_Synthetic_Tenant_When_Explicit_TenantId_Not_Found()
    {
        var tenantId = Guid.NewGuid();
        var store = Substitute.For<ITenantStore>();
        store.FindAsync(tenantId).Returns((TenantConfiguration?)null);
        store.FindAsync(ConnectionStrings.DefaultConnectionStringName).Returns(CreateTenantConfiguration(Guid.Empty));

        var provider = CreateProvider(store, new CountingContributor());
        var snapshot = await provider.GetAsync(tenantId);

        snapshot.TenantId.ShouldBe(tenantId);
        snapshot.TenantName.ShouldBe(tenantId.ToString("N"));
    }

    [Fact]
    public async Task GetAsync_Should_Not_Fallback_To_CurrentTenant_When_Explicit_TenantId_Is_Provided()
    {
        var tenantId = Guid.NewGuid();
        var currentTenantId = Guid.NewGuid();

        var store = Substitute.For<ITenantStore>();
        store.FindAsync(tenantId).Returns((TenantConfiguration?)null);
        store.FindAsync(currentTenantId).Returns(CreateTenantConfiguration(currentTenantId));
        store.FindAsync("current-tenant").Returns(CreateTenantConfiguration(currentTenantId));

        var currentTenant = Substitute.For<ICurrentTenant>();
        currentTenant.Id.Returns((Guid?)currentTenantId);
        currentTenant.Name.Returns("current-tenant");

        var provider = CreateProvider(store, new CountingContributor(), currentTenant);
        var snapshot = await provider.GetAsync(tenantId);

        snapshot.TenantId.ShouldBe(tenantId);
        snapshot.TenantName.ShouldBe(tenantId.ToString("N"));
    }

    private static TenantRuntimeConfigProvider CreateProvider(
        ITenantStore store,
        CountingContributor contributor,
        ICurrentTenant? currentTenant = null)
    {
        if (currentTenant is null)
        {
            currentTenant = Substitute.For<ICurrentTenant>();
            currentTenant.Id.Returns((Guid?)null);
            currentTenant.Name.Returns((string?)null);
        }

        var localCache = new MemoryCache(new MemoryCacheOptions());
        var distributedCache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        return new TenantRuntimeConfigProvider(
            currentTenant,
            store,
            localCache,
            distributedCache,
            [contributor],
            Options.Create(new DbConnOptions
            {
                EnabledSaasMultiTenancy = true,
                Url = "Data Source=default.db",
                DbType = DbType.Sqlite
            }),
            Options.Create(new TenantRuntimeConfigCacheOptions
            {
                LocalCacheTtl = TimeSpan.FromMinutes(10),
                DistributedCacheTtl = TimeSpan.FromMinutes(10)
            }),
            NullLogger<TenantRuntimeConfigProvider>.Instance);
    }

    private static TenantConfiguration CreateTenantConfiguration(Guid tenantId, bool withSuffixConnection = false)
    {
        var connectionStrings = new ConnectionStrings
        {
            [ConnectionStrings.DefaultConnectionStringName] = "Data Source=tenant-default.db",
            ["Audit"] = "Data Source=tenant-audit.db"
        };

        if (withSuffixConnection)
        {
            connectionStrings["Reporting@PostgreSQL"] = "Host=127.0.0.1;Database=reporting;";
        }

        return new TenantConfiguration
        {
            Id = tenantId,
            Name = "tenant-a",
            NormalizedName = "tenant-a",
            IsActive = true,
            ConnectionStrings = connectionStrings
        };
    }

    private sealed class CountingContributor : ITenantRuntimeConfigContributor
    {
        public int CallCount { get; private set; }

        public Task ContributeAsync(TenantRuntimeConfigBuildContext context, CancellationToken cancellationToken = default)
        {
            CallCount++;
            context.AddOrUpdateOption("Dictionary:Timezone", "Asia/Shanghai");
            return Task.CompletedTask;
        }
    }
}
