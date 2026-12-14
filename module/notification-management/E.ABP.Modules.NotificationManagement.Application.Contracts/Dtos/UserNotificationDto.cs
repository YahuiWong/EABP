namespace E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos;

public class UserNotificationDto : NotificationDto
{
    public bool IsRead { get; set; }

    public DateTime? ReadTime { get; set; }
}
