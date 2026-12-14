using E.ABP.Framework.Mapster;
using E.ABP.Framework.Rbac.Domain.Shared.Options;
using E.ABP.Framework.Rbac.Domain.Shared.Resources;
using E.ABP.Framework.Settings;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain;

namespace E.ABP.Framework.Rbac.Domain.Shared;

[DependsOn(typeof(AbpDddDomainSharedModule),
    typeof(EABPFrameworkMapsterModule),
    typeof(EABPFrameworkSettingsModule)
)]
public class EABPFrameworkRbacDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        Configure<JwtOptions>(configuration.GetSection(nameof(JwtOptions)));
        Configure<RefreshJwtOptions>(configuration.GetSection(nameof(RefreshJwtOptions)));
        Configure<RbacOptions>(configuration.GetSection(nameof(RbacOptions)));
        Configure<RbacAuthorizationOptions>(configuration.GetSection(RbacAuthorizationOptions.SectionName));

        context.Services.AddTransient<IRbacResourceDefinitionDescriptorProvider, ReflectionRbacResourceDefinitionDescriptorProvider>();
        Configure<RbacResourceDefinitionContributorDiscoveryOptions>(options =>
        {
            options.Assemblies.Add(typeof(EABPFrameworkRbacDomainSharedModule).Assembly);
        });
    }
}
