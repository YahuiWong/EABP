using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.WebSocket;
using E.ABP.Framework.WebSocket.Models;

namespace E.ABP.Framework.Rbac.Application.Services.Monitor
{
    public class OnlineService : ApplicationService, IOnlineService
    {
        private readonly IWebSocketConnectionService _webSocketConnectionService;

        public OnlineService(IWebSocketConnectionService webSocketConnectionService)
        {
            _webSocketConnectionService = webSocketConnectionService;
        }

        /// <summary>
        /// 动态条件获取当前在线用户
        /// </summary>
        /// <param name="online"></param>
        /// <returns></returns>
        public async Task<PagedResultDto<OnlineUserModel>> GetListAsync([FromQuery] OnlineUserModel online)
        {
            var data = await _webSocketConnectionService.GetOnlineUsersAsync();
            IEnumerable<OnlineUserModel> dataWhere = data.AsEnumerable();

            if (!string.IsNullOrEmpty(online.Ipaddr))
            {
                dataWhere = dataWhere.Where((u) => u.Ipaddr!.Contains(online.Ipaddr));
            }

            if (!string.IsNullOrEmpty(online.Username))
            {
                dataWhere = dataWhere.Where((u) => u.Username!.Contains(online.Username));
            }

            return new PagedResultDto<OnlineUserModel>()
            {
                TotalCount = data.Count,
                Items = dataWhere.ToList()
            };
        }


        /// <summary>
        /// 强制退出用户
        /// </summary>
        /// <param name="connnectionId"></param>
        /// <returns></returns>
        [HttpDelete]
        [Route("online/{connnectionId}")]
        public async Task<bool> ForceOut(string connnectionId)
        {
            return await _webSocketConnectionService.ForceOutAsync(connnectionId, "你已被强制退出！");
        }
    }
}
