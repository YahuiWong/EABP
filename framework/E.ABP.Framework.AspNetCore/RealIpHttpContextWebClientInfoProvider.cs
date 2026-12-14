using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using MyCSharp.HttpUserAgentParser.Providers;
using Volo.Abp.AspNetCore.WebClientInfo;

namespace E.ABP.Framework.AspNetCore;

/// <summary>
/// 真实IP地址提供程序,支持代理服务器场景
/// </summary>
public class RealIpHttpContextWebClientInfoProvider : HttpContextWebClientInfoProvider
{
    private const string XForwardedForHeader = "X-Forwarded-For";
    private const string XRealIpHeader = "X-Real-IP";

    /// <summary>
    /// 初始化真实IP地址提供程序的新实例
    /// </summary>
    public RealIpHttpContextWebClientInfoProvider(
        ILogger<HttpContextWebClientInfoProvider> logger,
        IHttpContextAccessor httpContextAccessor,
        IHttpUserAgentParserProvider httpUserAgentParser) 
        : base(logger, httpContextAccessor, httpUserAgentParser)
    {
    }

    /// <summary>
    /// 获取客户端IP地址,优先从X-Forwarded-For头部获取
    /// </summary>
    /// <returns>客户端IP地址</returns>
    protected override string? GetClientIpAddress()
    {
        try
        {
            var httpContext = HttpContextAccessor.HttpContext;
            if (httpContext == null)
            {
                return null;
            }

            var headers = httpContext.Request?.Headers;
            if (TryGetForwardedAddress(headers, out var forwardedAddress))
            {
                return forwardedAddress.ToString();
            }

            return httpContext.Connection.RemoteIpAddress?.ToString();
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "获取客户端IP地址时发生异常");
            return null;
        }
    }

    private static bool TryGetForwardedAddress(IHeaderDictionary? headers, out IPAddress address)
    {
        address = IPAddress.None;
        if (headers == null)
        {
            return false;
        }

        if (headers.TryGetValue(XForwardedForHeader, out var forwardedValues))
        {
            var firstForwarded = forwardedValues.ToString()
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault();

            if (IPAddress.TryParse(firstForwarded, out var parsedForwardedAddress))
            {
                address = parsedForwardedAddress;
                return true;
            }
        }

        if (headers.TryGetValue(XRealIpHeader, out var realIpValues)
            && IPAddress.TryParse(realIpValues.ToString(), out var parsedRealAddress))
        {
            address = parsedRealAddress;
            return true;
        }

        return false;
    }
}
