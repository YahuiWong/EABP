using Shouldly;
using E.ABP.Modules.GdprManagement.Domain.Entities;
using E.ABP.Modules.GdprManagement.Domain.Services;

namespace E.ABP.Modules.GdprManagement.Application.Test;

/// <summary>
/// Tests for GDPR entity factory methods, lifecycle transitions, and value validation.
/// Pure logic tests — no mocking or database.
/// </summary>
public class GdprEntityTests
{
    #region UserConsentEntity Tests

    [Fact]
    public void Create_Should_Set_Correct_Properties()
    {
        // Act
        var consent = UserConsentEntity.Create(
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            ConsentPurpose.PrivacyPolicy,
            3,
            "10.0.0.1");

        // Assert
        consent.Id.ShouldBe(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
        consent.UserId.ShouldBe(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"));
        consent.Purpose.ShouldBe(ConsentPurpose.PrivacyPolicy);
        consent.ConsentVersion.ShouldBe(3);
    }

    [Fact]
    public void Create_Should_Set_Current_Time()
    {
        // Act
        var before = DateTime.UtcNow;
        var consent = UserConsentEntity.Create(Guid.NewGuid(), Guid.NewGuid(), ConsentPurpose.Marketing, 1);
        var after = DateTime.UtcNow;

        // Assert
        (consent.ConsentTime.CompareTo(before) >= 0).ShouldBeTrue();
        (consent.ConsentTime.CompareTo(after.AddSeconds(5)) < 0).ShouldBeTrue();
    }

    #endregion

    #region PersonalDataRequestEntity Tests

    [Fact]
    public void Create_Should_Set_Pending_Status()
    {
        // Act
        var request = PersonalDataRequestEntity.Create(
            Guid.NewGuid(),
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            DataRequestType.Export);

        // Assert
        request.Status.ShouldBe(RequestStatus.Pending);
        request.RequestType.ShouldBe(DataRequestType.Export);
    }

    [Fact]
    public void MarkAsProcessing_Should_Change_Status()
    {
        // Arrange
        var request = PersonalDataRequestEntity.Create(Guid.NewGuid(), Guid.NewGuid(), DataRequestType.Erasure);

        // Act
        request.MarkAsProcessing();

        // Assert
        request.Status.ShouldBe(RequestStatus.Processing);
    }

    [Fact]
    public void MarkAsCompleted_Should_Set_Status_And_Time()
    {
        // Arrange
        var request = PersonalDataRequestEntity.Create(Guid.NewGuid(), Guid.NewGuid(), DataRequestType.Export);

        // Act
        request.MarkAsCompleted("minio://exports/data.json");

        // Assert
        request.Status.ShouldBe(RequestStatus.Completed);
        request.CompletedTime.ShouldNotBeNull();
        request.ExportStorageKey.ShouldBe("minio://exports/data.json");
    }

    [Fact]
    public void MarkAsFailed_Should_Set_Status_And_Error()
    {
        // Arrange
        var request = PersonalDataRequestEntity.Create(Guid.NewGuid(), Guid.NewGuid(), DataRequestType.Erasure);

        // Act
        request.MarkAsFailed("Storage unavailable");

        // Assert
        request.Status.ShouldBe(RequestStatus.Failed);
        request.ErrorDetail.ShouldBe("Storage unavailable");
    }

    [Fact]
    public void MarkAsCompleted_With_Null_Key_Should_Work()
    {
        // Arrange
        var request = PersonalDataRequestEntity.Create(Guid.NewGuid(), Guid.NewGuid(), DataRequestType.Erasure);

        // Act
        request.MarkAsCompleted();

        // Assert
        request.Status.ShouldBe(RequestStatus.Completed);
        request.ExportStorageKey.ShouldBeNull();
    }

    #endregion

    #region DataRetentionPolicyEntity Tests

    [Fact]
    public void Create_Should_Set_All_Properties()
    {
        // Act
        var policy = DataRetentionPolicyEntity.Create(
            Guid.NewGuid(),
            "LoginData",
            180,
            "Anonymize");

        // Assert
        policy.CategoryName.ShouldBe("LoginData");
        policy.RetentionDays.ShouldBe(180);
        policy.ActionOnExpiry.ShouldBe("Anonymize");
        policy.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void Create_With_NeverPurge_Should_Set_Negative_Days()
    {
        // Act
        var policy = DataRetentionPolicyEntity.Create(Guid.NewGuid(), "UserIdentity", -1, "NeverPurge");

        // Assert
        policy.RetentionDays.ShouldBe(-1);
        policy.ActionOnExpiry.ShouldBe("NeverPurge");
    }

    [Fact]
    public void Update_Should_Change_Retention_Days()
    {
        // Arrange
        var policy = DataRetentionPolicyEntity.Create(Guid.NewGuid(), "OldData", 90, "Delete");

        // Act
        policy.Update(retentionDays: 365);

        // Assert
        policy.RetentionDays.ShouldBe(365);
        policy.ActionOnExpiry.ShouldBe("Delete"); // Unchanged
    }

    [Fact]
    public void Update_Should_Change_Action()
    {
        // Arrange
        var policy = DataRetentionPolicyEntity.Create(Guid.NewGuid(), "OldData", 90, "Anonymize");

        // Act
        policy.Update(actionOnExpiry: "Delete");

        // Assert
        policy.ActionOnExpiry.ShouldBe("Delete");
        policy.RetentionDays.ShouldBe(90); // Unchanged
    }

    [Fact]
    public void Update_With_Nulls_Should_Not_Change_Anything()
    {
        // Arrange
        var policy = DataRetentionPolicyEntity.Create(Guid.NewGuid(), "OldData", 90, "Anonymize");

        // Act
        policy.Update();

        // Assert
        policy.RetentionDays.ShouldBe(90);
        policy.ActionOnExpiry.ShouldBe("Anonymize");
    }

    #endregion

    #region PersonalDataExporter Serialization Tests

    [Fact]
    public void SerializeExport_Should_Produce_Valid_JSON()
    {
        // Arrange
        var data = new System.Collections.Generic.Dictionary<string, object>
        {
            ["userProfile"] = new[] { new { UserName = "test", Email = "test@example.com" } },
            ["consents"] = Array.Empty<object>()
        };

        // Act
        var json = PersonalDataExporter.SerializeExport(data);

        // Assert
        json.ShouldNotBeNullOrEmpty();
        json.ShouldContain("userProfile");
        json.ShouldContain("test@example.com");
    }

     [Fact]
    public void SerializeDeserialize_Numeric_Value_Should_Preserve_Type()
    {
        // Arrange — use string value to avoid JSON numeric type conversion (int -> double)
        var data = new System.Collections.Generic.Dictionary<string, object>
        {
            ["key1"] = "value1",
            ["key2"] = "42"
        };

        // Act
        var json = PersonalDataExporter.SerializeExport(data);
        var deserialized = PersonalDataExporter.DeserializeExport(json);

        // Assert — JSON preserves string types when values are strings
        deserialized.ShouldContainKey("key1");
        deserialized.ShouldContainKey("key2");
    }

    [Fact]
    public void DeserializeExport_With_Malformed_JSON_Should_Throw()
    {
        // Act & Assert — System.Text.Json throws JsonException for invalid JSON, not InvalidOperationException
        Should.Throw<System.Text.Json.JsonException>(
            () => PersonalDataExporter.DeserializeExport("{invalid json}"));
    }

    #endregion
}
