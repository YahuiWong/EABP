using System.Collections.Concurrent;
using E.ABP.Modules.PaymentManagement.Domain.Models;
using E.ABP.Modules.PaymentManagement.Domain.Repositories;
using E.ABP.Modules.PaymentManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.PaymentManagement.Application.Services;

public class InMemoryPaymentRequestStore : IPaymentRequestStore
{
    private readonly ConcurrentDictionary<Guid, PaymentRequest> _entities = new();

    public Task<IReadOnlyList<PaymentRequest>> GetListAsync(Guid? tenantId, Guid? userId, PaymentRequestStatus? status, string? keyword)
    {
        var query = _entities.Values.AsEnumerable();

        if (tenantId.HasValue)
        {
            query = query.Where(x => x.TenantId == tenantId.Value);
        }

        if (userId.HasValue)
        {
            query = query.Where(x => x.UserId == userId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var keywordValue = keyword.Trim();
            query = query.Where(x => x.OrderNo.Contains(keywordValue, StringComparison.OrdinalIgnoreCase)
                                     || x.PlanCode.Contains(keywordValue, StringComparison.OrdinalIgnoreCase)
                                     || x.Provider.Contains(keywordValue, StringComparison.OrdinalIgnoreCase));
        }

        var items = query.OrderByDescending(x => x.CreationTime).ToList();
        return Task.FromResult((IReadOnlyList<PaymentRequest>)items);
    }

    public Task<PaymentRequest?> FindByIdAsync(Guid id)
    {
        _entities.TryGetValue(id, out var entity);
        return Task.FromResult(entity);
    }

    public Task<PaymentRequest?> FindByOrderNoAsync(string orderNo)
    {
        var entity = _entities.Values.FirstOrDefault(x => x.OrderNo.Equals(orderNo, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(entity);
    }

    public Task<PaymentRequest?> FindByExternalTradeNoAsync(string provider, string externalTradeNo)
    {
        var entity = _entities.Values.FirstOrDefault(x =>
            x.Provider.Equals(provider, StringComparison.OrdinalIgnoreCase)
            && string.Equals(x.ExternalTradeNo, externalTradeNo, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(entity);
    }

    public Task UpsertAsync(PaymentRequest entity)
    {
        _entities[entity.Id] = entity;
        return Task.CompletedTask;
    }
}
