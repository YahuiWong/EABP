namespace E.ABP.Modules.Admin.Domain.Shared.Authorization;

public static class AdminPermissionCodes
{
    public static class User
    {
        public const string List = "system:user:list";
        public const string Query = "system:user:query";
        public const string Add = "system:user:add";
        public const string Edit = "system:user:edit";
        public const string Remove = "system:user:remove";
        public const string ResetPassword = "system:user:resetPwd";
        public const string Export = "system:user:export";
        public const string Import = "system:user:import";
    }

    public static class Role
    {
        public const string List = "system:role:list";
        public const string Query = "system:role:query";
        public const string Add = "system:role:add";
        public const string Edit = "system:role:edit";
        public const string Remove = "system:role:remove";
    }

    public static class Menu
    {
        public const string List = "system:menu:list";
        public const string Query = "system:menu:query";
        public const string Add = "system:menu:add";
        public const string Edit = "system:menu:edit";
        public const string Remove = "system:menu:remove";
    }

    public static class Dept
    {
        public const string List = "system:dept:list";
        public const string Query = "system:dept:query";
        public const string Add = "system:dept:add";
        public const string Edit = "system:dept:edit";
        public const string Remove = "system:dept:remove";
    }

    public static class Post
    {
        public const string List = "system:post:list";
        public const string Query = "system:post:query";
        public const string Add = "system:post:add";
        public const string Edit = "system:post:edit";
        public const string Remove = "system:post:remove";
    }

    public static class Tenant
    {
        public const string List = "system:tenant:list";
        public const string Query = "system:tenant:query";
        public const string Edit = "system:tenant:edit";
    }

    public static class Setting
    {
        public const string List = "system:setting:list";
        public const string Query = "system:setting:query";
        public const string Add = "system:setting:add";
        public const string Edit = "system:setting:edit";
        public const string Remove = "system:setting:remove";
        public const string Group = "system:setting:group";
    }
}
