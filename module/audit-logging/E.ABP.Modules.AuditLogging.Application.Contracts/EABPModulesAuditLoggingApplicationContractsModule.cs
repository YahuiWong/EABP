using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.AuditLogging.Domain.Shared;

namespace E.ABP.Modules.AuditLogging.Application.Contracts;

[DependsOn(
    typeof(EABPModulesAuditLoggingDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesAuditLoggingApplicationContractsModule : AbpModule
{
}
