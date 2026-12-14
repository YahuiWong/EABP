namespace E.ABP.Framework.Rbac.Domain.Shared.Resources;

public interface IRbacResourceDefinitionDescriptorProvider
{
    IReadOnlyList<RbacResourceDefinitionDescriptor> GetResources();
}
