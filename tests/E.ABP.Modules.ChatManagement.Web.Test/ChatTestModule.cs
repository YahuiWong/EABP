using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using SqlSugar;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.Autofac;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
using E.ABP.Framework.SqlSugarCore;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.ChatManagement.Application;
using E.ABP.Modules.ChatManagement.Domain;
using E.ABP.Modules.ChatManagement.SqlSugarCore;

namespace E.ABP.Modules.ChatManagement.Web.Test;

/// <summary>
/// Chat 模块测试模块
/// 配置测试环境所需的依赖项
/// </summary>
[DependsOn(
    typeof(EABPModulesChatManagementDomainModule),
    typeof(EABPModulesChatManagementApplicationModule),
    typeof(EABPModulesChatManagementSqlSugarCoreModule),
    typeof(EABPFrameworkSqlSugarCoreModule),
    typeof(AbpAutofacModule),
    typeof(Volo.Abp.MultiTenancy.AbpMultiTenancyModule)
)]
public class ChatTestModule : AbpModule
{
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

        // 注册一个默认的 ICurrentPrincipalAccessor，用于测试
        // 使用 NSubstitute 创建一个模拟对象，返回预设的 ClaimsPrincipal
        context.Services.Replace(new ServiceDescriptor(
            typeof(ICurrentPrincipalAccessor),
            sp =>
            {
                var accessor = Substitute.For<ICurrentPrincipalAccessor>();
                // 返回一个有默认用户的 ClaimsPrincipal
                var defaultClaims = new System.Security.Claims.Claim[]
                {
                    new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, Guid.Parse("00000000-0000-0000-0000-000000000001").ToString()),
                    new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, "SystemUser")
                };
                var defaultPrincipal = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(defaultClaims));
                accessor.Principal.Returns(defaultPrincipal);
                return accessor;
            },
            ServiceLifetime.Scoped));
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        // 在 ABP 应用程序初始化时，设置默认用户
        // 这确保在请求上下文中 CurrentUser 被正确设置
        var accessor = context.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();

        // 使用 ABP 的 IPrincipalAccessor 来设置当前用户
        // 这会确保 CurrentUser.Id 在整个应用程序生命周期中都可用
    }

    public override async Task OnPostApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        // 该测试模块仅用于业务行为验证，不在初始化阶段执行种子数据
        await Task.CompletedTask;
    }
}
