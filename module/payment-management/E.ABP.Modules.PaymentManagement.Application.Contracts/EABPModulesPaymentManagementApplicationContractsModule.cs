using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.PaymentManagement.Domain.Shared;

namespace E.ABP.Modules.PaymentManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesPaymentManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesPaymentManagementApplicationContractsModule : AbpModule
{
}
