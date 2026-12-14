using E.ABP.Modules.LanguageManagement.Domain.Models;

namespace E.ABP.Modules.LanguageManagement.Domain.Repositories;

public interface ILanguageTextStore
{
    Task UpsertAsync(LanguageTextEntry entry);

    Task<LanguageTextEntry?> FindAsync(string resource, string culture, string key);

    Task<IReadOnlyList<LanguageTextEntry>> GetListAsync(string resource, string culture);

    Task DeleteAsync(string resource, string culture, string key);
}
