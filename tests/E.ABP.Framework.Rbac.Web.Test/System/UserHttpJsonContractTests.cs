using System.Text.Json;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.User;
using E.ABP.Framework.Rbac.Domain.Shared.Dtos;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class UserHttpJsonContractTests : AdminWebHostSmokeTestBase
{
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    public UserHttpJsonContractTests()
    {
        _jsonSerializerOptions = GetRequiredService<IOptions<JsonOptions>>().Value.JsonSerializerOptions;
    }

    [Fact]
    public void Account_Output_Serialization_Should_Preserve_Legacy_UserName_Field()
    {
        var userId = Guid.NewGuid();
        var payload = new UseMeDto
        {
            UserId = userId,
            UserName = "sampleuser",
            Nickname = "Sample",
            avatar = "avatar.png",
            Roles = new HashSet<string> { "admin" },
            Perms = new HashSet<string> { "sys:user:list" }
        };

        var json = JsonSerializer.Serialize(payload, _jsonSerializerOptions);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        root.GetProperty("userId").GetString().ShouldBe(userId.ToString());
        root.GetProperty("userName").GetString().ShouldBe("sampleuser");
        root.GetProperty("avatar").GetString().ShouldBe("avatar.png");
        root.TryGetProperty("username", out _).ShouldBeFalse();
    }

    [Fact]
    public void User_List_Output_Serialization_Should_Use_UserName_Field()
    {
        var payload = new UserGetListOutputDto
        {
            Id = Guid.NewGuid(),
            UserName = "list-user",
            Nick = "List Nick",
            DeptName = "研发部",
            State = true
        };

        var json = JsonSerializer.Serialize(payload, _jsonSerializerOptions);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        root.GetProperty("userName").GetString().ShouldBe("list-user");
        root.GetProperty("nick").GetString().ShouldBe("List Nick");
        root.TryGetProperty("username", out _).ShouldBeFalse();
    }

    [Fact]
    public void User_Detail_Output_Serialization_Should_Use_Username_Field()
    {
        var payload = new UserGetOutputDto
        {
            Id = Guid.NewGuid(),
            Username = "detail-user",
            Nick = "Detail Nick",
            State = true
        };

        var json = JsonSerializer.Serialize(payload, _jsonSerializerOptions);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        root.GetProperty("username").GetString().ShouldBe("detail-user");
        root.GetProperty("nick").GetString().ShouldBe("Detail Nick");
        root.TryGetProperty("userName", out _).ShouldBeFalse();
    }

    [Fact]
    public void User_Profile_Output_Serialization_Should_Use_UserName_And_Avatar_Fields()
    {
        var payload = new UserProfileDto
        {
            UserName = "profile-user",
            Nickname = "Profile Nick",
            avatar = "avatar.png",
            Gender = 1,
            Mobile = 13800138000,
            Email = "sampleuser@example.com",
            CreateTime = new DateTime(2026, 4, 21, 12, 0, 0, DateTimeKind.Utc)
        };

        var json = JsonSerializer.Serialize(payload, _jsonSerializerOptions);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        root.GetProperty("userName").GetString().ShouldBe("profile-user");
        root.GetProperty("avatar").GetString().ShouldBe("avatar.png");
        root.GetProperty("createTime").GetString().ShouldNotBeNullOrWhiteSpace();
        root.TryGetProperty("username", out _).ShouldBeFalse();
    }

    [Fact]
    public void User_Input_Deserialization_Should_Accept_Username_Field()
    {
        var payload = """
        {
          "name": "Sample",
          "username": "sampleuser",
          "password": "123456",
          "nick": "Sample Nick",
          "state": true
        }
        """;

        var result = JsonSerializer.Deserialize<UserCreateInputVo>(payload, _jsonSerializerOptions);

        result.ShouldNotBeNull();
        result.UserName.ShouldBe("sampleuser");
        result.Nick.ShouldBe("Sample Nick");
        result.State.ShouldBeTrue();
    }

    [Fact]
    public void Profile_Input_Deserialization_Should_Accept_Nickname_Field()
    {
        var payload = """
        {
          "nickname": "Sample Nick",
          "gender": 1
        }
        """;

        var result = JsonSerializer.Deserialize<ProfileUpdateInputVo>(payload, _jsonSerializerOptions);

        result.ShouldNotBeNull();
        result.Nickname.ShouldBe("Sample Nick");
        result.Gender.ShouldBe(GenderEnum.Woman);
    }
}
