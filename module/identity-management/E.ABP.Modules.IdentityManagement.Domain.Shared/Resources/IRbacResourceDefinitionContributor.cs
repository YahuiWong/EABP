using Volo.Abp.DependencyInjection;

namespace E.ABP.Framework.Rbac.Domain.Shared.Resources;

public interface IRbacResourceDefinitionContext
{
    RbacResourceDefinitionBuilder AddResource(string resourceCode, string displayName, string? description = null);
}

public interface IRbacResourceDefinitionContributor
{
    void Define(RbacResourceDefinitionContext context);
}

public interface IRbacResourceDefinitionProvider : IRbacResourceDefinitionContributor
{
    void Define(IRbacResourceDefinitionContext context);
}

public abstract class RbacResourceDefinitionProvider : IRbacResourceDefinitionProvider, IRbacResourceDefinitionContributor, ITransientDependency
{
    public abstract void Define(IRbacResourceDefinitionContext context);

    public void Define(RbacResourceDefinitionContext context)
    {
        Define((IRbacResourceDefinitionContext)context);
    }
}
