using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using E.ABP.Framework.Core.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Framework.AspNetCore.UnifyResult.Fiters;

/// <summary>
/// 规范化结构（请求成功）过滤器
/// </summary>
public class SucceededUnifyResultFilter : IAsyncActionFilter, IOrderedFilter
{
    private const int FilterOrder = 8888;
    private static readonly JsonSerializerOptions ValidationJsonSerializerOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
    private static readonly ConcurrentDictionary<MethodInfo, bool> SucceededNonUnifyCache = new();

    public int Order => FilterOrder;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var actionExecutedContext = await next();

        if (actionExecutedContext.HttpContext.IsWebSocketRequest())
        {
            return;
        }

        if (actionExecutedContext.Result is IStatusCodeActionResult statusCodeResult &&
            actionExecutedContext.Result is not BadRequestObjectResult &&
            statusCodeResult.StatusCode is { } rawStatusCode)
        {
            if (rawStatusCode < 200 || rawStatusCode > 299)
            {
                if (!CheckStatusCodeNonUnify(context.HttpContext, out var unifyResultProvider) &&
                    unifyResultProvider is not null)
                {
                    var httpContext = context.HttpContext;
                    var statusCode = rawStatusCode;

                    if (rawStatusCode == StatusCodes.Status401Unauthorized
                        && httpContext.Response.Headers.ContainsKey("access-token")
                        && httpContext.Response.Headers.ContainsKey("x-access-token"))
                    {
                        httpContext.Response.StatusCode = statusCode = StatusCodes.Status403Forbidden;
                    }

                    if (!httpContext.Response.HasStarted)
                    {
                        var options = httpContext.RequestServices
                            .GetService<IOptions<UnifyResultSettingsOptions>>()?.Value;
                        await unifyResultProvider.OnResponseStatusCodes(httpContext, statusCode, options);
                    }
                }

                return;
            }
        }

        if (actionExecutedContext.Exception != null)
        {
            return;
        }

        var actionDescriptor = context.ActionDescriptor as ControllerActionDescriptor;
        if (CheckSucceededNonUnify(actionDescriptor?.MethodInfo))
        {
            return;
        }

        var unifyResult = context.GetRequiredService<IUnifyResultProvider>();

        if (actionExecutedContext.Result is BadRequestObjectResult badRequestObjectResult)
        {
            var validationMetadata = GetValidationMetadata(badRequestObjectResult.Value);
            var result = unifyResult.OnValidateFailed(context, validationMetadata);
            if (result != null)
            {
                actionExecutedContext.Result = result;
            }

            return;
        }

        if (!CheckValidResult(actionExecutedContext.Result, out var data))
        {
            return;
        }

        actionExecutedContext.Result = unifyResult.OnSucceeded(actionExecutedContext, data);
    }

    private static ValidationMetadata GetValidationMetadata(object? errors)
    {
        ModelStateDictionary? modelState = null;
        object? validationResults = null;
        string? message = null;
        string? firstErrorMessage = null;
        string? firstErrorProperty = null;

        if (errors is IEnumerable && errors is not string)
        {
            Dictionary<string, string[]>? validationDictionary = null;

            if (errors is ModelStateDictionary modelStateErrors)
            {
                modelState = modelStateErrors;
                validationDictionary = modelStateErrors
                    .Where(u => modelStateErrors[u.Key].ValidationState == ModelValidationState.Invalid)
                    .ToDictionary(u => u.Key, u => modelStateErrors[u.Key].Errors.Select(c => c.ErrorMessage).ToArray());
            }
            else if (errors is ValidationProblemDetails validation)
            {
                validationDictionary = validation.Errors.ToDictionary(u => u.Key, u => u.Value.ToArray());
            }
            else if (errors is Dictionary<string, string[]> dicResults)
            {
                validationDictionary = dicResults;
            }

            validationResults = validationDictionary ?? errors;
            message = JsonSerializer.Serialize(validationResults, ValidationJsonSerializerOptions);

            if (validationDictionary is { Count: > 0 })
            {
                var first = validationDictionary.First();
                firstErrorProperty = first.Key;
                firstErrorMessage = first.Value.FirstOrDefault();
            }
        }
        else
        {
            validationResults = errors?.ToString();
            message = validationResults?.ToString();
            firstErrorMessage = message;
        }

        return new ValidationMetadata
        {
            ValidationResult = validationResults,
            Message = message,
            ModelState = modelState,
            FirstErrorProperty = firstErrorProperty,
            FirstErrorMessage = firstErrorMessage
        };
    }

    private static bool CheckValidResult(IActionResult? result, out object? data)
    {
        data = null;
        if (result == null)
        {
            return false;
        }

        var isDataResult = result switch
        {
            ViewResult => false,
            PartialViewResult => false,
            FileResult => false,
            ChallengeResult => false,
            SignInResult => false,
            SignOutResult => false,
            RedirectToPageResult => false,
            RedirectToRouteResult => false,
            RedirectResult => false,
            RedirectToActionResult => false,
            LocalRedirectResult => false,
            ForbidResult => false,
            ViewComponentResult => false,
            PageResult => false,
            NotFoundResult => false,
            NotFoundObjectResult => false,
            _ => true
        };

        if (isDataResult)
        {
            data = result switch
            {
                ContentResult content => content.Content,
                ObjectResult obj => obj.Value,
                JsonResult json => json.Value,
                _ => null
            };
        }

        return isDataResult;
    }

    /// <summary>
    /// 检查短路状态码（>=400）是否进行规范化处理
    /// </summary>
    /// <returns>返回 true 跳过处理，否则进行规范化处理</returns>
    internal static bool CheckStatusCodeNonUnify(HttpContext context, out IUnifyResultProvider? unifyResult)
    {
        var endpointFeature = context.Features.Get<IEndpointFeature>();
        if (endpointFeature == null)
        {
            unifyResult = null;
            return true;
        }

        var acceptHeader = context.Request.Headers.Accept.ToString();
        var isSkip = context.GetEndpoint()?.Metadata?.GetMetadata<NonUnifyAttribute>() != null
                     || endpointFeature.Endpoint?.Metadata?.GetMetadata<NonUnifyAttribute>() != null
                     || acceptHeader.Contains("odata.metadata=", StringComparison.OrdinalIgnoreCase)
                     || acceptHeader.Contains("odata.streaming=", StringComparison.OrdinalIgnoreCase);

        if (isSkip)
        {
            unifyResult = null;
            return true;
        }

        unifyResult = context.RequestServices.GetService<IUnifyResultProvider>();
        return unifyResult == null;
    }

    /// <summary>
    /// 检查请求成功是否进行规范化处理
    /// </summary>
    private static bool CheckSucceededNonUnify(MethodInfo? method)
    {
        if (method == null)
        {
            return false;
        }

        return SucceededNonUnifyCache.GetOrAdd(method, static methodInfo =>
        {
            var methodDeclaredSkip = methodInfo.CustomAttributes.Any(x =>
                typeof(NonUnifyAttribute).IsAssignableFrom(x.AttributeType) ||
                typeof(ProducesResponseTypeAttribute).IsAssignableFrom(x.AttributeType) ||
                typeof(IApiResponseMetadataProvider).IsAssignableFrom(x.AttributeType));

            if (methodDeclaredSkip)
            {
                return true;
            }

            if (methodInfo.ReflectedType?.IsDefined(typeof(NonUnifyAttribute), true) == true)
            {
                return true;
            }

            return methodInfo.DeclaringType?.Assembly.GetName().Name
                ?.StartsWith("Microsoft.AspNetCore.OData", StringComparison.Ordinal) == true;
        });
    }
}
