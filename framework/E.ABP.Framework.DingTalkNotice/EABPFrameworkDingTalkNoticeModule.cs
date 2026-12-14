using E.ABP.Framework.Settings;
using Volo.Abp.Domain;

namespace E.ABP.Framework.DingTalkNotice;

[DependsOn(
    typeof(AbpDddDomainSharedModule),
    typeof(EABPFrameworkSettingsModule))]
public class EABPFrameworkDingTalkNoticeModule : AbpModule
{
}
