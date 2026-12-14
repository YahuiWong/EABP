using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.WorkflowManagement.Application.Contracts.Dtos;

public class WorkflowDefinitionDto : EntityDto<Guid>
{
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }

    public DateTime LastModificationTime { get; set; }
}
