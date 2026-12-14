using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Modules.AdminManagement.SqlSugarCore.DataSeeds
{
    public class MenuPureDataSeed : IDataSeedContributor, ITransientDependency
    {
        private ISqlSugarRepository<SysMenuAggregateRoot> _repository;
        private IGuidGenerator _guidGenerator;
        public MenuPureDataSeed(ISqlSugarRepository<SysMenuAggregateRoot> repository, IGuidGenerator guidGenerator)
        {
            _repository = repository;
            _guidGenerator = guidGenerator;
        }

        public async Task SeedAsync(DataSeedContext context)
        {
            var systemMenu = await _repository._DbQueryable
                .Where(x => x.MenuName == "系统管理")
                .FirstAsync();

            if (systemMenu is null)
            {
                await _repository.InsertManyAsync(GetSeedData());
                systemMenu = await _repository._DbQueryable
                    .Where(x => x.MenuName == "系统管理")
                    .FirstAsync();
            }

            if (systemMenu is null)
            {
                return;
            }

            await EnsureEnterpriseModuleMenusAsync(systemMenu.Id);
        }
        public List<SysMenuAggregateRoot> GetSeedData()
        {
            List<SysMenuAggregateRoot> entities = new List<SysMenuAggregateRoot>();
            //系统管理
            SysMenuAggregateRoot system = new SysMenuAggregateRoot(_guidGenerator.Create(), Guid.Empty)
            {
                MenuName = "系统管理",
                MenuType = MenuTypeEnum.Catalogue,
                RouterPath = "/system",
                MenuIcon = "ri:settings-3-line",
                OrderNum = 100,
                Component = "Layout",
                Visible = true,
            };
            entities.Add(system);

            //系统监控
            SysMenuAggregateRoot monitoring = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "系统监控",
                MenuType = MenuTypeEnum.Catalogue,
                RouterPath = "/monitor",
                MenuIcon = "ep:monitor",
                OrderNum = 99,
                Component = "Layout",
                Visible = true,
            };
            entities.Add(monitoring);


            //在线用户
            SysMenuAggregateRoot online = new SysMenuAggregateRoot(_guidGenerator.Create(), monitoring.Id)
            {
                MenuName = "在线用户",
                PermissionCode = "monitor:online:list",
                MenuType = MenuTypeEnum.Menu,
                RouterPath = "/monitor/online-user",
                MenuIcon = "ri:user-voice-line",
                OrderNum = 100,
                RouterName = "OnlineUser",
                Component = "monitor/online/index",
                Visible = true,
            };
            entities.Add(online);


            //E.ABP框架
            SysMenuAggregateRoot guide = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "E.ABP框架",
                MenuType = MenuTypeEnum.Catalogue,
                // 指向本仓库自身，作为菜单外链的示例。
                RouterPath = "https://github.com/YahuiWong/EABP",
                // IsLink = true,
                MenuIcon = "ri:at-line",
                OrderNum = 90,
                Component = null
                ,Visible = true,
            };
            entities.Add(guide);

            //用户管理
            SysMenuAggregateRoot user = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "用户管理",
                PermissionCode = "system:user:list",
                MenuType = MenuTypeEnum.Menu,
                RouterPath = "/system/user",
                MenuIcon = "ri:admin-line",
                OrderNum = 100,
                ParentId = system.Id,
                RouterName = "SystemUser"
                ,Component = "system/user/index"
                ,Visible = true,
            };
            entities.Add(user);

            SysMenuAggregateRoot userQuery = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "用户查询",
                PermissionCode = "system:user:query",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = user.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(userQuery);

            SysMenuAggregateRoot userAdd = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "用户新增",
                PermissionCode = "system:user:add",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = user.Id,
                IsDeleted = false,
                Visible = true,
            };
            entities.Add(userAdd);

            SysMenuAggregateRoot userEdit = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "用户修改",
                PermissionCode = "system:user:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = user.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(userEdit);

            SysMenuAggregateRoot userRemove = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "用户删除",
                PermissionCode = "system:user:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = user.Id,
                IsDeleted = false,
                Visible = true,
            };
            entities.Add(userRemove);


            //字典管理
            SysMenuAggregateRoot dict = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "字典管理",
                PermissionCode = "system:dict:list",
                MenuType = MenuTypeEnum.Menu,
                RouterPath = "/system/dict",
                MenuIcon = "ri:admin-line",
                OrderNum = 100,
                ParentId = system.Id,
                RouterName = "SystemDict"
                ,Component = "system/dict/index"
                ,Visible = true,
            };
            entities.Add(dict);

            SysMenuAggregateRoot dictQuery = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "字典查询",
                PermissionCode = "system:dict:query",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = dict.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(dictQuery);

            SysMenuAggregateRoot dictAdd = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "字典新增",
                PermissionCode = "system:dict:add",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = dict.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(dictAdd);

            SysMenuAggregateRoot dictEdit = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "字典修改",
                PermissionCode = "system:dict:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = dict.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(dictEdit);

            SysMenuAggregateRoot dictRemove = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "字典删除",
                PermissionCode = "system:dict:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = dict.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(dictRemove);

            //字典元素管理
           SysMenuAggregateRoot dictitem = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "字典元素管理",
                PermissionCode = "system:dictitem:list",
                MenuType = MenuTypeEnum.Menu,
                RouterPath = "/system/dictitem",
                MenuIcon = "ri:admin-line",
                OrderNum = 100,
                ParentId = system.Id,
                RouterName = "SystemDictItem",
                Component = "system/dict/dict-item",
                Visible = false,
            };
            entities.Add(dictitem);

            SysMenuAggregateRoot dictitemQuery = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "字典元素查询",
                PermissionCode = "system:dictitem:query",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = dictitem.Id,
                IsDeleted = false,
                Visible = false,
            };
            entities.Add(dictitemQuery);

            SysMenuAggregateRoot dictitemAdd = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "字典元素新增",
                PermissionCode = "system:dictitem:add",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = dictitem.Id,
                IsDeleted = false,
                Visible = false,
            };
            entities.Add(dictitemAdd);

            SysMenuAggregateRoot dictitemEdit = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "字典元素修改",
                PermissionCode = "system:dictitem:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = dictitem.Id,
                IsDeleted = false,
                Visible = false,
            };
            entities.Add(dictitemEdit);

            SysMenuAggregateRoot dictitemRemove = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "字典元素删除",
                PermissionCode = "system:dictitem:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = dictitem.Id,
                IsDeleted = false,
                Visible = false,
            };
            entities.Add(dictitemRemove);

            
            SysMenuAggregateRoot userResetPwd = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "重置密码",
                PermissionCode = "system:user:resetPwd",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = user.Id,
                IsDeleted = false
            };
            entities.Add(userResetPwd);

            SysMenuAggregateRoot userExport = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "用户导出",
                PermissionCode = "system:user:export",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = user.Id,
                IsDeleted = false,
                Visible = false,
            };
            entities.Add(userExport);

            SysMenuAggregateRoot userImport = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "用户导入",
                PermissionCode = "system:user:import",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = user.Id,
                IsDeleted = false,
                Visible = false,
            };
            entities.Add(userImport);


            //角色管理
            SysMenuAggregateRoot role = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "角色管理",
                PermissionCode = "system:role:list",
                MenuType = MenuTypeEnum.Menu,
                RouterPath = "/system/role",
                MenuIcon = "ri:admin-fill",
                OrderNum = 99,
                ParentId = system.Id,
                Component = "system/role/index",
                RouterName = "SystemRole"
                ,Visible = true,
            };
            entities.Add(role);

            SysMenuAggregateRoot roleQuery = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "角色查询",
                PermissionCode = "system:role:query",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = role.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(roleQuery);

            SysMenuAggregateRoot roleAdd = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "角色新增",
                PermissionCode = "system:role:add",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = role.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(roleAdd);

            SysMenuAggregateRoot roleEdit = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "角色修改",
                PermissionCode = "system:role:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = role.Id,
                IsDeleted = false
            };
            entities.Add(roleEdit);

            SysMenuAggregateRoot roleRemove = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "角色删除",
                PermissionCode = "system:role:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = role.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(roleRemove);


            //菜单管理
            SysMenuAggregateRoot menu = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "菜单管理",
                PermissionCode = "system:menu:list",
                MenuType = MenuTypeEnum.Menu,
                RouterPath = "/system/menu/index",
                MenuIcon = "ep:menu",
                OrderNum = 98,
                ParentId = system.Id,
                Component = "system/menu/index",
                RouterName = "SystemMenu"
                ,Visible = true,
            };
            entities.Add(menu);

            SysMenuAggregateRoot menuQuery = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "菜单查询",
                PermissionCode = "system:menu:query",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = menu.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(menuQuery);

            SysMenuAggregateRoot menuAdd = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "菜单新增",
                PermissionCode = "system:menu:add",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = menu.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(menuAdd);

            SysMenuAggregateRoot menuEdit = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "菜单修改",
                PermissionCode = "system:menu:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = menu.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(menuEdit);

            SysMenuAggregateRoot menuRemove = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "菜单删除",
                PermissionCode = "system:menu:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = menu.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(menuRemove);

            //部门管理
            SysMenuAggregateRoot dept = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "部门管理",
                PermissionCode = "system:dept:list",
                MenuType = MenuTypeEnum.Menu,
                RouterPath = "/system/dept/index",
                MenuIcon = "ri:git-branch-line",
                OrderNum = 97,
                ParentId = system.Id,
                Component = "system/dept/index",
                RouterName = "SystemDept"
                ,Visible = true,
            };
            entities.Add(dept);

            SysMenuAggregateRoot deptQuery = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "部门查询",
                PermissionCode = "system:dept:query",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = dept.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(deptQuery);

            SysMenuAggregateRoot deptAdd = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "部门新增",
                PermissionCode = "system:dept:add",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = dept.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(deptAdd);

            SysMenuAggregateRoot deptEdit = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "部门修改",
                PermissionCode = "system:dept:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = dept.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(deptEdit);

            SysMenuAggregateRoot deptRemove = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "部门删除",
                PermissionCode = "system:dept:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = dept.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(deptRemove);



            //岗位管理
            SysMenuAggregateRoot post = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "岗位管理",
                PermissionCode = "system:post:list",
                MenuType = MenuTypeEnum.Menu,
                RouterPath = "/system/post/index",
                MenuIcon = "ant-design:deployment-unit-outlined",
                OrderNum = 96,
                ParentId = system.Id,
                Component = "system/post/index",
                RouterName = "SystemPost"
                ,Visible = true,
            };
            entities.Add(post);

            SysMenuAggregateRoot postQuery = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "岗位查询",
                PermissionCode = "system:post:query",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = post.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(postQuery);

            SysMenuAggregateRoot postAdd = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "岗位新增",
                PermissionCode = "system:post:add",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = post.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(postAdd);

            SysMenuAggregateRoot postEdit = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "岗位修改",
                PermissionCode = "system:post:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = post.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(postEdit);

            SysMenuAggregateRoot postRemove = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "岗位删除",
                PermissionCode = "system:post:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = post.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(postRemove);


            //操作日志
            SysMenuAggregateRoot operationLog = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "操作日志",
                PermissionCode = "monitor:operlog:list",
                MenuType = MenuTypeEnum.Menu,
                RouterPath = "/monitor/operation-logs",
                MenuIcon = "ri:history-fill",
                OrderNum = 100,
                ParentId = monitoring.Id,
                RouterName = "OperationLog",
                Component = "monitor/logs/operation/index"
                ,Visible = true,
            };
            entities.Add(operationLog);

            SysMenuAggregateRoot operationLogQuery = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "操作查询",
                PermissionCode = "monitor:operlog:query",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = operationLog.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(operationLogQuery);

            SysMenuAggregateRoot operationLogRemove = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "操作删除",
                PermissionCode = "monitor:operlog:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = operationLog.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(operationLogRemove);


            //登录日志
            SysMenuAggregateRoot loginLog = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "登录日志",
                PermissionCode = "monitor:logininfor:list",
                MenuType = MenuTypeEnum.Menu,
                RouterPath = "/monitor/login-logs",
                Visible = true,
                // IsLink = false,
                KeepAlive = true,
                Component = "monitor/logs/login/index",
                MenuIcon = "ri:window-line",
                OrderNum = 100,
                ParentId = monitoring.Id,
                RouterName = "LoginLog",
                
            };
            entities.Add(loginLog);

            SysMenuAggregateRoot loginLogQuery = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "登录查询",
                PermissionCode = "monitor:logininfor:query",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = loginLog.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(loginLogQuery);

            SysMenuAggregateRoot loginLogRemove = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "登录删除",
                PermissionCode = "monitor:logininfor:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = loginLog.Id,
                IsDeleted = false,
                Visible = true,

            };
            entities.Add(loginLogRemove);

            //参数设置
            SysMenuAggregateRoot config = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "参数设置",
                PermissionCode = "system:config:list",
                MenuType = MenuTypeEnum.Menu,
                RouterName = "Config",
                RouterPath = "config",
                Visible = true,
                // IsLink = false,
                KeepAlive = true,
                Component = "system/config/index",
                MenuIcon = "ri:edit-box-line",
                OrderNum = 94,
                ParentId = system.Id,
                IsDeleted = false
            };
            entities.Add(config);

            SysMenuAggregateRoot configQuery = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "参数查询",
                PermissionCode = "system:config:query",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = config.Id,
                IsDeleted = false,
                Visible = true,
            };
            entities.Add(configQuery);

            SysMenuAggregateRoot configAdd = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "参数新增",
                PermissionCode = "system:config:add",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = config.Id,
                IsDeleted = false,
                Visible = true,
            };
            entities.Add(configAdd);

            SysMenuAggregateRoot configEdit = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "参数修改",
                PermissionCode = "system:config:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = config.Id,
                IsDeleted = false,
                Visible = true,
            };
            entities.Add(configEdit);

            SysMenuAggregateRoot configRemove = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "参数删除",
                PermissionCode = "system:config:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = config.Id,
                IsDeleted = false,
                Visible = true,
            };
            entities.Add(configRemove);

            //通知公告
            SysMenuAggregateRoot notice = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "通知公告",
                PermissionCode = "system:notice:list",
                MenuType = MenuTypeEnum.Menu,
                RouterName = "notice",
                RouterPath = "notice",
                Visible = true,
                // IsLink = false,
                KeepAlive = true,
                Component = "system/notice/index",
                MenuIcon = "ri:edit-box-line",
                OrderNum = 94,
                ParentId = system.Id,
                IsDeleted = false
            };
            entities.Add(notice);

            SysMenuAggregateRoot noticeQuery = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "通知公告查询",
                PermissionCode = "system:notice:query",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = notice.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(noticeQuery);

            SysMenuAggregateRoot noticeAdd = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "通知公告新增",
                PermissionCode = "system:notice:add",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = notice.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(noticeAdd);

            SysMenuAggregateRoot noticeEdit = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "通知公告修改",
                PermissionCode = "system:notice:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = notice.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(noticeEdit);

            SysMenuAggregateRoot noticeRemove = new SysMenuAggregateRoot(_guidGenerator.Create())
            {

                MenuName = "通知公告删除",
                PermissionCode = "system:notice:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = notice.Id,
                IsDeleted = false
                ,Visible = true,
            };
            entities.Add(noticeRemove);
            //租户管理
            SysMenuAggregateRoot tenant = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "租户管理",
                PermissionCode = "system:tenant:list",
                MenuType = MenuTypeEnum.Menu,
                RouterName = "tenant",
                RouterPath = "tenant",
                Visible = true,
                KeepAlive = true,
                Component = "system/tenant/index",
                MenuIcon = "ri:community-line",
                OrderNum = 93,
                ParentId = system.Id,
                IsDeleted = false
            };
            entities.Add(tenant);

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "租户查询",
                PermissionCode = "system:tenant:query",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = tenant.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "租户编辑",
                PermissionCode = "system:tenant:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 101,
                ParentId = tenant.Id,
                IsDeleted = false,
                Visible = true,
            });

            //功能管理
            SysMenuAggregateRoot feature = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "功能管理",
                PermissionCode = "system:feature:list",
                MenuType = MenuTypeEnum.Menu,
                RouterName = "feature",
                RouterPath = "feature",
                Visible = true,
                KeepAlive = true,
                Component = "system/feature/index",
                MenuIcon = "ri:toggle-line",
                OrderNum = 92,
                ParentId = system.Id,
                IsDeleted = false
            };
            entities.Add(feature);

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "功能编辑",
                PermissionCode = "system:feature:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = feature.Id,
                IsDeleted = false,
                Visible = true,
            });

            //多语言管理
            SysMenuAggregateRoot language = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "多语言管理",
                PermissionCode = "system:language:list",
                MenuType = MenuTypeEnum.Menu,
                RouterName = "language",
                RouterPath = "language",
                Visible = true,
                KeepAlive = true,
                Component = "system/language/index",
                MenuIcon = "ri:translate-2",
                OrderNum = 91,
                ParentId = system.Id,
                IsDeleted = false
            };
            entities.Add(language);

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "词条查询",
                PermissionCode = "system:language:query",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = language.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "词条编辑",
                PermissionCode = "system:language:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 101,
                ParentId = language.Id,
                IsDeleted = false,
                Visible = true,
            });

            //设置管理（独立模块）
            SysMenuAggregateRoot setting = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "设置管理",
                PermissionCode = "system:setting:list",
                MenuType = MenuTypeEnum.Menu,
                RouterName = "setting",
                RouterPath = "setting",
                Visible = true,
                KeepAlive = true,
                Component = "system/setting/index",
                MenuIcon = "ri:settings-4-line",
                OrderNum = 89,
                ParentId = system.Id,
                IsDeleted = false
            };
            entities.Add(setting);

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "设置查询",
                PermissionCode = "system:setting:query",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = setting.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "设置新增",
                PermissionCode = "system:setting:add",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 101,
                ParentId = setting.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "设置编辑",
                PermissionCode = "system:setting:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 102,
                ParentId = setting.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "设置删除",
                PermissionCode = "system:setting:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 103,
                ParentId = setting.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "设置分组管理",
                PermissionCode = "system:setting:group",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 104,
                ParentId = setting.Id,
                IsDeleted = false,
                Visible = true,
            });

            //工作流管理（独立模块）
            SysMenuAggregateRoot workflow = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "工作流管理",
                PermissionCode = "system:workflow:list",
                MenuType = MenuTypeEnum.Menu,
                RouterName = "workflow",
                RouterPath = "workflow",
                Visible = true,
                KeepAlive = true,
                Component = "system/workflow/index",
                MenuIcon = "ri:flow-chart",
                OrderNum = 87,
                ParentId = system.Id,
                IsDeleted = false
            };
            entities.Add(workflow);

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "工作流编辑",
                PermissionCode = "system:workflow:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = workflow.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "工作流删除",
                PermissionCode = "system:workflow:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 101,
                ParentId = workflow.Id,
                IsDeleted = false,
                Visible = true,
            });

            //BPM 管理（独立模块）
            SysMenuAggregateRoot bpm = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "BPM管理",
                PermissionCode = "system:bpm:list",
                MenuType = MenuTypeEnum.Menu,
                RouterName = "bpm",
                RouterPath = "bpm",
                Visible = true,
                KeepAlive = true,
                Component = "system/bpm/index",
                MenuIcon = "ri:git-merge-line",
                OrderNum = 86,
                ParentId = system.Id,
                IsDeleted = false
            };
            entities.Add(bpm);

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "BPM编辑",
                PermissionCode = "system:bpm:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = bpm.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "BPM删除",
                PermissionCode = "system:bpm:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 101,
                ParentId = bpm.Id,
                IsDeleted = false,
                Visible = true,
            });

            //报表管理（独立模块）
            SysMenuAggregateRoot report = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "报表管理",
                PermissionCode = "system:report:list",
                MenuType = MenuTypeEnum.Menu,
                RouterName = "report",
                RouterPath = "report",
                Visible = true,
                KeepAlive = true,
                Component = "system/report/index",
                MenuIcon = "ri:bar-chart-box-line",
                OrderNum = 85,
                ParentId = system.Id,
                IsDeleted = false
            };
            entities.Add(report);

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "报表编辑",
                PermissionCode = "system:report:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = report.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "报表删除",
                PermissionCode = "system:report:remove",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 101,
                ParentId = report.Id,
                IsDeleted = false,
                Visible = true,
            });

            //SaaS管理（独立模块）
            SysMenuAggregateRoot saas = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "SaaS管理",
                PermissionCode = "system:saas:list",
                MenuType = MenuTypeEnum.Menu,
                RouterName = "saas",
                RouterPath = "saas",
                Visible = true,
                KeepAlive = true,
                Component = "system/saas/index",
                MenuIcon = "ri:vip-crown-2-line",
                OrderNum = 84,
                ParentId = system.Id,
                IsDeleted = false
            };
            entities.Add(saas);

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "套餐管理",
                PermissionCode = "system:saas:plan:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = saas.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "订阅管理",
                PermissionCode = "system:saas:subscription:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 101,
                ParentId = saas.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "用量上报",
                PermissionCode = "system:saas:usage:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 102,
                ParentId = saas.Id,
                IsDeleted = false,
                Visible = true,
            });

            //支付管理（独立模块）
            SysMenuAggregateRoot payment = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "支付管理",
                PermissionCode = "system:payment:list",
                MenuType = MenuTypeEnum.Menu,
                RouterName = "payment",
                RouterPath = "payment",
                Visible = true,
                KeepAlive = true,
                Component = "system/payment/index",
                MenuIcon = "ri:wallet-3-line",
                OrderNum = 83,
                ParentId = system.Id,
                IsDeleted = false
            };
            entities.Add(payment);

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "支付方案管理",
                PermissionCode = "system:payment:plan:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = payment.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "支付请求管理",
                PermissionCode = "system:payment:request:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 101,
                ParentId = payment.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "支付Webhook处理",
                PermissionCode = "system:payment:webhook:handle",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 102,
                ParentId = payment.Id,
                IsDeleted = false,
                Visible = true,
            });

            //OpenIddict管理（独立模块）
            SysMenuAggregateRoot openIddict = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "OpenIddict管理",
                PermissionCode = "system:openiddict:list",
                MenuType = MenuTypeEnum.Menu,
                RouterName = "openiddict",
                RouterPath = "openiddict",
                Visible = true,
                KeepAlive = true,
                Component = "system/openiddict/index",
                MenuIcon = "ri:key-2-line",
                OrderNum = 82,
                ParentId = system.Id,
                IsDeleted = false
            };
            entities.Add(openIddict);

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "客户端管理",
                PermissionCode = "system:openiddict:client:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = openIddict.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "Scope管理",
                PermissionCode = "system:openiddict:scope:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 101,
                ParentId = openIddict.Id,
                IsDeleted = false,
                Visible = true,
            });

            //文本模板管理（独立模块）
            SysMenuAggregateRoot textTemplate = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "文本模板管理",
                PermissionCode = "system:texttemplate:list",
                MenuType = MenuTypeEnum.Menu,
                RouterName = "text-template",
                RouterPath = "text-template",
                Visible = true,
                KeepAlive = true,
                Component = "system/text-template/index",
                MenuIcon = "ri:file-text-line",
                OrderNum = 81,
                ParentId = system.Id,
                IsDeleted = false
            };
            entities.Add(textTemplate);

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "模板定义管理",
                PermissionCode = "system:texttemplate:definition:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = textTemplate.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "模板内容管理",
                PermissionCode = "system:texttemplate:content:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 101,
                ParentId = textTemplate.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "模板渲染",
                PermissionCode = "system:texttemplate:render",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 102,
                ParentId = textTemplate.Id,
                IsDeleted = false,
                Visible = true,
            });

            //CMS管理（独立模块）
            SysMenuAggregateRoot cms = new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "CMS管理",
                PermissionCode = "system:cms:list",
                MenuType = MenuTypeEnum.Menu,
                RouterName = "cms",
                RouterPath = "cms",
                Visible = true,
                KeepAlive = true,
                Component = "system/cms/index",
                MenuIcon = "ri:article-line",
                OrderNum = 80,
                ParentId = system.Id,
                IsDeleted = false
            };
            entities.Add(cms);

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "页面管理",
                PermissionCode = "system:cms:page:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 100,
                ParentId = cms.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "博客管理",
                PermissionCode = "system:cms:blog:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 101,
                ParentId = cms.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "内容发布管理",
                PermissionCode = "system:cms:post:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 102,
                ParentId = cms.Id,
                IsDeleted = false,
                Visible = true,
            });

            entities.Add(new SysMenuAggregateRoot(_guidGenerator.Create())
            {
                MenuName = "媒体管理",
                PermissionCode = "system:cms:media:edit",
                MenuType = MenuTypeEnum.Component,
                OrderNum = 103,
                ParentId = cms.Id,
                IsDeleted = false,
                Visible = true,
            });

            //默认值
            entities.ForEach(m =>
            {
                m.IsDeleted = false;
                m.State = true;
                //m.MenuSource = MenuSourceEnum.Pure;
                // m.IsShow = true;
            });

            var p = entities.GroupBy(x => x.Id);
            foreach (var k in p)
            {
                if (k.ToList().Count > 1)
                {
                    Console.WriteLine("菜单id重复");
                }

            }
            return entities;
        }

        private async Task EnsureEnterpriseModuleMenusAsync(Guid systemMenuId)
        {
            var tenant = await EnsureMenuAsync(systemMenuId, "租户管理", "system:tenant:list", MenuTypeEnum.Menu, "tenant", "tenant", "system/tenant/index", "ri:community-line", 93, true);
            await EnsureMenuAsync(tenant.Id, "租户查询", "system:tenant:query", MenuTypeEnum.Component, null, null, null, null, 100, true);
            await EnsureMenuAsync(tenant.Id, "租户编辑", "system:tenant:edit", MenuTypeEnum.Component, null, null, null, null, 101, true);

            var feature = await EnsureMenuAsync(systemMenuId, "功能管理", "system:feature:list", MenuTypeEnum.Menu, "feature", "feature", "system/feature/index", "ri:toggle-line", 92, true);
            await EnsureMenuAsync(feature.Id, "功能编辑", "system:feature:edit", MenuTypeEnum.Component, null, null, null, null, 100, true);

            var language = await EnsureMenuAsync(systemMenuId, "多语言管理", "system:language:list", MenuTypeEnum.Menu, "language", "language", "system/language/index", "ri:translate-2", 91, true);
            await EnsureMenuAsync(language.Id, "词条查询", "system:language:query", MenuTypeEnum.Component, null, null, null, null, 100, true);
            await EnsureMenuAsync(language.Id, "词条编辑", "system:language:edit", MenuTypeEnum.Component, null, null, null, null, 101, true);

            var setting = await EnsureMenuAsync(systemMenuId, "设置管理", "system:setting:list", MenuTypeEnum.Menu, "setting", "setting", "system/setting/index", "ri:settings-4-line", 89, true);
            await EnsureMenuAsync(setting.Id, "设置查询", "system:setting:query", MenuTypeEnum.Component, null, null, null, null, 100, true);
            await EnsureMenuAsync(setting.Id, "设置新增", "system:setting:add", MenuTypeEnum.Component, null, null, null, null, 101, true);
            await EnsureMenuAsync(setting.Id, "设置编辑", "system:setting:edit", MenuTypeEnum.Component, null, null, null, null, 102, true);
            await EnsureMenuAsync(setting.Id, "设置删除", "system:setting:remove", MenuTypeEnum.Component, null, null, null, null, 103, true);
            await EnsureMenuAsync(setting.Id, "设置分组管理", "system:setting:group", MenuTypeEnum.Component, null, null, null, null, 104, true);

            var notification = await EnsureMenuAsync(systemMenuId, "通知管理", "system:notification:list", MenuTypeEnum.Menu, "notification", "notification", "system/notification/index", "ri:notification-2-line", 88, true);
            await EnsureMenuAsync(notification.Id, "通知编辑", "system:notification:edit", MenuTypeEnum.Component, null, null, null, null, 100, true);
            await EnsureMenuAsync(notification.Id, "通知发布", "system:notification:publish", MenuTypeEnum.Component, null, null, null, null, 101, true);

            await RemoveDeprecatedEmailMenusAsync();

            var workflow = await EnsureMenuAsync(systemMenuId, "工作流管理", "system:workflow:list", MenuTypeEnum.Menu, "workflow", "workflow", "system/workflow/index", "ri:flow-chart", 87, true);
            await EnsureMenuAsync(workflow.Id, "工作流编辑", "system:workflow:edit", MenuTypeEnum.Component, null, null, null, null, 100, true);
            await EnsureMenuAsync(workflow.Id, "工作流删除", "system:workflow:remove", MenuTypeEnum.Component, null, null, null, null, 101, true);

            var bpm = await EnsureMenuAsync(systemMenuId, "BPM管理", "system:bpm:list", MenuTypeEnum.Menu, "bpm", "bpm", "system/bpm/index", "ri:git-merge-line", 86, true);
            await EnsureMenuAsync(bpm.Id, "BPM编辑", "system:bpm:edit", MenuTypeEnum.Component, null, null, null, null, 100, true);
            await EnsureMenuAsync(bpm.Id, "BPM删除", "system:bpm:remove", MenuTypeEnum.Component, null, null, null, null, 101, true);

            var report = await EnsureMenuAsync(systemMenuId, "报表管理", "system:report:list", MenuTypeEnum.Menu, "report", "report", "system/report/index", "ri:bar-chart-box-line", 85, true);
            await EnsureMenuAsync(report.Id, "报表编辑", "system:report:edit", MenuTypeEnum.Component, null, null, null, null, 100, true);
            await EnsureMenuAsync(report.Id, "报表删除", "system:report:remove", MenuTypeEnum.Component, null, null, null, null, 101, true);

            var saas = await EnsureMenuAsync(systemMenuId, "SaaS管理", "system:saas:list", MenuTypeEnum.Menu, "saas", "saas", "system/saas/index", "ri:vip-crown-2-line", 84, true);
            await EnsureMenuAsync(saas.Id, "套餐管理", "system:saas:plan:edit", MenuTypeEnum.Component, null, null, null, null, 100, true);
            await EnsureMenuAsync(saas.Id, "订阅管理", "system:saas:subscription:edit", MenuTypeEnum.Component, null, null, null, null, 101, true);
            await EnsureMenuAsync(saas.Id, "用量上报", "system:saas:usage:edit", MenuTypeEnum.Component, null, null, null, null, 102, true);

            var payment = await EnsureMenuAsync(systemMenuId, "支付管理", "system:payment:list", MenuTypeEnum.Menu, "payment", "payment", "system/payment/index", "ri:wallet-3-line", 83, true);
            await EnsureMenuAsync(payment.Id, "支付方案管理", "system:payment:plan:edit", MenuTypeEnum.Component, null, null, null, null, 100, true);
            await EnsureMenuAsync(payment.Id, "支付请求管理", "system:payment:request:edit", MenuTypeEnum.Component, null, null, null, null, 101, true);
            await EnsureMenuAsync(payment.Id, "支付Webhook处理", "system:payment:webhook:handle", MenuTypeEnum.Component, null, null, null, null, 102, true);

            var openIddict = await EnsureMenuAsync(systemMenuId, "OpenIddict管理", "system:openiddict:list", MenuTypeEnum.Menu, "openiddict", "openiddict", "system/openiddict/index", "ri:key-2-line", 82, true);
            await EnsureMenuAsync(openIddict.Id, "客户端管理", "system:openiddict:client:edit", MenuTypeEnum.Component, null, null, null, null, 100, true);
            await EnsureMenuAsync(openIddict.Id, "Scope管理", "system:openiddict:scope:edit", MenuTypeEnum.Component, null, null, null, null, 101, true);

            var textTemplate = await EnsureMenuAsync(systemMenuId, "文本模板管理", "system:texttemplate:list", MenuTypeEnum.Menu, "text-template", "text-template", "system/text-template/index", "ri:file-text-line", 81, true);
            await EnsureMenuAsync(textTemplate.Id, "模板定义管理", "system:texttemplate:definition:edit", MenuTypeEnum.Component, null, null, null, null, 100, true);
            await EnsureMenuAsync(textTemplate.Id, "模板内容管理", "system:texttemplate:content:edit", MenuTypeEnum.Component, null, null, null, null, 101, true);
            await EnsureMenuAsync(textTemplate.Id, "模板渲染", "system:texttemplate:render", MenuTypeEnum.Component, null, null, null, null, 102, true);

            var cms = await EnsureMenuAsync(systemMenuId, "CMS管理", "system:cms:list", MenuTypeEnum.Menu, "cms", "cms", "system/cms/index", "ri:article-line", 80, true);
            await EnsureMenuAsync(cms.Id, "页面管理", "system:cms:page:edit", MenuTypeEnum.Component, null, null, null, null, 100, true);
            await EnsureMenuAsync(cms.Id, "博客管理", "system:cms:blog:edit", MenuTypeEnum.Component, null, null, null, null, 101, true);
            await EnsureMenuAsync(cms.Id, "内容发布管理", "system:cms:post:edit", MenuTypeEnum.Component, null, null, null, null, 102, true);
            await EnsureMenuAsync(cms.Id, "媒体管理", "system:cms:media:edit", MenuTypeEnum.Component, null, null, null, null, 103, true);

            // 聊天管理
            var chat = await EnsureMenuAsync(systemMenuId, "聊天管理", "system:chat:list", MenuTypeEnum.Menu, "chat", "chat", "system/chat/index", "ri:wechat-line", 79, true);
            await EnsureMenuAsync(chat.Id, "聊天发送", "system:chat:send", MenuTypeEnum.Component, null, null, null, null, 100, true);
        }

        /// <summary>
        /// 确保菜单存在，如果存在则更新配置（用于菜单配置变更）
        /// </summary>
        private async Task<SysMenuAggregateRoot> EnsureMenuAsync(
            Guid parentId,
            string menuName,
            string permissionCode,
            MenuTypeEnum menuType,
            string? routerName,
            string? routerPath,
            string? component,
            string? menuIcon,
            int orderNum,
            bool visible)
        {
            var existing = await _repository._DbQueryable.Where(x => x.PermissionCode == permissionCode).FirstAsync();
            if (existing is not null)
            {
                // 如果菜单已存在，更新配置以确保与代码一致
                existing.MenuName = menuName;
                existing.MenuType = menuType;
                existing.RouterName = routerName;
                existing.RouterPath = routerPath;
                existing.Component = component;
                existing.MenuIcon = menuIcon;
                existing.OrderNum = orderNum;
                existing.Visible = visible;
                existing.State = true;
                existing.IsDeleted = false;

                // 不需要更新 ParentId，因为移动菜单到其他父菜单的情况很少见
                // 如果确实需要，可以添加一个 forceUpdateParent 参数

                await _repository.UpdateAsync(existing);
                return existing;
            }

            var entity = new SysMenuAggregateRoot(_guidGenerator.Create(), parentId)
            {
                MenuName = menuName,
                PermissionCode = permissionCode,
                MenuType = menuType,
                RouterName = routerName,
                RouterPath = routerPath,
                Component = component,
                MenuIcon = menuIcon,
                OrderNum = orderNum,
                ParentId = parentId,
                Visible = visible,
                IsDeleted = false,
                State = true
            };

            await _repository.InsertAsync(entity);
            return entity;
        }

        private async Task RemoveDeprecatedEmailMenusAsync()
        {
            var emailPermissions = new[]
            {
                "system:email:list",
                "system:email:query",
                "system:email:send"
            };

            var legacyMenus = await _repository._DbQueryable
                .Where(x => emailPermissions.Contains(x.PermissionCode))
                .ToListAsync();
            if (legacyMenus.Count == 0)
            {
                return;
            }

            var legacyIds = legacyMenus.Select(x => x.Id).ToList();
            await _repository.DeleteAsync(x =>
                emailPermissions.Contains(x.PermissionCode) || legacyIds.Contains(x.ParentId));
        }

    }
}
