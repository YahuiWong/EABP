using E.ABP.Modules.NotificationManagement.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.NotificationManagement.Domain;

[DependsOn(
    typeof(EABPModulesNotificationManagementDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesNotificationManagementDomainModule : AbpModule
{
}
