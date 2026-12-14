namespace E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos;

public class NotificationBatchPublishInput
{
    public List<Guid> Ids { get; set; } = [];

    public bool IsPublished { get; set; } = true;
}
