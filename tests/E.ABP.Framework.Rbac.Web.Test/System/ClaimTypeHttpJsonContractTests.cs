using System.Text.Json;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.ClaimType;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class ClaimTypeHttpJsonContractTests : AdminWebHostSmokeTestBase
{
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    public ClaimTypeHttpJsonContractTests()
    {
        _jsonSerializerOptions = GetRequiredService<IOptions<JsonOptions>>().Value.JsonSerializerOptions;
    }

    [Fact]
    public void ClaimType_Output_Serialization_Should_Use_CamelCase_Fields()
    {
        var payload = new ClaimTypeGetOutputDto
        {
            Id = Guid.NewGuid(),
            ClaimType = "tenant_id",
            DisplayName = "租户编号",
            Description = "tenant identity",
            IsRequired = true,
            State = true,
            OrderNum = 1
        };

        var json = JsonSerializer.Serialize(payload, _jsonSerializerOptions);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        root.GetProperty("claimType").GetString().ShouldBe("tenant_id");
        root.GetProperty("displayName").GetString().ShouldBe("租户编号");
        root.GetProperty("isRequired").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public void ClaimType_Input_Deserialization_Should_Accept_Stable_Fields()
    {
        var payload = """
        {
          "claimType": "tenant_id",
          "displayName": "租户编号",
          "description": "tenant identity",
          "isRequired": true,
          "state": true,
          "orderNum": 1
        }
        """;

        var result = JsonSerializer.Deserialize<ClaimTypeCreateInput>(payload, _jsonSerializerOptions);

        result.ShouldNotBeNull();
        result.ClaimType.ShouldBe("tenant_id");
        result.DisplayName.ShouldBe("租户编号");
        result.IsRequired.ShouldBeTrue();
        result.State.ShouldBeTrue();
    }
}
