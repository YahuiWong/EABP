using E.ABP.Modules.LanguageManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.LanguageManagement.Application.Contracts.IServices;

public interface ILanguageManagementService : IApplicationService, IRemoteService
{
    Task<LanguageTextDto> UpsertAsync(UpsertLanguageTextInput input);

    Task<string> GetValueAsync(string resource, string culture, string key);

    Task<IReadOnlyList<LanguageTextDto>> GetListAsync(string resource, string culture);

    Task DeleteAsync(string resource, string culture, string key);
}
