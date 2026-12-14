namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account
{
    public class RegisterDto
    {

        //电话号码，根据code的表示来获取

        /// <summary>
        /// 账号
        /// </summary>
        public string UserName { get; set; }

        /// <summary>
        /// 密码
        /// </summary>
        public string Password { get; set; }

        /// <summary>
        /// 唯一标识码
        /// </summary>
        public string? Uuid { get; set; }

        /// <summary>
        /// 电话
        /// </summary>
        public long? Phone { get; set; }

        /// <summary>
        /// 邮箱
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// 验证码
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// 邮箱验证码（邮箱注册时使用，未提供时兼容使用 Code 字段）
        /// </summary>
        public string? EmailCode { get; set; }
        
        /// <summary>
        /// 昵称
        /// </summary>
        public string? Nick{ get; set; }

        /// <summary>
        /// 外部登录提供方（wechat/github）
        /// </summary>
        public string? ExternalProvider { get; set; }

        /// <summary>
        /// 外部提供方用户Id
        /// </summary>
        public string? ExternalProviderUserId { get; set; }

        /// <summary>
        /// 外部绑定票据（OAuth 登录未绑定时由后端签发）
        /// </summary>
        public string? ExternalBindingTicket { get; set; }
        
    }
}
