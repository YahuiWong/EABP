using E.ABP.Modules.FileManagement.Domain.Shared;
using E.ABP.Framework.BlobStoring;
using Volo.Abp.Domain;

namespace E.ABP.Modules.FileManagement.Domain;

[DependsOn(
    typeof(EABPModulesFileManagementDomainSharedModule),
    typeof(EABPFrameworkBlobStoringAbstractionsModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesFileManagementDomainModule : AbpModule
{
}
