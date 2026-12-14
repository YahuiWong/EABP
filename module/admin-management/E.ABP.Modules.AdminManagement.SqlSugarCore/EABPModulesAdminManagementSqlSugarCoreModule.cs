using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.IdentityManagement.Domain;

namespace E.ABP.Modules.AdminManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesIdentityManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesAdminManagementSqlSugarCoreModule : AbpModule
{
}
