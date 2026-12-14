using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.LanguageManagement.Domain;
using E.ABP.Modules.LanguageManagement.Domain.Repositories;
using E.ABP.Modules.LanguageManagement.SqlSugarCore.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Modules.LanguageManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesLanguageManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesLanguageManagementSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<ILanguageTextStore, SqlSugarLanguageTextStore>());
    }
}
