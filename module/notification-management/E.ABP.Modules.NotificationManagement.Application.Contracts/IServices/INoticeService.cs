using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos.Notice;

namespace E.ABP.Modules.NotificationManagement.Application.Contracts.IServices;

public interface INoticeService : IEABPCrudAppService<NoticeGetOutputDto, NoticeGetListOutputDto, Guid, NoticeGetListInput, NoticeCreateInput, NoticeUpdateInput>
{
}
