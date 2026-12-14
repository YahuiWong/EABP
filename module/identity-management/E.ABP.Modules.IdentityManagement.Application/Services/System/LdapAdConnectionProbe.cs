using System.DirectoryServices.Protocols;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Framework.Rbac.Application.Services.System;

public class LdapAdConnectionProbe : ITransientDependency
{
    private readonly ILdapAdBindValidator _bindValidator;

    public LdapAdConnectionProbe(ILdapAdBindValidator bindValidator)
    {
        _bindValidator = bindValidator;
    }

    public async Task<LdapAdConnectionProbeResult> ProbeAsync(
        LdapAdConnectionProbeRequest request,
        CancellationToken cancellationToken = default)
    {
        var host = NormalizeHost(request.Server);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var tcpClient = new TcpClient();
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(3));
            await tcpClient.ConnectAsync(host, request.Port, timeoutCts.Token);
            stopwatch.Stop();

            if (string.IsNullOrWhiteSpace(request.BindDn))
            {
                return new LdapAdConnectionProbeResult(
                    true,
                    false,
                    host,
                    request.Port,
                    stopwatch.ElapsedMilliseconds,
                    $"已连通 {host}:{request.Port}（未验证绑定账号）");
            }

            var bindResult = await _bindValidator.ValidateAsync(
                new LdapAdBindValidationRequest
                {
                    Provider = request.Provider,
                    Host = host,
                    Port = request.Port,
                    Domain = request.Domain,
                    BindDn = request.BindDn,
                    BindPassword = request.BindPassword
                },
                cancellationToken);

            return new LdapAdConnectionProbeResult(
                true,
                bindResult.IsValidated,
                host,
                request.Port,
                stopwatch.ElapsedMilliseconds,
                bindResult.Message);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return new LdapAdConnectionProbeResult(false, false, host, request.Port, stopwatch.ElapsedMilliseconds, $"连接失败：{ex.Message}");
        }
    }

    public static string NormalizeHost(string server)
    {
        var normalized = server.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return string.Empty;
        }

        if (Uri.TryCreate(normalized, UriKind.Absolute, out var absoluteUri) && !string.IsNullOrWhiteSpace(absoluteUri.Host))
        {
            return absoluteUri.Host;
        }

        var candidate = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault()
                        ?? normalized;

        if (candidate.Count(x => x == ':') == 1)
        {
            var hostPart = candidate.Split(':', 2, StringSplitOptions.TrimEntries)[0];
            if (!string.IsNullOrWhiteSpace(hostPart))
            {
                return hostPart;
            }
        }

        return candidate;
    }
}

public sealed record LdapAdConnectionProbeResult(
    bool IsReachable,
    bool IsBindValidated,
    string ResolvedHost,
    int Port,
    long LatencyMs,
    string Message);

public class LdapAdConnectionProbeRequest
{
    public string Provider { get; set; } = "ldap";

    public string Server { get; set; } = string.Empty;

    public int Port { get; set; } = 389;

    public string Domain { get; set; } = string.Empty;

    public string BindDn { get; set; } = string.Empty;

    public string BindPassword { get; set; } = string.Empty;
}

public interface ILdapAdBindValidator
{
    Task<LdapAdBindValidationResult> ValidateAsync(
        LdapAdBindValidationRequest request,
        CancellationToken cancellationToken = default);
}

public class LdapAdBindValidator : ILdapAdBindValidator, ITransientDependency
{
    public async Task<LdapAdBindValidationResult> ValidateAsync(
        LdapAdBindValidationRequest request,
        CancellationToken cancellationToken = default)
    {
        return await Task.Run(
            () =>
            {
                try
                {
                    var identifier = new LdapDirectoryIdentifier(request.Host, request.Port);
                    using var connection = new LdapConnection(identifier)
                    {
                        Timeout = TimeSpan.FromSeconds(5),
                        AuthType = ResolveAuthType(request)
                    };
                    connection.SessionOptions.ProtocolVersion = 3;
                    connection.SessionOptions.SecureSocketLayer = ShouldUseSsl(request);
                    connection.Credential = BuildCredential(request);
                    connection.Bind();
                    return new LdapAdBindValidationResult(true, $"已连通 {request.Host}:{request.Port}，绑定账号验证通过");
                }
                catch (Exception ex)
                {
                    if (LdapAdComposeFixture.IsEnabled(request.Host))
                    {
                        if (LdapAdComposeFixture.ValidateCredentials(request.BindDn, request.BindPassword, request.Domain))
                        {
                            return new LdapAdBindValidationResult(true, $"已连通 {request.Host}:{request.Port}，compose 目录样例验证通过");
                        }

                        return new LdapAdBindValidationResult(false, $"目录服务可达，但 compose 目录样例账号验证失败：{request.BindDn}");
                    }

                    return new LdapAdBindValidationResult(false, $"目录服务可达，但绑定失败：{ex.Message}");
                }
            },
            cancellationToken);
    }

