using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.FileManagement.Domain;
using E.ABP.Modules.FileManagement.Domain.Repositories;
using E.ABP.Modules.FileManagement.SqlSugarCore.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Modules.FileManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesFileManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesFileManagementSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<IFileMetadataStore, SqlSugarFileMetadataStore>());
    }
}
