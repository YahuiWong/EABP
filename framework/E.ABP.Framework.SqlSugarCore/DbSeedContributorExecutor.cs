using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlSugar;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.SqlSugarCore;

public interface IDbSeedContributorExecutor
{
    Task ExecuteAsync(IEnumerable<IDataSeedContributor> contributors, DataSeedContext context, CancellationToken cancellationToken = default);
}

public class DbSeedContributorExecutor : IDbSeedContributorExecutor, ITransientDependency
{
    private const int MinimumRetryDelayMs = 50;
    private static readonly SemaphoreSlim SeedExecutionLock = new(1, 1);

    private readonly DbConnOptions _dbConnOptions;
    private readonly ILogger<DbSeedContributorExecutor> _logger;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public DbSeedContributorExecutor(
        IOptions<DbConnOptions> dbConnOptions,
        ILogger<DbSeedContributorExecutor> logger,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _dbConnOptions = dbConnOptions.Value;
        _logger = logger;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public async Task ExecuteAsync(IEnumerable<IDataSeedContributor> contributors, DataSeedContext context, CancellationToken cancellationToken = default)
    {
        var contributorList = contributors.Where(x => x is not null).ToList();
        if (contributorList.Count == 0)
        {
            _logger.LogInformation("未找到可执行的种子贡献者，跳过种子初始化。");
            return;
        }

        await SeedExecutionLock.WaitAsync(cancellationToken);
        try
        {
            _logger.LogInformation("开始顺序执行种子贡献者，共 {Count} 个。", contributorList.Count);
            for (var index = 0; index < contributorList.Count; index++)
            {
                await ExecuteWithRetryAsync(contributorList[index], index + 1, contributorList.Count, context, cancellationToken);
            }
        }
        finally
        {
            SeedExecutionLock.Release();
        }
    }

    private async Task ExecuteWithRetryAsync(
        IDataSeedContributor contributor,
        int index,
        int total,
        DataSeedContext context,
        CancellationToken cancellationToken)
    {
        var maxAttempts = GetMaxAttempts();
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var stopWatch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                _logger.LogInformation("执行种子贡献者 {Index}/{Total}: {Contributor}（第 {Attempt}/{MaxAttempts} 次）。",
                    index,
                    total,
                    contributor.GetType().FullName,
                    attempt,
                    maxAttempts);

                using var uow = _unitOfWorkManager.Begin();
                await contributor.SeedAsync(context);
                await uow.CompleteAsync();

                _logger.LogInformation("种子贡献者 {Contributor} 执行完成，耗时 {Elapsed}ms。",
                    contributor.GetType().FullName,
                    stopWatch.ElapsedMilliseconds);
                return;
            }
            catch (Exception ex) when (ShouldRetryForSqliteLock(ex, attempt, maxAttempts))
            {
                var delay = GetRetryDelay(attempt);
                _logger.LogWarning(ex,
                    "种子贡献者 {Contributor} 命中 SQLite 锁，{Delay}ms 后重试（{Attempt}/{MaxAttempts}）。",
                    contributor.GetType().FullName,
                    delay,
                    attempt,
                    maxAttempts);

                await Task.Delay(delay, cancellationToken);
            }
        }
    }

    private bool ShouldRetryForSqliteLock(Exception exception, int attempt, int maxAttempts)
    {
        if (_dbConnOptions.DbType != DbType.Sqlite || attempt >= maxAttempts)
        {
            return false;
        }

        var text = exception.ToString();
        return text.Contains("database is locked", StringComparison.OrdinalIgnoreCase)
               || text.Contains("SQLITE_BUSY", StringComparison.OrdinalIgnoreCase)
               || text.Contains("database table is locked", StringComparison.OrdinalIgnoreCase);
    }

    private int GetMaxAttempts()
    {
        if (_dbConnOptions.DbType != DbType.Sqlite)
        {
            return 1;
        }

        var retries = Math.Max(0, _dbConnOptions.DbSeedSqliteRetryCount);
        return retries + 1;
    }

    private int GetRetryDelay(int attempt)
    {
        var baseDelay = Math.Max(MinimumRetryDelayMs, _dbConnOptions.DbSeedSqliteRetryDelayMs);
        return baseDelay * attempt;
    }
}
