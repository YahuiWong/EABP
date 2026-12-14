using Microsoft.Extensions.DependencyInjection;
using SqlSugar;
using Volo.Abp.Auditing;
using Volo.Abp.Autofac;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Uow;
using E.ABP.Framework.SqlSugarCore;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.ChatManagement.Application;
using E.ABP.Modules.ChatManagement.Domain;
using E.ABP.Modules.ChatManagement.SqlSugarCore;

namespace E.ABP.Modules.ChatManagement.Web.Test;

// 注意：我们不直接依赖 EABPModulesChatManagementWebModule，因为它在 OnApplicationInitialization 中需要有效的 ApplicationBuilder
// 这个测试模块只包含必要的依赖来验证仓储和应用服务
[DependsOn(
    typeof(EABPModulesChatManagementDomainModule),
    typeof(EABPModulesChatManagementApplicationModule),
    typeof(EABPModulesChatManagementSqlSugarCoreModule),
    typeof(AbpAutofacModule)
)]
public class ChatWebTestModule : AbpModule
{
    private readonly string _dbFileName = $"eabp-chat-test-{DateTime.UtcNow:yyyyMMdd_HHmmss_fffffff}-{Guid.NewGuid():N}.db";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClient();

        Configure<AbpBackgroundWorkerOptions>(options =>
        {
            options.IsEnabled = false;
        });

        Configure<AbpAuditingOptions>(options =>
        {
            options.IsEnabled = false;
        });

        Configure<AbpUnitOfWorkDefaultOptions>(options =>
        {
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled;
        });

        Configure<DbConnOptions>(options =>
        {
            options.Url = $"DataSource={_dbFileName}";
            options.DbType = DbType.Sqlite;
            options.EnabledCodeFirst = true;
            options.EnabledDbSeed = false;
        });
    }

    public override async Task OnPostApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        // 该测试模块仅用于业务行为验证，不在初始化阶段执行种子数据
        await Task.CompletedTask;
    }
}
