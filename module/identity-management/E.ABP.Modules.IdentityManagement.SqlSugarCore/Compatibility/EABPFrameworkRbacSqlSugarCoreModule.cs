using Volo.Abp.Modularity;

namespace E.ABP.Framework.Rbac.SqlSugarCore;

[DependsOn(
    typeof(E.ABP.Modules.IdentityManagement.SqlSugarCore.EABPModulesIdentityManagementSqlSugarCoreModule)
)]
public class EABPFrameworkRbacSqlSugarCoreModule : AbpModule
{
}
