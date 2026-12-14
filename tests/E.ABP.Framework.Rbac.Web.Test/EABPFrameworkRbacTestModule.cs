using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Auditing;
using Volo.Abp.Autofac;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Uow;
using E.ABP.Framework.Rbac.Application;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.SqlSugarCore;
using E.ABP.Framework.Rbac.Web.Compatibility;
using E.ABP.Framework.SqlSugarCore;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.SqlSugarCore.Test;
using E.ABP.Modules.Admin.Domain.Shared;
using E.ABP.Modules.AdminManagement.Application;
using E.ABP.Modules.AdminManagement.SqlSugarCore;
using E.ABP.Modules.AccountManagement.Application;
using E.ABP.Modules.NotificationManagement.Application;
using E.ABP.Modules.SettingManagement.Application;
using E.ABP.Modules.SettingManagement.SqlSugarCore;

namespace E.ABP.Framework.Rbac.Test
{
    [DependsOn(
        typeof(EABPModulesAdminDomainSharedModule),
        typeof(EABPModulesAdminManagementApplicationModule),
        typeof(EABPModulesAdminManagementSqlSugarCoreModule),
        typeof(EABPFrameworkRbacApplicationModule),
        typeof(EABPModulesAccountManagementApplicationModule),
        typeof(EABPFrameworkRbacSqlSugarCoreModule),
        typeof(EABPModulesNotificationManagementApplicationModule),
        typeof(EABPModulesSettingManagementApplicationModule),
        typeof(EABPModulesSettingManagementSqlSugarCoreModule),

        typeof(AbpAutofacModule)
        )]
    public class EABPFrameworkRbacTestModule : AbpModule
    {
        private readonly string _dbFileName = $"eabp-rbac-test-{DateTime.UtcNow:yyyyMMdd_HHmmss_fffffff}-{Guid.NewGuid():N}.db";

        public override void ConfigureServices(ServiceConfigurationContext context)
        {
            context.Services.AddHttpClient();
            context.Services.AddTransient<IMenuService, LegacyMenuServiceAdapter>();

            context.Services.AddEABPDbContext<EABPRbacDbContext>(c =>
            {
                c.Url = $"DataSource={_dbFileName}";
            });
            // Configure<AbpBackgroundWorkerQuartzOptions>(options =>
            // {
            //     options.IsAutoRegisterEnabled = false;
            // });
            Configure<AbpBackgroundWorkerOptions> (options =>
            {
                options.IsEnabled = false; //禁用作业执行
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
            });
        }

        public override async Task OnPostApplicationInitializationAsync(ApplicationInitializationContext context)
        {
            // 该测试模块仅用于业务行为验证，不在初始化阶段执行角色菜单授权，
            // 避免 SQLite 在多次启动/销毁宿主时出现锁冲突。
            await Task.CompletedTask;
        }

    }
}
