using E.ABP.Framework.BlobStoring;

namespace E.ABP.Modules.FileManagement.Application.Providers;

public class BlobProviderResolver : IBlobProviderResolver
{
    private readonly IReadOnlyDictionary<string, IBlobProvider> _providers;

    public BlobProviderResolver(IEnumerable<IBlobProvider> providers)
    {
        _providers = providers.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);
    }

    public IBlobProvider Resolve(string providerName)
    {
        if (_providers.TryGetValue(providerName, out var provider))
        {
            return provider;
        }

        throw new UserFriendlyException($"Unsupported blob provider '{providerName}'.");
    }
}
