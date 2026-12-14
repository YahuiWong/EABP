using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using E.ABP.Framework.Rbac.Domain.Shared.Options;

namespace E.ABP.Framework.Rbac.Domain.Authorization.Engines;

public class RbacAuthorizationEngineResolver : IRbacAuthorizationEngineResolver, ITransientDependency
{
    private readonly IReadOnlyDictionary<string, IRbacAuthorizationEngine> _engineLookup;
    private readonly RbacAuthorizationOptions _options;
    private readonly ILogger<RbacAuthorizationEngineResolver> _logger;

    public RbacAuthorizationEngineResolver(
        IEnumerable<IRbacAuthorizationEngine> engines,
        IOptions<RbacAuthorizationOptions> options,
        ILogger<RbacAuthorizationEngineResolver> logger)
    {
        _engineLookup = engines.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);
        _options = options.Value;
        _logger = logger;
    }

    public IRbacAuthorizationEngine Resolve()
    {
        var configured = _options.Engine?.Trim();
        if (!string.IsNullOrWhiteSpace(configured) &&
            _engineLookup.TryGetValue(configured, out var configuredEngine))
        {
            return configuredEngine;
        }

        if (_engineLookup.TryGetValue(RbacAuthorizationEngineNames.Native, out var nativeEngine))
        {
            if (!string.IsNullOrWhiteSpace(configured))
            {
                _logger.LogWarning("RBAC authorization engine \"{Engine}\" not found. Falling back to Native.", configured);
            }

            return nativeEngine;
        }

        var firstEngine = _engineLookup.Values.FirstOrDefault();
        if (firstEngine is not null)
        {
            return firstEngine;
        }

        throw new InvalidOperationException("No RBAC authorization engine is registered.");
    }
}
