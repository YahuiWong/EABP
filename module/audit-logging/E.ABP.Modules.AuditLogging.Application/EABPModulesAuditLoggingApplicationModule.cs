using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.AuditLogging.Application.Contracts;
using E.ABP.Modules.AuditLogging.Application.Services;
using E.ABP.Modules.AuditLogging.Domain;
using E.ABP.Modules.AuditLogging.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace E.ABP.Modules.AuditLogging.Application;

[DependsOn(
    typeof(EABPModulesAuditLoggingApplicationContractsModule),
    typeof(EABPModulesAuditLoggingDomainModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesAuditLoggingApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IAuditEventStore, InMemoryAuditEventStore>();
    }
}
