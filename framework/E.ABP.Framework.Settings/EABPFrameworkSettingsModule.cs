using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain;

namespace E.ABP.Framework.Settings;

[DependsOn(typeof(AbpDddDomainSharedModule))]
public class EABPFrameworkSettingsModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<ISettingDefinitionDescriptorProvider, ReflectionSettingDefinitionDescriptorProvider>();
        Configure<SettingDefinitionContributorDiscoveryOptions>(options =>
        {
            if (!options.Assemblies.Contains(typeof(EABPFrameworkSettingsModule).Assembly))
            {
                options.Assemblies.Add(typeof(EABPFrameworkSettingsModule).Assembly);
            }
        });
    }
}
