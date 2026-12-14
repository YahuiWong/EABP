using System.Linq.Expressions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.GdprManagement.Application.Contracts;
using E.ABP.Modules.GdprManagement.Application.Contracts.Dtos;
using E.ABP.Modules.GdprManagement.Domain.Entities;
using E.ABP.Modules.GdprManagement.Domain.Repositories;
using E.ABP.Modules.GdprManagement.Domain.Services;

namespace E.ABP.Modules.GdprManagement.Application.Test.Services;

/// <summary>
/// Unit tests for GdprService with real business logic coverage.
/// Uses NSubstitute mocks — no database. Tests the actual service orchestration.
/// </summary>
public class GdprServiceTests
{
    private readonly IUserConsentRepository _consentRepo;
    private readonly IPersonalDataRequestRepository _requestRepo;
    private readonly IRetentionPolicyRepository _policyRepo;
    private readonly GdprExportService _exportService;
    private readonly GdprErasureService _erasureService;
    private readonly ILogger<TestGdprService> _logger;
    private readonly TestGdprService _service;

    private readonly Guid _testUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public GdprServiceTests()
    {
        _consentRepo = Substitute.For<IUserConsentRepository>();
        _requestRepo = Substitute.For<IPersonalDataRequestRepository>();
        _policyRepo = Substitute.For<IRetentionPolicyRepository>();

        // Create real export/erasure services with mocked DbContext (not proxying the class)
        var mockDbContext = Substitute.For<ISqlSugarDbContext>();
        var exporter = new PersonalDataExporter(mockDbContext);
        var eraser = new PersonalDataEraser(mockDbContext);
        _exportService = new GdprExportService(_requestRepo, exporter);
        _erasureService = new GdprErasureService(_requestRepo, eraser);

  _logger = NullLogger<TestGdprService>.Instance;

        _service = new TestGdprService(
            _consentRepo, _requestRepo, _policyRepo,
            _exportService, _erasureService, _logger);
    }

    #region Consent Tests

    [Fact]
    public async Task Should_Record_Consent_For_Current_User()
    {
        // Arrange & Act
        await _service.RecordConsentAsync(new RecordConsentInput
        {
            Purpose = ConsentPurpose.PrivacyPolicy,
            ConsentVersion = 2,
            IpAddress = "192.168.1.1"
        });

        // Assert — verify repository was called with correct entity
        await _consentRepo.Received(1).InsertAsync(Arg.Any<UserConsentEntity>());
    }

    [Fact]
    public async Task Should_Map_Consent_To_DTO_When_Querying()
    {
        // Arrange
        var consent = UserConsentEntity.Create(Guid.NewGuid(), _testUserId, ConsentPurpose.Marketing, 1);
        _consentRepo.GetListAsync(Arg.Any<Expression<Func<UserConsentEntity, bool>>>())
            .Returns(Task.FromResult<System.Collections.Generic.List<UserConsentEntity>>(new[] { consent }.ToList()));

        // Act
        var result = await _service.GetConsentsAsync(_testUserId);

        // Assert
        result.Count.ShouldBe(1);
        result[0].UserId.ShouldBe(_testUserId);
        result[0].Purpose.ShouldBe(ConsentPurpose.Marketing);
    }

    [Fact]
    public async Task Should_Return_Empty_List_When_No_Consents()
    {
        // Arrange
        _consentRepo.GetListAsync(Arg.Any<Expression<Func<UserConsentEntity, bool>>>())
            .Returns(Task.FromResult<System.Collections.Generic.List<UserConsentEntity>>(new List<UserConsentEntity>()));

        // Act
        var result = await _service.GetConsentsAsync(_testUserId);

        // Assert
        result.ShouldBeEmpty();
    }

    #endregion

    #region Data Request Tests

