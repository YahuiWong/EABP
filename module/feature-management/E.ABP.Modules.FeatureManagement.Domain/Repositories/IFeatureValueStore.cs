namespace E.ABP.Modules.FeatureManagement.Domain.Repositories;

public interface IFeatureValueStore
{
    Task<string?> GetAsync(string featureKey, Guid? tenantId);

    Task<IDictionary<string, string>> GetAllAsync(Guid? tenantId);

    Task SetAsync(string featureKey, string value, Guid? tenantId);

    Task RemoveAsync(string featureKey, Guid? tenantId);

    Task RemoveAllAsync(string featureKey);
}
