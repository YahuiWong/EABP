namespace E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos;

public class UpsertNotificationInput
{
    public Guid? Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string Type { get; set; } = "System";

    public bool IsPublished { get; set; }

    public string TargetScope { get; set; } = "All";

    public List<string> TargetUserIds { get; set; } = [];

    public List<string> TargetRoleNames { get; set; } = [];

    public Guid? TenantId { get; set; }
}
