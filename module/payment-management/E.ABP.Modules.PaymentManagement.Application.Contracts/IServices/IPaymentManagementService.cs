using E.ABP.Modules.PaymentManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.PaymentManagement.Application.Contracts.IServices;

public interface IPaymentManagementService : IApplicationService, IRemoteService
{
    Task<IReadOnlyList<PaymentPlanDto>> GetPlansAsync(bool? isEnabled = null);

    Task<PaymentPlanDto> UpsertPlanAsync(UpsertPaymentPlanInput input);

    Task<bool> DeletePlanAsync(Guid id);

    Task<PaymentRequestDto> CreateRequestAsync(CreatePaymentRequestInput input);

    Task<IReadOnlyList<PaymentRequestDto>> GetRequestsAsync(PaymentRequestQueryInput input);

    Task<PaymentRequestDto?> GetRequestAsync(Guid id);

    Task<PaymentRequestDto> MarkAsPaidAsync(ChangePaymentRequestStatusInput input);

    Task<PaymentRequestDto> MarkAsFailedAsync(ChangePaymentRequestStatusInput input);

    Task<PaymentRequestDto> CancelRequestAsync(Guid paymentRequestId);

    Task<PaymentWebhookLogDto> HandleWebhookAsync(HandlePaymentWebhookInput input);

    Task<IReadOnlyList<PaymentWebhookLogDto>> GetWebhookLogsAsync(string? provider = null);
}
