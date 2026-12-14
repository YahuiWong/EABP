using E.ABP.Modules.Admin.Web;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;

//创建日志,可使用{SourceContext}记录
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .MinimumLevel.Override("Microsoft.AspNetCore.Hosting.Diagnostics", LogEventLevel.Error)
    .MinimumLevel.Override("Quartz", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Async(c => c.File("logs/all/log-.txt", rollingInterval: RollingInterval.Day, restrictedToMinimumLevel: LogEventLevel.Debug))
    .WriteTo.Async(c => c.File("logs/error/errorlog-.txt", rollingInterval: RollingInterval.Day, restrictedToMinimumLevel: LogEventLevel.Error))
    .WriteTo.Async(c => c.Console())
    .CreateLogger();

try
{
    Log.Information("""
                    

                    """);
    Log.Information("EABP框架-Abp.vNext，启动！");

    var builder = WebApplication.CreateBuilder(args);
    Log.Information($"当前主机启动环境-【{builder.Environment.EnvironmentName}】");
    Log.Information($"当前主机启动地址-【{builder.Configuration["App:SelfUrl"]}】");
    builder.WebHost.UseUrls(builder.Configuration["App:SelfUrl"]);
    builder.Host.UseAutofac();
    builder.Host.UseSerilog();
    await builder.Services.AddApplicationAsync<EABPModulesAdminWebModule>();
    // Document name is webapi
    var documentName = "webapi";
    builder.Services.AddOpenApi(documentName,options =>
    {
        options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    
    
    });
    var app = builder.Build();
    

    await app.InitializeApplicationAsync();
    //使用上面设置的 documentName
    app.MapOpenApi($"/{documentName}/openapi/{{documentName}}/openapi.json");
    app.MapScalarApiReference($"{documentName}/scalar",(options, context)  =>
    {
        options.Title = "This is my Scalar API";
        options.DarkMode = true;
        options.Favicon = "path";
        options.DefaultHttpClient = new KeyValuePair<ScalarTarget, ScalarClient>(ScalarTarget.CSharp, ScalarClient.RestSharp);
        options.HideModels = false;
        options.Layout = ScalarLayout.Modern;
        options.ShowSidebar = true;
        options.Authentication = new ScalarAuthenticationOptions
        {
            PreferredSecurityScheme = "Bearer"
        };
        options.OpenApiRoutePattern = $"/{documentName}/openapi/{documentName}/openapi.json";
    
    });

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "E.ABP框架-Abp.vNext，爆炸！");
}
finally
{
    Log.CloseAndFlush();
}
