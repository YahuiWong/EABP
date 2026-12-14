using System.Text.Json;
using E.ABP.Modules.OpenIddictManagement.Application.Contracts.Dtos;
using E.ABP.Modules.OpenIddictManagement.Application.Contracts.IServices;
using E.ABP.Modules.OpenIddictManagement.Domain.Models;
using E.ABP.Modules.OpenIddictManagement.Domain.Repositories;
using E.ABP.Modules.OpenIddictManagement.Domain.Shared.Enums;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.OpenIddictManagement.Application.Services;

public class OpenIddictManagementService : ApplicationService, IOpenIddictManagementService
{
    private readonly IOpenIddictClientStore _clientStore;
    private readonly IOpenIddictScopeStore _scopeStore;

    public OpenIddictManagementService(
        IOpenIddictClientStore clientStore,
        IOpenIddictScopeStore scopeStore)
    {
        _clientStore = clientStore;
        _scopeStore = scopeStore;
    }

    [HttpGet]
    [Route("openiddict-management/clients")]
    public async Task<IReadOnlyList<OpenIddictClientDto>> GetClientsAsync([FromQuery] OpenIddictClientQueryInput input)
    {
        var items = await _clientStore.GetListAsync(input.Keyword, input.IsActive);
        return items.Select(MapClient).ToList();
    }

    [HttpGet]
    [Route("openiddict-management/clients/{id}")]
    public async Task<OpenIddictClientDto?> GetClientAsync(Guid id)
    {
        var entity = await _clientStore.FindByIdAsync(id);
        return entity is null ? null : MapClient(entity);
    }

    [HttpPost]
    [Route("openiddict-management/clients/upsert")]
    public async Task<OpenIddictClientDto> UpsertClientAsync([FromBody] UpsertOpenIddictClientInput input)
    {
        await ValidateClientInputAsync(input);

        var existing = await _clientStore.FindByClientIdAsync(input.ClientId.Trim());
        if (existing is not null && (!input.Id.HasValue || existing.Id != input.Id.Value))
        {
            throw new UserFriendlyException($"ClientId already exists: {input.ClientId}");
        }

        var entity = existing ?? new OpenIddictClient
        {
            Id = input.Id ?? Guid.NewGuid(),
            ClientId = input.ClientId.Trim(),
            CreationTime = DateTime.UtcNow
        };

        entity.ClientName = input.ClientName.Trim();
        entity.ClientType = input.ClientType;
        entity.ClientSecret = input.ClientType == OpenIddictClientType.Public
            ? null
            : NormalizeOptional(input.ClientSecret) ?? GenerateSecret(32);
        entity.RedirectUrisJson = SerializeStringList(input.RedirectUris);
        entity.PostLogoutRedirectUrisJson = SerializeStringList(input.PostLogoutRedirectUris);
        entity.PermissionsJson = SerializeStringList(input.Permissions);
        entity.AllowedScopesJson = SerializeStringList(input.AllowedScopes);
        entity.AllowAuthorizationCode = input.AllowAuthorizationCode;
        entity.AllowClientCredentials = input.AllowClientCredentials;
        entity.AllowPassword = input.AllowPassword;
        entity.AllowRefreshToken = input.AllowRefreshToken;
        entity.AccessTokenLifetimeSeconds = input.AccessTokenLifetimeSeconds;
        entity.RefreshTokenLifetimeSeconds = input.RefreshTokenLifetimeSeconds;
        entity.IsActive = input.IsActive;
        entity.LastModificationTime = DateTime.UtcNow;

        await _clientStore.UpsertAsync(entity);
        return MapClient(entity);
    }

