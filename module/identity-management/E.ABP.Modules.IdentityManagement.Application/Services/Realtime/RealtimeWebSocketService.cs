using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Application.Services;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.WebSocket;
using E.ABP.Framework.WebSocket.Caches;
using E.ABP.Framework.WebSocket.Dtos;
using E.ABP.Framework.WebSocket.Options;

namespace E.ABP.Framework.Rbac.Application.Services.Realtime;

public class RealtimeWebSocketService : ApplicationService, IRealtimeWebSocketService
{
    private readonly IWebSocketTicketService _webSocketTicketService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly WebSocketOptions _webSocketOptions;

    public RealtimeWebSocketService(
        IWebSocketTicketService webSocketTicketService,
        IHttpContextAccessor httpContextAccessor,
        IOptions<WebSocketOptions> webSocketOptions)
    {
        _webSocketTicketService = webSocketTicketService;
        _httpContextAccessor = httpContextAccessor;
        _webSocketOptions = webSocketOptions.Value;
    }

    [Authorize]
    [HttpPost("realtime/ws/pre-connect")]
    public async Task<WebSocketPreConnectOutputDto> PostPreConnectAsync()
    {
        if (CurrentUser.Id is null || !CurrentUser.IsAuthenticated)
        {
            throw new UserFriendlyException("当前用户未登录");
        }

        var httpContext = _httpContextAccessor.HttpContext;
        var loginInfo = httpContext is null ? null : new SysLoginLogAggregateRoot().GetInfoByHttpContext(httpContext);
        var now = DateTime.UtcNow;

        var issueResult = await _webSocketTicketService.IssueAsync(
            new WebSocketTicketCacheItem
            {
                UserId = CurrentUser.Id,
                TenantId = CurrentUser.TenantId,
                Roles = CurrentUser.Roles?.ToList() ?? [],
                Username = CurrentUser.UserName ?? CurrentUser.Name ?? CurrentUser.Id.Value.ToString("N"),
                Ipaddr = loginInfo?.LoginIp,
                LoginLocation = loginInfo?.LoginLocation,
                Browser = loginInfo?.Browser,
                Os = loginInfo?.Os,
                CreationTime = now
            });

        return new WebSocketPreConnectOutputDto
        {
            Ticket = issueResult.Ticket,
            WsUrl = BuildWebSocketUrl(httpContext),
            ExpiresInSeconds = issueResult.ExpiresInSeconds,
            ExpiresAt = issueResult.ExpiresAt
        };
    }

    private string BuildWebSocketUrl(HttpContext? httpContext)
    {
        // Prefer explicit PublicWsUrl if configured (e.g. for external access)
        if (!string.IsNullOrWhiteSpace(_webSocketOptions.PublicWsUrl))
        {
            return _webSocketOptions.PublicWsUrl.Trim();
        }

        var path = NormalizePath(_webSocketOptions.Path);
        if (httpContext?.Request is null || !httpContext.Request.Host.HasValue)
        {
            // Return relative path for proxied environments (Nginx → Gateway → admin-web).
            // The browser will connect to the same origin, which Nginx proxies through.
            return path;
        }

        var scheme = httpContext.Request.IsHttps ? "wss" : "ws";
        var host = httpContext.Request.Host.Value;
        var pathBase = httpContext.Request.PathBase.HasValue ? httpContext.Request.PathBase.Value : string.Empty;

        // When behind a reverse proxy (Nginx), the browser-facing URL uses the same scheme/host as the request.
        // Return a relative path so the browser connects through the proxy chain.
        return path;
    }

    private static string NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "/ws";
        }

        return path.StartsWith('/') ? path : $"/{path}";
    }
}
