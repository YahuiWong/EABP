namespace E.ABP.Framework.Settings;

public interface ISettingDefinitionContext
{
    void Add(params SettingDefinition[] definitions);

    SettingDefinition? GetOrNull(string name);

    IReadOnlyList<SettingDefinition> GetAll();
}
