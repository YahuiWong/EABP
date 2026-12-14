using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.GdprManagement.Domain;
using E.ABP.Modules.GdprManagement.Domain.Repositories;
using E.ABP.Modules.GdprManagement.SqlSugarCore.Repositories;
using E.ABP.Modules.GdprManagement.SqlSugarCore.Workers;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace E.ABP.Modules.GdprManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesGdprManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule)
)]
public class EABPModulesGdprManagementSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<IUserConsentRepository, UserConsentRepository>();
        context.Services.AddTransient<IPersonalDataRequestRepository, PersonalDataRequestRepository>();
        context.Services.AddTransient<IRetentionPolicyRepository, RetentionPolicyRepository>();

        // Register background worker
        context.Services.AddHostedService<GdprBackgroundWorker>();
    }
}
