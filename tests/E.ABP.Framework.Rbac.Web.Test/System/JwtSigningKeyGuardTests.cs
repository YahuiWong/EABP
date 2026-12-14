using E.ABP.Framework.AspNetCore.Security;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

/// <summary>
/// 守卫 JWT 签名密钥的启动期校验。
///
/// 背景：本仓库此前把签名密钥硬编码在 <c>JwtOptions</c> 的字段初始值里，
/// 那等于把密钥编译进 DLL —— 任何人反编译即可取得它并伪造任意 JWT。
/// 现在默认值已移除，密钥必须来自配置或环境变量，由
/// <see cref="JwtSigningKeyGuard"/> 在启动期兜底。
///
/// 这些用例的意义在于「反证」：如果守卫被误改成永远放行，下面的生产环境用例
/// 会立刻失败。只验证「能编译」不足以说明安全属性成立。
/// </summary>
public class JwtSigningKeyGuardTests
{
    // 明显是测试值的密钥，非真实凭据。长度足以通过 32 字节下限校验。
    private const string ValidKey = "eabp-test-only-signing-key-not-for-production-0123456789";

    [Fact]
    public void Should_Return_Configured_Key_Unchanged()
    {
        var result = JwtSigningKeyGuard.Ensure(ValidKey, "JwtOptions", isProduction: true);

        result.ShouldBe(ValidKey);
    }

    [Fact]
    public void Should_Throw_In_Production_When_Key_Missing()
    {
        var act = () => JwtSigningKeyGuard.Ensure(null, "JwtOptions", isProduction: true);

        act.ShouldThrow<InvalidOperationException>();
    }

    [Fact]
    public void Should_Throw_In_Production_When_Key_Is_Whitespace()
    {
        var act = () => JwtSigningKeyGuard.Ensure("   ", "RefreshJwtOptions", isProduction: true);

        act.ShouldThrow<InvalidOperationException>();
    }

    [Fact]
    public void Should_Generate_Ephemeral_Key_In_Development()
    {
        string? captured = null;

        var result = JwtSigningKeyGuard.Ensure(
            null, "JwtOptions", isProduction: false, onEphemeralKeyGenerated: k => captured = k);

        captured.ShouldNotBeNull();
        result.ShouldNotBeNullOrWhiteSpace();
        result.ShouldBe(captured);
    }

    [Fact]
    public void Should_Report_Which_Configuration_Section_Is_Missing()
    {
        var act = () => JwtSigningKeyGuard.Ensure(null, "RefreshJwtOptions", isProduction: true);

        // 报错必须指名缺失的配置节，否则运维不知道该配哪一个。
        act.ShouldThrow<InvalidOperationException>().Message.ShouldContain("RefreshJwtOptions");
    }

    [Fact]
    public void Should_Generate_Different_Key_On_Each_Call()
    {
        var first = JwtSigningKeyGuard.Ensure(null, "JwtOptions", isProduction: false);
        var second = JwtSigningKeyGuard.Ensure(null, "JwtOptions", isProduction: false);

        // 临时密钥必须每次随机，不能被缓存或复用成固定值。
        first.ShouldNotBe(second);
    }

    [Theory]
    [InlineData("short")]                       // 5 字节
    [InlineData("not-long-enough")]             // 15 字节
    public void Should_Reject_Key_Shorter_Than_256_Bits(string weakKey)
    {
        // HS* 系列要求至少 256 位（32 字节）。过短的密钥本会在首次签发时才炸，
        // 守卫把它提前到启动期。
        var act = () => JwtSigningKeyGuard.Ensure(weakKey, "JwtOptions", isProduction: true);

        act.ShouldThrow<InvalidOperationException>();
    }
}