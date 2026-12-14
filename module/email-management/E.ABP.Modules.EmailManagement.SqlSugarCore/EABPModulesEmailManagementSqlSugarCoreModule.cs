using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.EmailManagement.Domain;

namespace E.ABP.Modules.EmailManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesEmailManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesEmailManagementSqlSugarCoreModule : AbpModule
{
}
