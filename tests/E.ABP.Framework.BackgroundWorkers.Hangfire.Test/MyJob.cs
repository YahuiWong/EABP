using System;
using System.Collections.Generic;
using Volo.Abp.BackgroundWorkers.Hangfire;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Local;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Threading;

namespace Volo.Abp.BackgroundJobs;

public class MyJob  :HangfireBackgroundWorkerBase
{
private readonly ILocalEventBus _localEventBus;

public MyJob(ILocalEventBus localEventBus)
{
    _localEventBus = localEventBus;
    RecurringJobId = "访问日志写入缓存";
    //每分钟执行一次，将本地缓存转入redis，防止丢数据
    CronExpression = "0 * * * * ?";
    //
    // JobDetail = JobBuilder.Create<AccessLogCacheJob>().WithIdentity(nameof(AccessLogCacheJob))
    //     .Build();

    //每10秒执行一次，将本地缓存转入redis，防止丢数据
    // Trigger = TriggerBuilder.Create().WithIdentity(nameof(AccessLogCacheJob))
    //     .WithSimpleSchedule((schedule) => { schedule.WithInterval(TimeSpan.FromSeconds(10)).RepeatForever();; })
    //     .Build();
}
    
public override  Task DoWorkAsync(CancellationToken cancellationToken = new CancellationToken())
{
    Console.WriteLine("DoWorkAsync");
    return Task.CompletedTask;
}
}
