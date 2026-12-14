namespace E.ABP.Framework.SqlSugarCore.Abstractions;

public interface ITenantRuntimeConfigContributor
{
    Task ContributeAsync(TenantRuntimeConfigBuildContext context, CancellationToken cancellationToken = default);
}
