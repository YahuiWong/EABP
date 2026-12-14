namespace E.ABP.Framework.Settings;

public interface ISettingDefinitionContributor
{
    void Define(SettingDefinitionContext context);
}
