using E.ABP.Modules.GdprManagement.Application.Contracts;
using E.ABP.Modules.GdprManagement.Application.Contracts.Dtos;
using E.ABP.Modules.GdprManagement.Domain.Entities;
using E.ABP.Modules.GdprManagement.Domain.Repositories;
using E.ABP.Modules.GdprManagement.Domain.Services;
using Microsoft.Extensions.Logging;

namespace E.ABP.Modules.GdprManagement.Application.Test.Services;

/// <summary>
/// Testable GdprService that accepts a fake CurrentUser for unit testing.
/// Uses manual DTO mapping to avoid ObjectMapper dependency in the test project.
/// </summary>
public class TestGdprService : IGdprService
{
    private readonly IUserConsentRepository _consentRepo;
    private readonly IPersonalDataRequestRepository _requestRepo;
    private readonly IRetentionPolicyRepository _policyRepo;
    private readonly GdprExportService _exportService;
    private readonly GdprErasureService _erasureService;
    private readonly ILogger<TestGdprService> _logger;

    public Guid? FakeUserId { get; set; } = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private Guid? CurrentUserId => FakeUserId;

    public TestGdprService(
        IUserConsentRepository consentRepo,
        IPersonalDataRequestRepository requestRepo,
        IRetentionPolicyRepository policyRepo,
        GdprExportService exportService,
        GdprErasureService erasureService,
        ILogger<TestGdprService> logger)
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
        if (CurrentUserId == null)
            throw new UserFriendlyException("User not authenticated");

        var consent = UserConsentEntity.Create(
            Guid.NewGuid(), CurrentUserId.Value,
            input.Purpose, input.ConsentVersion, input.IpAddress);
        await _consentRepo.InsertAsync(consent);
    }

    public async Task<List<ConsentDto>> GetConsentsAsync(Guid userId)
    {
        var consents = await _consentRepo.GetListAsync(c => c.UserId == userId);
        return consents.Select(MapToConsentDto).ToList();
    }

    public async Task<DataRequestDto> SubmitDataRequestAsync(SubmitDataRequestInput input)
    {
        if (CurrentUserId == null)
            throw new UserFriendlyException("User not authenticated");

        var userId = CurrentUserId.Value;
        var activeRequest = await _requestRepo.GetActiveRequestByUserAsync(userId);
        if (activeRequest != null)
        {
            throw new UserFriendlyException($"A {activeRequest.RequestType} request is already in progress (ID: {activeRequest.Id})");
        }

        PersonalDataRequestEntity result;
        if (input.RequestType == DataRequestType.Export)
        {
            result = await _exportService.StartExportAsync(userId);
        }
        else
        {
            result = await _erasureService.StartErasureAsync(userId);
        }

        return MapToDataRequestDto(result);
    }

    public async Task<DataRequestDto> GetDataRequestStatusAsync(Guid requestId)
    {
        var request = await _requestRepo.GetByIdAsync(requestId);
        if (request == null)
            throw new UserFriendlyException($"Data request {requestId} not found");

        return MapToDataRequestDto(request);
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
        return policies.Select(MapToPolicyDto).ToList();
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
                Guid.NewGuid(), input.CategoryName,
                input.RetentionDays, input.ActionOnExpiry);
            await _policyRepo.InsertAsync(policy);
        }
    }

    /// <summary>
    /// 与生产实现 <c>GdprService.CancelUserRequestsAsync</c> 保持一致：
    /// 取消该用户当前处于 pending/processing 的请求。测试替身必须跟随接口演进，
    /// 否则接口新增方法时本类会编译失败（CS0535）。
    /// </summary>
    public async Task CancelUserRequestsAsync(Guid userId)
    {
        var activeRequest = await _requestRepo.GetActiveRequestByUserAsync(userId);
        if (activeRequest != null)
        {
            activeRequest.Cancel("Cancelled by E2E test cleanup");
            await _requestRepo.UpdateAsync(activeRequest);
        }
    }

    private static ConsentDto MapToConsentDto(UserConsentEntity e) => new()
    {
        Id = e.Id,
        UserId = e.UserId,
        Purpose = e.Purpose,
        ConsentVersion = e.ConsentVersion,
        IpAddress = e.IpAddress,
        ConsentTime = e.ConsentTime,
        ExpirationTime = e.ExpirationTime
    };

    private static DataRequestDto MapToDataRequestDto(PersonalDataRequestEntity e) => new()
    {
        Id = e.Id,
        UserId = e.UserId,
        RequestType = e.RequestType,
        Status = e.Status,
        RequestedTime = e.RequestedTime,
        CompletedTime = e.CompletedTime,
        ErrorDetail = e.ErrorDetail
    };

    private static RetentionPolicyDto MapToPolicyDto(DataRetentionPolicyEntity e) => new()
    {
        Id = e.Id,
        CategoryName = e.CategoryName,
        RetentionDays = e.RetentionDays,
        ActionOnExpiry = e.ActionOnExpiry,
        IsActive = e.IsActive
    };
}
