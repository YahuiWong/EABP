using System.Collections.Concurrent;
using E.ABP.Modules.PaymentManagement.Domain.Models;
using E.ABP.Modules.PaymentManagement.Domain.Repositories;

namespace E.ABP.Modules.PaymentManagement.Application.Services;

public class InMemoryPaymentWebhookLogStore : IPaymentWebhookLogStore
{
    private readonly ConcurrentDictionary<Guid, PaymentWebhookLog> _entities = new();

    public Task<IReadOnlyList<PaymentWebhookLog>> GetListAsync(string? provider)
    {
        var query = _entities.Values.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(provider))
        {
            query = query.Where(x => x.Provider.Equals(provider.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        var items = query.OrderByDescending(x => x.CreationTime).ToList();
        return Task.FromResult((IReadOnlyList<PaymentWebhookLog>)items);
    }

    public Task<PaymentWebhookLog?> FindByProviderEventTradeNoAsync(string provider, string eventName, string? externalTradeNo)
    {
        var entity = _entities.Values.FirstOrDefault(x =>
            x.Provider.Equals(provider, StringComparison.OrdinalIgnoreCase)
            && x.EventName.Equals(eventName, StringComparison.OrdinalIgnoreCase)
            && string.Equals(x.ExternalTradeNo ?? string.Empty, externalTradeNo ?? string.Empty, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(entity);
    }

    public Task AddAsync(PaymentWebhookLog entity)
    {
        _entities[entity.Id] = entity;
        return Task.CompletedTask;
    }
}
