using System.Linq;
using Shouldly;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.GdprManagement.Application.Contracts.Dtos;
using E.ABP.Modules.GdprManagement.Domain.Entities;
using E.ABP.Modules.GdprManagement.Domain.Repositories;
using E.ABP.Modules.GdprManagement.Domain.Services;

namespace E.ABP.Modules.GdprManagement.Web.Test;

public class GdprIntegrationTests : GdprTestBase, IDisposable
{
    private readonly IUserConsentRepository _consentRepo;
    private readonly IPersonalDataRequestRepository _requestRepo;
    private readonly IRetentionPolicyRepository _policyRepo;

    public GdprIntegrationTests()
    {
        _consentRepo = GetRequiredService<IUserConsentRepository>();
        _requestRepo = GetRequiredService<IPersonalDataRequestRepository>();
        _policyRepo = GetRequiredService<IRetentionPolicyRepository>();
    }

    [Fact]
    public async Task Should_Record_Consent()
    {
        // Arrange
        await ClearDatabase();
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var consent = UserConsentEntity.Create(
            Guid.NewGuid(),
            userId,
            ConsentPurpose.PrivacyPolicy,
            2,
            "192.168.1.1");

        await _consentRepo.InsertAsync(consent);

        // Assert
        var saved = await _consentRepo.GetByIdAsync(consent.Id);
        saved.ShouldNotBeNull();
        saved!.UserId.ShouldBe(userId);
        saved.Purpose.ShouldBe(ConsentPurpose.PrivacyPolicy);
        saved.ConsentVersion.ShouldBe(2);
    }

