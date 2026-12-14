using E.ABP.Modules.FeatureManagement.Domain.Models;

namespace E.ABP.Modules.FeatureManagement.Domain.Repositories;

public interface IFeatureDefinitionStore
{
    Task<IReadOnlyList<FeatureDefinition>> GetListAsync(string? key, string? name, int skipCount, int maxResultCount);

    Task<int> GetCountAsync(string? key, string? name);

    Task<IReadOnlyList<FeatureDefinition>> GetAllAsync();

    Task<FeatureDefinition?> FindByIdAsync(Guid id);

    Task<FeatureDefinition?> FindByKeyAsync(string key);

    Task<FeatureDefinition> InsertAsync(FeatureDefinition entity);

    Task<FeatureDefinition> UpdateAsync(FeatureDefinition entity);

    Task DeleteAsync(Guid id);
}
