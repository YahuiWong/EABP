using E.ABP.Framework.Rbac.Domain.Shared.Resources;
using E.ABP.Modules.Admin.Domain.Shared.Authorization;

namespace E.ABP.Modules.Admin.Domain.Shared.Resources;

public class AdminResourceDefinitionProvider : RbacResourceDefinitionProvider
{
    public override void Define(IRbacResourceDefinitionContext context)
    {
        context.AddResource("admin.system.user", "用户管理")
            .AddAction(AdminPermissionCodes.User.List, "列表")
            .AddAction(AdminPermissionCodes.User.Query, "查询")
            .AddAction(AdminPermissionCodes.User.Add, "新增")
            .AddAction(AdminPermissionCodes.User.Edit, "编辑")
            .AddAction(AdminPermissionCodes.User.Remove, "删除")
            .AddAction(AdminPermissionCodes.User.ResetPassword, "重置密码")
            .AddAction(AdminPermissionCodes.User.Export, "导出")
            .AddAction(AdminPermissionCodes.User.Import, "导入");

        context.AddResource("admin.system.role", "角色管理")
            .AddAction(AdminPermissionCodes.Role.List, "列表")
            .AddAction(AdminPermissionCodes.Role.Query, "查询")
            .AddAction(AdminPermissionCodes.Role.Add, "新增")
            .AddAction(AdminPermissionCodes.Role.Edit, "编辑")
            .AddAction(AdminPermissionCodes.Role.Remove, "删除");

        context.AddResource("admin.system.menu", "菜单管理")
            .AddAction(AdminPermissionCodes.Menu.List, "列表")
            .AddAction(AdminPermissionCodes.Menu.Query, "查询")
            .AddAction(AdminPermissionCodes.Menu.Add, "新增")
            .AddAction(AdminPermissionCodes.Menu.Edit, "编辑")
            .AddAction(AdminPermissionCodes.Menu.Remove, "删除");

        context.AddResource("admin.system.dept", "部门管理")
            .AddAction(AdminPermissionCodes.Dept.List, "列表")
            .AddAction(AdminPermissionCodes.Dept.Query, "查询")
            .AddAction(AdminPermissionCodes.Dept.Add, "新增")
            .AddAction(AdminPermissionCodes.Dept.Edit, "编辑")
            .AddAction(AdminPermissionCodes.Dept.Remove, "删除");

        context.AddResource("admin.system.post", "岗位管理")
            .AddAction(AdminPermissionCodes.Post.List, "列表")
            .AddAction(AdminPermissionCodes.Post.Query, "查询")
            .AddAction(AdminPermissionCodes.Post.Add, "新增")
            .AddAction(AdminPermissionCodes.Post.Edit, "编辑")
            .AddAction(AdminPermissionCodes.Post.Remove, "删除");

        context.AddResource("admin.system.tenant", "租户管理")
            .AddAction(AdminPermissionCodes.Tenant.List, "列表")
            .AddAction(AdminPermissionCodes.Tenant.Query, "查询")
            .AddAction(AdminPermissionCodes.Tenant.Edit, "编辑");

        context.AddResource("admin.system.setting", "设置管理")
            .AddAction(AdminPermissionCodes.Setting.List, "列表")
            .AddAction(AdminPermissionCodes.Setting.Query, "查询")
            .AddAction(AdminPermissionCodes.Setting.Add, "新增")
            .AddAction(AdminPermissionCodes.Setting.Edit, "编辑")
            .AddAction(AdminPermissionCodes.Setting.Remove, "删除")
            .AddAction(AdminPermissionCodes.Setting.Group, "分组");
    }
}
