using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class AdminHostSmokeContractTests : AdminWebHostSmokeTestBase
{
    [Fact]
    public void Admin_Host_Should_Register_Key_Api_App_Route_Prefixes()
    {
        var routeTemplates = GetRequiredService<IActionDescriptorCollectionProvider>()
            .ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .Select(descriptor => descriptor.AttributeRouteInfo?.Template)
            .Where(template => !string.IsNullOrWhiteSpace(template))
            .Select(template => template!.Trim().TrimStart('/').ToLowerInvariant())
            .Distinct()
            .ToList();

        routeTemplates.Any(template => template.StartsWith("api/app/account")).ShouldBeTrue();
        routeTemplates.Any(template => template.StartsWith("api/app/menu")).ShouldBeTrue();
        routeTemplates.Any(template => template.StartsWith("api/app/config")).ShouldBeTrue();
        routeTemplates.Any(template => template.StartsWith("api/app/setting-management")).ShouldBeTrue();
        routeTemplates.Any(template => template.StartsWith("api/app/feature-management")).ShouldBeTrue();
        routeTemplates.Any(template => template.StartsWith("api/app/notification-management")).ShouldBeTrue();
        routeTemplates.Any(template => template.StartsWith("api/app/openiddict-management")).ShouldBeTrue();
        routeTemplates.Any(template => template.StartsWith("api/app/payment-management")).ShouldBeTrue();
        routeTemplates.Any(template => template.StartsWith("api/app/workflow-management")).ShouldBeTrue();
        routeTemplates.Any(template => template.StartsWith("api/app/report-management")).ShouldBeTrue();
        routeTemplates.Any(template => template.StartsWith("api/app/text-template-management")).ShouldBeTrue();
    }

    [Fact]
    public void Admin_Host_Should_Register_Menu_And_Account_Action_Contracts()
    {
        var actions = GetRequiredService<IActionDescriptorCollectionProvider>()
            .ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .Select(descriptor => new
            {
                Template = descriptor.AttributeRouteInfo?.Template?.Trim().TrimStart('/').ToLowerInvariant(),
                Action = descriptor.ActionName,
                Controller = descriptor.ControllerName,
            })
            .Where(item => !string.IsNullOrWhiteSpace(item.Template))
            .ToList();

        actions.Any(item => item.Template == "api/app/account").ShouldBeTrue();
        actions.Any(item => item.Template!.StartsWith("api/app/account/captcha")).ShouldBeTrue();
        actions.Any(item => item.Template == "api/app/menu/list").ShouldBeTrue();
        actions.Any(item => item.Template == "api/app/menu/options").ShouldBeTrue();
    }
}
