using System.Collections.Concurrent;
using System.Threading;
using Medallion.Threading;

namespace E.ABP.Framework.Rbac.Domain.DistributedLocking;

/// <summary>
/// Local-process fallback lock provider used when Redis distributed lock is disabled.
/// </summary>
public sealed class InMemoryDistributedLockProvider : IDistributedLockProvider
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _semaphores = new();

    public IDistributedLock CreateLock(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new InMemoryDistributedLock(name, _semaphores);
    }

    private sealed class InMemoryDistributedLock : IDistributedLock
    {
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _semaphores;

        public InMemoryDistributedLock(string name, ConcurrentDictionary<string, SemaphoreSlim> semaphores)
        {
            Name = name;
            _semaphores = semaphores;
        }

        public string Name { get; }

        public IDistributedSynchronizationHandle? TryAcquire(TimeSpan timeout = default, CancellationToken cancellationToken = default)
        {
            var semaphore = GetSemaphore();
            var acquired = semaphore.Wait(timeout, cancellationToken);
            return acquired ? new InMemoryDistributedSynchronizationHandle(semaphore) : null;
        }

        public IDistributedSynchronizationHandle Acquire(TimeSpan? timeout = null, CancellationToken cancellationToken = default)
        {
            var semaphore = GetSemaphore();
            if (timeout is null)
            {
                semaphore.Wait(cancellationToken);
                return new InMemoryDistributedSynchronizationHandle(semaphore);
            }

            var acquired = semaphore.Wait(timeout.Value, cancellationToken);
            if (!acquired)
            {
                throw new TimeoutException($"Failed to acquire lock '{Name}' within timeout {timeout.Value}.");
            }

            return new InMemoryDistributedSynchronizationHandle(semaphore);
        }

        public async ValueTask<IDistributedSynchronizationHandle?> TryAcquireAsync(TimeSpan timeout = default, CancellationToken cancellationToken = default)
        {
            var semaphore = GetSemaphore();
            var acquired = await semaphore.WaitAsync(timeout, cancellationToken);
            return acquired ? new InMemoryDistributedSynchronizationHandle(semaphore) : null;
        }

        public async ValueTask<IDistributedSynchronizationHandle> AcquireAsync(TimeSpan? timeout = null, CancellationToken cancellationToken = default)
        {
            var semaphore = GetSemaphore();
            if (timeout is null)
            {
                await semaphore.WaitAsync(cancellationToken);
                return new InMemoryDistributedSynchronizationHandle(semaphore);
            }

            var acquired = await semaphore.WaitAsync(timeout.Value, cancellationToken);
            if (!acquired)
            {
                throw new TimeoutException($"Failed to acquire lock '{Name}' within timeout {timeout.Value}.");
            }

            return new InMemoryDistributedSynchronizationHandle(semaphore);
        }

        private SemaphoreSlim GetSemaphore()
        {
            return _semaphores.GetOrAdd(Name, _ => new SemaphoreSlim(1, 1));
        }
    }

    private sealed class InMemoryDistributedSynchronizationHandle : IDistributedSynchronizationHandle
    {
        private readonly SemaphoreSlim _semaphore;
        private int _released;

        public InMemoryDistributedSynchronizationHandle(SemaphoreSlim semaphore)
        {
            _semaphore = semaphore;
        }

        public CancellationToken HandleLostToken => CancellationToken.None;

        public ValueTask DisposeAsync()
        {
            Release();
            return ValueTask.CompletedTask;
        }

        public void Dispose()
        {
            Release();
        }

        private void Release()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0)
            {
                _semaphore.Release();
            }
        }
    }
}
