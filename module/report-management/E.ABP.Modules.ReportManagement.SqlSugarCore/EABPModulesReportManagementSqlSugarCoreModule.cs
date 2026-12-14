using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.ReportManagement.Domain;
using E.ABP.Modules.ReportManagement.Domain.Repositories;
using E.ABP.Modules.ReportManagement.SqlSugarCore.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Modules.ReportManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesReportManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesReportManagementSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<IReportDefinitionStore, SqlSugarReportDefinitionStore>());
    }
}
