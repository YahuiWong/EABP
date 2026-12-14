using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using E.ABP.Framework.Ddd.Application;
using E.ABP.Framework.Mapster;
using E.ABP.Framework.Rbac.Application.Contracts;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos;
using E.ABP.Framework.Rbac.Domain;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.WebSocket;
using Mapster;

namespace E.ABP.Framework.Rbac.Application
{
    [DependsOn(
        typeof(EABPFrameworkRbacApplicationContractsModule),
        typeof(EABPFrameworkRbacDomainModule),


        typeof(EABPFrameworkDddApplicationModule),
        typeof(EABPFrameworkMapsterModule),
        typeof(EABPFrameworkWebSocketModule)
        )]
    public class EABPFrameworkRbacApplicationModule : AbpModule
    {
        public override void ConfigureServices(ServiceConfigurationContext context)
        {
            // Configure<>(options =>
            // {
            //     //Add all mappings defined in the assembly of the MyModule class
            //     options.AddMaps<MyModule>();
            // });
            TypeAdapterConfig<SysDeptAggregateRoot, OptionResponse<Guid>>.NewConfig()
                .Map(dest => dest.value, src => src.Id)
                .Map(dest => dest.label, src => src.DeptName)
                .Map(dest=>dest.children,src=>src.Children)
                ;
            
            TypeAdapterConfig<DictionaryEntity, OptionResponse<string>>.NewConfig()
                .Map(dest => dest.value, src => src.DictValue)
                .Map(dest => dest.label, src => src.DictLabel)
                ;
            TypeAdapterConfig<SysRoleAggregateRoot, OptionResponse<Guid>>.NewConfig()
                .Map(dest => dest.value, src => src.Id)
                .Map(dest => dest.label, src => src.RoleName)
                ;
            TypeAdapterConfig<SysPostAggregateRoot, OptionResponse<Guid>>.NewConfig()
                .Map(dest => dest.value, src => src.Id)
                .Map(dest => dest.label, src => src.PostName)
                
                ;
            
            TypeAdapterConfig.GlobalSettings.Scan(typeof(EABPFrameworkRbacApplicationModule).Assembly);
            // Configure<EABPFrameworkMapsterOptions>(options =>
            // {
            //     options.AddMaps<EABPFrameworkRbacApplicationModule>();
            // });
        }

        public async override Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
        {
        }
    }
}
