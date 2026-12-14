using E.ABP.Modules.GdprManagement.DomainShared;
using Volo.Abp.Modularity;

namespace E.ABP.Modules.GdprManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesGdprManagementDomainSharedModule)
)]
public class EABPModulesGdprManagementApplicationContractsModule : AbpModule { }
