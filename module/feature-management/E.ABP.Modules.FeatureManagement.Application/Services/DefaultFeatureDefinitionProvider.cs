using E.ABP.Modules.FeatureManagement.Domain.Models;
using E.ABP.Modules.FeatureManagement.Domain.Providers;

namespace E.ABP.Modules.FeatureManagement.Application.Services;

public class DefaultFeatureDefinitionProvider : IFeatureDefinitionProvider
{
    private static readonly IReadOnlyList<FeatureDefinition> Definitions = new List<FeatureDefinition>
    {
        new()
        {
            Key = "System.FileUpload",
            Name = "文件上传",
            Description = "控制系统是否允许上传文件",
            DefaultValue = "true"
        },
        new()
        {
            Key = "System.AuditExport",
            Name = "审计导出",
            Description = "控制系统是否允许导出审计日志",
            DefaultValue = "false"
        },
        new()
        {
            Key = "Tenant.MaxUsers",
            Name = "租户最大用户数",
            Description = "租户可创建的用户上限",
            DefaultValue = "100"
        }
    };

    public IReadOnlyList<FeatureDefinition> GetDefinitions()
    {
        return Definitions;
    }
}