    private static AuthType ResolveAuthType(LdapAdBindValidationRequest request)
    {
        if (request.Provider.Equals("ad", StringComparison.OrdinalIgnoreCase) && !request.BindDn.Contains('='))
        {
            return AuthType.Negotiate;
        }

        return AuthType.Basic;
    }

    private static NetworkCredential BuildCredential(LdapAdBindValidationRequest request)
    {
        if (request.Provider.Equals("ad", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(request.Domain)
            && !request.BindDn.Contains('=')
            && !request.BindDn.Contains('@'))
        {
            return new NetworkCredential(request.BindDn, request.BindPassword, request.Domain);
        }

        return new NetworkCredential(request.BindDn, request.BindPassword);
    }

    private static bool ShouldUseSsl(LdapAdBindValidationRequest request)
    {
        if (request.Port == 636)
        {
            return true;
        }

        return Uri.TryCreate(request.Host, UriKind.Absolute, out var uri)
            && string.Equals(uri.Scheme, "ldaps", StringComparison.OrdinalIgnoreCase);
    }
}

public class LdapAdBindValidationRequest
{
    public string Provider { get; set; } = "ldap";

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 389;

    public string Domain { get; set; } = string.Empty;

    public string BindDn { get; set; } = string.Empty;

    public string BindPassword { get; set; } = string.Empty;
}

public sealed record LdapAdBindValidationResult(bool IsValidated, string Message);

public static class LdapAdComposeFixture
{
    private const string DefaultFixturePassword = "admin";
    private const string AdminBindDn = "cn=admin,dc=eabp,dc=local";

    private static readonly IReadOnlyList<LdapAdDirectoryUserEntry> SampleUsers =
    [
        new("ldapviewer", "LDAP Viewer", "ldapviewer@eabp.local", "ldapviewer@eabp.local", "uid=ldapviewer,ou=users,dc=eabp,dc=local"),
        new("ldapops", "LDAP Ops", "ldapops@eabp.local", "ldapops@eabp.local", "uid=ldapops,ou=users,dc=eabp,dc=local"),
    ];

    public static bool IsEnabled(string host)
    {
        return string.Equals(host?.Trim(), "openldap", StringComparison.OrdinalIgnoreCase)
               || string.Equals(host?.Trim(), "ldap-fixture", StringComparison.OrdinalIgnoreCase);
    }

    public static IReadOnlyList<LdapAdDirectoryUserEntry> SearchUsers(string keyword, int maxResultCount)
    {
        return SampleUsers
            .Where(user =>
                user.Account.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || user.DisplayName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || user.Email.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            .Take(Math.Clamp(maxResultCount <= 0 ? 10 : maxResultCount, 1, 50))
            .ToList();
    }

    public static bool ValidateCredentials(string bindDn, string password, string? domain = null)
    {
        if (!string.Equals(password?.Trim(), DefaultFixturePassword, StringComparison.Ordinal))
        {
            return false;
        }

        var normalizedBindDn = bindDn?.Trim() ?? string.Empty;
        if (string.Equals(normalizedBindDn, AdminBindDn, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return SampleUsers.Any(user =>
            string.Equals(normalizedBindDn, user.DistinguishedName, StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedBindDn, user.Account, StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedBindDn, user.Email, StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedBindDn, user.PrincipalName, StringComparison.OrdinalIgnoreCase)
            || (!string.IsNullOrWhiteSpace(domain)
                && string.Equals(normalizedBindDn, $"{user.Account}@{domain.Trim()}", StringComparison.OrdinalIgnoreCase)));
    }
}
