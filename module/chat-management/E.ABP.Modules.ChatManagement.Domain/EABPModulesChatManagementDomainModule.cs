using E.ABP.Modules.ChatManagement.Domain.Repositories;
using E.ABP.Modules.ChatManagement.Domain.Services;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Modules.ChatManagement.Domain;

[DependsOn(
    typeof(AbpMultiTenancyModule)
)]
public class EABPModulesChatManagementDomainModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<ChatManagementOptions>(options =>
        {
            options.SystemUserId = Guid.Empty;
        });

        context.Services.AddTransient<IChatDomainService, ChatDomainService>();
    }
}
