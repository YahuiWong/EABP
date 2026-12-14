using Volo.Abp.DependencyInjection;

namespace E.ABP.Framework.Settings;

public abstract class SettingDefinitionProvider : ISettingDefinitionProvider, ISettingDefinitionContributor, ITransientDependency
{
    public abstract void Define(ISettingDefinitionContext context);

    public void Define(SettingDefinitionContext context)
    {
        Define((ISettingDefinitionContext)context);
    }
}
