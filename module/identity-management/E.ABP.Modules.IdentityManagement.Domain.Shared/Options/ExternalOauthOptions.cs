namespace E.ABP.Framework.Rbac.Domain.Shared.Options;

public class ExternalOauthOptions
{
    public int StateExpireSeconds { get; set; } = 300;

    public int PendingBindingExpireSeconds { get; set; } = 600;

    public GithubOauthOptions Github { get; set; } = new();

    public WechatOauthOptions Wechat { get; set; } = new();
}

public class GithubOauthOptions
{
    public string ClientId { get; set; } = string.Empty;

    public string ClientSecret { get; set; } = string.Empty;

    public string AuthorizeUrl { get; set; } = "https://github.com/login/oauth/authorize";

    public string TokenUrl { get; set; } = "https://github.com/login/oauth/access_token";

    public string UserInfoUrl { get; set; } = "https://api.github.com/user";

    public string Scope { get; set; } = "read:user user:email";
}

public class WechatOauthOptions
{
    public string AppId { get; set; } = string.Empty;

    public string AppSecret { get; set; } = string.Empty;

    public string AuthorizeUrl { get; set; } = "https://open.weixin.qq.com/connect/qrconnect";

    public string TokenUrl { get; set; } = "https://api.weixin.qq.com/sns/oauth2/access_token";

    public string UserInfoUrl { get; set; } = "https://api.weixin.qq.com/sns/userinfo";

    public string Scope { get; set; } = "snsapi_login";
}