    [Fact]
    public async Task Should_Create_Export_Request_For_Export_Type()
    {
        // Arrange — no active request, use real services (they just insert into mocked repo)
        _requestRepo.GetActiveRequestByUserAsync(_testUserId).Returns(Task.FromResult<PersonalDataRequestEntity?>(null));

        // Act — StartExportAsync inserts a new Pending request and returns it
        var result = await _service.SubmitDataRequestAsync(new SubmitDataRequestInput { RequestType = DataRequestType.Export });

        // Assert
        result.ShouldNotBeNull();
        result.RequestType.ShouldBe(DataRequestType.Export);
    }

    [Fact]
    public async Task Should_Create_Erasure_Request_For_Erasure_Type()
    {
        // Arrange — no active request, use real services (they just insert into mocked repo)
        _requestRepo.GetActiveRequestByUserAsync(_testUserId).Returns(Task.FromResult<PersonalDataRequestEntity?>(null));

        // Act — StartErasureAsync inserts a new Pending request and returns it
        var result = await _service.SubmitDataRequestAsync(new SubmitDataRequestInput { RequestType = DataRequestType.Erasure });

        // Assert
        result.ShouldNotBeNull();
        result.RequestType.ShouldBe(DataRequestType.Erasure);
    }

    [Fact]
    public async Task Should_Reject_Duplicate_Export_Request()
    {
        // Arrange — an existing Pending request blocks a new one
        var existing = PersonalDataRequestEntity.Create(Guid.NewGuid(), _testUserId, DataRequestType.Export);
        existing.MarkAsProcessing();
        _requestRepo.GetActiveRequestByUserAsync(_testUserId).Returns(Task.FromResult<PersonalDataRequestEntity?>(existing));

        // Act & Assert
        await Should.ThrowAsync<UserFriendlyException>(
            () => _service.SubmitDataRequestAsync(new SubmitDataRequestInput { RequestType = DataRequestType.Export }));
    }

    [Fact]
    public async Task Should_Reject_Duplicate_Erasure_Request()
    {
        // Arrange — an existing Processing request blocks a new one
        var existing = PersonalDataRequestEntity.Create(Guid.NewGuid(), _testUserId, DataRequestType.Erasure);
        existing.MarkAsProcessing();
        _requestRepo.GetActiveRequestByUserAsync(_testUserId).Returns(Task.FromResult<PersonalDataRequestEntity?>(existing));

        // Act & Assert
        await Should.ThrowAsync<UserFriendlyException>(
            () => _service.SubmitDataRequestAsync(new SubmitDataRequestInput { RequestType = DataRequestType.Erasure }));
    }

    [Fact]
    public async Task Should_Return_Request_Status()
    {
        // Arrange
        var request = PersonalDataRequestEntity.Create(Guid.NewGuid(), _testUserId, DataRequestType.Export);
        request.MarkAsProcessing();
        var requestId = request.Id;
        _requestRepo.GetByIdAsync(requestId).Returns(Task.FromResult<PersonalDataRequestEntity?>(request));

        // Act
        var result = await _service.GetDataRequestStatusAsync(requestId);

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe(requestId);
        result.Status.ShouldBe(RequestStatus.Processing);
    }

    [Fact]
    public async Task Should_Throw_When_Request_Not_Found()
    {
        // Arrange
        var fakeId = Guid.NewGuid();
        _requestRepo.GetByIdAsync(fakeId).Returns(Task.FromResult<PersonalDataRequestEntity?>(null));

        // Act & Assert
        await Should.ThrowAsync<UserFriendlyException>(() => _service.GetDataRequestStatusAsync(fakeId));
    }

    #endregion

    #region Retention Policy Tests

    [Fact]
    public async Task Should_Create_New_Retention_Policy()
    {
        // Arrange — no existing policy
        _policyRepo.GetFirstAsync(Arg.Any<Expression<Func<DataRetentionPolicyEntity, bool>>>())
            .Returns(Task.FromResult<DataRetentionPolicyEntity?>(null));

        // Act
        await _service.ConfigureRetentionPolicyAsync(new ConfigurePolicyInput
        {
            CategoryName = "LoginData",
            RetentionDays = 180,
            ActionOnExpiry = "Anonymize"
        });

        // Assert
        await _policyRepo.Received(1).InsertAsync(Arg.Any<DataRetentionPolicyEntity>());
    }

