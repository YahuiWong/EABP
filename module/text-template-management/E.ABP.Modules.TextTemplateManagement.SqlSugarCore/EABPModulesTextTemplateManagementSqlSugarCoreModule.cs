using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.TextTemplateManagement.Domain;
using E.ABP.Modules.TextTemplateManagement.Domain.Repositories;
using E.ABP.Modules.TextTemplateManagement.SqlSugarCore.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Modules.TextTemplateManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesTextTemplateManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesTextTemplateManagementSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<ITextTemplateDefinitionStore, SqlSugarTextTemplateDefinitionStore>());
        context.Services.Replace(ServiceDescriptor.Transient<ITextTemplateContentStore, SqlSugarTextTemplateContentStore>());
    }
}
