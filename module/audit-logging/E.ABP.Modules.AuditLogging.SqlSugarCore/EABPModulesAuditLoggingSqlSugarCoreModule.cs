using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.AuditLogging.Domain;
using E.ABP.Modules.AuditLogging.Domain.Repositories;
using E.ABP.Modules.AuditLogging.SqlSugarCore.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Modules.AuditLogging.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesAuditLoggingDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesAuditLoggingSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<IAuditEventStore, SqlSugarAuditEventStore>());
    }
}
