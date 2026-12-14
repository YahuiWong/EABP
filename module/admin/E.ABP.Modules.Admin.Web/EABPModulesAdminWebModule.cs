using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Threading.RateLimiting;
using E.ABP.Framework.AspNetCore;
using E.ABP.Framework.AspNetCore.Security;
using E.ABP.Framework.AspNetCore.Microsoft.AspNetCore.Builder;
using E.ABP.Framework.AspNetCore.Microsoft.Extensions.DependencyInjection;
using E.ABP.Framework.BackgroundWorkers.Hangfire;
using E.ABP.Framework.Core.Json;
using E.ABP.Framework.DingTalkNotice;
using E.ABP.Framework.Email;
using E.ABP.Framework.Grpc;
using E.ABP.Framework.Grpc.Extensions;
using E.ABP.Framework.Rbac.Domain.Authorization;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.Rbac.Domain.Shared.Options;
using E.ABP.Framework.Rbac.Web.Compatibility;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.WebSocket;
using E.ABP.Framework.WebSocket.Options;
using E.ABP.Framework.WebSocket.Services;
using E.ABP.Modules.Admin.Domain.Shared;
using E.ABP.Modules.AdminManagement.Application;
using E.ABP.Modules.AdminManagement.SqlSugarCore;
using E.ABP.Modules.AccountManagement.Application;
using E.ABP.Modules.AuditLogging.Application;
using E.ABP.Modules.AuditLogging.SqlSugarCore;
using E.ABP.Modules.BpmManagement.Application;
using E.ABP.Modules.BpmManagement.SqlSugarCore;
using E.ABP.Modules.CmsManagement.Grpc.Contracts;
using E.ABP.Modules.EmailManagement.Application;
using E.ABP.Modules.EmailManagement.SqlSugarCore;
using E.ABP.Modules.FeatureManagement.Application;
using E.ABP.Modules.FeatureManagement.SqlSugarCore;
using E.ABP.Modules.IdentityManagement.Application;
using E.ABP.Modules.LanguageManagement.Application;
using E.ABP.Modules.LanguageManagement.SqlSugarCore;
using E.ABP.Modules.NotificationManagement.Application;
using E.ABP.Modules.NotificationManagement.SqlSugarCore;
using E.ABP.Modules.OpenIddictManagement.Application;
using E.ABP.Modules.OpenIddictManagement.SqlSugarCore;
using E.ABP.Modules.PaymentManagement.Application;
using E.ABP.Modules.PaymentManagement.SqlSugarCore;
using E.ABP.Modules.IdentityManagement.SqlSugarCore;
using E.ABP.Modules.ReportManagement.Application;
using E.ABP.Modules.ReportManagement.SqlSugarCore;
using E.ABP.Modules.SagaManagement.Application;
using E.ABP.Modules.SagaManagement.SqlSugarCore;
using E.ABP.Modules.SaasManagement.Application;
using E.ABP.Modules.SaasManagement.SqlSugarCore;
using E.ABP.Modules.SettingManagement.Application;
using E.ABP.Modules.SettingManagement.SqlSugarCore;
using E.ABP.Modules.TenantManagement.Application;
using E.ABP.Modules.TenantManagement.SqlSugarCore;
using E.ABP.Modules.TextTemplateManagement.Application;
using E.ABP.Modules.TextTemplateManagement.SqlSugarCore;
using E.ABP.Modules.GdprManagement.Application;
using E.ABP.Modules.GdprManagement.SqlSugarCore;
using E.ABP.Modules.GdprManagement.Web;
using E.ABP.Modules.WorkflowManagement.Application;
using E.ABP.Modules.WorkflowManagement.SqlSugarCore;
using Dapr.Client;
using Hangfire;
using Hangfire.MemoryStorage;
using Hangfire.Redis.StackExchange;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SqlSugar;
using StackExchange.Redis;
using Volo.Abp.AspNetCore.Auditing;
using Volo.Abp.AspNetCore.Authentication.JwtBearer;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.AspNetCore.MultiTenancy;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc.AntiForgery;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Auditing;
using Volo.Abp.Autofac;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Caching;
using Volo.Abp.EventBus.RabbitMq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using FrameworkWebSocketOptions = E.ABP.Framework.WebSocket.Options.WebSocketOptions;
using LegacyMenuService = E.ABP.Framework.Rbac.Application.Contracts.IServices.IMenuService;

