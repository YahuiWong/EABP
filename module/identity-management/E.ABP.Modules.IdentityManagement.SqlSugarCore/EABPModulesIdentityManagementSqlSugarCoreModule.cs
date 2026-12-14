using E.ABP.Framework.Mapster;
using E.ABP.Framework.Rbac.SqlSugarCore;
using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.IdentityManagement.Domain;
using Volo.Abp.Modularity;

namespace E.ABP.Modules.IdentityManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesIdentityManagementDomainModule),
    typeof(EABPFrameworkMapsterModule),
    typeof(EABPFrameworkSqlSugarCoreModule)
)]
public class EABPModulesIdentityManagementSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddEABPDbContext<EABPRbacDbContext>();
    }
}
