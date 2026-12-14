using E.ABP.Framework.SqlSugarCore.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SqlSugar;
using Volo.Abp.Data;
using Volo.Abp.Uow;

namespace E.ABP.Framework.SqlSugarCore.Test.Tests;

public class DbSeedContributorExecutorTests
{
    [Fact]
    public async Task Should_Execute_Contributors_In_Registration_Order()
    {
        var executionOrder = new List<string>();
        var sut = CreateSut(new DbConnOptions { DbType = DbType.Sqlite });

        var contributors = new IDataSeedContributor[]
        {
            new DelegateSeedContributor(() =>
            {
                executionOrder.Add("A");
                return Task.CompletedTask;
            }),
            new DelegateSeedContributor(() =>
            {
                executionOrder.Add("B");
                return Task.CompletedTask;
            }),
            new DelegateSeedContributor(() =>
            {
                executionOrder.Add("C");
                return Task.CompletedTask;
            })
        };

        await sut.Executor.ExecuteAsync(contributors, new DataSeedContext());

        executionOrder.ShouldBe(["A", "B", "C"]);
        sut.UnitOfWorkManager.Received(3).Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>());
    }

    [Fact]
    public async Task Should_Retry_When_Sqlite_Lock_Occurs()
    {
        var attempt = 0;
        var sut = CreateSut(new DbConnOptions
        {
            DbType = DbType.Sqlite,
            DbSeedSqliteRetryCount = 3,
            DbSeedSqliteRetryDelayMs = 1
        });

        var contributor = new DelegateSeedContributor(() =>
        {
            attempt++;
            if (attempt < 3)
            {
                throw new InvalidOperationException("SQLite Error 5: 'database is locked'.");
            }

            return Task.CompletedTask;
        });

        await sut.Executor.ExecuteAsync([contributor], new DataSeedContext());

        attempt.ShouldBe(3);
        sut.UnitOfWorkManager.Received(3).Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>());
    }

    [Fact]
    public async Task Should_Not_Retry_For_Non_Sqlite_Database()
    {
        var attempt = 0;
        var sut = CreateSut(new DbConnOptions
        {
            DbType = DbType.MySql,
            DbSeedSqliteRetryCount = 5,
            DbSeedSqliteRetryDelayMs = 1
        });

        var contributor = new DelegateSeedContributor(() =>
        {
            attempt++;
            throw new InvalidOperationException("database is locked");
        });

        await Should.ThrowAsync<InvalidOperationException>(async () =>
            await sut.Executor.ExecuteAsync([contributor], new DataSeedContext()));

        attempt.ShouldBe(1);
        sut.UnitOfWorkManager.Received(1).Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>());
    }

    private static (DbSeedContributorExecutor Executor, IUnitOfWorkManager UnitOfWorkManager) CreateSut(DbConnOptions options)
    {
        var unitOfWorkManager = Substitute.For<IUnitOfWorkManager>();
        unitOfWorkManager.Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>()).Returns(_ =>
        {
            var uow = Substitute.For<IUnitOfWork>();
            uow.CompleteAsync().Returns(Task.CompletedTask);
            return uow;
        });

        var logger = Substitute.For<ILogger<DbSeedContributorExecutor>>();
        var executor = new DbSeedContributorExecutor(
            Options.Create(options),
            logger,
            unitOfWorkManager);

        return (executor, unitOfWorkManager);
    }

    private sealed class DelegateSeedContributor : IDataSeedContributor
    {
        private readonly Func<Task> _seedAction;

        public DelegateSeedContributor(Func<Task> seedAction)
        {
            _seedAction = seedAction;
        }

        public Task SeedAsync(DataSeedContext context)
        {
            return _seedAction();
        }
    }
}
