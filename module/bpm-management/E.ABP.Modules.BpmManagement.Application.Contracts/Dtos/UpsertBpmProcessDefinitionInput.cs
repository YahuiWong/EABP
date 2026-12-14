namespace E.ABP.Modules.BpmManagement.Application.Contracts.Dtos;

public class UpsertBpmProcessDefinitionInput
{
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;
}
