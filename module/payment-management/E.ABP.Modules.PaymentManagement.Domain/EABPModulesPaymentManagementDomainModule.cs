using E.ABP.Modules.PaymentManagement.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.PaymentManagement.Domain;

[DependsOn(
    typeof(EABPModulesPaymentManagementDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesPaymentManagementDomainModule : AbpModule
{
}
