using E.ABP.Modules.PaymentManagement.Domain.Models;
using E.ABP.Modules.PaymentManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.PaymentManagement.Domain.Repositories;

public interface IPaymentRequestStore
{
    Task<IReadOnlyList<PaymentRequest>> GetListAsync(Guid? tenantId, Guid? userId, PaymentRequestStatus? status, string? keyword);

    Task<PaymentRequest?> FindByIdAsync(Guid id);

    Task<PaymentRequest?> FindByOrderNoAsync(string orderNo);

    Task<PaymentRequest?> FindByExternalTradeNoAsync(string provider, string externalTradeNo);

    Task UpsertAsync(PaymentRequest entity);
}
