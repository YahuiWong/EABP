using E.ABP.Modules.OpenIddictManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.OpenIddictManagement.Application.Contracts.IServices;

public interface IOpenIddictManagementService : IApplicationService, IRemoteService
{
    Task<IReadOnlyList<OpenIddictClientDto>> GetClientsAsync(OpenIddictClientQueryInput input);

    Task<OpenIddictClientDto?> GetClientAsync(Guid id);

    Task<OpenIddictClientDto> UpsertClientAsync(UpsertOpenIddictClientInput input);

    Task<bool> DeleteClientAsync(Guid id);

    Task<string> ResetClientSecretAsync(ResetClientSecretInput input);

    Task<IReadOnlyList<OpenIddictScopeDto>> GetScopesAsync(OpenIddictScopeQueryInput input);

    Task<OpenIddictScopeDto?> GetScopeAsync(Guid id);

    Task<OpenIddictScopeDto> UpsertScopeAsync(UpsertOpenIddictScopeInput input);

    Task<bool> DeleteScopeAsync(Guid id);
}
