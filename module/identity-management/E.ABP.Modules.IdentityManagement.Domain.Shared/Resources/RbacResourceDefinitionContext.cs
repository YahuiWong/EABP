namespace E.ABP.Framework.Rbac.Domain.Shared.Resources;

public class RbacResourceDefinitionBuilder
{
    private readonly RbacResourceDefinitionDescriptor _descriptor;

    internal RbacResourceDefinitionBuilder(RbacResourceDefinitionDescriptor descriptor)
    {
        _descriptor = descriptor;
    }

    public RbacResourceDefinitionBuilder AddAction(string actionCode, string? displayName = null)
    {
        if (string.IsNullOrWhiteSpace(actionCode))
        {
            return this;
        }

        if (_descriptor.Actions.Any(x => string.Equals(x.ActionCode, actionCode, StringComparison.OrdinalIgnoreCase)))
        {
            return this;
        }

        _descriptor.Actions.Add(new RbacResourceActionDefinitionDescriptor
        {
            ActionCode = actionCode.Trim(),
            DisplayName = displayName
        });

        return this;
    }
}

public class RbacResourceDefinitionContext : IRbacResourceDefinitionContext
{
    private readonly Dictionary<string, RbacResourceDefinitionDescriptor> _resources = new(StringComparer.OrdinalIgnoreCase);

    public RbacResourceDefinitionBuilder AddResource(string resourceCode, string displayName, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(resourceCode))
        {
            throw new ArgumentException("Resource code can not be empty.", nameof(resourceCode));
        }

        var normalizedCode = resourceCode.Trim();
        if (!_resources.TryGetValue(normalizedCode, out var descriptor))
        {
            descriptor = new RbacResourceDefinitionDescriptor
            {
                ResourceCode = normalizedCode,
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? normalizedCode : displayName.Trim(),
                Description = description
            };
            _resources[normalizedCode] = descriptor;
        }

        return new RbacResourceDefinitionBuilder(descriptor);
    }

    public IReadOnlyList<RbacResourceDefinitionDescriptor> Build()
    {
        var output = new List<RbacResourceDefinitionDescriptor>(_resources.Count);
        foreach (var resource in _resources.Values.OrderBy(x => x.ResourceCode, StringComparer.OrdinalIgnoreCase))
        {
            var cloned = new RbacResourceDefinitionDescriptor
            {
                ResourceCode = resource.ResourceCode,
                DisplayName = resource.DisplayName,
                Description = resource.Description
            };

            foreach (var action in resource.Actions.OrderBy(x => x.ActionCode, StringComparer.OrdinalIgnoreCase))
            {
                cloned.Actions.Add(new RbacResourceActionDefinitionDescriptor
                {
                    ActionCode = action.ActionCode,
                    DisplayName = action.DisplayName
                });
            }

            output.Add(cloned);
        }

        return output;
    }
}
