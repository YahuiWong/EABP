using System.Threading.Tasks;
using E.ABP.Modules.GdprManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.GdprManagement.Application.Contracts;

public interface IGdprService : IApplicationService
{
    /// <summary>
    /// Record a consent event for the current user.
    /// </summary>
    Task RecordConsentAsync(RecordConsentInput input);

    /// <summary>
    /// Get all consents for a specific user.
    /// </summary>
    Task<List<ConsentDto>> GetConsentsAsync(Guid userId);

    /// <summary>
    /// Submit a GDPR data request (Export Art.15 or Erasure Art.17).
    /// </summary>
    Task<DataRequestDto> SubmitDataRequestAsync(SubmitDataRequestInput input);

    /// <summary>
    /// Get the current status of a data request.
    /// </summary>
    Task<DataRequestDto> GetDataRequestStatusAsync(Guid requestId);

    /// <summary>
    /// Get export download info (storage key, filename) for a completed request.
    /// </summary>
    Task<GdprExportDownloadDto> GetExportDownloadInfoAsync(Guid requestId);

    /// <summary>
    /// Get all retention policies.
    /// </summary>
    Task<List<RetentionPolicyDto>> GetRetentionPoliciesAsync();

    /// <summary>
    /// Create or update a retention policy.
    /// </summary>
    Task ConfigureRetentionPolicyAsync(ConfigurePolicyInput input);

    /// <summary>
    /// Cancel and delete all pending/processing requests for a given user (used by E2E test cleanup).
    /// </summary>
    Task CancelUserRequestsAsync(Guid userId);
}
