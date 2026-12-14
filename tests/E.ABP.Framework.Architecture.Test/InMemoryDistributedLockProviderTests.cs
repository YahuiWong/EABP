using E.ABP.Framework.Rbac.Domain.DistributedLocking;
using Shouldly;

namespace E.ABP.Framework.Architecture.Test;

public class InMemoryDistributedLockProviderTests
{
    [Fact]
    public void TryAcquire_Should_Return_Null_When_Lock_Is_Already_Held()
    {
        var provider = new InMemoryDistributedLockProvider();
        var @lock = provider.CreateLock("rbac-test-lock");

        using var handle = @lock.Acquire(TimeSpan.FromSeconds(1));
        var second = @lock.TryAcquire(TimeSpan.Zero);

        second.ShouldBeNull();
    }

    [Fact]
    public async Task AcquireAsync_Should_Be_Acquirable_Again_After_Dispose()
    {
        var provider = new InMemoryDistributedLockProvider();
        var @lock = provider.CreateLock("rbac-test-lock-dispose");

        await using (await @lock.AcquireAsync(TimeSpan.FromSeconds(1)))
        {
            // keep lock
        }

        using var second = @lock.Acquire(TimeSpan.FromSeconds(1));
        second.ShouldNotBeNull();
    }
}
