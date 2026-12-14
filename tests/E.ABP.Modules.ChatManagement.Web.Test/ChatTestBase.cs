using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SqlSugar;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Security.Claims;

namespace E.ABP.Modules.ChatManagement.Web.Test;

/// <summary>
/// Chat 模块测试基类
/// 提供测试所需的依赖注入容器和数据库上下文
/// </summary>
public class ChatTestBase : AbpTestBaseWithServiceProvider, IDisposable
{
    public ILogger Logger { get; private set; } = default!;
    protected IServiceScope TestServiceScope { get; }
    private readonly IHost _host;

    public ChatTestBase()
    {
        _host = Host.CreateDefaultBuilder()
           .UseAutofac()
           .ConfigureServices((host, service) =>
           {
               ConfigureServices(host, service);
               service.AddLogging(builder => builder.ClearProviders().AddConsole().AddDebug());
               service.AddApplicationAsync<ChatTestModule>().Wait();
           })
           .ConfigureAppConfiguration(ConfigureAppConfiguration)
           .Build();

        ServiceProvider = _host.Services;
        TestServiceScope = ServiceProvider.CreateScope();
        Logger = (ILogger)ServiceProvider.GetRequiredService(typeof(ILogger<>).MakeGenericType(GetType()));

        // 初始化 ABP 应用程序
        _host.InitializeAsync().Wait();

        // 手动初始化数据库表（确保 CodeFirst 已执行）
        InitializeDatabaseTablesAsync().Wait();
    }

    private async Task InitializeDatabaseTablesAsync()
    {
        try
        {
            var logger = ServiceProvider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ChatTestBase>>();
            var sqlSugarDbContext = ServiceProvider.GetRequiredService<E.ABP.Framework.SqlSugarCore.Abstractions.ISqlSugarDbContext>();
            var db = sqlSugarDbContext.SqlSugarClient;

            // 创建数据库（如果不存在）
            db.DbMaintenance.CreateDatabase();

            // 获取 Chat 模块的实体类型
            var entityTypes = new[] {
                typeof(E.ABP.Modules.ChatManagement.Domain.Entities.Conversation),
                typeof(E.ABP.Modules.ChatManagement.Domain.Entities.Message)
            };

            // 创建表
            db.CodeFirst.InitTables(entityTypes);
            logger.LogInformation("数据库表创建完成，共 {Count} 个表", entityTypes.Length);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "初始化数据库失败");
            throw;
        }
    }

    public virtual void ConfigureServices(HostBuilderContext host, IServiceCollection service)
    {
    }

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