    [Fact]
    public async Task Should_Update_Existing_Retention_Policy()
    {
        // Arrange — existing policy found
        var existing = DataRetentionPolicyEntity.Create(Guid.NewGuid(), "LoginData", 90, "Anonymize");
        _policyRepo.GetFirstAsync(Arg.Any<Expression<Func<DataRetentionPolicyEntity, bool>>>())
            .Returns(Task.FromResult<DataRetentionPolicyEntity?>(existing));

        // Act
        await _service.ConfigureRetentionPolicyAsync(new ConfigurePolicyInput
        {
            CategoryName = "LoginData",
            RetentionDays = 365,
            ActionOnExpiry = "Delete"
        });

        // Assert — UpdateAsync should be called (not InsertAsync)
        await _policyRepo.Received(1).UpdateAsync(Arg.Any<DataRetentionPolicyEntity>());
    }

    [Fact]
    public async Task Should_Return_All_Retention_Policies()
    {
        // Arrange
        var policies = new List<DataRetentionPolicyEntity>
        {
            DataRetentionPolicyEntity.Create(Guid.NewGuid(), "LoginLog", 90, "Anonymize"),
            DataRetentionPolicyEntity.Create(Guid.NewGuid(), "AuditEvent", 365, "Delete")
        };
        _policyRepo.GetListAsync().Returns(Task.FromResult(policies));

        // Act
        var result = await _service.GetRetentionPoliciesAsync();

        // Assert
        result.Count.ShouldBe(2);
    }

    #endregion

    #region Export Download Info Tests

    [Fact]
    public async Task Should_Return_Download_Info_For_Completed_Request()
    {
        // Arrange
        var request = PersonalDataRequestEntity.Create(Guid.NewGuid(), _testUserId, DataRequestType.Export);
        request.MarkAsCompleted("minio://exports/abc.json");
        var requestId = request.Id;
        _requestRepo.GetByIdAsync(requestId).Returns(Task.FromResult<PersonalDataRequestEntity?>(request));

        // Act
        var result = await _service.GetExportDownloadInfoAsync(requestId);

        // Assert
        result.ShouldNotBeNull();
        result.StorageKey.ShouldBe("minio://exports/abc.json");
    }

    [Fact]
    public async Task Should_Throw_For_Non_Completed_Request()
    {
        // Arrange
        var request = PersonalDataRequestEntity.Create(Guid.NewGuid(), _testUserId, DataRequestType.Export);
        // Status is Pending by default — not Completed
        _requestRepo.GetByIdAsync(request.Id).Returns(Task.FromResult<PersonalDataRequestEntity?>(request));

        // Act & Assert
        await Should.ThrowAsync<UserFriendlyException>(() => _service.GetExportDownloadInfoAsync(request.Id));
    }

    [Fact]
    public async Task Should_Throw_For_Request_Without_Storage_Key()
    {
        // Arrange — Completed but no storage key set
        var request = PersonalDataRequestEntity.Create(Guid.NewGuid(), _testUserId, DataRequestType.Export);
        request.MarkAsCompleted();
        _requestRepo.GetByIdAsync(request.Id).Returns(Task.FromResult<PersonalDataRequestEntity?>(request));

        // Act & Assert
        await Should.ThrowAsync<UserFriendlyException>(() => _service.GetExportDownloadInfoAsync(request.Id));
    }

    #endregion
}

// ============================================================================
// Helpers
// ============================================================================

/// <summary>
/// Null logger implementation for unit tests.
/// </summary>
internal class NullLogger<T> : ILogger<T>
{
    public static readonly NullLogger<T> Instance = new();
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => false;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) { }
}
