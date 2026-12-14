using E.ABP.Framework.DbMigrator.Etos;

namespace E.ABP.Framework.DbMigrator.Services;

public interface ITenantDbMigrationOrchestrator
{
    Task<TenantDbMigrationExecutionResult> ExecuteAsync(TenantDbMigrationRequestedEto request, CancellationToken cancellationToken = default);
}