    [Fact]
    public async Task Should_Query_Consents_By_UserId()
    {
        // Arrange
        await ClearDatabase();
        var userId1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var userId2 = Guid.Parse("22222222-2222-2222-2222-222222222222");

        var consent1 = UserConsentEntity.Create(Guid.NewGuid(), userId1, ConsentPurpose.TermsOfService, 1);
        var consent2 = UserConsentEntity.Create(Guid.NewGuid(), userId1, ConsentPurpose.Marketing, 1);
        var consent3 = UserConsentEntity.Create(Guid.NewGuid(), userId2, ConsentPurpose.PrivacyPolicy, 1);

        await _consentRepo.InsertAsync(consent1);
        await _consentRepo.InsertAsync(consent2);
        await _consentRepo.InsertAsync(consent3);

        // Act
        var consents = await _consentRepo.GetListAsync(c => c.UserId == userId1);

        // Assert
        consents.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Should_Create_And_Query_Retention_Policy()
    {
        // Arrange
        await ClearDatabase();

        // Act
        var policy = DataRetentionPolicyEntity.Create(
            Guid.NewGuid(),
            "UserData",
            365,
            "Anonymize");
        await _policyRepo.InsertAsync(policy);

        // Assert
        var policies = await _policyRepo.GetListAsync();
        policies.Count.ShouldBe(1);
        policies[0].CategoryName.ShouldBe("UserData");
        policies[0].RetentionDays.ShouldBe(365);
    }

    [Fact]
    public async Task Should_Update_Retention_Policy()
    {
        // Arrange
        await ClearDatabase();
        var policy = DataRetentionPolicyEntity.Create(Guid.NewGuid(), "OldData", 90, "Delete");
        await _policyRepo.InsertAsync(policy);

        // Act
        policy.Update(retentionDays: 180, actionOnExpiry: "Anonymize");
        await _policyRepo.UpdateAsync(policy);

        // Assert
        var updated = await _policyRepo.GetByIdAsync(policy.Id);
        updated.ShouldNotBeNull();
        updated!.RetentionDays.ShouldBe(180);
        updated.ActionOnExpiry.ShouldBe("Anonymize");
    }

    [Fact]
    public async Task Should_Create_Export_Request()
    {
        // Arrange
        await ClearDatabase();
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var request = PersonalDataRequestEntity.Create(
            Guid.NewGuid(),
            userId,
            DataRequestType.Export);
        await _requestRepo.InsertAsync(request);

        // Assert
        var saved = await _requestRepo.GetByIdAsync(request.Id);
        saved.ShouldNotBeNull();
        saved!.UserId.ShouldBe(userId);
        saved.RequestType.ShouldBe(DataRequestType.Export);
        saved.Status.ShouldBe(RequestStatus.Pending);
    }

    [Fact]
    public async Task Should_Transition_Request_Through_Lifecycle()
    {
        // Arrange
        await ClearDatabase();
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        var request = PersonalDataRequestEntity.Create(
            Guid.NewGuid(),
            userId,
            DataRequestType.Export);
        await _requestRepo.InsertAsync(request);

        // Act: Pending -> Processing
        request.MarkAsProcessing();
        await _requestRepo.UpdateAsync(request);

        // Assert
        var check1 = await _requestRepo.GetByIdAsync(request.Id);
        check1!.Status.ShouldBe(RequestStatus.Processing);

        // Act: Processing -> Completed
        request.MarkAsCompleted("minio://gdpr-exports/abc123.json");
        await _requestRepo.UpdateAsync(request);

        // Assert
        var check2 = await _requestRepo.GetByIdAsync(request.Id);
        check2!.Status.ShouldBe(RequestStatus.Completed);
        check2.ExportStorageKey.ShouldBe("minio://gdpr-exports/abc123.json");
    }

    [Fact]
    public async Task Should_Transition_Request_To_Failed()
    {
        // Arrange
        await ClearDatabase();
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        var request = PersonalDataRequestEntity.Create(
            Guid.NewGuid(),
            userId,
            DataRequestType.Erasure);
        await _requestRepo.InsertAsync(request);

        // Act
        request.MarkAsProcessing();
        await _requestRepo.UpdateAsync(request);

        request.MarkAsFailed("Storage backend unavailable");
        await _requestRepo.UpdateAsync(request);

        // Assert
        var saved = await _requestRepo.GetByIdAsync(request.Id);
        saved!.Status.ShouldBe(RequestStatus.Failed);
        saved.ErrorDetail.ShouldBe("Storage backend unavailable");
    }

    [Fact]
    public async Task Should_Detect_Active_Request_By_User()
    {
        // Arrange
        await ClearDatabase();
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        var request = PersonalDataRequestEntity.Create(
            Guid.NewGuid(),
            userId,
            DataRequestType.Export);
        await _requestRepo.InsertAsync(request);

        // Act: Mark as Processing so it's "active"
        request.MarkAsProcessing();
        await _requestRepo.UpdateAsync(request);

        // Assert
        var active = await _requestRepo.GetActiveRequestByUserAsync(userId);
        active.ShouldNotBeNull();
        active!.UserId.ShouldBe(userId);

        var hasActive = await _requestRepo.HasPendingOrProcessingRequestAsync(userId);
        hasActive.ShouldBeTrue();
    }

    [Fact]
    public async Task No_Active_Request_When_All_Done()
    {
        // Arrange
        await ClearDatabase();
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        var request = PersonalDataRequestEntity.Create(
            Guid.NewGuid(),
            userId,
            DataRequestType.Export);
        await _requestRepo.InsertAsync(request);
        request.MarkAsCompleted();
        await _requestRepo.UpdateAsync(request);

        // Assert
        var active = await _requestRepo.GetActiveRequestByUserAsync(userId);
        active.ShouldBeNull();

        var hasActive = await _requestRepo.HasPendingOrProcessingRequestAsync(userId);
        hasActive.ShouldBeFalse();
    }

    [Fact]
    public async Task Should_Serialize_And_Deserialize_Export_Data()
    {
        // Arrange
        var data = new System.Collections.Generic.Dictionary<string, object>
        {
            ["userProfile"] = new System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object>>
            {
                new() { ["UserName"] = "testuser", ["Email"] = "test@example.com" }
            },
            ["consents"] = new System.Collections.Generic.List<object>()
        };

        // Act
        var json = PersonalDataExporter.SerializeExport(data);
        var deserialized = PersonalDataExporter.DeserializeExport(json);

        // Assert
        deserialized.ShouldContainKey("userProfile");
        deserialized.ShouldContainKey("consents");
    }

    [Fact]
    public async Task Should_Create_Erasure_Request()
    {
        // Arrange
        await ClearDatabase();
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var request = PersonalDataRequestEntity.Create(
            Guid.NewGuid(),
            userId,
            DataRequestType.Erasure);
        await _requestRepo.InsertAsync(request);

        // Assert
        var saved = await _requestRepo.GetByIdAsync(request.Id);
        saved!.RequestType.ShouldBe(DataRequestType.Erasure);
        saved.Status.ShouldBe(RequestStatus.Pending);
    }

    private async Task ClearDatabase()
    {
        await _consentRepo._Db.Deleteable<UserConsentEntity>().ExecuteCommandAsync();
        await _requestRepo._Db.Deleteable<PersonalDataRequestEntity>().ExecuteCommandAsync();
        await _policyRepo._Db.Deleteable<DataRetentionPolicyEntity>().ExecuteCommandAsync();
    }
}
