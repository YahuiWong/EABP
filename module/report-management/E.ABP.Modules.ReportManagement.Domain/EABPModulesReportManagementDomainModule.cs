using E.ABP.Modules.ReportManagement.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.ReportManagement.Domain;

[DependsOn(
    typeof(EABPModulesReportManagementDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesReportManagementDomainModule : AbpModule
{
}
