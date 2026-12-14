using E.ABP.Framework.Ddd.Application;
using E.ABP.Framework.Mapster;
using E.ABP.Modules.AdminManagement.Application.Contracts;
using E.ABP.Modules.AdminManagement.Application.Contracts.Dtos;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Modules.IdentityManagement.Domain;
using Mapster;

namespace E.ABP.Modules.AdminManagement.Application;

[DependsOn(
    typeof(EABPModulesAdminManagementApplicationContractsModule),
    typeof(EABPModulesIdentityManagementDomainModule),
    typeof(EABPFrameworkDddApplicationModule),
    typeof(EABPFrameworkMapsterModule))]
public class EABPModulesAdminManagementApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        TypeAdapterConfig<SysMenuAggregateRoot, OptionResponse<Guid>>.NewConfig()
            .Map(dest => dest.value, src => src.Id)
            .Map(dest => dest.label, src => src.MenuName)
            .Map(dest => dest.children, src => src.Children);

        TypeAdapterConfig.GlobalSettings.Scan(typeof(EABPModulesAdminManagementApplicationModule).Assembly);
    }
}
