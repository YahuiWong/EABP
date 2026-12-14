using E.ABP.Modules.GdprManagement.Application.Contracts;
using E.ABP.Modules.GdprManagement.Application.Contracts.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace E.ABP.Modules.GdprManagement.Web;

/// <summary>
/// GDPR module API controller — provides REST endpoints for consent, data requests, and retention policies.
/// </summary>
[ApiController]
[Route("api/gdpr")]
[Authorize]
public class GdprController : AbpControllerBase
{
    private readonly IGdprService _gdprService;

    public GdprController(IGdprService gdprService)
    {
        _gdprService = gdprService;
    }

    /// <summary>Record a consent event for the current user.</summary>
    [HttpPost("consent")]
    public async Task RecordConsentAsync([FromBody] RecordConsentInput input)
        => await _gdprService.RecordConsentAsync(input);

    /// <summary>Get all consents for a specific user.</summary>
    [HttpGet("consents")]
    public async Task<List<ConsentDto>> GetConsentsAsync([FromQuery] Guid userId)
        => await _gdprService.GetConsentsAsync(userId);

    /// <summary>Submit a GDPR data request (Export Art.15 or Erasure Art.17).</summary>
    [HttpPost("requests")]
    public async Task<DataRequestDto> SubmitDataRequestAsync([FromBody] SubmitDataRequestInput input)
        => await _gdprService.SubmitDataRequestAsync(input);

    /// <summary>Get the current status of a data request.</summary>
    [HttpGet("requests/{requestId}")]
    public async Task<DataRequestDto> GetDataRequestStatusAsync(Guid requestId)
        => await _gdprService.GetDataRequestStatusAsync(requestId);

    /// <summary>Get export download info for a completed request.</summary>
    [HttpGet("requests/{requestId}/download-info")]
    public async Task<GdprExportDownloadDto> GetExportDownloadInfoAsync(Guid requestId)
        => await _gdprService.GetExportDownloadInfoAsync(requestId);

    /// <summary>Download the exported personal data file (v1: inline base64).</summary>
    [HttpGet("requests/{requestId}/download")]
    public async Task<IActionResult> DownloadExportAsync(Guid requestId)
    {
        var downloadInfo = await _gdprService.GetExportDownloadInfoAsync(requestId);

        if (downloadInfo.StorageKey.StartsWith("inline:", StringComparison.OrdinalIgnoreCase))
        {
            var base64Content = downloadInfo.StorageKey["inline:".Length..];
            var jsonBytes = Convert.FromBase64String(base64Content);
            return File(jsonBytes, "application/json", downloadInfo.FileName);
        }

        if (downloadInfo.StorageKey.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            var filePath = downloadInfo.StorageKey["file:".Length..];
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound("Export file not found");
            }

            var jsonBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return File(jsonBytes, "application/json", downloadInfo.FileName);
        }

        // TODO: Stream from MinIO/S3 for v2
        return NotFound("Export storage not available");
    }

    /// <summary>Get all retention policies.</summary>
    [HttpGet("retention-policies")]
    public async Task<List<RetentionPolicyDto>> GetRetentionPoliciesAsync()
        => await _gdprService.GetRetentionPoliciesAsync();

    /// <summary>Create or update a retention policy.</summary>
    [HttpPost("retention-policies")]
    public async Task ConfigureRetentionPolicyAsync([FromBody] ConfigurePolicyInput input)
        => await _gdprService.ConfigureRetentionPolicyAsync(input);

    /// <summary>Cancel all pending/processing requests for a user (E2E cleanup).</summary>
    [HttpPost("cleanup-stale-requests")]
    public async Task CancelStaleRequestsAsync([FromBody] Guid userId)
        => await _gdprService.CancelUserRequestsAsync(userId);
}
