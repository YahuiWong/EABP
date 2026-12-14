using System.Reflection;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlSugar;
using Volo.Abp.Data;
using Volo.Abp.Domain;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.MultiTenancy.ConfigurationStore;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.SqlSugarCore.Repositories;
using E.ABP.Framework.SqlSugarCore.Uow;

namespace E.ABP.Framework.SqlSugarCore
{
    /// <summary>
    /// SqlSugar Core模块
    /// </summary>
    [DependsOn(typeof(AbpDddDomainModule))]
    public class EABPFrameworkSqlSugarCoreModule : AbpModule
    {
        public override Task ConfigureServicesAsync(ServiceConfigurationContext context)
        {
            var services = context.Services;
            var configuration = services.GetConfiguration();
            services.AddMemoryCache();

            // 配置数据库连接选项
            ConfigureDbOptions(services, configuration);
            Configure<TenantRuntimeConfigCacheOptions>(configuration.GetSection("TenantRuntimeConfigCacheOptions"));

            // 配置GUID生成器
            ConfigureGuidGenerator(services);

            // 注册仓储和服务
            RegisterRepositories(services);

            return Task.CompletedTask;
        }

        private void ConfigureDbOptions(IServiceCollection services, IConfiguration configuration)
        {
            var section = configuration.GetSection("DbConnOptions");
            Configure<DbConnOptions>(section);

            var dbConnOptions = new DbConnOptions();
            section.Bind(dbConnOptions);

            // 配置默认连接字符串
            Configure<AbpDbConnectionOptions>(options => 
            { 
                options.ConnectionStrings.Default = dbConnOptions.Url; 
            });

            // 配置默认租户
            ConfigureDefaultTenant(services, dbConnOptions);
        }

        private void ConfigureGuidGenerator(IServiceCollection services)
        {
            var dbConnOptions = services.GetConfiguration()
                .GetSection("DbConnOptions")
                .Get<DbConnOptions>();

            var guidType = GetSequentialGuidType(dbConnOptions?.DbType);
            Configure<AbpSequentialGuidGeneratorOptions>(options =>
            {
                options.DefaultSequentialGuidType = guidType;
            });
        }

        private void RegisterRepositories(IServiceCollection services)
        {
            services.TryAddTransient<ISqlSugarDbContext, SqlSugarDbContextFactory>();
            services.TryAddTransient<ITenantRuntimeConfigProvider, TenantRuntimeConfigProvider>();
            services.TryAddTransient<IDbSeedContributorExecutor, DbSeedContributorExecutor>();
            services.AddTransient(typeof(IRepository<>), typeof(SqlSugarRepository<>));
            services.AddTransient(typeof(IRepository<,>), typeof(SqlSugarRepository<,>));
            services.AddTransient(typeof(ISqlSugarRepository<>), typeof(SqlSugarRepository<>));
            services.AddTransient(typeof(ISqlSugarRepository<,>), typeof(SqlSugarRepository<,>));
            services.AddTransient(typeof(ISugarDbContextProvider<>), typeof(UnitOfWorkSqlsugarDbContextProvider<>));
            services.AddSingleton<ISerializeService, SqlSugarNonPublicSerializer>();
            services.AddEABPDbContext<DefaultSqlSugarDbContext>();
        }

        private void ConfigureDefaultTenant(IServiceCollection services, DbConnOptions dbConfig)
        {
            Configure<AbpDefaultTenantStoreOptions>(options => 
            {
                var tenants = options.Tenants.ToList();
                
                // 规范化租户名称
                foreach (var tenant in tenants)
                {
                    tenant.NormalizedName = tenant.Name.Contains("@") 
                        ? tenant.Name.Substring(0, tenant.Name.LastIndexOf("@")) 
                        : tenant.Name;
                }

                // 添加默认租户
                tenants.Insert(0, new TenantConfiguration
                {
                    Id = Guid.Empty,
                    Name = ConnectionStrings.DefaultConnectionStringName,
                    NormalizedName = ConnectionStrings.DefaultConnectionStringName,
                    ConnectionStrings = new ConnectionStrings 
                    { 
                        { ConnectionStrings.DefaultConnectionStringName, dbConfig.Url } 
                    },
                    IsActive = true
                });

                options.Tenants = tenants.ToArray();
            });
        }

        private SequentialGuidType GetSequentialGuidType(DbType? dbType)
        {
            return dbType switch
            {
                DbType.MySql or DbType.PostgreSQL => SequentialGuidType.SequentialAsString,
                DbType.SqlServer => SequentialGuidType.SequentialAtEnd,
                DbType.Oracle => SequentialGuidType.SequentialAsBinary,
                _ => SequentialGuidType.SequentialAtEnd
            };
        }

