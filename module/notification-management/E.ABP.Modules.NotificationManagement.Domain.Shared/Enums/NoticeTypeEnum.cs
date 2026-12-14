using System.ComponentModel;

namespace E.ABP.Modules.NotificationManagement.Domain.Shared.Enums;

public enum NoticeTypeEnum
{
    [Description("走马灯")]
    MerryGoRound = 0,

    [Description("提示弹窗")]
    Popup = 1
}
