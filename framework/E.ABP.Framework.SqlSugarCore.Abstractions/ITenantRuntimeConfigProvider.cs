namespace E.ABP.Framework.SqlSugarCore.Abstractions;

public interface ITenantRuntimeConfigProvider
{
    Task<TenantRuntimeConfigSnapshot> GetAsync(Guid? tenantId = null, string? tenantName = null, CancellationToken cancellationToken = default);

    Task InvalidateAsync(Guid? tenantId = null, string? tenantName = null, CancellationToken cancellationToken = default);
}