namespace E.ABP.Modules.Admin.Web;

[DependsOn(
    typeof(EABPModulesAdminDomainSharedModule),
    typeof(EABPModulesAdminManagementApplicationModule),
    typeof(EABPModulesAdminManagementSqlSugarCoreModule),
    typeof(EABPModulesIdentityManagementApplicationModule),
    typeof(EABPModulesIdentityManagementSqlSugarCoreModule),
    typeof(EABPModulesAccountManagementApplicationModule),
    typeof(EABPModulesAuditLoggingApplicationModule),
    typeof(EABPModulesAuditLoggingSqlSugarCoreModule),
    typeof(EABPModulesTenantManagementApplicationModule),
    typeof(EABPModulesTenantManagementSqlSugarCoreModule),
    typeof(EABPModulesSettingManagementApplicationModule),
    typeof(EABPModulesSettingManagementSqlSugarCoreModule),
    typeof(EABPModulesFeatureManagementApplicationModule),
    typeof(EABPModulesFeatureManagementSqlSugarCoreModule),
    typeof(EABPModulesLanguageManagementApplicationModule),
    typeof(EABPModulesLanguageManagementSqlSugarCoreModule),
    typeof(EABPModulesNotificationManagementApplicationModule),
    typeof(EABPModulesNotificationManagementSqlSugarCoreModule),
    typeof(EABPModulesOpenIddictManagementApplicationModule),
    typeof(EABPModulesOpenIddictManagementSqlSugarCoreModule),
    typeof(EABPModulesPaymentManagementApplicationModule),
    typeof(EABPModulesPaymentManagementSqlSugarCoreModule),
    typeof(EABPModulesWorkflowManagementApplicationModule),
    typeof(EABPModulesWorkflowManagementSqlSugarCoreModule),
    typeof(EABPModulesBpmManagementApplicationModule),
    typeof(EABPModulesBpmManagementSqlSugarCoreModule),
    typeof(EABPModulesEmailManagementApplicationModule),
    typeof(EABPModulesEmailManagementSqlSugarCoreModule),
    typeof(EABPModulesReportManagementApplicationModule),
    typeof(EABPModulesReportManagementSqlSugarCoreModule),
    typeof(EABPModulesSagaManagementApplicationModule),
    typeof(EABPModulesSagaManagementSqlSugarCoreModule),
    typeof(EABPModulesSaasManagementApplicationModule),
    typeof(EABPModulesSaasManagementSqlSugarCoreModule),
    typeof(EABPModulesTextTemplateManagementApplicationModule),
    typeof(EABPModulesTextTemplateManagementSqlSugarCoreModule),
    typeof(EABPModulesGdprManagementWebModule),
    typeof(AbpAspNetCoreMultiTenancyModule),
    typeof(AbpAspNetCoreMvcModule),

    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpAuditingModule),
    typeof(AbpAspNetCoreAuthenticationJwtBearerModule),
    typeof(EABPFrameworkAspNetCoreModule),
    typeof(EABPFrameworkGrpcModule),
    typeof(EABPFrameworkWebSocketModule),
    typeof(EABPFrameworkEmailModule),
    typeof(EABPFrameworkDingTalkNoticeModule),
    // typeof(EABPFrameworkAspNetCoreAuthenticationOAuthModule),
        
    typeof(EABPFrameworkBackgroundWorkersHangfireModule),
    typeof(AbpEventBusRabbitMqModule),
    typeof(AbpAutofacModule)
)]
public class EABPModulesAdminWebModule: AbpModule
{
    private const string DefaultCorsPolicyName = "Default";

