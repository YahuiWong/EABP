using E.ABP.Framework.AspNetCore;
using E.ABP.Framework.AspNetCore.Security;
using E.Framework.Caching.FreeRedis;
using E.ABP.Framework.Mapster;
using E.ABP.Modules.ChatManagement.Application;
using E.ABP.Modules.ChatManagement.Application.Services;
using E.ABP.Modules.ChatManagement.SqlSugarCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Text;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Autofac;

namespace E.ABP.Modules.ChatManagement.Web;

/// <summary>
/// Chat 宿主自己的 JWT 选项。
/// 注意：这与 <c>E.ABP.Framework.Rbac.Domain.Shared.Options.JwtOptions</c> 是两个独立的类型
/// ——chat 模块不依赖 identity-management，无法复用那个类。两处的默认值与校验策略保持一致。
/// </summary>
public class JwtOptions
{
    /// <summary>签发方占位域名，部署时覆盖。</summary>
    public string Issuer { get; set; } = "eabp.local";

    /// <summary>受众占位域名，部署时覆盖。原值 <c>https//ccnetcore.com</c> 缺冒号，是上游 bug。</summary>
    public string Audience { get; set; } = "eabp.local";

    /// <summary>
    /// JWT 签名密钥，<b>故意不设默认值</b>（硬编码密钥会编译进 DLL）。
    /// 缺失时由 <c>JwtSigningKeyGuard</c> 在启动期处理：生产抛异常，开发生成临时密钥。
    /// </summary>
    public string? SecurityKey { get; set; }

    public long ExpiresMinuteTime { get; set; } = 120;
}

[DependsOn(
    typeof(EABPModulesChatManagementApplicationModule),
    typeof(EABPModulesChatManagementSqlSugarCoreModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(EABPFrameworkAspNetCoreModule),
    typeof(EABPFrameworkMapsterModule),
    typeof(EABPFrameworkCachingFreeRedisModule)
)]
public class EABPModulesChatManagementWebModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(EABPModulesChatManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "chatManagement");
            options.ConventionalControllers.ConventionalControllerSettings.ForEach(x => x.RootPath = "api/app");
        });
    }

    /// <summary>
    /// 开发环境下由 <see cref="JwtSigningKeyGuard"/> 生成的一次性密钥提示，
    /// 延迟到 <c>OnPreApplicationInitializationAsync</c> 才有 ServiceProvider 可取 logger，故先记在这里。
    /// </summary>
    private string? _ephemeralKeyWarning;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // JWT 认证配置
        var jwtOptions = context.Services.GetConfiguration().GetSection("JwtOptions").Get<JwtOptions>();
        if (jwtOptions != null)
        {
            // 启动期校验签名密钥。密钥不再有任何硬编码默认值：
            // 生产环境缺失即抛异常终止，开发环境生成一次性临时密钥。
            //
            // 环境判定直接读进程环境变量：ASPNETCORE_ENVIRONMENT 在本地脚本与 compose 中
            // 都是真实环境变量，此处不依赖 DI 容器是否已就绪。
            var isProduction = !string.Equals(
                Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production",
                "Development",
                StringComparison.OrdinalIgnoreCase);

            _ephemeralKeyWarning = null;
            jwtOptions.SecurityKey = JwtSigningKeyGuard.Ensure(
                jwtOptions.SecurityKey,
                nameof(JwtOptions),
                isProduction,
                key => jwtOptions.SecurityKey = key,
                message => _ephemeralKeyWarning = message);

            context.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ClockSkew = TimeSpan.Zero,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtOptions.Issuer,
                        ValidAudience = jwtOptions.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecurityKey))
                    };
                });
        }

        // WebSocket 配置
        var webSocketSection = context.Services.GetConfiguration().GetSection("WebSocket");
        if (webSocketSection.GetChildren().Any())
        {
            Configure<E.ABP.Framework.WebSocket.Options.WebSocketOptions>(webSocketSection);
        }

        // ChatPresenceService：根据 Redis 配置选择实现
        var redisEnabled = bool.TryParse(context.Services.GetConfiguration()["Redis:IsEnabled"], out var enabled) && enabled;
        if (redisEnabled)
        {
            context.Services.AddSingleton<IChatPresenceService, ChatPresenceService>();
        }
        else
        {
            context.Services.AddSingleton<IChatPresenceService, NullChatPresenceService>();
        }
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        // 开发环境若使用了临时 JWT 密钥，在这里补一条告警。
        // ConfigureServices 阶段还没有 ServiceProvider，取不到 logger，故延后到此处。
        if (_ephemeralKeyWarning != null)
        {
            context.ServiceProvider
                .GetRequiredService<ILogger<EABPModulesChatManagementWebModule>>()
                .LogWarning("{Warning}", _ephemeralKeyWarning);
        }

        var app = context.GetApplicationBuilder();

        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseAuditing();

        app.UseAbpSerilogEnrichers();

        app.UseConfiguredEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });
    }
}
