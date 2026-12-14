namespace E.ABP.Framework.SqlSugarCore.Abstractions;

public class TenantRuntimeConfigCacheOptions
{
    public TimeSpan LocalCacheTtl { get; set; } = TimeSpan.FromMinutes(5);

    public TimeSpan DistributedCacheTtl { get; set; } = TimeSpan.FromMinutes(30);
}
