using Volo.Abp.Application.Dtos;
using E.ABP.Framework.WebSocket.Models;

namespace E.ABP.Framework.Rbac.Application.Contracts.IServices
{
    public interface IOnlineService
    {
      Task< PagedResultDto<OnlineUserModel>> GetListAsync(OnlineUserModel online);
    }
}
