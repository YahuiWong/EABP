using E.ABP.Modules.Cms.DbMigrator.Host;
using Serilog;
using Serilog.Events;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Async(c => c.Console())
    .WriteTo.Async(c => c.File("logs/cms-dbmigrator/log-.txt", rollingInterval: RollingInterval.Day))
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.WebHost.UseUrls(builder.Configuration["App:SelfUrl"] ?? "http://*:19004");
    builder.Host.UseAutofac();
    builder.Host.UseSerilog();

    await builder.Services.AddApplicationAsync<EABPModulesCmsDbMigratorHostModule>();

    var app = builder.Build();
    await app.InitializeApplicationAsync();

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Cms DbMigrator host terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}
