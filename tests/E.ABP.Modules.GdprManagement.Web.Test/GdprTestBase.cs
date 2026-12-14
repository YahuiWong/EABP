using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SqlSugar;
using Volo.Abp;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.GdprManagement.Domain.Entities;

namespace E.ABP.Modules.GdprManagement.Web.Test;

public class GdprTestBase : AbpTestBaseWithServiceProvider, IDisposable
{
    public IServiceScope TestServiceScope { get; }
    private readonly IHost _host;

    public GdprTestBase()
    {
        _host = Host.CreateDefaultBuilder()
           .UseAutofac()
           .ConfigureServices((host, service) =>
           {
               ConfigureServices(host, service);
               service.AddApplicationAsync<GdprTestModule>().Wait();
           })
           .ConfigureAppConfiguration(ConfigureAppConfiguration)
           .Build();

        ServiceProvider = _host.Services;
        TestServiceScope = ServiceProvider.CreateScope();

        // Initialize database tables (CodeFirst)
        InitializeDatabaseTablesAsync().Wait();
    }

    private async Task InitializeDatabaseTablesAsync()
    {
        try
        {
            var sqlSugarDbContext = ServiceProvider.GetRequiredService<ISqlSugarDbContext>();
            var db = sqlSugarDbContext.SqlSugarClient;

            db.DbMaintenance.CreateDatabase();

            var entityTypes = new[]
            {
                typeof(UserConsentEntity),
                typeof(PersonalDataRequestEntity),
                typeof(DataRetentionPolicyEntity)
            };

            db.CodeFirst.InitTables(entityTypes);
        }
        catch (Exception ex)
        {
            throw new Exception("Database initialization failed", ex);
        }
    }

    public virtual void ConfigureServices(HostBuilderContext host, IServiceCollection service) { }

    protected virtual void ConfigureAppConfiguration(IConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.AddJsonFile("appsettings.json");
    }

    public virtual void Dispose()
    {
        TestServiceScope.Dispose();
        _host.Dispose();
    }
}