    /// <summary>
    /// 开发环境下由 <see cref="JwtSigningKeyGuard"/> 生成的一次性密钥提示。
    /// ConfigureServices 阶段还没有 ServiceProvider，取不到 logger，故先收集、延后记录。
    /// </summary>
    private readonly List<string> _ephemeralKeyWarnings = new();

    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        //动态Api-改进在pre中配置，启动更快
        PreConfigure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(EABPModulesAdminManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "adminManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesIdentityManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "rbac");
            options.ConventionalControllers.Create(typeof(EABPModulesAccountManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "accountManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesAuditLoggingApplicationModule).Assembly,
                options => options.RemoteServiceName = "auditLogging");
            options.ConventionalControllers.Create(typeof(EABPModulesTenantManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "tenantManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesSettingManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "settingManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesFeatureManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "featureManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesLanguageManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "languageManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesNotificationManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "notificationManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesOpenIddictManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "openIddictManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesPaymentManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "paymentManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesWorkflowManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "workflowManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesBpmManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "bpmManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesEmailManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "emailManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesReportManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "reportManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesSagaManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "sagaManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesSaasManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "saasManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesTextTemplateManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "textTemplateManagement");
            options.ConventionalControllers.Create(typeof(EABPModulesGdprManagementApplicationModule).Assembly,
                options => options.RemoteServiceName = "gdprManagement");

            //统一前缀
            options.ConventionalControllers.ConventionalControllerSettings.ForEach(x => x.RootPath = "api/app");
        });
        
        
    }
    public override Task ConfigureServicesAsync(ServiceConfigurationContext context)
        {
            var configuration = context.Services.GetConfiguration();
            var host = context.Services.GetHostingEnvironment();
            var service = context.Services;

            Configure<ExternalOauthOptions>(configuration.GetSection("OAuth"));
            var webSocketSection = configuration.GetSection("WebSocket");
            var hasWebSocketSection = webSocketSection.GetChildren().Any();
            Configure<FrameworkWebSocketOptions>(hasWebSocketSection ? webSocketSection : configuration.GetSection("Realtime"));
            context.Services.AddDaprClient();
            context.Services.AddControllers().AddDapr();
            service.AddHttpClient();
            var cmsGrpcAddress = configuration["Grpc:Services:CmsRealtime"] ?? "http://127.0.0.1:19002";
            service.AddEabpGrpcClient<CmsRealtimeQuery.CmsRealtimeQueryClient>(cmsGrpcAddress);
            service.AddSingleton<IWebSocketConnectionService, WebSocketConnectionService>();
            service.AddTransient<IWebSocketTicketService, WebSocketTicketService>();
            service.AddTransient<WebSocketEndpointHandler>();
            service.AddTransient<LegacyMenuService, LegacyMenuServiceAdapter>();

            var disableBackgroundWorkersInDevelopment =
                configuration.GetValue<bool?>("BackgroundWorkers:DisableInDevelopment") ?? true;

            // 本地开发默认禁用后台作业，避免挂起的开发实例持续处理任务。
            // docker compose 验收可以通过 BackgroundWorkers:DisableInDevelopment=false 显式启用。
            if (host.IsDevelopment() && disableBackgroundWorkersInDevelopment)
            {
                Configure<AbpBackgroundWorkerOptions> (options =>
                {
                    options.IsEnabled = false; 
                });
            }

            var dbConnOptions = configuration.GetSection("DbConnOptions").Get<DbConnOptions>();
            if ((dbConnOptions?.DbType ?? DbType.Sqlite) == DbType.Sqlite)
            {
                Configure<AbpUnitOfWorkDefaultOptions>(options =>
                {
                    // SQLite 在当前架构下开启事务 UoW 容易出现写入阻塞，开发模式默认关闭事务。
                    options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled;
                });
            }
            
            //请求日志
            Configure<AbpAuditingOptions>(options =>
            {
                //默认关闭，开启会有大量的审计日志
                options.IsEnabled = false;
            });
            //忽略审计日志路径
            Configure<AbpAspNetCoreAuditingOptions>(options =>
            {
                options.IgnoredUrls.Add("/api/app/file/");
                options.IgnoredUrls.Add("/hangfire");
            });

            //采用furion格式的规范化api，默认不开启，使用abp优雅的方式
            //你没看错。。。
            //service.AddFurionUnifyResultApi();

            //配置错误处理显示详情
            Configure<AbpExceptionHandlingOptions>(options => { options.SendExceptionsDetailsToClients = true; });

            //【NewtonsoftJson严重问题！！！！！逆天】设置api格式，留给后人铭记
            // service.AddControllers().AddNewtonsoftJson(options =>
            // {
            //     options.SerializerSettings.DateFormatString = "yyyy-MM-dd HH:mm:ss";
            //     options.SerializerSettings.Converters.Add(new StringEnumConverter());
            // });

            //请使用微软的，注意abp date又包了一层，采用DefaultJsonTypeInfoResolver统一覆盖
            Configure<JsonOptions>(options =>
            {
                options.JsonSerializerOptions.TypeInfoResolver = new DefaultJsonTypeInfoResolver();
                options.JsonSerializerOptions.Converters.Add(new DatetimeJsonConverter());
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            });

            //设置缓存不要过期，默认滑动20分钟
            Configure<AbpDistributedCacheOptions>(cacheOptions =>
            {
                cacheOptions.GlobalCacheEntryOptions.SlidingExpiration = null;
                //缓存key前缀
                cacheOptions.KeyPrefix = "EABP:";
            });


            Configure<AbpAntiForgeryOptions>(options => { options.AutoValidate = false; });

            // //Swagger #todo 换成 openapi的形式
            context.Services.AddEABPSwaggerGen<EABPModulesAdminWebModule>(options =>
            {
                options.SwaggerDoc("default",
                    new OpenApiInfo { Title = "E.ABP.Framework.Abp", Version = "v1", Description = "集大成者" });
            });
           
            //跨域
            context.Services.AddCors(options =>
            {
                options.AddPolicy(DefaultCorsPolicyName, builder =>
                {
                    builder
                        .WithOrigins(
                            configuration["App:CorsOrigins"]!
                                .Split(";", StringSplitOptions.RemoveEmptyEntries)
                                .Select(o => o.RemovePostFix("/"))
                                .ToArray()
                        )
                        .WithAbpExposedHeaders()
                        .SetIsOriginAllowedToAllowWildcardSubdomains()
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                });
            });

            //配置多租户
            Configure<AbpTenantResolveOptions>(options =>
            {
                //基于cookie jwt不好用，有坑
                options.TenantResolvers.Clear();
                options.TenantResolvers.Add(new HeaderTenantResolveContributor());
                //options.TenantResolvers.Add(new HeaderTenantResolveContributor());
                //options.TenantResolvers.Add(new CookieTenantResolveContributor());
                //options.TenantResolvers.RemoveAll(x => x.Name == CookieTenantResolveContributor.ContributorName);
            });

            //配置Hangfire定时任务存储，开启redis后，优先使用redis
            var redisConfiguration = configuration["Redis:Configuration"];
            context.Services.AddHangfire(config=>
            {
                bool.TryParse( configuration["Redis:IsEnabled"], out var redisEnabled);
                if (redisEnabled)
                {
                    var jobDb=configuration.GetSection("Redis").GetValue<int>("JobDb");
                    config.UseRedisStorage(
                        ConnectionMultiplexer.Connect(redisConfiguration),
                        new RedisStorageOptions()
                        {
                            Db =jobDb,
                            InvisibilityTimeout = TimeSpan.FromHours(1), //JOB允许执行1小时
                            Prefix = "EABP:HangfireJob:"
                        }).WithJobExpirationTimeout(TimeSpan.FromHours(1));
                }
                else
                {
                    config.UseMemoryStorage();
                }
            });

            //速率限制
            //每60秒限制100个请求，滑块添加，分6段
            service.AddRateLimiter(_ =>
            {
                _.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                _.OnRejected = (context, _) =>
                {
                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        context.HttpContext.Response.Headers.RetryAfter =
                            ((int)retryAfter.TotalSeconds).ToString(NumberFormatInfo.InvariantInfo);
                    }

                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.HttpContext.Response.WriteAsync("Too many requests. Please try again later.");

                    return new ValueTask();
                };

                //全局使用，链式表达式
                _.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                    PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                    {
                        var userAgent = httpContext.Request.Headers.UserAgent.ToString();

                        return RateLimitPartition.GetSlidingWindowLimiter
                        (userAgent, _ =>
                            new SlidingWindowRateLimiterOptions
                            {
                                PermitLimit = 1000,
                                Window = TimeSpan.FromSeconds(60),
                                SegmentsPerWindow = 6,
                                QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                            });
                    }));
            });


            //jwt鉴权
            var jwtOptions = configuration.GetSection(nameof(JwtOptions)).Get<JwtOptions>();
            var refreshJwtOptions = configuration.GetSection(nameof(RefreshJwtOptions)).Get<RefreshJwtOptions>();

            // 启动期校验签名密钥。密钥已无任何硬编码默认值（原先编译在 JwtOptions 字段里，
            // 反编译即可取得并伪造 JWT）。生产缺失即抛异常终止；开发生成一次性临时密钥。
            //
            // 环境判定直接读进程环境变量，不依赖 DI 容器是否就绪。
            var isProduction = !string.Equals(
                Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production",
                "Development",
                StringComparison.OrdinalIgnoreCase);

            _ephemeralKeyWarnings.Clear();
            if (jwtOptions != null)
            {
                jwtOptions.SecurityKey = JwtSigningKeyGuard.Ensure(
                    jwtOptions.SecurityKey, nameof(JwtOptions), isProduction,
                    key => jwtOptions.SecurityKey = key,
                    message => _ephemeralKeyWarnings.Add(message));
            }

            if (refreshJwtOptions != null)
            {
                refreshJwtOptions.SecurityKey = JwtSigningKeyGuard.Ensure(
                    refreshJwtOptions.SecurityKey, nameof(RefreshJwtOptions), isProduction,
                    key => refreshJwtOptions.SecurityKey = key,
                    message => _ephemeralKeyWarnings.Add(message));
            }

            // identity 模块通过 Configure<JwtOptions> 绑定同一配置节，
            // AccountManager/UserManager 会经 IOptions<JwtOptions> 取用。
            // 这里把校验后的密钥回写进 options，避免它们拿到空密钥直到签发时才失败。
            if (jwtOptions != null)
            {
                var resolvedJwt = jwtOptions;
                context.Services.PostConfigure<JwtOptions>(o => o.SecurityKey ??= resolvedJwt.SecurityKey);
            }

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
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            //优先Query中获取，再去cookies中获取
                            var accessToken = context.Request.Query["access_token"];
                            if (!string.IsNullOrEmpty(accessToken))
                            {
                                context.Token = accessToken;
                            }
                            else
                            {
                                if (context.Request.Cookies.TryGetValue("Token", out var cookiesToken))
                                {
                                    context.Token = cookiesToken;
                                }
                            }

                            return Task.CompletedTask;
                        }
                    };
                })
                .AddJwtBearer(TokenTypeConst.Refresh, options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ClockSkew = TimeSpan.Zero,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = refreshJwtOptions.Issuer,
                        ValidAudience = refreshJwtOptions.Audience,
                        IssuerSigningKey =
                            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(refreshJwtOptions.SecurityKey))
                    };
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            var refresh_token = context.Request.Headers["refresh_token"];
                            if (!string.IsNullOrEmpty(refresh_token))
                            {
                                context.Token = refresh_token;
                                return Task.CompletedTask;
                            }

                            var refreshToken = context.Request.Query["refresh_token"];
                            if (!string.IsNullOrEmpty(refreshToken))
                            {
                                context.Token = refreshToken;
                            }

                            return Task.CompletedTask;
                        }
                    };
                })
                // .AddQQ(options => { configuration.GetSection("OAuth:QQ").Bind(options); })
                // .AddGitee(options => { configuration.GetSection("OAuth:Gitee").Bind(options); })
                ;

            //授权
            context.Services.AddAuthorization();

         
            return Task.CompletedTask;
        }


        public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
        {
            var service = context.ServiceProvider;

            // 开发环境若使用了临时 JWT 密钥，在这里补告警。
            // ConfigureServicesAsync 阶段还没有 ServiceProvider，取不到 logger，故延后到此处。
            foreach (var warning in _ephemeralKeyWarnings)
            {
                service.GetRequiredService<ILogger<EABPModulesAdminWebModule>>().LogWarning("{Warning}", warning);
            }

            var env = context.GetEnvironment();
            var app = context.GetApplicationBuilder();
            app.UseRouting();
            app.UseCloudEvents();

            //跨域
            app.UseCors(DefaultCorsPolicyName);

            if (!env.IsDevelopment())
            {
                //速率限制
                app.UseRateLimiter();
            }


            //无感token，先刷新再鉴权
            app.UseRefreshToken();

            //鉴权
            app.UseAuthentication();

            //多租户
            app.UseMultiTenancy();

            var realtimeOptions = service.GetRequiredService<IOptions<FrameworkWebSocketOptions>>().Value;
            var realtimePath = NormalizeRealtimePath(realtimeOptions.Path);
            app.UseWebSockets(new Microsoft.AspNetCore.Builder.WebSocketOptions
            {
                KeepAliveInterval = TimeSpan.FromSeconds(Math.Max(5, realtimeOptions.KeepAliveIntervalSeconds))
            });
            app.Use(async (httpContext, next) =>
            {
                if (httpContext.Request.Path.Equals(realtimePath, StringComparison.OrdinalIgnoreCase))
                {
                    var handler = httpContext.RequestServices.GetRequiredService<WebSocketEndpointHandler>();
                    await handler.HandleAsync(httpContext);
                    return;
                }

                await next();
            });

            //swagger
            app.UseEABPSwagger();
            // //流量访问统计,需redis支持，否则不生效
            // app.UseAccessLog();
            
            //请求处理
            app.UseApiInfoHandling();

            //静态资源
            app.UseStaticFiles(new StaticFileOptions
            {
                RequestPath = "/api/app/wwwroot",
                // 可以在这里添加或修改MIME类型映射  
                ContentTypeProvider = new FileExtensionContentTypeProvider
                {
                    Mappings =
                    {
                        [".wxss"] = "text/css"
                    }
                }
            });
            app.UseDefaultFiles();
            app.UseDirectoryBrowser("/api/app/wwwroot");


            // app.Properties.Add("_AbpExceptionHandlingMiddleware_Added",false);
            //工作单元
            app.UseUnitOfWork();

            //授权
            app.UseAuthorization();

            //审计日志
            app.UseAuditing();

            //日志记录
            app.UseAbpSerilogEnrichers();

            //Hangfire定时任务面板，可配置授权，意框架支持jwt
            app.UseAbpHangfireDashboard("/hangfire",
                options =>
                {
                    options.AsyncAuthorization = new[] { new EABPTokenAuthorizationFilter(app.ApplicationServices) };
                });

            //终节点
            app.UseConfiguredEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapSubscribeHandler();
            });
        }

        private static string NormalizeRealtimePath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return "/ws";
            }

            return path.StartsWith('/') ? path : $"/{path}";
        }

}
