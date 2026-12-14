using E.ABP.Modules.Cms.Web;
using Serilog;
using Serilog.Events;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Async(c => c.Console())
    .WriteTo.Async(c => c.File("logs/cms/log-.txt", rollingInterval: RollingInterval.Day))
    .CreateLogger();

try
{
    AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

    var builder = WebApplication.CreateBuilder(args);
    builder.WebHost.UseUrls(builder.Configuration["App:SelfUrl"] ?? "http://*:19002");
    builder.Host.UseAutofac();
    builder.Host.UseSerilog();

    await builder.Services.AddApplicationAsync<EABPModulesCmsWebModule>();

    var app = builder.Build();
    await app.InitializeApplicationAsync();

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Cms host terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}
