namespace E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos;

public class UserNotificationGetListInput
{
    public string? Keyword { get; set; }

    public bool? IsRead { get; set; }
}
