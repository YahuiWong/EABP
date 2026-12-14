using E.ABP.Modules.PaymentManagement.Domain.Models;

namespace E.ABP.Modules.PaymentManagement.Domain.Repositories;

public interface IPaymentWebhookLogStore
{
    Task<IReadOnlyList<PaymentWebhookLog>> GetListAsync(string? provider);

    Task<PaymentWebhookLog?> FindByProviderEventTradeNoAsync(string provider, string eventName, string? externalTradeNo);

    Task AddAsync(PaymentWebhookLog entity);
}
