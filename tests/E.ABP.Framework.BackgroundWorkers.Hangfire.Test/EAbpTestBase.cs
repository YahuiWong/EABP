using E.ABP.Framework.BackgroundWorkers.Hangfire;
using E.ABP.Framework.Cacheings.FreeRedis.Test;
using Hangfire;
using Hangfire.MemoryStorage;
using Hangfire.Redis.StackExchange;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using Volo.Abp.Testing;

namespace E.ABP.Framework.Core.Test;

public class EAbpTestBase  :AbpIntegratedTest<EABPFrameworkBackgroundWorkersHangfireTestModule>
{
protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
{
    options.UseAutofac();
}
}