        public override async Task OnPreApplicationInitializationAsync(ApplicationInitializationContext context)
        {
            var serviceProvider = context.ServiceProvider;
            var options = serviceProvider.GetRequiredService<IOptions<DbConnOptions>>().Value;
            var logger = serviceProvider.GetRequiredService<ILogger<EABPFrameworkSqlSugarCoreModule>>();

            // 记录配置信息
            LogConfiguration(logger, options);

            // 初始化数据库
            if (options.EnabledCodeFirst)
            {
                await InitializeDatabase(serviceProvider, options, logger);
            }

            // 初始化种子数据
            if (options.EnabledDbSeed)
            {
                await InitializeSeedData(serviceProvider);
            }
        }

        private void LogConfiguration(ILogger logger, DbConnOptions options)
        {
            var logMessage = new StringBuilder()
                .AppendLine()
                .AppendLine("==========EABP-SQL配置:==========")
                .AppendLine($"数据库连接字符串：{options.Url}")
                .AppendLine($"数据库类型：{options.DbType}")
                .AppendLine($"是否开启种子数据：{options.EnabledDbSeed}")
                .AppendLine($"是否开启CodeFirst：{options.EnabledCodeFirst}")
                .AppendLine($"是否开启Saas多租户：{options.EnabledSaasMultiTenancy}")
                .AppendLine($"是否开启实体变更事件：{options.EnableEntityChangeEvents}")
                .AppendLine("===============================")
                .ToString();

            logger.LogInformation(logMessage);
        }

        private async Task InitializeDatabase(
            IServiceProvider serviceProvider,
            DbConnOptions options,
            ILogger<EABPFrameworkSqlSugarCoreModule> logger)
        {
            var moduleContainer = serviceProvider.GetRequiredService<IModuleContainer>();
            var db = serviceProvider.GetRequiredService<ISqlSugarDbContext>().SqlSugarClient;

            // 获取需要创建表的实体类型
            var entityTypes = moduleContainer.Modules
                .SelectMany(m => m.Assembly.GetTypes())
                .Where(t => t.GetCustomAttribute<IgnoreCodeFirstAttribute>() == null
                    && t.GetCustomAttribute<SugarTable>() != null
                    && t.GetCustomAttribute<SplitTableAttribute>() == null)
                .ToList();

            await ExecuteWithSqliteRetryAsync(options, logger, async () =>
            {
                // 创建数据库
                db.DbMaintenance.CreateDatabase();

                if (entityTypes.Any())
                {
                    db.CopyNew().CodeFirst.InitTables(entityTypes.ToArray());
                }

                await Task.CompletedTask;
            });
        }

        private static async Task ExecuteWithSqliteRetryAsync(
            DbConnOptions options,
            ILogger logger,
            Func<Task> operation)
        {
            var isSqlite = (options.DbType ?? DbType.Sqlite) == DbType.Sqlite;
            var retryCount = Math.Max(0, options.DbSeedSqliteRetryCount);
            var retryDelay = Math.Max(100, options.DbSeedSqliteRetryDelayMs);

            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    await operation();
                    return;
                }
                catch (Exception ex) when (isSqlite && attempt < retryCount && IsSqliteLockException(ex))
                {
                    var delay = retryDelay * (attempt + 1);
                    logger.LogWarning(ex, "SQLite code-first initialization locked, retry {Attempt}/{MaxRetries} after {Delay}ms.", attempt + 1, retryCount, delay);
                    await Task.Delay(delay);
                }
            }
        }

        private static bool IsSqliteLockException(Exception ex)
        {
            var message = ex.ToString();
            return message.Contains("database is locked", StringComparison.OrdinalIgnoreCase) ||
                   message.Contains("database table is locked", StringComparison.OrdinalIgnoreCase);
        }

        private async Task InitializeSeedData(IServiceProvider serviceProvider)
        {
            var dataSeedOptions = serviceProvider.GetRequiredService<IOptions<AbpDataSeedOptions>>().Value;
            var contributors = dataSeedOptions.Contributors
                .Distinct()
                .Select(type => serviceProvider.GetRequiredService(type))
                .OfType<IDataSeedContributor>()
                .ToList();
            var contributorExecutor = serviceProvider.GetRequiredService<IDbSeedContributorExecutor>();
            await contributorExecutor.ExecuteAsync(contributors, new DataSeedContext());
        }
    }
}
