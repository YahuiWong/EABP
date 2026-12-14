using E.ABP.Framework.Rbac.Test;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.SqlSugarCore.Test;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Volo.Abp.Domain.Repositories;

namespace E.ABP.Framework.SqlSugarCore.Test.Tests;

public class SoftDeleteRepositoryBehaviorTests : EABPFrameworkRbacTestBase
{
    private readonly ISqlSugarRepository<SysUserAggregateRoot> _repository;

    public SoftDeleteRepositoryBehaviorTests()
    {
        _repository = ServiceProvider.GetRequiredService<ISqlSugarRepository<SysUserAggregateRoot>>();
    }

    [Fact]
    public async Task DeleteAsync_With_Predicate_Should_SoftDelete_Entity()
    {
        var username = $"soft-delete-{Guid.NewGuid():N}";
        await _repository.InsertAsync(CreateUser(username));

        var deleted = await _repository.DeleteAsync(x => x.Username == username);
        deleted.ShouldBeTrue();

        var rows = await (await _repository.AsQueryable()).Where(x => x.Username == username).ToListAsync();
        rows.Count.ShouldBe(1);
        rows[0].IsDeleted.ShouldBeTrue();
    }

    [Fact]
    public async Task DeleteDirectAsync_Should_HardDelete_Entity()
    {
        var username = $"hard-delete-{Guid.NewGuid():N}";
        await _repository.InsertAsync(CreateUser(username));

        await ((IRepository<SysUserAggregateRoot>)_repository)
            .DeleteDirectAsync(x => x.Username == username);

        var rows = await (await _repository.AsQueryable()).Where(x => x.Username == username).ToListAsync();
        rows.Count.ShouldBe(0);
    }

    private static SysUserAggregateRoot CreateUser(string username)
    {
        return new SysUserAggregateRoot
        {
            Username = username,
            Name = "SqlSugar Test User",
            Nick = "tester",
            Email = $"{username}@example.com"
        };
    }
}

