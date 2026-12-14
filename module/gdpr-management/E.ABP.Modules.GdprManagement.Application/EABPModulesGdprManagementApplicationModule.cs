using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.GdprManagement.Application.Contracts;
using E.ABP.Modules.GdprManagement.Domain;
using E.ABP.Modules.GdprManagement.DomainShared;
using Volo.Abp.Modularity;

namespace E.ABP.Modules.GdprManagement.Application;

[DependsOn(
    typeof(EABPModulesGdprManagementDomainSharedModule),
    typeof(EABPModulesGdprManagementApplicationContractsModule),
    typeof(EABPModulesGdprManagementDomainModule),
    typeof(EABPFrameworkDddApplicationModule)
)]
public class EABPModulesGdprManagementApplicationModule : AbpModule { }
