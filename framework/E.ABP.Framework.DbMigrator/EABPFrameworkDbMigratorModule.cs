using E.ABP.Framework.Core;
using E.ABP.Framework.DbMigrator.Options;
using E.ABP.Framework.DbMigrator.Services;
using E.ABP.Framework.EventBus;
using E.ABP.Framework.SqlSugarCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Framework.DbMigrator;

[DependsOn(
    typeof(EABPFrameworkCoreModule),
    typeof(EABPFrameworkEventBusModule),
    typeof(EABPFrameworkSqlSugarCoreModule)
)]
public class EABPFrameworkDbMigratorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        Configure<DbMigratorOptions>(configuration.GetSection("DbMigrator"));

        context.Services.TryAddTransient<ITenantDbMigrationOrchestrator, TenantDbMigrationOrchestrator>();
    }
}
