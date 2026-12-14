using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.ReportManagement.Application.Contracts;
using E.ABP.Modules.ReportManagement.Domain;

namespace E.ABP.Modules.ReportManagement.Application;

[DependsOn(
    typeof(EABPModulesReportManagementApplicationContractsModule),
    typeof(EABPModulesReportManagementDomainModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesReportManagementApplicationModule : AbpModule
{
}
