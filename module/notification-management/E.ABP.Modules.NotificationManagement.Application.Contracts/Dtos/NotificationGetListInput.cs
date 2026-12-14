namespace E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos;

public class NotificationGetListInput
{
    public string? Keyword { get; set; }

    public bool? IsPublished { get; set; }

    public Guid? TenantId { get; set; }

    public string? TargetScope { get; set; }
}
