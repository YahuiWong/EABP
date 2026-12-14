// This file is used to trigger database migration by publishing an event
// It's a one-off script that should be run after the db-migrator service is started

using E.ABP.Framework.DbMigrator.Etos;
using E.ABP.Framework.EventBus;

namespace E.ABP.Modules.ChatManagement.DbMigrator.Host;

public class TriggerMigration
{
    public static async Task RunAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Host.UseAutofac();

        await builder.Services.AddApplicationAsync<EABPModulesChatManagementDbMigratorHostModule>();

        var app = builder.Build();
        await app.InitializeApplicationAsync();

        // Publish migration event
        var eventPublisher = app.Services.GetRequiredService<IEabpEventPublisher>();
        await eventPublisher.PublishAsync(new TenantDbMigrationRequestedEto
        {
            RequestId = Guid.NewGuid(),
            ServiceName = "chat",
            Mode = "All",
            TenantId = null,
            TenantName = "Default"
        }, onUnitOfWorkComplete: false);

        Console.WriteLine("Migration triggered successfully!");
    }
}
