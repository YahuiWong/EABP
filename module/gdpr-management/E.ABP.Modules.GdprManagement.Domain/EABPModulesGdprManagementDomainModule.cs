using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Modules.GdprManagement.Domain;

[DependsOn(
    typeof(AbpMultiTenancyModule)
)]
public class EABPModulesGdprManagementDomainModule : AbpModule { }
