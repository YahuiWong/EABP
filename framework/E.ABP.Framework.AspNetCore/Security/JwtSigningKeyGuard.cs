using System;
using System.Security.Cryptography;

namespace E.ABP.Framework.AspNetCore.Security;

/// <summary>
/// JWT 签名密钥的启动期校验。
/// </summary>
/// <remarks>
/// 本仓库历史上把签名密钥硬编码在 <c>JwtOptions</c> 的字段初始值里，
/// 那意味着密钥会被编译进 DLL：任何人反编译都能拿到，且能伪造任意 JWT。
/// 现在默认值已移除，密钥必须来自配置或环境变量。
/// <para>
/// 缺失时的行为按环境区分：
/// <list type="bullet">
/// <item><description><b>生产</b>：抛异常终止启动。宁可起不来，也不要带着一个
/// 无人知晓的密钥对外服务。</description></item>
/// <item><description><b>开发</b>：生成一次性随机密钥并记录告警。保证「clone 下来
/// 就能跑」，代价是重启后此前签发的 JWT 全部失效——这个代价在开发环境可以接受，
/// 但绝不允许延续到生产。</description></item>
/// </list>
/// </para>
/// </remarks>
public static class JwtSigningKeyGuard
{
    /// <summary>
    /// 确保 JWT 签名密钥存在，返回最终生效的密钥。
    /// </summary>
    /// <param name="securityKey">从配置绑定到的原始密钥，可为 null 或空白。</param>
    /// <param name="optionsName">配置节名称，仅用于报错信息定位，例如 <c>"JwtOptions"</c>。</param>
    /// <param name="isProduction">当前是否生产环境。</param>
    /// <param name="onEphemeralKeyGenerated">
    /// 开发环境生成临时密钥时的回调，用于把新密钥写回配置对象。生产环境不会调用。
    /// </param>
    /// <param name="logWarning">开发环境记录告警的回调。</param>
    /// <returns>最终生效的签名密钥。</returns>
    /// <exception cref="InvalidOperationException">生产环境缺失密钥时抛出。</exception>
    public static string Ensure(
        string? securityKey,
        string optionsName,
        bool isProduction,
        Action<string>? onEphemeralKeyGenerated = null,
        Action<string>? logWarning = null)
    {
        if (!string.IsNullOrWhiteSpace(securityKey))
        {
            ValidateKeyLength(securityKey, optionsName);
            return securityKey;
        }

        if (isProduction)
        {
            throw new InvalidOperationException(
                $"缺少 JWT 签名密钥：配置节 \"{optionsName}:SecurityKey\" 为空。" +
                "生产环境禁止使用默认或临时密钥——那等同于允许任何人伪造 JWT。" +
                "请通过环境变量或配置文件注入一个至少 256 位的随机密钥。");
        }

        // 64 字节 = 512 位，足够覆盖 HS256/HS384/HS512 的最低要求。
        var ephemeral = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        onEphemeralKeyGenerated?.Invoke(ephemeral);
        logWarning?.Invoke(
            $"配置节 \"{optionsName}:SecurityKey\" 为空，已在开发环境生成一次性临时签名密钥。" +
            "应用重启后此前签发的 JWT 将全部失效。请勿在生产环境依赖此行为。");

        return ephemeral;
    }

    /// <summary>
    /// HS* 系列算法要求密钥不短于 256 位（32 字节）。过短的密钥会在首次签发时才失败，
    /// 与其把问题推迟到运行时，不如在启动期就报清楚。
    /// </summary>
    private static void ValidateKeyLength(string securityKey, string optionsName)
    {
        // 配置里常见的是原始字符串而非 base64，这里按其 UTF-8 字节长度衡量。
        var byteLength = System.Text.Encoding.UTF8.GetByteCount(securityKey);
        if (byteLength < 32)
        {
            throw new InvalidOperationException(
                $"JWT 签名密钥过短：配置节 \"{optionsName}:SecurityKey\" 只有 {byteLength} 字节，" +
                "HS* 系列算法要求至少 32 字节（256 位）。" +
                "可用 `openssl rand -base64 64` 生成一个。");
        }
    }
}