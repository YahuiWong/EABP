using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.Autofac;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.GdprManagement.Application;
using E.ABP.Modules.GdprManagement.Domain;
using E.ABP.Modules.GdprManagement.SqlSugarCore;

namespace E.ABP.Modules.GdprManagement.Web.Test;

[DependsOn(
    typeof(EABPModulesGdprManagementDomainModule),
    typeof(EABPModulesGdprManagementApplicationModule),
    typeof(EABPModulesGdprManagementSqlSugarCoreModule),
    typeof(EABPFrameworkSqlSugarCoreModule),
    typeof(AbpAutofacModule),
    typeof(Volo.Abp.MultiTenancy.AbpMultiTenancyModule)
)]
public class GdprTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClient();

        Configure<AbpBackgroundWorkerOptions>(options => options.IsEnabled = false);
        Configure<AbpAuditingOptions>(options => options.IsEnabled = false);
        Configure<AbpUnitOfWorkDefaultOptions>(options => options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled);

        // Mock ICurrentPrincipalAccessor with a test user
        context.Services.Replace(new ServiceDescriptor(
            typeof(ICurrentPrincipalAccessor),
            sp =>
            {
                var accessor = Substitute.For<ICurrentPrincipalAccessor>();
                var claims = new System.Security.Claims.Claim[]
                {
                    new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, Guid.Parse("11111111-1111-1111-1111-111111111111").ToString()),
                    new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, "TestUser")
                };
                var principal = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(claims));
                accessor.Principal.Returns(principal);
                return accessor;
            },
            ServiceLifetime.Scoped));
    }
}
