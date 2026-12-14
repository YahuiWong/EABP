using E.ABP.Modules.SaasManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.SaasManagement.Application.Contracts.IServices;

public interface ISaasManagementService : IApplicationService, IRemoteService
{
    Task<IReadOnlyList<SaasPlanDto>> GetPlansAsync();

    Task<SaasPlanDto> UpsertPlanAsync(UpsertSaasPlanInput input);

    Task<bool> DeletePlanAsync(string code);

    Task<IReadOnlyList<TenantSubscriptionDto>> GetSubscriptionsAsync(SaasQueryInput input);

    Task<TenantSubscriptionDto> UpsertSubscriptionAsync(UpsertTenantSubscriptionInput input);

    Task<TenantSubscriptionDto> ChangeSubscriptionStatusAsync(ChangeSubscriptionStatusInput input);

    Task<TenantUsageDto> ReportUsageAsync(ReportTenantUsageInput input);

    Task<SaasQuotaStatusDto> GetQuotaStatusAsync(Guid tenantId);

    Task<IReadOnlyList<SaasBillingRecordDto>> GetBillingRecordsAsync(SaasQueryInput input);
}
