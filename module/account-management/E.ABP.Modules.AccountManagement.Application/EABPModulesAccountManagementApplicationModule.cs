using E.ABP.Framework.Ddd.Application;
using E.ABP.Framework.Rbac.Application.Contracts;
using E.ABP.Modules.IdentityManagement.Domain;
using Lazy.Captcha.Core.Generator;
using Microsoft.Extensions.DependencyInjection;

namespace E.ABP.Modules.AccountManagement.Application;

[DependsOn(
    typeof(EABPFrameworkRbacApplicationContractsModule),
    typeof(EABPModulesIdentityManagementDomainModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesAccountManagementApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddCaptcha(options =>
        {
            options.CaptchaType = CaptchaType.ARITHMETIC;
        });
    }
}
