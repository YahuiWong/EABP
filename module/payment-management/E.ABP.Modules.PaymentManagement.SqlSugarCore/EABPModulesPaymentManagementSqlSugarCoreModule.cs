using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.PaymentManagement.Domain;
using E.ABP.Modules.PaymentManagement.Domain.Repositories;
using E.ABP.Modules.PaymentManagement.SqlSugarCore.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Modules.PaymentManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesPaymentManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesPaymentManagementSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<IPaymentPlanStore, SqlSugarPaymentPlanStore>());
        context.Services.Replace(ServiceDescriptor.Transient<IPaymentRequestStore, SqlSugarPaymentRequestStore>());
        context.Services.Replace(ServiceDescriptor.Transient<IPaymentWebhookLogStore, SqlSugarPaymentWebhookLogStore>());
    }
}
