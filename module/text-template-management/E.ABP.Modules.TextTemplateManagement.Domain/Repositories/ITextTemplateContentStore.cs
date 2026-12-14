using E.ABP.Modules.TextTemplateManagement.Domain.Models;

namespace E.ABP.Modules.TextTemplateManagement.Domain.Repositories;

public interface ITextTemplateContentStore
{
    Task<IReadOnlyList<TextTemplateContent>> GetListAsync(string? templateName);

    Task<TextTemplateContent?> FindByIdAsync(Guid id);

    Task<TextTemplateContent?> FindByTemplateAndCultureAsync(string templateName, string cultureName);

    Task UpsertAsync(TextTemplateContent entity);

    Task DeleteAsync(Guid id);

    Task DeleteByTemplateAsync(string templateName);
}
