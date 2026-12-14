using E.ABP.Modules.LanguageManagement.Application.Contracts.Dtos;
using E.ABP.Modules.LanguageManagement.Application.Services;
using Shouldly;

namespace E.ABP.Modules.LanguageManagement.Application.Test;

public class LanguageManagementServiceTests
{
    [Fact]
    public async Task UpsertAsync_And_GetValueAsync_Should_Return_Exact_Culture_Value()
    {
        var service = CreateService();

        await service.UpsertAsync(new UpsertLanguageTextInput
        {
            Resource = "Portal",
            Culture = "zh-CN",
            Key = "menu.setting",
            Value = "系统设置"
        });

        var value = await service.GetValueAsync("Portal", "zh-CN", "menu.setting");

        value.ShouldBe("系统设置");
    }

    [Fact]
    public async Task GetValueAsync_Should_Fallback_To_Parent_Then_English()
    {
        var service = CreateService();

        await service.UpsertAsync(new UpsertLanguageTextInput
        {
            Resource = "Portal",
            Culture = "zh",
            Key = "menu.tenant",
            Value = "租户管理"
        });

        await service.UpsertAsync(new UpsertLanguageTextInput
        {
            Resource = "Portal",
            Culture = "en",
            Key = "menu.user",
            Value = "User Management"
        });

        (await service.GetValueAsync("Portal", "zh-CN", "menu.tenant")).ShouldBe("租户管理");
        (await service.GetValueAsync("Portal", "ja-JP", "menu.user")).ShouldBe("User Management");
    }

    [Fact]
    public async Task UpsertAsync_Should_Take_Effect_Immediately_For_Runtime_Queries()
    {
        var service = CreateService();

        await service.UpsertAsync(new UpsertLanguageTextInput
        {
            Resource = "Portal",
            Culture = "en",
            Key = "menu.audit",
            Value = "Audit"
        });

        (await service.GetValueAsync("Portal", "en", "menu.audit")).ShouldBe("Audit");

        await service.UpsertAsync(new UpsertLanguageTextInput
        {
            Resource = "Portal",
            Culture = "en",
            Key = "menu.audit",
            Value = "Audit Logs"
        });

        (await service.GetValueAsync("Portal", "en", "menu.audit")).ShouldBe("Audit Logs");
    }

    [Fact]
    public async Task DeleteAsync_Should_Remove_Value_And_Fallback_To_Key()
    {
        var service = CreateService();

        await service.UpsertAsync(new UpsertLanguageTextInput
        {
            Resource = "Portal",
            Culture = "en",
            Key = "menu.feature",
            Value = "Feature Management"
        });

        await service.DeleteAsync("Portal", "en", "menu.feature");

        (await service.GetValueAsync("Portal", "en", "menu.feature")).ShouldBe("menu.feature");
    }

    private static LanguageManagementService CreateService()
    {
        return new LanguageManagementService(new InMemoryLanguageTextStore(), new LanguageRuntimeCache());
    }
}
