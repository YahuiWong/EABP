using E.ABP.Modules.ChatManagement.Web;
using Serilog;
using Serilog.Events;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Async(c => c.Console())
    .WriteTo.Async(c => c.File("logs/chat-web/log-.txt", rollingInterval: RollingInterval.Day))
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseAutofac();
    builder.Host.UseSerilog();

    await builder.Services.AddApplicationAsync<EABPModulesChatManagementWebModule>();

    var app = builder.Build();
    await app.InitializeApplicationAsync();

    // Use SelfUrl from configuration for Kestrel listening address
    var selfUrl = builder.Configuration["App:SelfUrl"];
    if (!string.IsNullOrEmpty(selfUrl))
    {
        Log.Information($"当前主机启动地址-【{selfUrl}】");
        builder.WebHost.UseUrls(selfUrl);
    }

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Chat Web host terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}
