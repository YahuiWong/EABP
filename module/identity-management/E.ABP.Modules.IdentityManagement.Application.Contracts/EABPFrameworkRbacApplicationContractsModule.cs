using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Framework.Rbac.Domain.Shared;
using E.ABP.Framework.WebSocket;

namespace E.ABP.Framework.Rbac.Application.Contracts;

[DependsOn(
    typeof(EABPFrameworkRbacDomainSharedModule),
    typeof(EABPFrameworkWebSocketModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPFrameworkRbacApplicationContractsModule : AbpModule
{
}
