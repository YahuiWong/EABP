using E.ABP.Modules.TextTemplateManagement.Domain.Models;

namespace E.ABP.Modules.TextTemplateManagement.Domain.Repositories;

public interface ITextTemplateDefinitionStore
{
    Task<IReadOnlyList<TextTemplateDefinition>> GetListAsync(string? keyword);

    Task<TextTemplateDefinition?> FindByIdAsync(Guid id);

    Task<TextTemplateDefinition?> FindByNameAsync(string name);

    Task UpsertAsync(TextTemplateDefinition entity);

    Task DeleteAsync(Guid id);
}
