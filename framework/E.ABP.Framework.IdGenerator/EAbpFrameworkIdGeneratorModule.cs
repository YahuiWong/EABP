using E.ABP.Framework.IdGenerator.Snowflake;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Modularity;

namespace E.ABP.Framework.IdGenerator;

public class EAbpFrameworkIdGeneratorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var snowflakeIdOptions = new SnowflakeIdOptions();
        context.Services.ExecutePreConfiguredActions(snowflakeIdOptions);

        context.Services.TryAddSingleton<IDistributedIdGenerator>(SnowflakeIdGenerator.Create(snowflakeIdOptions));
    }
}
