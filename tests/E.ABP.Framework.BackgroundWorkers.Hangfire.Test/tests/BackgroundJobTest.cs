
using E.ABP.Framework.Core.Test;
using Shouldly;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BackgroundWorkers.Hangfire;



public class BackgroundJobTest:EAbpTestBase
{
    private readonly IBackgroundJobManager _backgroundJobManager;
    private readonly IBackgroundJobStore _backgroundJobStore;

    public BackgroundJobTest()
    {
        _backgroundJobManager = GetRequiredService<IBackgroundJobManager>();
        _backgroundJobStore = GetRequiredService<IBackgroundJobStore>();
    }

    [Fact]
    public async Task  TestSimpleSetGet()
    {
        var jobIdAsString = await _backgroundJobManager.EnqueueAsync(new MyJobArgs("42"));
        jobIdAsString.ShouldNotBe(default);
        (await _backgroundJobStore.FindAsync(Guid.Parse(jobIdAsString))).ShouldNotBeNull();

         //Act
         // await _backgroundJobExecuter.ExecuteAsync(
         //     new JobExecutionContext(
         //         ServiceProvider,
         //         typeof(MyJob),
         //         new MyJobArgs("42")
         //     )
         // );

    }
}