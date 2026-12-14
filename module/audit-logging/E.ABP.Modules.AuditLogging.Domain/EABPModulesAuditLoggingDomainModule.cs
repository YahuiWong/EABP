using E.ABP.Modules.AuditLogging.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.AuditLogging.Domain;

[DependsOn(
    typeof(EABPModulesAuditLoggingDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesAuditLoggingDomainModule : AbpModule
{
}
