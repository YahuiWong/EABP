using E.ABP.Framework.AspNetCore;
using E.ABP.Framework.AspNetCore.UnifyResult;
using E.ABP.Framework.AspNetCore.UnifyResult.Fiters;
using E.ABP.Framework.AspNetCore.UnifyResult.Providers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MyCSharp.HttpUserAgentParser.Providers;
using Shouldly;
using Volo.Abp.AspNetCore.WebClientInfo;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class AspNetCoreFrameworkOptimizationTests
{
    [Fact]
    public void RealIpProvider_Should_Parse_First_Valid_XForwardedFor_Ip()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["X-Forwarded-For"] = "10.20.30.40, 127.0.0.1";

        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var provider = new TestRealIpProvider(
            NullLogger<HttpContextWebClientInfoProvider>.Instance,
            accessor,
            new HttpUserAgentParserDefaultProvider());

        provider.ExposeClientIpAddress().ShouldBe("10.20.30.40");
    }

    [Fact]
    public void RealIpProvider_Should_Fallback_To_XRealIp_When_XForwardedFor_Invalid()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["X-Forwarded-For"] = "not-a-valid-ip";
        httpContext.Request.Headers["X-Real-IP"] = "172.16.8.9";

        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var provider = new TestRealIpProvider(
            NullLogger<HttpContextWebClientInfoProvider>.Instance,
            accessor,
            new HttpUserAgentParserDefaultProvider());

        provider.ExposeClientIpAddress().ShouldBe("172.16.8.9");
    }

    [Fact]
    public void RestfulResultProvider_Should_Adapt_StatusCode_To_200_For_Configured_Codes()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
        var settings = new UnifyResultSettingsOptions
        {
            Return200StatusCodes = [StatusCodes.Status401Unauthorized]
        };

        RESTfulResultProvider.SetResponseStatusCodes(httpContext, StatusCodes.Status401Unauthorized, settings);

        httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task SucceededFilter_Should_Handle_NonController_ActionDescriptor_Without_Exception()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IUnifyResultProvider, TestUnifyResultProvider>();
        var serviceProvider = services.BuildServiceProvider();

        var httpContext = new DefaultHttpContext
        {
            RequestServices = serviceProvider
        };
        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new ActionDescriptor(),
            new ModelStateDictionary());
        var filters = new List<IFilterMetadata>();
        var controller = new object();
        var executingContext = new ActionExecutingContext(
            actionContext,
            filters,
            new Dictionary<string, object?>(),
            controller);

        var executedContext = new ActionExecutedContext(actionContext, filters, controller)
        {
            Result = new BadRequestObjectResult(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["Email"] = ["invalid format"]
            }))
        };

        var sut = new SucceededUnifyResultFilter();
        await sut.OnActionExecutionAsync(executingContext, () => Task.FromResult(executedContext));

        executedContext.Result.ShouldBeOfType<JsonResult>();
    }

    private sealed class TestRealIpProvider : RealIpHttpContextWebClientInfoProvider
    {
        public TestRealIpProvider(
            Microsoft.Extensions.Logging.ILogger<HttpContextWebClientInfoProvider> logger,
            IHttpContextAccessor accessor,
            IHttpUserAgentParserProvider httpUserAgentParser)
            : base(logger, accessor, httpUserAgentParser)
        {
        }

        public string? ExposeClientIpAddress()
        {
            return GetClientIpAddress();
        }
    }

    private sealed class TestUnifyResultProvider : IUnifyResultProvider
    {
        public IActionResult OnException(ExceptionContext context, ExceptionMetadata metadata)
        {
            return new JsonResult(new { metadata.StatusCode, metadata.Errors });
        }

        public IActionResult OnSucceeded(ActionExecutedContext context, object? data)
        {
            return new JsonResult(new { success = true, data });
        }

        public IActionResult OnValidateFailed(ActionExecutingContext context, ValidationMetadata metadata)
        {
            return new JsonResult(new { success = false, metadata.Message });
        }

        public Task OnResponseStatusCodes(
            HttpContext context,
            int statusCode,
            UnifyResultSettingsOptions? unifyResultSettings = null)
        {
            context.Response.StatusCode = statusCode;
            return Task.CompletedTask;
        }
    }
}
