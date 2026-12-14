namespace E.ABP.Modules.WorkflowManagement.Application.Contracts.Dtos;

public class UpsertWorkflowDefinitionInput
{
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;
}
