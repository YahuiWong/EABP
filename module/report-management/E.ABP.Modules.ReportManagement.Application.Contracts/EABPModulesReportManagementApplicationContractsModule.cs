using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.ReportManagement.Domain.Shared;

namespace E.ABP.Modules.ReportManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesReportManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesReportManagementApplicationContractsModule : AbpModule
{
}
