using E.ABP.Modules.OpenIddictManagement.Application.Contracts.Dtos;
using E.ABP.Modules.OpenIddictManagement.Application.Services;
using E.ABP.Modules.OpenIddictManagement.Domain.Shared.Enums;
using Shouldly;
using Volo.Abp;

namespace E.ABP.Modules.OpenIddictManagement.Application.Test;

public class OpenIddictManagementServiceTests
{
    [Fact]
    public async Task Should_Create_Client_And_Reset_Secret()
    {
        var service = CreateService();

        await service.UpsertScopeAsync(new UpsertOpenIddictScopeInput
        {
            Name = "portal.api",
            DisplayName = "Portal API",
            IsEnabled = true
        });

        var created = await service.UpsertClientAsync(new UpsertOpenIddictClientInput
        {
            ClientId = "vue-admin",
            ClientName = "Vue Admin",
            ClientType = OpenIddictClientType.Confidential,
            ClientSecret = "secret123456",
            Permissions = ["openid", "profile"],
            AllowedScopes = ["portal.api"],
            AllowAuthorizationCode = true,
            AllowRefreshToken = true,
            AccessTokenLifetimeSeconds = 3600,
            RefreshTokenLifetimeSeconds = 604800
        });

        created.ClientId.ShouldBe("vue-admin");
        created.AllowedScopes.ShouldContain("portal.api");
        created.AllowAuthorizationCode.ShouldBeTrue();
        created.AccessTokenLifetimeSeconds.ShouldBe(3600);

        var secret = await service.ResetClientSecretAsync(new ResetClientSecretInput
        {
            ClientId = created.Id,
            SecretLength = 24
        });

        secret.Length.ShouldBe(24);
    }

    [Fact]
    public async Task Should_Create_And_Query_Scope()
    {
        var service = CreateService();

        var created = await service.UpsertScopeAsync(new UpsertOpenIddictScopeInput
        {
            Name = "eabp.api",
            DisplayName = "EABP API",
            Resources = ["gateway", "rbac"]
        });

        created.Name.ShouldBe("eabp.api");

        var scopes = await service.GetScopesAsync(new OpenIddictScopeQueryInput { Keyword = "eabp" });
        scopes.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Should_Reject_Client_With_Disabled_Or_Missing_Scope()
    {
        var service = CreateService();

        await Should.ThrowAsync<UserFriendlyException>(() => service.UpsertClientAsync(new UpsertOpenIddictClientInput
        {
            ClientId = "bad-client",
            ClientName = "Bad",
            ClientType = OpenIddictClientType.Confidential,
            ClientSecret = "secret123456",
            AllowedScopes = ["not-exists"]
        }));
    }

    private static OpenIddictManagementService CreateService()
    {
        return new OpenIddictManagementService(new InMemoryOpenIddictClientStore(), new InMemoryOpenIddictScopeStore());
    }
}
