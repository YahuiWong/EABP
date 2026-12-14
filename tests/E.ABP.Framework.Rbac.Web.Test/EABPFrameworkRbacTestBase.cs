using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using E.ABP.Framework.Rbac.Domain.Repositories;
using E.ABP.Framework.Rbac.SqlSugarCore.Repositories;

namespace E.ABP.Framework.Rbac.Test
{
    public class EABPrameworkRbacTestBase : AbpTestBaseWithServiceProvider, IDisposable
    {
        public ILogger Logger { get; private set; }
        protected IServiceScope TestServiceScope { get; }
        private readonly IHost _host;

        public EABPrameworkRbacTestBase()
        {
            //在启动之前，清除sqlite全库，由于非常危险，建议使用sqlite
            //Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            //var dbPath = "eabp-rbac-test.db";
            //if (File.Exists(dbPath))
            //{
            //    File.Delete(dbPath);
            //}
            _host = Host.CreateDefaultBuilder()
               .UseAutofac()
               .ConfigureServices((host, service) =>
               {
                   ConfigureServices(host, service);
                   service.AddLogging(builder => builder.ClearProviders().AddConsole().AddDebug());
                   /*application= */
                   service.AddApplicationAsync<EABPFrameworkRbacTestModule>().Wait();
               })
               .ConfigureAppConfiguration(ConfigureAppConfiguration)
               .Build();

            ServiceProvider = _host.Services;
            TestServiceScope = ServiceProvider.CreateScope();
            Logger = (ILogger)ServiceProvider.GetRequiredService(typeof(ILogger<>).MakeGenericType(GetType()));

            _host.InitializeAsync().Wait();
        }


        public virtual void ConfigureServices(HostBuilderContext host, IServiceCollection service)
        {
        }
        protected virtual void ConfigureAppConfiguration(IConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.AddJsonFile("appsettings.json");
            //configurationBuilder.AddJsonFile("appsettings.Development.json");

        }

        public virtual void Dispose()
        {
            TestServiceScope.Dispose();
            _host.Dispose();
        }
    }
}
