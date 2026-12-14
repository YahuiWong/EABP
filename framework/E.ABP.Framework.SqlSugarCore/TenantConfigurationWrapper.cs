using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.SqlSugarCore;

public class TenantConfigurationWrapper : ITransientDependency
{
    private readonly IAbpLazyServiceProvider _serviceProvider;

    private ITenantRuntimeConfigProvider TenantRuntimeConfigProvider =>
        _serviceProvider.LazyGetRequiredService<ITenantRuntimeConfigProvider>();

    public TenantConfigurationWrapper(IAbpLazyServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task<TenantConfiguration?> GetAsync()
    {
        var snapshot = await TenantRuntimeConfigProvider.GetAsync();
        var connectionStrings = new ConnectionStrings();
        foreach (var item in snapshot.Connections)
        {
            connectionStrings[item.Key] = item.Value.ConnectionString;
        }

        return new TenantConfiguration
        {
            Id = snapshot.TenantId ?? Guid.Empty,
            Name = snapshot.TenantName,
            NormalizedName = snapshot.TenantName,
            ConnectionStrings = connectionStrings,
            IsActive = true
        };
    }

    public async Task<string> GetCurrentConnectionStringAsync()
    {
        return (await GetAsync()).ConnectionStrings.Default!;
    }

    public async Task<string> GetCurrentConnectionNameAsync()
    {
        return (await GetAsync()).Name;
    }
}

public static class TenantConfigurationExtensions
{
    public static string GetCurrentConnectionString(this TenantConfiguration tenantConfiguration)
    {
        return tenantConfiguration.ConnectionStrings.Default!;
    }

    public static string GetCurrentConnectionName(this TenantConfiguration tenantConfiguration)
    {
        return tenantConfiguration.Name;
    }
}
