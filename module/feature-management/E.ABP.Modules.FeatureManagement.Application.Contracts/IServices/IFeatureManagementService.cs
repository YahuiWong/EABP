using E.ABP.Modules.FeatureManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.FeatureManagement.Application.Contracts.IServices;

public interface IFeatureManagementService : IApplicationService, IRemoteService
{
    Task<PagedResultDto<FeatureDefinitionDto>> GetDefinitionPageAsync(FeatureDefinitionGetListInputVo input);

    Task<List<FeatureDefinitionDto>> GetDefinitionsAsync();

    Task<FeatureDefinitionDto?> GetDefinitionAsync(Guid id);

    Task<FeatureDefinitionDto> CreateDefinitionAsync(FeatureDefinitionCreateInputVo input);

    Task<FeatureDefinitionDto> UpdateDefinitionAsync(Guid id, FeatureDefinitionUpdateInputVo input);

    Task DeleteDefinitionAsync(Guid id);

    Task<List<FeatureValueDto>> GetValuesAsync(Guid? tenantId = null);

    Task<FeatureValueDto> GetValueAsync(string key, Guid? tenantId = null);

    Task SetValueAsync(SetFeatureValueInput input);

    Task<bool> IsEnabledAsync(string key, Guid? tenantId = null);
}
