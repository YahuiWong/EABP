using E.ABP.Framework.DbMigrator.Etos;
using E.ABP.Framework.EventBus;
using E.ABP.Modules.ChatManagement.DbMigrator.Host;
using Serilog;
using Serilog.Events;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Async(c => c.Console())
    .WriteTo.Async(c => c.File("logs/dbmigrator/log-.txt", rollingInterval: RollingInterval.Day))
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.WebHost.UseUrls(builder.Configuration["App:SelfUrl"] ?? "http://*:19006");
    builder.Host.UseAutofac();
    builder.Host.UseSerilog();

    await builder.Services.AddApplicationAsync<EABPModulesChatManagementDbMigratorHostModule>();

    var app = builder.Build();
    await app.InitializeApplicationAsync();

    // Trigger database migration by publishing an event
    Log.Information("Triggering database migration for chat service...");
    var eventPublisher = app.Services.GetRequiredService<IEabpEventPublisher>();
    await eventPublisher.PublishAsync(new TenantDbMigrationRequestedEto
    {
        RequestId = Guid.NewGuid(),
        ServiceName = "chat",
        Mode = "All",
        TenantId = Guid.Empty,
        TenantName = "Default"
    }, onUnitOfWorkComplete: false);

    Log.Information("Database migration triggered successfully.");

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "DbMigrator host terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}
