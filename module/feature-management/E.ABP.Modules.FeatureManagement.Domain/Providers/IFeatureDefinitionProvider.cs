using E.ABP.Modules.FeatureManagement.Domain.Models;

namespace E.ABP.Modules.FeatureManagement.Domain.Providers;

public interface IFeatureDefinitionProvider
{
    IReadOnlyList<FeatureDefinition> GetDefinitions();
}
