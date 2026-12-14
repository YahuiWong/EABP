using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace E.ABP.Framework.Rbac.Domain.Shared.Options
{
    public class JwtOptions
    {
        /// <summary>
        /// 签发方。默认值是项目自身的占位域名，不是任何第三方域名；
        /// 部署时请在配置中覆盖为实际对外域名。
        /// </summary>
        public string Issuer { get; set; } = "eabp.local";

        /// <summary>
        /// 受众。同上，部署时覆盖。
        /// 注意：这里曾写成 <c>https//ccnetcore.com</c>（缺少冒号），是上游模板遗留的 bug。
        /// </summary>
        public string Audience { get; set; } = "eabp.local";

        /// <summary>
        /// JWT 签名密钥。
        /// <para>
        /// <b>故意不设默认值。</b>此前这里硬编码了一个密钥，那会被编译进 DLL——
        /// 任何人反编译即可取得它并伪造任意 JWT。
        /// </para>
        /// <para>
        /// 缺失时由 <c>E.ABP.Framework.AspNetCore.Security.JwtSigningKeyGuard</c> 在启动期处理：
        /// 生产环境抛异常终止，开发环境生成一次性临时密钥并告警。
        /// </para>
        /// </summary>
        public string? SecurityKey { get; set; }

        public long ExpiresMinuteTime { get; set; } = 120;
    }
}
