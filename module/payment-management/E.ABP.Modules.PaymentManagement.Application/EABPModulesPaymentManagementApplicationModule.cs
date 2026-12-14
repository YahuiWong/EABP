using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.PaymentManagement.Application.Contracts;
using E.ABP.Modules.PaymentManagement.Application.Options;
using E.ABP.Modules.PaymentManagement.Application.Services;
using E.ABP.Modules.PaymentManagement.Domain;
using E.ABP.Modules.PaymentManagement.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace E.ABP.Modules.PaymentManagement.Application;

[DependsOn(
    typeof(EABPModulesPaymentManagementApplicationContractsModule),
    typeof(EABPModulesPaymentManagementDomainModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesPaymentManagementApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        Configure<PaymentWebhookValidationOptions>(configuration.GetSection("Payment:WebhookValidation"));

        context.Services.AddSingleton<IPaymentPlanStore, InMemoryPaymentPlanStore>();
        context.Services.AddSingleton<IPaymentRequestStore, InMemoryPaymentRequestStore>();
        context.Services.AddSingleton<IPaymentWebhookLogStore, InMemoryPaymentWebhookLogStore>();
    }
}
