using E.ABP.Modules.PaymentManagement.Domain.Models;

namespace E.ABP.Modules.PaymentManagement.Domain.Repositories;

public interface IPaymentPlanStore
{
    Task<IReadOnlyList<PaymentPlan>> GetListAsync(bool? isEnabled);

    Task<PaymentPlan?> FindByIdAsync(Guid id);

    Task<PaymentPlan?> FindByCodeAsync(string code);

    Task UpsertAsync(PaymentPlan entity);

    Task DeleteAsync(Guid id);
}
