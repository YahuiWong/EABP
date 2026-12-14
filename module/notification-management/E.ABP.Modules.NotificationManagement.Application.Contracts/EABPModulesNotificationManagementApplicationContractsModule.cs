using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.NotificationManagement.Domain.Shared;

namespace E.ABP.Modules.NotificationManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesNotificationManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesNotificationManagementApplicationContractsModule : AbpModule
{
}
