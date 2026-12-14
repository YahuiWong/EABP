using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.FeatureManagement.Domain;

namespace E.ABP.Modules.FeatureManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesFeatureManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesFeatureManagementSqlSugarCoreModule : AbpModule
{
}
