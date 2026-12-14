using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.NotificationManagement.Domain;
using E.ABP.Modules.NotificationManagement.Domain.Repositories;
using E.ABP.Modules.NotificationManagement.SqlSugarCore.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Modules.NotificationManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesNotificationManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesNotificationManagementSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<INotificationStore, SqlSugarNotificationStore>());
    }
}
