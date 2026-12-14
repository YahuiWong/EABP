using E.ABP.Framework.DingTalkNotice;
using Volo.Abp.Domain;

namespace E.ABP.Modules.NotificationManagement.Domain.Shared;

[DependsOn(
    typeof(AbpDddDomainSharedModule),
    typeof(EABPFrameworkDingTalkNoticeModule))]
public class EABPModulesNotificationManagementDomainSharedModule : AbpModule
{
}
