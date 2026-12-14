namespace E.ABP.Framework.Rbac.Domain.Shared.Dtos;

public class Vue3PureRouterDto
{
    public Guid Id { get; set; }
    public Guid ParentId { get; set; }
    public string Path { get; set; }
    public string Name { get; set; }
    public MetaPureRouterDto Meta { get; set; } = new MetaPureRouterDto();
    
    public string? component { get; set; }
    //@Schema(description = "跳转链接", example = "https://www.youlai.tech")
    public string redirect{get;set;}
    public List<Vue3PureRouterDto>? Children { get; set; }
}

public class MetaPureRouterDto
{
    //@Schema(description = "路由title")
    public string title{get;set;}

    //@Schema(description = "ICON")
    public string icon{get;set;}

    //@Schema(description = "是否隐藏(true-是 false-否)", example = "true")
    public bool hidden{get;set;}
    //@Schema(description = "拥有路由权限的角色编码", example = "['ADMIN','ROOT']")
    public List<string> roles{get;set;}

    //@Schema(description = "【菜单】是否开启页面缓存", example = "true")
    //@JsonInclude(JsonInclude.Include.NON_NULL)
    public bool keepAlive{get;set;}
    //@Schema(description = "【目录】只有一个子路由是否始终显示", example = "true")
    //@JsonInclude(JsonInclude.Include.NON_NULL)
    public bool alwaysShow{get;set;}
    /// <summary>
    /// 参数
    /// </summary>
    public  Dictionary<string, string> Params { get; set; }
}