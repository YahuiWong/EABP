using E.ABP.Modules.GdprManagement.Application.Contracts;
using E.ABP.Modules.GdprManagement.Application.Contracts.Dtos;
using E.ABP.Modules.GdprManagement.Domain.Entities;
using E.ABP.Modules.GdprManagement.Domain.Repositories;
using E.ABP.Modules.GdprManagement.Domain.Services;
using Microsoft.Extensions.Logging;

namespace E.ABP.Modules.GdprManagement.Application;

public class GdprService : GdprApplicationServiceBase, IGdprService
{
    private readonly IUserConsentRepository _consentRepo;
    private readonly IPersonalDataRequestRepository _requestRepo;
    private readonly IRetentionPolicyRepository _policyRepo;
    private readonly GdprExportService _exportService;
    private readonly GdprErasureService _erasureService;
    private readonly ILogger<GdprService> _logger;

    public GdprService(
        IUserConsentRepository consentRepo,
        IPersonalDataRequestRepository requestRepo,
        IRetentionPolicyRepository policyRepo,
        GdprExportService exportService,
        GdprErasureService erasureService,
        ILogger<GdprService> logger)
    {
        _consentRepo = consentRepo;
        _requestRepo = requestRepo;
        _policyRepo = policyRepo;
        _exportService = exportService;
        _erasureService = erasureService;
        _logger = logger;
    }

    public async Task RecordConsentAsync(RecordConsentInput input)
    {
        if (CurrentUser.Id == null)
            throw new UserFriendlyException("User not authenticated");

        var consent = UserConsentEntity.Create(
            Guid.NewGuid(),
            CurrentUser.Id.Value,
            input.Purpose,
            input.ConsentVersion,
            input.IpAddress);

        await _consentRepo.InsertAsync(consent);
    }

    public async Task<List<ConsentDto>> GetConsentsAsync(Guid userId)
    {
        var consents = await _consentRepo.GetListAsync(c => c.UserId == userId);
        return consents.Select(c => ObjectMapper.Map<UserConsentEntity, ConsentDto>(c)).ToList();
    }

    public async Task<DataRequestDto> SubmitDataRequestAsync(SubmitDataRequestInput input)
    {
        if (CurrentUser.Id == null)
            throw new UserFriendlyException("User not authenticated");

        var userId = CurrentUser.Id.Value;

        // Prevent duplicate pending/processing requests
        var activeRequest = await _requestRepo.GetActiveRequestByUserAsync(userId);
        if (activeRequest != null)
        {
            throw new UserFriendlyException($"A {activeRequest.RequestType} request is already in progress (ID: {activeRequest.Id})");
        }

        PersonalDataRequestEntity result;
        if (input.RequestType == DataRequestType.Export)
        {
            result = await _exportService.StartExportAsync(userId);
            _logger.LogInformation("Export request {RequestId} created for user {UserId}", result.Id, userId);
        }
        else
        {
            result = await _erasureService.StartErasureAsync(userId);
            _logger.LogInformation("Erasure request {RequestId} created for user {UserId}", result.Id, userId);
        }

        return ObjectMapper.Map<PersonalDataRequestEntity, DataRequestDto>(result);
    }

    public async Task<DataRequestDto> GetDataRequestStatusAsync(Guid requestId)
    {
        var request = await _requestRepo.GetByIdAsync(requestId);
        if (request == null)
            throw new UserFriendlyException($"Data request {requestId} not found");

        return ObjectMapper.Map<PersonalDataRequestEntity, DataRequestDto>(request);
    }

    public async Task<GdprExportDownloadDto> GetExportDownloadInfoAsync(Guid requestId)
    {
        var request = await _requestRepo.GetByIdAsync(requestId);
        if (request == null)
            throw new UserFriendlyException($"Data request {requestId} not found");

        if (request.Status != RequestStatus.Completed)
            throw new UserFriendlyException($"Export is not ready. Current status: {request.Status}");

        if (string.IsNullOrEmpty(request.ExportStorageKey))
            throw new UserFriendlyException("Export file is not available");

        return new GdprExportDownloadDto
        {
            RequestId = request.Id,
            StorageKey = request.ExportStorageKey,
            FileName = $"gdpr-export-{request.UserId:N}.json",
            ContentType = "application/json"
        };
    }

    public async Task<List<RetentionPolicyDto>> GetRetentionPoliciesAsync()
    {
        var policies = await _policyRepo.GetListAsync();
        return policies.Select(p => ObjectMapper.Map<DataRetentionPolicyEntity, RetentionPolicyDto>(p)).ToList();
    }

    public async Task ConfigureRetentionPolicyAsync(ConfigurePolicyInput input)
    {
        var existing = await _policyRepo.GetFirstAsync(p => p.CategoryName == input.CategoryName);
        if (existing != null)
        {
            existing.Update(input.RetentionDays, input.ActionOnExpiry);
            await _policyRepo.UpdateAsync(existing);
        }
        else
        {
            var policy = DataRetentionPolicyEntity.Create(
                Guid.NewGuid(),
                input.CategoryName,
                input.RetentionDays,
                input.ActionOnExpiry);
            await _policyRepo.InsertAsync(policy);
        }
    }

    public async Task CancelUserRequestsAsync(Guid userId)
    {
        var activeRequest = await _requestRepo.GetActiveRequestByUserAsync(userId);
        if (activeRequest != null)
        {
            activeRequest.Cancel("Cancelled by E2E test cleanup");
            await _requestRepo.UpdateAsync(activeRequest);
        }
    }
}
