using Volo.Abp.Application.Services;
using E.ABP.Framework.WebSocket.Dtos;

namespace E.ABP.Framework.Rbac.Application.Contracts.IServices;

public interface IRealtimeWebSocketService : IApplicationService
{
    Task<WebSocketPreConnectOutputDto> PostPreConnectAsync();
}
