using E.ABP.Modules.GdprManagement.Web;
using Serilog;
using Serilog.Events;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Async(c => c.Console())
    .WriteTo.Async(c => c.File("logs/gdpr-web/log-.txt", rollingInterval: RollingInterval.Day))
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseAutofac();
    builder.Host.UseSerilog();

    await builder.Services.AddApplicationAsync<EABPModulesGdprManagementWebModule>();

    var app = builder.Build();
    await app.InitializeApplicationAsync();

    var selfUrl = builder.Configuration["App:SelfUrl"];
    if (!string.IsNullOrEmpty(selfUrl))
    {
        Log.Information($"Host startup URL - {selfUrl}");
        builder.WebHost.UseUrls(selfUrl);
    }

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "GDPR Web host terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}
