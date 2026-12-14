using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.SettingManagement.Domain;

namespace E.ABP.Modules.SettingManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesSettingManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesSettingManagementSqlSugarCoreModule : AbpModule
{
}