    [HttpDelete]
    [Route("openiddict-management/clients/{id}")]
    public async Task<bool> DeleteClientAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new UserFriendlyException("Client id cannot be empty.");
        }

        await _clientStore.DeleteAsync(id);
        return true;
    }

    [HttpPost]
    [Route("openiddict-management/clients/reset-secret")]
    public async Task<string> ResetClientSecretAsync([FromBody] ResetClientSecretInput input)
    {
        if (input.ClientId == Guid.Empty)
        {
            throw new UserFriendlyException("Client id cannot be empty.");
        }

        var entity = await _clientStore.FindByIdAsync(input.ClientId);
        if (entity is null)
        {
            throw new UserFriendlyException("Client not found.");
        }

        if (entity.ClientType == OpenIddictClientType.Public)
        {
            throw new UserFriendlyException("Public client does not support secret.");
        }

        var secretLength = input.SecretLength < 16 ? 16 : input.SecretLength;
        var secret = GenerateSecret(secretLength);
        entity.ClientSecret = secret;
        entity.LastModificationTime = DateTime.UtcNow;

        await _clientStore.UpsertAsync(entity);
        return secret;
    }

    [HttpGet]
    [Route("openiddict-management/scopes")]
    public async Task<IReadOnlyList<OpenIddictScopeDto>> GetScopesAsync([FromQuery] OpenIddictScopeQueryInput input)
    {
        var items = await _scopeStore.GetListAsync(input.Keyword, input.IsEnabled);
        return items.Select(MapScope).ToList();
    }

    [HttpGet]
    [Route("openiddict-management/scopes/{id}")]
    public async Task<OpenIddictScopeDto?> GetScopeAsync(Guid id)
    {
        var entity = await _scopeStore.FindByIdAsync(id);
        return entity is null ? null : MapScope(entity);
    }

    [HttpPost]
    [Route("openiddict-management/scopes/upsert")]
    public async Task<OpenIddictScopeDto> UpsertScopeAsync([FromBody] UpsertOpenIddictScopeInput input)
    {
        ValidateScopeInput(input);

        var existing = await _scopeStore.FindByNameAsync(input.Name.Trim());
        if (existing is not null && (!input.Id.HasValue || existing.Id != input.Id.Value))
        {
            throw new UserFriendlyException($"Scope already exists: {input.Name}");
        }

        var entity = existing ?? new OpenIddictScope
        {
            Id = input.Id ?? Guid.NewGuid(),
            Name = input.Name.Trim(),
            CreationTime = DateTime.UtcNow
        };

        entity.DisplayName = input.DisplayName.Trim();
        entity.Description = NormalizeOptional(input.Description);
        entity.ResourcesJson = SerializeStringList(input.Resources);
        entity.IsEnabled = input.IsEnabled;
        entity.LastModificationTime = DateTime.UtcNow;

        await _scopeStore.UpsertAsync(entity);
        return MapScope(entity);
    }

    [HttpDelete]
    [Route("openiddict-management/scopes/{id}")]
    public async Task<bool> DeleteScopeAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new UserFriendlyException("Scope id cannot be empty.");
        }

        await _scopeStore.DeleteAsync(id);
        return true;
    }

    private async Task ValidateClientInputAsync(UpsertOpenIddictClientInput input)
    {
        if (string.IsNullOrWhiteSpace(input.ClientId))
        {
            throw new UserFriendlyException("ClientId cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.ClientName))
        {
            throw new UserFriendlyException("ClientName cannot be empty.");
        }

        if (input.ClientType == OpenIddictClientType.Confidential && string.IsNullOrWhiteSpace(input.ClientSecret) && input.Id is null)
        {
            throw new UserFriendlyException("Confidential client must provide secret when creating.");
        }

        if (!input.AllowAuthorizationCode
            && !input.AllowClientCredentials
            && !input.AllowPassword
            && !input.AllowRefreshToken)
        {
            throw new UserFriendlyException("At least one grant type must be enabled.");
        }

        if (input.AccessTokenLifetimeSeconds is < 300 or > 86400)
        {
            throw new UserFriendlyException("AccessTokenLifetimeSeconds must be in [300, 86400].");
        }

        if (input.RefreshTokenLifetimeSeconds is < 600 or > 7776000)
        {
            throw new UserFriendlyException("RefreshTokenLifetimeSeconds must be in [600, 7776000].");
        }

        if (input.AllowRefreshToken && input.RefreshTokenLifetimeSeconds < input.AccessTokenLifetimeSeconds)
        {
            throw new UserFriendlyException("RefreshTokenLifetimeSeconds must be greater than AccessTokenLifetimeSeconds.");
        }

        if (input.AllowedScopes is null || input.AllowedScopes.Count == 0)
        {
            return;
        }

        foreach (var scopeName in input.AllowedScopes
                     .Where(x => !string.IsNullOrWhiteSpace(x))
                     .Select(x => x.Trim())
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var scope = await _scopeStore.FindByNameAsync(scopeName);
            if (scope is null || !scope.IsEnabled)
            {
                throw new UserFriendlyException($"Allowed scope does not exist or is disabled: {scopeName}");
            }
        }
    }

    private static void ValidateScopeInput(UpsertOpenIddictScopeInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name))
        {
            throw new UserFriendlyException("Scope name cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.DisplayName))
        {
            throw new UserFriendlyException("Scope display name cannot be empty.");
        }
    }

    private static string GenerateSecret(int length)
    {
        const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        return new string(Enumerable.Range(0, length).Select(_ => chars[Random.Shared.Next(chars.Length)]).ToArray());
    }

    private static string? SerializeStringList(List<string>? values)
    {
        var normalized = values?
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalized is null || normalized.Count == 0)
        {
            return null;
        }

        return JsonSerializer.Serialize(normalized);
    }

    private static List<string> DeserializeStringList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static OpenIddictClientDto MapClient(OpenIddictClient entity)
    {
        return new OpenIddictClientDto
        {
            Id = entity.Id,
            ClientId = entity.ClientId,
            ClientName = entity.ClientName,
            ClientType = entity.ClientType,
            RedirectUris = DeserializeStringList(entity.RedirectUrisJson),
            PostLogoutRedirectUris = DeserializeStringList(entity.PostLogoutRedirectUrisJson),
            Permissions = DeserializeStringList(entity.PermissionsJson),
            AllowedScopes = DeserializeStringList(entity.AllowedScopesJson),
            AllowAuthorizationCode = entity.AllowAuthorizationCode,
            AllowClientCredentials = entity.AllowClientCredentials,
            AllowPassword = entity.AllowPassword,
            AllowRefreshToken = entity.AllowRefreshToken,
            AccessTokenLifetimeSeconds = entity.AccessTokenLifetimeSeconds,
            RefreshTokenLifetimeSeconds = entity.RefreshTokenLifetimeSeconds,
            IsActive = entity.IsActive,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static OpenIddictScopeDto MapScope(OpenIddictScope entity)
    {
        return new OpenIddictScopeDto
        {
            Id = entity.Id,
            Name = entity.Name,
            DisplayName = entity.DisplayName,
            Description = entity.Description,
            Resources = DeserializeStringList(entity.ResourcesJson),
            IsEnabled = entity.IsEnabled,
            LastModificationTime = entity.LastModificationTime
        };
    }
}
