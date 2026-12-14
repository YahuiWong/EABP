using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.ChatManagement.Domain;
using E.ABP.Modules.ChatManagement.Domain.Repositories;
using E.ABP.Modules.ChatManagement.SqlSugarCore.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace E.ABP.Modules.ChatManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesChatManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule)
)]
public class EABPModulesChatManagementSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<IConversationRepository, ConversationRepository>();
        context.Services.AddTransient<IMessageRepository, MessageRepository>();
    }
}
