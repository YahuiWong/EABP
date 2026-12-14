using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.CmsManagement.Domain;

namespace E.ABP.Modules.CmsManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPFrameworkSqlSugarCoreModule),
    typeof(EABPModulesCmsManagementDomainModule)
)]
public class EABPModulesCmsManagementSqlSugarCoreModule : AbpModule
{
}
