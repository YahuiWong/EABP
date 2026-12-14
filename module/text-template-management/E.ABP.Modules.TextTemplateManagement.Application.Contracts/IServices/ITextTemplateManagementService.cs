using E.ABP.Modules.TextTemplateManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.TextTemplateManagement.Application.Contracts.IServices;

public interface ITextTemplateManagementService : IApplicationService, IRemoteService
{
    Task<IReadOnlyList<TextTemplateDefinitionDto>> GetDefinitionsAsync(TextTemplateDefinitionQueryInput input);

    Task<TextTemplateDefinitionDto?> GetDefinitionAsync(Guid id);

    Task<TextTemplateDefinitionDto> UpsertDefinitionAsync(UpsertTextTemplateDefinitionInput input);

    Task<bool> DeleteDefinitionAsync(Guid id);

    Task<IReadOnlyList<TextTemplateContentDto>> GetContentsAsync(TextTemplateContentQueryInput input);

    Task<TextTemplateContentDto?> GetContentAsync(Guid id);

    Task<TextTemplateContentDto> UpsertContentAsync(UpsertTextTemplateContentInput input);

    Task<bool> DeleteContentAsync(Guid id);

    Task<RenderedTextTemplateDto> RenderAsync(RenderTextTemplateInput input);
}
