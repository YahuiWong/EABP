using E.ABP.Modules.SettingManagement.Application.Options;
using E.ABP.Modules.SettingManagement.Application.Services;
using Shouldly;

namespace E.ABP.Modules.SettingManagement.Application.Test;

public class AesSettingValueEncryptionServiceTests
{
    [Fact]
    public void Encrypt_And_Decrypt_Should_RoundTrip()
    {
        var service = new AesSettingValueEncryptionService(
            Microsoft.Extensions.Options.Options.Create(new SettingEncryptionOptions { Secret = "unit-test-secret" }));

        var cipher = service.Encrypt("plain-value");
        var plain = service.Decrypt(cipher);

        cipher.ShouldNotBe("plain-value");
        plain.ShouldBe("plain-value");
    }
}
