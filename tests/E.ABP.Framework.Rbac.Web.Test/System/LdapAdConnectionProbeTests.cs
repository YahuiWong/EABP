using System.Net;
using System.Net.Sockets;
using E.ABP.Framework.Rbac.Application.Services.System;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class LdapAdConnectionProbeTests
{
    [Theory]
    [InlineData("ldap://corp.example.com", "corp.example.com")]
    [InlineData("ldaps://directory.internal:636", "directory.internal")]
    [InlineData("directory.internal:389", "directory.internal")]
    [InlineData("directory.internal", "directory.internal")]
    public void NormalizeHost_Should_Extract_Server_Name(string input, string expected)
    {
        LdapAdConnectionProbe.NormalizeHost(input).ShouldBe(expected);
    }

    [Fact]
    public async Task ProbeAsync_Should_Succeed_For_Reachable_Local_Port()
    {
        var probe = new LdapAdConnectionProbe(new FakeBindValidator());
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            var acceptTask = listener.AcceptTcpClientAsync();

            var result = await probe.ProbeAsync(new LdapAdConnectionProbeRequest
            {
                Server = "127.0.0.1",
                Port = port
            });

            result.IsReachable.ShouldBeTrue();
            result.IsBindValidated.ShouldBeFalse();
            result.ResolvedHost.ShouldBe("127.0.0.1");
            result.Port.ShouldBe(port);
            result.Message.ShouldContain("未验证绑定账号");

            using var client = await acceptTask;
        }
        finally
        {
            listener.Stop();
        }
    }

    [Fact]
    public async Task ProbeAsync_Should_Report_Bind_Validation_When_Credentials_Are_Provided()
    {
        var probe = new LdapAdConnectionProbe(new FakeBindValidator());
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            var acceptTask = listener.AcceptTcpClientAsync();

            var result = await probe.ProbeAsync(new LdapAdConnectionProbeRequest
            {
                Provider = "ldap",
                Server = "127.0.0.1",
                Port = port,
                BindDn = "cn=admin,dc=corp,dc=example,dc=com",
                BindPassword = "secret"
            });

            result.IsReachable.ShouldBeTrue();
            result.IsBindValidated.ShouldBeTrue();
            result.Message.ShouldContain("绑定账号验证通过");

            using var client = await acceptTask;
        }
        finally
        {
            listener.Stop();
        }
    }

    private sealed class FakeBindValidator : ILdapAdBindValidator
    {
        public Task<LdapAdBindValidationResult> ValidateAsync(
            LdapAdBindValidationRequest request,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new LdapAdBindValidationResult(true, $"已连通 {request.Host}:{request.Port}，绑定账号验证通过"));
        }
    }
}
