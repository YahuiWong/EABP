using E.ABP.Modules.ChatManagement.Web;
using Shouldly;
using Volo.Abp.Modularity;
using Xunit;

namespace E.ABP.Modules.ChatManagement.Web.Test.IntegrationTests;

/// <summary>
/// Chat Web 模块依赖关系测试
/// 验证模块的依赖配置是否正确
/// </summary>
public class ChatWebModuleDependencyTests
{
    [Fact]
    public void ChatWebModule_Should_Depend_On_Application_Module()
    {
        var dependsOnAttribute = typeof(EABPModulesChatManagementWebModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), true)
            .OfType<DependsOnAttribute>()
            .Single();

        var dependencyNames = dependsOnAttribute.DependedTypes
            .Select(x => x.FullName)
            .ToHashSet(StringComparer.Ordinal);

        dependencyNames.ShouldContain("E.ABP.Modules.ChatManagement.Application.EABPModulesChatManagementApplicationModule");
    }

    [Fact]
    public void ChatWebModule_Should_Depend_On_SqlSugarCore_Module()
    {
        var dependsOnAttribute = typeof(EABPModulesChatManagementWebModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), true)
            .OfType<DependsOnAttribute>()
            .Single();

        var dependencyNames = dependsOnAttribute.DependedTypes
            .Select(x => x.FullName)
            .ToHashSet(StringComparer.Ordinal);

        dependencyNames.ShouldContain("E.ABP.Modules.ChatManagement.SqlSugarCore.EABPModulesChatManagementSqlSugarCoreModule");
    }

    [Fact]
    public void ChatWebModule_Should_Depend_On_AbpAspNetCoreMvc_Module()
    {
        var dependsOnAttribute = typeof(EABPModulesChatManagementWebModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), true)
            .OfType<DependsOnAttribute>()
            .Single();

        var dependencyNames = dependsOnAttribute.DependedTypes
            .Select(x => x.FullName)
            .ToHashSet(StringComparer.Ordinal);

        dependencyNames.ShouldContain("Volo.Abp.AspNetCore.Mvc.AbpAspNetCoreMvcModule");
    }

    [Fact]
    public void ChatWebModule_Should_Depend_On_AbpAutofac_Module()
    {
        var dependsOnAttribute = typeof(EABPModulesChatManagementWebModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), true)
            .OfType<DependsOnAttribute>()
            .Single();

        var dependencyNames = dependsOnAttribute.DependedTypes
            .Select(x => x.FullName)
            .ToHashSet(StringComparer.Ordinal);

        dependencyNames.ShouldContain("Volo.Abp.Autofac.AbpAutofacModule");
    }

    [Fact]
    public void ChatWebModule_Should_Depend_On_AbpAspNetCoreSerilog_Module()
    {
        var dependsOnAttribute = typeof(EABPModulesChatManagementWebModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), true)
            .OfType<DependsOnAttribute>()
            .Single();

        var dependencyNames = dependsOnAttribute.DependedTypes
            .Select(x => x.FullName)
            .ToHashSet(StringComparer.Ordinal);

        dependencyNames.ShouldContain("Volo.Abp.AspNetCore.Serilog.AbpAspNetCoreSerilogModule");
    }

    [Fact]
    public void ChatWebModule_Should_Depend_On_EABPFrameworkAspNetCore_Module()
    {
        var dependsOnAttribute = typeof(EABPModulesChatManagementWebModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), true)
            .OfType<DependsOnAttribute>()
            .Single();

        var dependencyNames = dependsOnAttribute.DependedTypes
            .Select(x => x.FullName)
            .ToHashSet(StringComparer.Ordinal);

        dependencyNames.ShouldContain("E.ABP.Framework.AspNetCore.EABPFrameworkAspNetCoreModule");
    }
}
