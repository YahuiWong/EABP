namespace E.ABP.Framework.Rbac.Domain.Shared.Resources;

public class RbacResourceActionDefinitionDescriptor
{
    public string ActionCode { get; set; } = string.Empty;

    public string? DisplayName { get; set; }
}

public class RbacResourceDefinitionDescriptor
{
    public string ResourceCode { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public List<RbacResourceActionDefinitionDescriptor> Actions { get; } = [];
}
