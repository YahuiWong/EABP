using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.EmailManagement.Application.Contracts;
using E.ABP.Modules.EmailManagement.Application.Options;
using E.ABP.Modules.EmailManagement.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace E.ABP.Modules.EmailManagement.Application;

[DependsOn(
    typeof(EABPModulesEmailManagementApplicationContractsModule),
    typeof(EABPModulesEmailManagementDomainModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesEmailManagementApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        Configure<EmailManagementOptions>(configuration.GetSection("EmailManagement"));
    }
}
