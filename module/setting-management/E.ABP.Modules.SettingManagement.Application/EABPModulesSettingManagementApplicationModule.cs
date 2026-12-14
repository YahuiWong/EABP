using E.ABP.Framework.Ddd.Application;
using E.ABP.Framework.EventBus;
using E.ABP.Modules.SettingManagement.Application.Options;
using E.ABP.Modules.SettingManagement.Application.Services;
using E.ABP.Modules.SettingManagement.Application.Contracts;
using E.ABP.Modules.SettingManagement.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace E.ABP.Modules.SettingManagement.Application;

[DependsOn(
    typeof(EABPModulesSettingManagementApplicationContractsModule),
    typeof(EABPModulesSettingManagementDomainModule),
    typeof(EABPFrameworkEventBusModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesSettingManagementApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        Configure<SettingEncryptionOptions>(configuration.GetSection("SettingEncryption"));
        context.Services.AddTransient<ISettingValueEncryptionService, AesSettingValueEncryptionService>();
    }
}
