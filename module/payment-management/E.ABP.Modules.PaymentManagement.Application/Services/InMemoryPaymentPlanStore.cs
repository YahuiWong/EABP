using System.Collections.Concurrent;
using E.ABP.Modules.PaymentManagement.Domain.Models;
using E.ABP.Modules.PaymentManagement.Domain.Repositories;

namespace E.ABP.Modules.PaymentManagement.Application.Services;

public class InMemoryPaymentPlanStore : IPaymentPlanStore
{
    private readonly ConcurrentDictionary<Guid, PaymentPlan> _entities = new();

    public Task<IReadOnlyList<PaymentPlan>> GetListAsync(bool? isEnabled)
    {
        IEnumerable<PaymentPlan> query = _entities.Values;
        if (isEnabled.HasValue)
        {
            query = query.Where(x => x.IsEnabled == isEnabled.Value);
        }

        var items = query.OrderBy(x => x.Code).ToList();
        return Task.FromResult((IReadOnlyList<PaymentPlan>)items);
    }

    public Task<PaymentPlan?> FindByIdAsync(Guid id)
    {
        _entities.TryGetValue(id, out var entity);
        return Task.FromResult(entity);
    }

    public Task<PaymentPlan?> FindByCodeAsync(string code)
    {
        var entity = _entities.Values.FirstOrDefault(x => x.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(entity);
    }

    public Task UpsertAsync(PaymentPlan entity)
    {
        _entities[entity.Id] = entity;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id)
    {
        _entities.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}
