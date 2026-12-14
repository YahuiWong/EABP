using E.ABP.Framework.Gateway;
using E.ABP.Framework.Gateway.Microsoft.AspNetCore.Builder;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc.AntiForgery;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Autofac;

namespace E.ABP.Modules.Gateway.Web;

[DependsOn(
    typeof(EABPFrameworkGatewayModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpAutofacModule)
)]
public class EABPModulesGatewayWebModule : AbpModule
{
    private const string DefaultCorsPolicyName = "Default";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        Configure<AbpAntiForgeryOptions>(options =>
        {
            options.AutoValidate = false;
        });

        context.Services.AddCors(options =>
        {
            options.AddPolicy(DefaultCorsPolicyName, policy =>
            {
                var origins = (configuration["App:CorsOrigins"] ?? string.Empty)
                    .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                if (origins.Length > 0)
                {
                    policy.WithOrigins(origins)
                        .SetIsOriginAllowedToAllowWildcardSubdomains()
                        .AllowAnyMethod()
                        .AllowAnyHeader()
                        .AllowCredentials();
                }
                else
                {
                    policy.AllowAnyOrigin()
                        .AllowAnyMethod()
                        .AllowAnyHeader();
                }
            });
        });
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();

        app.UseRouting();
        app.UseCors(DefaultCorsPolicyName);
        app.UseEabpGatewayErrorHandling();
        app.UseAuthorization();
        app.UseAbpSerilogEnrichers();

        // YARP natively supports WebSocket proxying (101 Switching Protocols).
        // No custom middleware needed — the admin_app_compat route (/api/app/{**catch-all})
        // will automatically forward WebSocket upgrade requests to admin-web.
        app.UseConfiguredEndpoints(endpoints =>
        {
            endpoints.MapReverseProxy();
        });
    }
}
